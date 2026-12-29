# Setup — do this before you arrive

**Time needed: 30–40 minutes, mostly waiting on Azure.** Do not leave it for the morning of the workshop. We start Lab 1 twenty minutes in, and there is no time to create resources during the session.

If you get stuck, bring the error — we'll have a few minutes at the start to unstick people.

---

## 1. What you need

- An **Azure subscription** you can create resources in (and assign roles in — see step 4; a subscription where you are only a Contributor on a resource group may not let you assign roles).
- A laptop with **Python 3.10+** or the **.NET 10 SDK**. You only need one.
- **Azure CLI** installed and signed in.
- **Git**, a terminal and an editor.

Every lab is a small runnable sample in both Python and C#. Pick the language you're comfortable in; you won't miss anything.

---

## 2. Create the Azure resources

### Azure AI Search

Create a search service in a **region that supports agentic retrieval**. Check the current region list in the Microsoft docs before you pick — this is the single most common reason a lab fails to start.

- Tier: **Basic or higher** (the free tier won't do what we need).
- Note the service endpoint: `https://<your-service>.search.windows.net`
- Under **Settings → Keys**, choose **Role-based access control** or **Both**. The labs sign in with your identity, not a key.
- Under **Settings → Identity**, turn the **system-assigned managed identity** on.

### Microsoft Foundry project

Create a Foundry resource and a project inside it, then deploy **two models**:

| Purpose | Model |
|---------|-------|
| Chat | a current chat model (e.g. `gpt-5.4-mini`) |
| Embeddings | `text-embedding-3-large` |

Note the deployment names exactly as you typed them — you'll reference them in code, and they do not have to match the model names.

### Two values from the project

- **Project endpoint**: `https://<your-foundry-resource>.services.ai.azure.com/api/projects/<your-project>`
- **Project resource ID**: the full Azure resource ID, starting with `/subscriptions/`. In the Azure portal, open the project and copy it from **Properties** (or **JSON View**).

You don't need to create a connection by hand. Lab 2 creates the one the agents use.

### (Optional, for Lab 1 stretch) Azure Blob Storage

A storage account with a container holding a few PDFs. Any documents you like — product manuals, policies, papers. If you skip this, you'll still complete Lab 1's minimum path.

---

## 3. Role assignments

On the **Azure AI Search service**, assign your own user account:

- **Search Service Contributor**
- **Search Index Data Contributor**
- **Search Index Data Reader**

Also on the **Azure AI Search service**, assign the **Foundry project's managed identity**:

- **Search Index Data Reader**. The agents in Labs 2 and 3 query the knowledge base as this identity.

On the **Foundry resource**, assign the **search service's managed identity**:

- **Cognitive Services User**. The knowledge base calls your models as this identity.

Also on the **Foundry resource**, assign your own account:

- **Foundry User** (previously *Azure AI User*), to create and run agents
- **Cognitive Services Contributor**, to create the project connection in Lab 2

Role assignments can take a minute or two to propagate. If you get a 403 right after assigning, wait and retry before you start debugging anything else.

> We use `DefaultAzureCredential` throughout. No API keys appear anywhere in the lab code, and you should not put any there.

---

## 4. Local environment

Clone this repo, sign in, then set up **one** of the two languages.

```bash
git clone https://github.com/nhcloud/microsoft-iq-hands-on.git
cd microsoft-iq-hands-on/Foundry-IQ/src
az login          # DefaultAzureCredential picks this up
```

**Python**

```bash
cd python
python -m venv .venv
source .venv/bin/activate          # Windows: .venv\Scripts\activate
pip install -r requirements.txt
```

**C#**

```bash
cd dotnet
dotnet build
```

> Package versions are pinned in [`requirements.txt`](../src/python/requirements.txt) and [`FoundryIqLab.csproj`](../src/dotnet/FoundryIqLab.csproj). Agentic retrieval is in preview and names move between releases, so don't upgrade before the workshop.

---

## 5. Your `.env` file

In the folder for your language, copy `.env.example` to `.env` and fill it in. The template is the same for [Python](../src/python/.env.example) and [C#](../src/dotnet/.env.example).

```bash
# Azure AI Search
SEARCH_ENDPOINT=https://<your-service>.search.windows.net

# Foundry / Azure OpenAI — the base resource URL, without /openai/v1
AOAI_ENDPOINT=https://<your-foundry-resource>.openai.azure.com
GPT_DEPLOYMENT=<your-chat-deployment-name>
GPT_MODEL=gpt-5.4-mini
EMBEDDING_DEPLOYMENT=text-embedding-3-large

# Foundry project — both values must point at the SAME project
PROJECT_ENDPOINT=<your-foundry-project-endpoint>
PROJECT_RESOURCE_ID=/subscriptions/<...>/projects/<your-project>

# Names we'll create during the labs
INDEX_NAME=workshop-index
KNOWLEDGE_SOURCE_NAME=workshop-ks
KNOWLEDGE_BASE_NAME=workshop-kb
PROJECT_CONNECTION_NAME=workshop-kb-mcp
```

Leave the names in the last group as they are. The labs create those resources and cleanup **deletes** them, so never point them at something you want to keep.

`.env` is already in this repo's `.gitignore`. If you work outside the repo, add it to yours before you forget.

---

## 6. Verify you're ready

This checks your settings and sign-in. It creates nothing.

**Python**

```bash
python setup_check.py
```

**C#**

```bash
dotnet run -- setup
```

You're set when the last line says `Ready.`

**Common failures**

| Symptom | Fix |
|---------|-----|
| `Missing or unfilled in .env: ...` | Those values are empty or still hold the `<placeholder>`. Also check that `.env` is in `src/python` or `src/dotnet`, and that you're running from that folder |
| Token request fails | Run `az login` again; check you selected the right tenant and subscription |
| 403 later, in the labs | Role assignments missing or still propagating — recheck step 3 |

---

**Done?** Bring the laptop you ran this on. See you there.
