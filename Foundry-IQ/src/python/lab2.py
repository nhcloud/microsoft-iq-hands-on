"""Lab 2 — publish the knowledge base over MCP and let an agent decide when to call it.

    python lab2.py effort     step 1: compare minimal / low / medium reasoning effort
    python lab2.py            steps 2-4: connect, create the agent, ask two questions
"""
import sys
import time

import requests
from azure.ai.projects import AIProjectClient
from azure.ai.projects.models import MCPTool, PromptAgentDefinition
from azure.search.documents.knowledgebases import KnowledgeBaseRetrievalClient
from azure.search.documents.knowledgebases.models import (
    KnowledgeBaseMessage,
    KnowledgeBaseMessageTextContent,
    KnowledgeBaseRetrievalRequest,
    KnowledgeRetrievalLowReasoningEffort,
    KnowledgeRetrievalMediumReasoningEffort,
    KnowledgeRetrievalMinimalReasoningEffort,
    KnowledgeRetrievalSemanticIntent,
)

from common import (
    CONNECTION_URL,
    GPT_DEPLOYMENT,
    KNOWLEDGE_BASE_NAME,
    LAB2_AGENT,
    MCP_ENDPOINT,
    PROJECT_CONNECTION_NAME,
    PROJECT_ENDPOINT,
    SEARCH_ENDPOINT,
    arm_headers,
    credential,
)

INSTRUCTIONS = (
    "You answer questions about NASA's book Earth at Night, which is in your knowledge base. "
    "It covers what Earth looks like from space at night, and why. "
    "For any question about that, always search the knowledge base before you answer, "
    "and cite what you used. Never say it has nothing relevant unless you have searched. "
    "If a question is not about Earth at night, don't search and don't answer it: "
    "say it is outside your knowledge base."
)


def compare_effort() -> None:
    question = "Why is the Nile visible from space at night?"
    client = KnowledgeBaseRetrievalClient(
        endpoint=SEARCH_ENDPOINT,
        knowledge_base_name=KNOWLEDGE_BASE_NAME,
        credential=credential,
    )
    # Minimal does no LLM planning, so it takes the searches to run ("intents").
    # Low and medium take a conversation ("messages") and plan the searches themselves.
    intents = [KnowledgeRetrievalSemanticIntent(search=question)]
    messages = [
        KnowledgeBaseMessage(
            role="user", content=[KnowledgeBaseMessageTextContent(text=question)]
        )
    ]
    runs = {
        "minimal": KnowledgeBaseRetrievalRequest(
            intents=intents,
            include_activity=True,
            retrieval_reasoning_effort=KnowledgeRetrievalMinimalReasoningEffort(),
        ),
        "low": KnowledgeBaseRetrievalRequest(
            messages=messages,
            include_activity=True,
            retrieval_reasoning_effort=KnowledgeRetrievalLowReasoningEffort(),
        ),
        "medium": KnowledgeBaseRetrievalRequest(
            messages=messages,
            include_activity=True,
            retrieval_reasoning_effort=KnowledgeRetrievalMediumReasoningEffort(),
        ),
    }

    # Untimed warm-up, so sign-in and connection setup don't count against the first run
    client.retrieve(runs["minimal"])

    print(f"{'effort':<10}{'seconds':<10}{'activity':<10}references")
    for name, request in runs.items():
        started = time.perf_counter()
        result = client.retrieve(request)
        seconds = time.perf_counter() - started
        print(
            f"{name:<10}{seconds:<10.1f}{len(result.activity or []):<10}"
            f"{len(result.references or [])}"
        )


def create_connection() -> None:
    """Let the Foundry project call the MCP endpoint as its own managed identity."""
    response = requests.put(
        CONNECTION_URL,
        headers=arm_headers(),
        json={
            "properties": {
                "authType": "ProjectManagedIdentity",
                "category": "RemoteTool",
                "target": MCP_ENDPOINT,
                "isSharedToAll": True,
                "audience": "https://search.azure.com/",
                "metadata": {"ApiType": "Azure"},
            }
        },
        timeout=60,
    )
    if not response.ok:
        sys.exit(f"Creating the connection failed ({response.status_code}): {response.text}")


def build_agent() -> PromptAgentDefinition:
    knowledge_tool = MCPTool(
        server_label="knowledge-base",
        server_url=MCP_ENDPOINT,
        require_approval="never",
        allowed_tools=["knowledge_base_retrieve"],
        project_connection_id=PROJECT_CONNECTION_NAME,
    )
    return PromptAgentDefinition(
        model=GPT_DEPLOYMENT, instructions=INSTRUCTIONS, tools=[knowledge_tool]
    )


def main() -> None:
    print("MCP endpoint:", MCP_ENDPOINT)
    create_connection()
    print(f"Connection '{PROJECT_CONNECTION_NAME}' ready")

    project = AIProjectClient(endpoint=PROJECT_ENDPOINT, credential=credential)
    agent = project.agents.create_version(agent_name=LAB2_AGENT, definition=build_agent())
    print(f"Agent '{agent.name}' version {agent.version} ready")

    openai = project.get_openai_client()
    for question in (
        "Why is the Nile visible from space at night?",  # in the documents
        "What is the capital of France?",  # not in the documents
    ):
        response = openai.responses.create(
            input=question,
            extra_body={"agent_reference": {"name": agent.name, "type": "agent_reference"}},
        )
        print(f"\n=== {question}")
        calls = [item for item in response.output if item.type == "mcp_call"]
        for call in calls:
            print(f"-> agent called {call.name} with {call.arguments}")
        if not calls:
            print("-> agent did not call retrieval")
        print(response.output_text)


if __name__ == "__main__":
    if sys.argv[1:] == ["effort"]:
        compare_effort()
    else:
        main()
