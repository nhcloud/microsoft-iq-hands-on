"""Delete everything the labs created. Safe to run twice."""
import requests
from azure.ai.projects import AIProjectClient
from azure.core.exceptions import ResourceNotFoundError
from azure.search.documents.indexes import SearchIndexClient

from common import (
    CONNECTION_URL,
    INDEX_NAME,
    KNOWLEDGE_BASE_NAME,
    KNOWLEDGE_SOURCE_NAME,
    LAB2_AGENT,
    LAB3_AGENT,
    PROJECT_CONNECTION_NAME,
    PROJECT_ENDPOINT,
    SEARCH_ENDPOINT,
    arm_headers,
    credential,
)


def delete(label: str, action, name: str) -> None:
    try:
        action(name)
        print(f"deleted   {label} '{name}'")
    except ResourceNotFoundError:
        print(f"not found {label} '{name}'")


project = AIProjectClient(endpoint=PROJECT_ENDPOINT, credential=credential)
index_client = SearchIndexClient(SEARCH_ENDPOINT, credential)

# Dependents first
delete("agent", project.agents.delete, LAB2_AGENT)
delete("agent", project.agents.delete, LAB3_AGENT)

response = requests.delete(CONNECTION_URL, headers=arm_headers(), timeout=60)
if response.status_code != 404:
    response.raise_for_status()
print(f"deleted   connection '{PROJECT_CONNECTION_NAME}'")

delete("knowledge base", index_client.delete_knowledge_base, KNOWLEDGE_BASE_NAME)
delete("knowledge source", index_client.delete_knowledge_source, KNOWLEDGE_SOURCE_NAME)
delete("index", index_client.delete_index, INDEX_NAME)
