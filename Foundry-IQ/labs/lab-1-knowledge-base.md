# Lab 1 — From an index to a grounded answer

**25 minutes** · Python: [`lab1.py`](../src/python/lab1.py) · C#: [`Lab1.cs`](../src/dotnet/Lab1.cs)

---

## What you're building

By the end of this lab you will ask a question in plain English and get back a written answer with citations pointing at the documents it came from — not a list of search hits.

Three pieces, in order:

```
documents  →  search index  →  knowledge source  →  knowledge base  →  cited answer
```

- **Search index** — where the chunks and their vectors live.
- **Knowledge source** — a pointer that tells Foundry IQ where the data is and which fields identify it for citations.
- **Knowledge base** — the source plus a model, plus the instruction to synthesize an answer rather than return raw chunks.

**Done when:** you have printed a synthesized answer, at least one reference, and the activity log for a question about your documents.

---

## Before you start

- [`00-setup.md`](00-setup.md) complete, `az login` done.
- `.env` filled in, setup check prints `Ready.`
- Permissions granted **and checked** ([setup step 5](00-setup.md#5-grant-permissions)). The setup check doesn't cover them. This lab uses rows 1, 2, 3 and 5.
- Terminal open in your language folder. Python: virtual environment activated.

> Every step runs in **Python** or **C#**: same steps, same resource names, so you can even build in one and query from the other. Run Python commands from `Foundry-IQ/src/python` and C# commands from `Foundry-IQ/src/dotnet`. The snippets below are excerpts from [`lab1.py`](../src/python/lab1.py) and [`Lab1.cs`](../src/dotnet/Lab1.cs).

Run the lab now. It does all four steps in one go, and takes a minute or two:

**Python**

```bash
python lab1.py
```

**C#**

```bash
dotnet run -- lab1
```

Then read through the steps below to see what each part did. It's safe to run again: every step creates or updates.

---

## Step 1 — Create the index and load documents

*(~6 min)*

The code is in the sample file, not in this guide: open [`lab1.py`](../src/python/lab1.py#L63) and find `build_index`, or open [`Lab1.cs`](../src/dotnet/Lab1.cs#L51) and find `BuildIndex`. You already ran it as part of the `lab1` command. What it builds:

- A text field for the chunk content and a vector field (3072 dimensions for `text-embedding-3-large`).
- A **vector search profile** using HNSW, with an Azure OpenAI vectorizer pointed at your embedding deployment — so the service embeds your text for you at index and query time.
- A **semantic configuration**. This is not optional: agentic retrieval requires it.

Then it uploads the sample documents (the NASA *Earth at Night* set).

> **Using your own documents instead?** You can, but do it in the stretch section at the end. Getting a known-good corpus working first means that when something breaks in step 3, you know it isn't your data.

**Checkpoint 1** — in the Azure portal, open your search service → **Search management → Indexes**. `workshop-index` is there with a document count greater than zero. The count can lag by a minute.

---

## Step 2 — Create the knowledge source

*(~4 min)*

A knowledge source wraps the index and declares which fields carry the identity of a chunk, so citations can point back at something real.

**Python**

```python
knowledge_source = SearchIndexKnowledgeSource(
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

index_client.create_or_update_knowledge_source(knowledge_source=knowledge_source)
```

**C#**

```csharp
var knowledgeSource = new SearchIndexKnowledgeSource(
    knowledgeSourceName,
    new SearchIndexKnowledgeSourceParameters(indexName)
    {
        SourceDataFields =
        {
            new SearchIndexFieldReference("id"),
            new SearchIndexFieldReference("page_number"),
        },
    })
{
    Description = "NASA Earth at Night data",
};

await indexClient.CreateOrUpdateKnowledgeSourceAsync(knowledgeSource);
```

The `source_data_fields` are what you'll see coming back in references later. Choose fields a human could use to find the original — an id, a page number, a title, a URL.

**Checkpoint 2** — the call returns without error and the knowledge source is listed on your search service.

---

## Step 3 — Create the knowledge base

*(~5 min)*

The knowledge base is where retrieval stops being search and starts being an answer. It pairs your source with a model and tells it what to produce.

**Python**

```python
knowledge_base = KnowledgeBase(
    name=KNOWLEDGE_BASE_NAME,
    models=[
        KnowledgeBaseAzureOpenAIModel(
            azure_open_ai_parameters=AzureOpenAIVectorizerParameters(
                resource_url=AOAI_ENDPOINT,
                deployment_name=GPT_DEPLOYMENT,
                model_name=GPT_MODEL,
            )
        )
    ],
    knowledge_sources=[KnowledgeSourceReference(name=KNOWLEDGE_SOURCE_NAME)],
    output_mode=KnowledgeRetrievalOutputMode.ANSWER_SYNTHESIS,
    answer_instructions="Provide a concise, informative answer grounded in the retrieved documents.",
)

index_client.create_or_update_knowledge_base(knowledge_base)
```

**C#**

```csharp
var knowledgeBase = new KnowledgeBase(
    knowledgeBaseName,
    [new KnowledgeSourceReference(knowledgeSourceName)])
{
    Models =
    {
        new KnowledgeBaseAzureOpenAIModel(new AzureOpenAIVectorizerParameters
        {
            ResourceUri = new Uri(aoaiEndpoint),
            DeploymentName = gptDeployment,
            ModelName = gptModel,
        }),
    },
    OutputMode = KnowledgeRetrievalOutputMode.AnswerSynthesis,
    AnswerInstructions = "Provide a concise, informative answer grounded in the retrieved documents.",
};

await indexClient.CreateOrUpdateKnowledgeBaseAsync(knowledgeBase);
```

Two things to notice:

**`output_mode=ANSWER_SYNTHESIS`** is the switch. Without it you get ranked chunks back and you're writing the answer yourself. With it, the knowledge base writes the answer and attaches citations.

**`answer_instructions`** is your steering. It shapes tone, length and format of every answer this knowledge base produces. Worth coming back to in the stretch section.

**Checkpoint 3** — the knowledge base exists.

---

## Step 4 — Ask it something

*(~6 min)*

**Python**

```python
retrieval_client = KnowledgeBaseRetrievalClient(
    endpoint=SEARCH_ENDPOINT,
    knowledge_base_name=KNOWLEDGE_BASE_NAME,
    credential=credential,
)

result = retrieval_client.retrieve(
    KnowledgeBaseRetrievalRequest(
        messages=[
            KnowledgeBaseMessage(
                role="user",
                content=[KnowledgeBaseMessageTextContent(text=query)],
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
)
```

**C#**

```csharp
var retrievalClient = new KnowledgeBaseRetrievalClient(
    new Uri(searchEndpoint), knowledgeBaseName, credential);

var request = new KnowledgeBaseRetrievalRequest
{
    Messages =
    {
        new KnowledgeBaseMessage([new KnowledgeBaseMessageTextContent(question)]) { Role = "user" },
    },
    KnowledgeSourceParams =
    {
        new SearchIndexKnowledgeSourceParams(knowledgeSourceName)
        {
            IncludeReferences = true,
            IncludeReferenceSourceData = true,
        },
    },
    IncludeActivity = true,
    RetrievalReasoningEffort = new KnowledgeRetrievalLowReasoningEffort(),
};

KnowledgeBaseRetrievalResponse result = await retrievalClient.RetrieveAsync(request);
```

The default question has two parts in it, so you can watch the planner split it:

> "Why is the Nile visible from space at night, and how does that compare to the Sahara?"

Ask your own by passing it as an argument:

**Python**

```bash
python lab1.py "How do scientists use night lights to study cities?"
```

**C#**

```bash
dotnet run -- lab1 "How do scientists use night lights to study cities?"
```

The sample prints three things, separately:

1. **The answer** — the synthesized text.
2. **The references** — what it cited, including the source data fields you declared in step 2.
3. **The activity log** (`include_activity=True`) — the sub-queries it generated, which sources it searched, and what came back.

The activity log is the lab's real payload. It is how you answer "where did this come from" later, and it is the first place you look when an agent answers from the wrong source.

**Checkpoint 4** — you can point at a specific sub-query in the activity log and say why the planner wrote it.

---

## Minimum path

Steps 1 through 4, checkpoint 4 reached. If you're there, you've built the thing the next two labs sit on.

---

## Stretch

Pick whichever interests you — no need to do all three.

**Change the answer instructions.** Rewrite `answer_instructions` ("answer in bullet points", "always state what you could not find", "answer as if for a non-technical reader"), update the knowledge base, and re-run the same question. This is the cheapest control surface in the whole system and most people never touch it.

**Add a second source.** Point a new knowledge source at a storage container of PDFs. Foundry IQ builds the ingestion for you: discovery, chunking, embedding and indexing. The search service reads the container with its managed identity, so there's still no key.

*1. Create the storage and grant access.* Use the terminal from setup, or set the variables again ([steps 2 and 4c](00-setup.md#2-sign-in-and-choose-names)). First choose a globally unique name of 3–24 lowercase letters and digits. PowerShell: `$STORAGE = "stiq<initials-and-digits>"`. Bash: `STORAGE="stiq<initials-and-digits>"`. Then:

```bash
az storage account create --name $STORAGE --resource-group $RG --location $LOCATION --sku Standard_LRS --allow-blob-public-access false
az storage account show --name $STORAGE --resource-group $RG --query id -o tsv
```

The second command prints the storage account's resource ID. Save it as `STORAGE_ID` (PowerShell: `$STORAGE_ID = "<id>"`, Bash: `STORAGE_ID="<id>"`), then let yourself upload and let the search service's identity read:

```bash
az role assignment create --assignee-object-id $ME --assignee-principal-type User --role "Storage Blob Data Contributor" --scope $STORAGE_ID
az role assignment create --assignee-object-id $SEARCH_MI --assignee-principal-type ServicePrincipal --role "Storage Blob Data Reader" --scope $STORAGE_ID
```

*2. Upload a few PDFs.* Wait a few minutes for the roles, then:

```bash
az storage container create --account-name $STORAGE --name docs --auth-mode login
az storage blob upload-batch --account-name $STORAGE --destination docs --source "<folder-with-pdfs>" --pattern "*.pdf" --auth-mode login
```

*3. Fill in `.env`.* The connection string holds the resource ID, not a key:

```bash
BLOB_CONNECTION_STRING=ResourceId=<your-storage-account-resource-id>;
BLOB_CONTAINER_NAME=docs
```

*4. Create the knowledge source.*

**Python** — in `lab1.py`, add this function above `main`:

```python
def build_blob_source():
    import os

    from azure.search.documents.indexes.models import (
        AzureBlobKnowledgeSource,
        AzureBlobKnowledgeSourceParameters,
    )
    from azure.search.documents.knowledgebases.models import (
        KnowledgeSourceAzureOpenAIVectorizer,
        KnowledgeSourceIngestionParameters,
    )

    return AzureBlobKnowledgeSource(
        name=os.environ["BLOB_KNOWLEDGE_SOURCE_NAME"],
        description="Product manuals and documentation in Blob Storage",
        azure_blob_parameters=AzureBlobKnowledgeSourceParameters(
            connection_string=os.environ["BLOB_CONNECTION_STRING"],
            container_name=os.environ["BLOB_CONTAINER_NAME"],
            ingestion_parameters=KnowledgeSourceIngestionParameters(
                embedding_model=KnowledgeSourceAzureOpenAIVectorizer(
                    azure_open_ai_parameters=AzureOpenAIVectorizerParameters(
                        resource_url=AOAI_ENDPOINT,
                        deployment_name=EMBEDDING_DEPLOYMENT,
                        model_name="text-embedding-3-large",
                    )
                )
            ),
        ),
    )
```

In `main`, add this line just before `print(f"3. Knowledge base ...`:

```python
    index_client.create_or_update_knowledge_source(build_blob_source())
```

In `build_knowledge_base`, list both sources:

```python
        knowledge_sources=[
            KnowledgeSourceReference(name=KNOWLEDGE_SOURCE_NAME),
            KnowledgeSourceReference(name="workshop-blob-ks"),
        ],
```

**C#** — in `Lab1.cs`, add this method to the `Lab1` class:

```csharp
static AzureBlobKnowledgeSource BuildBlobSource() => new(
    Environment.GetEnvironmentVariable("BLOB_KNOWLEDGE_SOURCE_NAME")!,
    new AzureBlobKnowledgeSourceParameters(
        Environment.GetEnvironmentVariable("BLOB_CONNECTION_STRING")!,
        Environment.GetEnvironmentVariable("BLOB_CONTAINER_NAME")!)
    {
        IngestionParameters = new KnowledgeSourceIngestionParameters
        {
            EmbeddingModel = new KnowledgeSourceAzureOpenAIVectorizer
            {
                AzureOpenAIParameters = new AzureOpenAIVectorizerParameters
                {
                    ResourceUri = new Uri(Settings.AoaiEndpoint),
                    DeploymentName = Settings.EmbeddingDeployment,
                    ModelName = "text-embedding-3-large",
                },
            },
        },
    })
{
    Description = "Product manuals and documentation in Blob Storage",
};
```

In `RunAsync`, add this line just before `Console.WriteLine($"3. Knowledge base ...`:

```csharp
        await indexClient.CreateOrUpdateKnowledgeSourceAsync(BuildBlobSource());
```

In `BuildKnowledgeBase`, list both sources:

```csharp
        [
            new KnowledgeSourceReference(Settings.KnowledgeSourceName),
            new KnowledgeSourceReference("workshop-blob-ks"),
        ])
```

*5. Run Lab 1 again*, and wait for ingestion to finish. It runs in the background: in the Azure portal, open the search service → **Indexers** and wait for the new one to show success. Then ask a question your PDFs answer, and watch the activity log choose which source to search.

**Try your own documents.** Swap the sample corpus for something from your own work. Ask it a question you already know the answer to, and see whether the citations point where you'd expect. Before Labs 2 and 3, update the agent instructions in `lab2.py` / `Lab2.cs` to describe your documents.

---

## Troubleshooting

| Symptom | Likely cause |
|---------|--------------|
| 403 at `1. Index` before any upload | Your account needs **Search Service Contributor** on the search service ([setup step 5](00-setup.md#5-grant-permissions), row 1). |
| 403 while uploading documents | Your account needs **Search Index Data Contributor** (row 2). Being Owner doesn't cover it. |
| 403 at `4. Asking` | Your account needs **Search Index Data Reader** (row 3). |
| 401 or 403 that mentions the model or Azure OpenAI | The **search service's** managed identity is off, or lacks **Cognitive Services User** on the Foundry resource ([setup step 4a](00-setup.md#4a-the-search-services-identity) and row 5). |
| 403 although every role is there | Just assigned? Wait up to ten minutes. Then run the setup check: `signed in as` must be the account that has the roles. Otherwise check that the search service allows role-based access ([setup step 3b](00-setup.md#3b-azure-ai-search-service)). |
| Knowledge base creation fails | Semantic configuration missing from the index, or the model deployment name in `.env` doesn't match what's deployed. |
| Answer comes back empty or "I don't know" | Index has no documents, or the question is outside the corpus. Check the document count first. |
| Vectorizer errors at query time | The Azure OpenAI vectorizer can't reach your embedding deployment — check the deployment name, then the search service's identity and its Cognitive Services User role (row 5). |
| `ImportError`, or a C# type that doesn't resolve | You're not on the pinned preview packages. Reinstall from `requirements.txt`, or restore the versions in `FoundryIqLab.csproj`. |

---

## Cleanup

Leave everything running — Labs 2 and 3 build directly on this knowledge base. Teardown is in Lab 3.

---

## What just happened

You turned a pile of documents into something an agent can ask questions of. You didn't write a retrieval loop, a reranker, a chunker, or a citation formatter. What you wrote was three object definitions and one call.

The next lab is about who gets to make that call.
