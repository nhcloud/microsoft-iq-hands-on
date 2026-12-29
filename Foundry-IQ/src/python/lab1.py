"""Lab 1 — index -> knowledge source -> knowledge base -> cited answer.

    python lab1.py                     build everything, then ask the default question
    python lab1.py "your question"     build everything, then ask your own
"""
import json
import sys

import requests
from azure.search.documents import SearchClient
from azure.search.documents.indexes import SearchIndexClient
from azure.search.documents.indexes.models import (
    AzureOpenAIVectorizer,
    AzureOpenAIVectorizerParameters,
    HnswAlgorithmConfiguration,
    KnowledgeBase,
    KnowledgeBaseAzureOpenAIModel,
    KnowledgeSourceReference,
    SearchField,
    SearchIndex,
    SearchIndexFieldReference,
    SearchIndexKnowledgeSource,
    SearchIndexKnowledgeSourceParameters,
    SemanticConfiguration,
    SemanticField,
    SemanticPrioritizedFields,
    SemanticSearch,
    VectorSearch,
    VectorSearchProfile,
)
from azure.search.documents.knowledgebases import KnowledgeBaseRetrievalClient
from azure.search.documents.knowledgebases.models import (
    KnowledgeBaseMessage,
    KnowledgeBaseMessageTextContent,
    KnowledgeBaseRetrievalRequest,
    KnowledgeRetrievalLowReasoningEffort,
    KnowledgeRetrievalOutputMode,
    SearchIndexKnowledgeSourceParams,
)

from common import (
    AOAI_ENDPOINT,
    EMBEDDING_DEPLOYMENT,
    GPT_DEPLOYMENT,
    GPT_MODEL,
    INDEX_NAME,
    KNOWLEDGE_BASE_NAME,
    KNOWLEDGE_SOURCE_NAME,
    SEARCH_ENDPOINT,
    credential,
)

# NASA "Earth at Night", already chunked and embedded with text-embedding-3-large
DATA_URL = (
    "https://raw.githubusercontent.com/Azure-Samples/azure-search-sample-data/"
    "main/nasa-e-book/earth-at-night-json/documents.json"
)
DEFAULT_QUESTION = (
    "Why is the Nile visible from space at night, and how does that compare to the Sahara?"
)


def build_index() -> SearchIndex:
    return SearchIndex(
        name=INDEX_NAME,
        fields=[
            SearchField(name="id", type="Edm.String", key=True, filterable=True),
            SearchField(name="page_chunk", type="Edm.String", searchable=True),
            SearchField(
                name="page_embedding_text_3_large",
                type="Collection(Edm.Single)",
                searchable=True,
                stored=False,
                vector_search_dimensions=3072,
                vector_search_profile_name="vector-profile",
            ),
            SearchField(name="page_number", type="Edm.Int32", filterable=True),
        ],
        vector_search=VectorSearch(
            algorithms=[HnswAlgorithmConfiguration(name="hnsw")],
            profiles=[
                VectorSearchProfile(
                    name="vector-profile",
                    algorithm_configuration_name="hnsw",
                    vectorizer_name="openai-vectorizer",
                )
            ],
            # Lets the search service embed each query for us
            vectorizers=[
                AzureOpenAIVectorizer(
                    vectorizer_name="openai-vectorizer",
                    parameters=AzureOpenAIVectorizerParameters(
                        resource_url=AOAI_ENDPOINT,
                        deployment_name=EMBEDDING_DEPLOYMENT,
                        model_name="text-embedding-3-large",
                    ),
                )
            ],
        ),
        # Not optional: agentic retrieval requires a semantic configuration
        semantic_search=SemanticSearch(
            default_configuration_name="semantic-config",
            configurations=[
                SemanticConfiguration(
                    name="semantic-config",
                    prioritized_fields=SemanticPrioritizedFields(
                        content_fields=[SemanticField(field_name="page_chunk")]
                    ),
                )
            ],
        ),
    )


def build_knowledge_source() -> SearchIndexKnowledgeSource:
    return SearchIndexKnowledgeSource(
        name=KNOWLEDGE_SOURCE_NAME,
        description="NASA Earth at Night data",
        search_index_parameters=SearchIndexKnowledgeSourceParameters(
            search_index_name=INDEX_NAME,
            source_data_fields=[
                SearchIndexFieldReference(name="id"),
                SearchIndexFieldReference(name="page_number"),
            ],
        ),
    )


def build_knowledge_base() -> KnowledgeBase:
    return KnowledgeBase(
        name=KNOWLEDGE_BASE_NAME,
        knowledge_sources=[KnowledgeSourceReference(name=KNOWLEDGE_SOURCE_NAME)],
        models=[
            KnowledgeBaseAzureOpenAIModel(
                azure_open_ai_parameters=AzureOpenAIVectorizerParameters(
                    resource_url=AOAI_ENDPOINT,
                    deployment_name=GPT_DEPLOYMENT,
                    model_name=GPT_MODEL,
                )
            )
        ],
        output_mode=KnowledgeRetrievalOutputMode.ANSWER_SYNTHESIS,
        answer_instructions=(
            "Provide a concise, informative answer grounded in the retrieved documents."
        ),
    )


def build_request(question: str) -> KnowledgeBaseRetrievalRequest:
    return KnowledgeBaseRetrievalRequest(
        messages=[
            KnowledgeBaseMessage(
                role="user", content=[KnowledgeBaseMessageTextContent(text=question)]
            )
        ],
        knowledge_source_params=[
            SearchIndexKnowledgeSourceParams(
                knowledge_source_name=KNOWLEDGE_SOURCE_NAME,
                include_references=True,
                include_reference_source_data=True,
            )
        ],
        include_activity=True,
        retrieval_reasoning_effort=KnowledgeRetrievalLowReasoningEffort(),
    )


def upload_documents() -> None:
    response = requests.get(DATA_URL, timeout=120)
    response.raise_for_status()
    documents = response.json()

    search_client = SearchClient(SEARCH_ENDPOINT, INDEX_NAME, credential)
    for start in range(0, len(documents), 50):  # small batches keep requests under 16 MB
        search_client.upload_documents(documents[start : start + 50])
    print(f"   {len(documents)} documents uploaded")


def main() -> None:
    question = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_QUESTION
    index_client = SearchIndexClient(SEARCH_ENDPOINT, credential)

    print(f"1. Index '{INDEX_NAME}'")
    index_client.create_or_update_index(build_index())
    upload_documents()

    print(f"2. Knowledge source '{KNOWLEDGE_SOURCE_NAME}'")
    index_client.create_or_update_knowledge_source(build_knowledge_source())

    print(f"3. Knowledge base '{KNOWLEDGE_BASE_NAME}'")
    index_client.create_or_update_knowledge_base(build_knowledge_base())

    print(f"4. Asking: {question}")
    retrieval_client = KnowledgeBaseRetrievalClient(
        endpoint=SEARCH_ENDPOINT,
        knowledge_base_name=KNOWLEDGE_BASE_NAME,
        credential=credential,
    )
    result = retrieval_client.retrieve(build_request(question))

    print("\n=== Answer ===")
    for message in result.response or []:
        for content in message.content:
            print(content.text)

    print("\n=== References ===")
    for reference in result.references or []:
        print(f"[{reference.id}] {json.dumps(reference.source_data)}")

    print("\n=== Activity ===")
    for activity in result.activity or []:
        print(json.dumps(activity.as_dict()))


if __name__ == "__main__":
    main()
