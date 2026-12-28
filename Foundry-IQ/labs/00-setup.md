# Setup — do this before you arrive

**Time needed: 30–40 minutes, mostly waiting on Azure.** Do not leave it for the morning of the workshop. We start Lab 1 twenty minutes in, and there is no time to create resources during the session.

If you get stuck, bring the error — we'll have a few minutes at the start to unstick people.

---

## 1. What you need

- An **Azure subscription** you can create resources in (and assign roles in — see step 4; a subscription where you are only a Contributor on a resource group may not let you assign roles).
- A laptop with **Python 3.10+** or **.NET 8+**.
- **Azure CLI** installed and signed in.
- A terminal and an editor. VS Code with the Jupyter extension is the smoothest path for the Python labs.

The labs are written in Python because the Microsoft cookbooks are. The .NET SDK calls have the same shape; we'll show the equivalents as we go.

---

## 2. Create the Azure resources

### Azure AI Search

Create a search service in a **region that supports agentic retrieval**. Check the current region list in the Microsoft docs before you pick — this is the single most common reason a lab fails to start.

- Tier: **Basic or higher** (the free tier won't do what we need).
- Note the service endpoint: `https://<your-service>.search.windows.net`

### Microsoft Foundry project

Create a Foundry resource and a project inside it, then deploy **two models**:

| Purpose | Model |
|---------|-------|
| Chat | a current chat model (e.g. `gpt-4o-mini` or newer) |
| Embeddings | `text-embedding-3-large` |

Note the deployment names exactly as you typed them — you'll reference them in code, and they do not have to match the model names.

### Connection from Foundry to Azure AI Search

In your Foundry project, create a **connection** to the Azure AI Search service you just made. Note the connection name. Lab 3 needs it.

### (Optional, for Lab 1 stretch) Azure Blob Storage

A storage account with a container holding a few PDFs. Any documents you like — product manuals, policies, papers. If you skip this, you'll still complete Lab 1's minimum path.

---

## 3. Role assignments

On the **Azure AI Search service**, assign your own user account:

- **Search Service Contributor**
- **Search Index Data Contributor**
- **Search Index Data Reader**

On the **Foundry resource**, assign the search service's managed identity (and your own account):

- **Cognitive Services User**

Role assignments can take a minute or two to propagate. If you get a 403 right after assigning, wait and retry before you start debugging anything else.

> We use `DefaultAzureCredential` throughout. No API keys appear anywhere in the lab code, and you should not put any there.

---

## 4. Local environment

```bash
# sign in — DefaultAzureCredential picks this up
az login

# python
python -m venv .venv
source .venv/bin/activate          # Windows: .venv\Scripts\activate
pip install azure-search-documents --pre
pip install azure-ai-projects azure-identity python-dotenv
```

> The agentic-retrieval classes live in a **preview** release of `azure-search-documents`, which is why `--pre` is there. Preview APIs move: if a class name in these labs doesn't resolve, check the cookbook notebook for the version you installed — the notebooks at github.com/microsoft/iq-series are the source of truth, these labs are the map.

For .NET:

```bash
dotnet new console -n FoundryIqLab
cd FoundryIqLab
dotnet add package Azure.Search.Documents --prerelease
dotnet add package Azure.AI.Projects --prerelease
dotnet add package Azure.Identity
dotnet add package DotNetEnv          # so the same .env file works
```

> **A word on the C# samples in these labs.** The Microsoft cookbooks are Python. The C# alongside them mirrors the same objects and the same call sequence, in .NET naming conventions — it is the shape you're aiming for, not a transcript of a verified sample. Both SDKs are in preview and the .NET surface can lag or differ. Let IntelliSense correct the details; the structure holds.

---

## 5. Your `.env` file

Copy the template from the starter folder for your language — [`src/python/.env.example`](../src/python/.env.example) or [`src/dotnet/.env.example`](../src/dotnet/.env.example) — to `.env` in your working folder, then fill it in:

```bash
# Azure AI Search
SEARCH_ENDPOINT=https://<your-service>.search.windows.net

# Foundry / Azure OpenAI
AOAI_ENDPOINT=https://<your-foundry-resource>.openai.azure.com
GPT_DEPLOYMENT=<your-chat-deployment-name>
GPT_MODEL=gpt-4o-mini
EMBEDDING_DEPLOYMENT=text-embedding-3-large

# Foundry project
PROJECT_ENDPOINT=<your-foundry-project-endpoint>
PROJECT_CONNECTION_NAME=<the-search-connection-you-created>

# Names we'll create during the labs
INDEX_NAME=workshop-index
KNOWLEDGE_SOURCE_NAME=workshop-ks
KNOWLEDGE_BASE_NAME=workshop-kb
```

`.env` is already in this repo's `.gitignore`. If you work outside the repo, add it to yours before you forget.

---

## 6. Get the cookbooks

```bash
git clone https://github.com/microsoft/iq-series.git
cd iq-series/Foundry-IQ
```

Three cookbooks, one per lab:

1. `1-Foundry-IQ-Unlocking-Knowledge-for-Agents/` → Lab 1
2. `2-Foundry-IQ-Building-the-Data-Pipeline-with-Knowledge-Sources/` → Lab 1 stretch
3. `3-Foundry-IQ-Querying-the-Multi-Source-AI-Knowledge-Bases/` → Lab 2

---

## 7. Verify you're ready

Run this. If it prints your endpoints and a token, you're set.

**Python**

```python
import os
from dotenv import load_dotenv
from azure.identity import DefaultAzureCredential

load_dotenv()

required = ["SEARCH_ENDPOINT", "AOAI_ENDPOINT", "GPT_DEPLOYMENT",
            "EMBEDDING_DEPLOYMENT", "PROJECT_ENDPOINT"]
missing = [k for k in required if not os.getenv(k)]
print("missing:", missing or "none")

cred = DefaultAzureCredential()
token = cred.get_token("https://search.azure.com/.default")
print("token acquired, expires:", token.expires_on)
print("search:", os.getenv("SEARCH_ENDPOINT"))
```

**C#**

```csharp
using Azure.Core;
using Azure.Identity;
using DotNetEnv;

Env.Load();   // reads .env from the working folder

string[] required = {
    "SEARCH_ENDPOINT", "AOAI_ENDPOINT", "GPT_DEPLOYMENT",
    "EMBEDDING_DEPLOYMENT", "PROJECT_ENDPOINT"
};

var missing = required
    .Where(k => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(k)))
    .ToList();
Console.WriteLine($"missing: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}");

var credential = new DefaultAzureCredential();
var token = await credential.GetTokenAsync(
    new TokenRequestContext(new[] { "https://search.azure.com/.default" }));

Console.WriteLine($"token acquired, expires: {token.ExpiresOn}");
Console.WriteLine($"search: {Environment.GetEnvironmentVariable("SEARCH_ENDPOINT")}");
```

**Common failures**

| Symptom | Fix |
|---------|-----|
| `missing: [...]` | `.env` isn't in the folder you're running from, or `load_dotenv()` didn't find it |
| Token request fails | Run `az login` again; check you selected the right tenant and subscription |
| 403 later, in the labs | Role assignments missing or still propagating — recheck step 3 |

---

**Done?** Bring the laptop you ran this on. See you there.
