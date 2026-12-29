"""Settings shared by every lab. Values come from the .env file next to this script."""
import os
import sys
from pathlib import Path

from azure.identity import DefaultAzureCredential
from dotenv import load_dotenv

sys.stdout.reconfigure(encoding="utf-8")
sys.stderr.reconfigure(encoding="utf-8")
load_dotenv(Path(__file__).with_name(".env"))

_missing = []


def _setting(name: str) -> str:
    value = os.getenv(name, "").strip()
    if not value or "<" in value:  # empty, or still the template placeholder
        _missing.append(name)
    return value


SEARCH_ENDPOINT = _setting("SEARCH_ENDPOINT").rstrip("/")
AOAI_ENDPOINT = _setting("AOAI_ENDPOINT").rstrip("/")
GPT_DEPLOYMENT = _setting("GPT_DEPLOYMENT")
GPT_MODEL = _setting("GPT_MODEL")
EMBEDDING_DEPLOYMENT = _setting("EMBEDDING_DEPLOYMENT")
PROJECT_ENDPOINT = _setting("PROJECT_ENDPOINT")
PROJECT_RESOURCE_ID = _setting("PROJECT_RESOURCE_ID").rstrip("/")
INDEX_NAME = _setting("INDEX_NAME")
KNOWLEDGE_SOURCE_NAME = _setting("KNOWLEDGE_SOURCE_NAME")
KNOWLEDGE_BASE_NAME = _setting("KNOWLEDGE_BASE_NAME")
PROJECT_CONNECTION_NAME = _setting("PROJECT_CONNECTION_NAME")

if _missing:
    sys.exit(f"Missing or unfilled in .env: {', '.join(_missing)}")

LAB2_AGENT = "workshop-kb-agent"
LAB3_AGENT = "workshop-foundry-agent"

# Every knowledge base has an MCP endpoint. There is nothing to deploy.
MCP_ENDPOINT = (
    f"{SEARCH_ENDPOINT}/knowledgebases/{KNOWLEDGE_BASE_NAME}"
    "/mcp?api-version=2025-11-01-Preview"
)

# Azure Resource Manager address of the connection the agents use to reach that endpoint.
CONNECTION_URL = (
    f"https://management.azure.com{PROJECT_RESOURCE_ID}"
    f"/connections/{PROJECT_CONNECTION_NAME}?api-version=2025-10-01-preview"
)

# Sign in as the "az login" account. Otherwise, on an Azure VM, DefaultAzureCredential
# picks the VM's managed identity first. Set the variable yourself to override.
if not os.getenv("AZURE_TOKEN_CREDENTIALS"):
    os.environ["AZURE_TOKEN_CREDENTIALS"] = "AzureCliCredential"
credential = DefaultAzureCredential()


def arm_headers() -> dict:
    token = credential.get_token("https://management.azure.com/.default").token
    return {"Authorization": f"Bearer {token}"}
