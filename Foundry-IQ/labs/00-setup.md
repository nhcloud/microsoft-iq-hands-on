# Setup — do this before you arrive

**Time needed: about 40 minutes, partly waiting on Azure.** Do not leave it for the morning of the workshop. We start Lab 1 twenty minutes in, and there is no time to create resources during the session.

If you get stuck, bring the error — we'll have a few minutes at the start to unstick people.

| Step | What you do |
|------|-------------|
| [1](#1-what-you-need) | Check your subscription and tools |
| [2](#2-sign-in-and-choose-names) | Sign in and choose names |
| [3](#3-create-the-azure-resources) | Create the search service, Foundry resource, project and two model deployments |
| [4](#4-turn-on-the-managed-identities) | Turn on two managed identities |
| [5](#5-grant-permissions) | Grant eight role assignments, and check them |
| [6](#6-set-up-your-laptop) | Install the sample code |
| [7](#7-fill-in-your-env-file) | Fill in `.env` |
| [8](#8-verify-youre-ready) | Run the setup check |

Steps 3 to 5 give **Azure CLI commands** and the **Azure portal** equivalent. Use either one. The CLI is quicker and gives you the `.env` values at the end.

---

## 1. What you need

- An **Azure subscription** where you are **Owner**, or **Contributor plus User Access Administrator**. Contributor alone can create the resources but can't grant the permissions in step 5.
- **Azure CLI 2.80 or later**. Check with `az version`; update with `az upgrade`.
- **Python 3.10+** or the **.NET 10 SDK**. You only need one.
- **Git**, a terminal and an editor.

Every lab is a small runnable sample in both Python and C#. Pick the language you're comfortable in; you won't miss anything.

---

## 2. Sign in and choose names

```bash
az login
az account show --query "{subscription:name, tenant:tenantId}" -o table
```

If that's the wrong subscription, switch with `az account set --subscription "<name-or-id>"`.

Now set these variables. `SEARCH` and `FOUNDRY` must be **globally unique**, 2–24 characters, lowercase letters, digits and hyphens. **Already have these resources?** Use their real names, and skip the create commands in step 3 for anything that exists.

**PowerShell**

```powershell
$RG       = "rg-foundry-iq-workshop"
$LOCATION = "eastus"
$SEARCH   = "srch-iq-<your-initials-and-digits>"
$FOUNDRY  = "fdry-iq-<your-initials-and-digits>"
$PROJECT  = "workshop"
```

**Bash**

```bash
RG="rg-foundry-iq-workshop"
LOCATION="eastus"
SEARCH="srch-iq-<your-initials-and-digits>"
FOUNDRY="fdry-iq-<your-initials-and-digits>"
PROJECT="workshop"
export MSYS_NO_PATHCONV=1   # only matters in Git Bash on Windows; harmless elsewhere
```

Every other command in this guide works in both shells unless it's marked. **Keep the same terminal open through step 7**: a new one won't have the variables.

> **Region.** The search service needs a region that supports **agentic retrieval** and the **semantic ranker**; check the [region list](https://learn.microsoft.com/en-us/azure/search/search-region-support). Some regions that support both, such as East US 2 and West Europe, are in high demand and may refuse new search services. The search service and the Foundry resource can be in different regions.

---

## 3. Create the Azure resources

### 3a. Resource group

```bash
az provider register --namespace Microsoft.Search
az provider register --namespace Microsoft.CognitiveServices
az group create --name $RG --location $LOCATION
```

**Portal:** search for **Resource groups → Create**, pick a name and region, then **Review + create**.

### 3b. Azure AI Search service

```bash
az search service create --name $SEARCH --resource-group $RG --location $LOCATION --sku basic --partition-count 1 --replica-count 1 --identity-type SystemAssigned --auth-options aadOrApiKey --aad-auth-failure-mode http401WithBearerChallenge --semantic-search free
```

This takes a few minutes. It also turns on the managed identity and role-based access.

**Portal**

1. Search for **Azure AI Search → Create** (Microsoft's docs now also call it a *Foundry IQ service*). Choose your resource group, name and region, and the **Basic** tier or higher. The free tier can't use a managed identity.
2. When it's deployed, open it and go to **Settings → Keys**. Choose **Both** or **Role-based access control**. The labs sign in with your identity, not a key.

**Using an existing service?** Turn on role-based access while leaving its keys working:

```bash
az search service update --name $SEARCH --resource-group $RG --auth-options aadOrApiKey --aad-auth-failure-mode http401WithBearerChallenge
```

Check that the semantic ranker is on too. This should print `free` or `standard`, not `disabled`:

```bash
az search service show --name $SEARCH --resource-group $RG --query semanticSearch -o tsv
```

### 3c. Foundry resource and project

```bash
az cognitiveservices account create --name $FOUNDRY --resource-group $RG --location $LOCATION --kind AIServices --sku S0 --custom-domain $FOUNDRY --assign-identity --allow-project-management true --yes
az cognitiveservices account project create --name $FOUNDRY --project-name $PROJECT --resource-group $RG --location $LOCATION
```

**Portal**

1. Sign in to [ai.azure.com](https://ai.azure.com) with the **New Foundry** toggle on.
2. Select the project name in the upper-left corner, then **Create new project**.
3. Name it, open the advanced options to choose your resource group and region, then **Create**. This creates the Foundry resource and the project together.

Use a **Foundry project**. The older hub-based projects won't work with these labs.

### 3d. Two model deployments

| Purpose | Model | Deployment name used here |
|---------|-------|---------------------------|
| Chat | `gpt-5.4-mini` | `gpt-5.4-mini` |
| Embeddings | `text-embedding-3-large` | `text-embedding-3-large` |

```bash
az cognitiveservices account deployment create --name $FOUNDRY --resource-group $RG --deployment-name gpt-5.4-mini --model-name gpt-5.4-mini --model-version 2026-03-17 --model-format OpenAI --sku-name GlobalStandard --sku-capacity 50
az cognitiveservices account deployment create --name $FOUNDRY --resource-group $RG --deployment-name text-embedding-3-large --model-name text-embedding-3-large --model-version 1 --model-format OpenAI --sku-name GlobalStandard --sku-capacity 50
```

`--sku-capacity 50` means 50,000 tokens per minute. If you get a quota error, use a smaller number.

**Portal:** in your Foundry project, find each model in the model catalog and deploy it.

The embedding model must be `text-embedding-3-large`, because the sample documents were embedded with it. You can use a different chat model if knowledge bases support it. Deployment names don't have to match model names; just note exactly what you typed.

Both should show `Succeeded`:

```bash
az cognitiveservices account deployment list --name $FOUNDRY --resource-group $RG --query "[].{deployment:name, model:properties.model.name, state:properties.provisioningState}" -o table
```

---

## 4. Turn on the managed identities

A **managed identity** is an account Azure runs for a resource, so it can sign in to other resources without a key. The labs use two:

```
knowledge base  ──(search service's identity)──▶  your models in Foundry
your agents     ──(Foundry project's identity)──▶  the knowledge base in Azure AI Search
```

### 4a. The search service's identity

Already on if you created the service with the command in 3b. Running this again does no harm:

```bash
az search service update --name $SEARCH --resource-group $RG --identity-type SystemAssigned
```

> **Existing service with a user-assigned identity?** Use the portal steps instead, so you don't replace it.

**Portal:** open the search service → **Settings → Identity** → **System assigned** tab → **Status: On** → **Save**.

### 4b. The Foundry project's identity

A new project gets a system-assigned identity automatically. You want the **project's** identity, not the Foundry resource's: they are two different accounts, and granting permissions to the wrong one is an easy mistake to make.

**Portal:** open the **project** resource (type *Foundry project*, not the parent Foundry resource) → **Identity**, and check the system-assigned **Status** is **On**.

### 4c. Check both, and save their IDs

**PowerShell**

```powershell
$ME         = az ad signed-in-user show --query id -o tsv
$SEARCH_ID  = az search service show --name $SEARCH --resource-group $RG --query id -o tsv
$FOUNDRY_ID = az cognitiveservices account show --name $FOUNDRY --resource-group $RG --query id -o tsv
$PROJECT_ID = az cognitiveservices account project show --name $FOUNDRY --project-name $PROJECT --resource-group $RG --query id -o tsv
$SEARCH_MI  = az search service show --name $SEARCH --resource-group $RG --query identity.principalId -o tsv
$PROJECT_MI = az cognitiveservices account project show --name $FOUNDRY --project-name $PROJECT --resource-group $RG --query identity.principalId -o tsv
```

**Bash**

```bash
ME=$(az ad signed-in-user show --query id -o tsv)
SEARCH_ID=$(az search service show --name $SEARCH --resource-group $RG --query id -o tsv)
FOUNDRY_ID=$(az cognitiveservices account show --name $FOUNDRY --resource-group $RG --query id -o tsv)
PROJECT_ID=$(az cognitiveservices account project show --name $FOUNDRY --project-name $PROJECT --resource-group $RG --query id -o tsv)
SEARCH_MI=$(az search service show --name $SEARCH --resource-group $RG --query identity.principalId -o tsv)
PROJECT_MI=$(az cognitiveservices account project show --name $FOUNDRY --project-name $PROJECT --resource-group $RG --query identity.principalId -o tsv)
```

Then print them:

```bash
echo "me=$ME" "search identity=$SEARCH_MI" "project identity=$PROJECT_MI" "search=$SEARCH_ID" "foundry=$FOUNDRY_ID" "project=$PROJECT_ID"
```

**All six must have a value.** If an identity is empty, it isn't turned on: go back to 4a or 4b, then run this step again.

---

## 5. Grant permissions

Eight assignments. **Being Owner is not enough**: Owner lets you manage a search service, but not read or write the data in it.

| # | On this resource | Give this role | To | Used for |
|---|------------------|----------------|----|----------|
| 1 | Search service | **Search Service Contributor** | You | Create the index, knowledge source and knowledge base |
| 2 | Search service | **Search Index Data Contributor** | You | Upload documents |
| 3 | Search service | **Search Index Data Reader** | You | Query the knowledge base |
| 4 | Search service | **Search Index Data Reader** | Foundry **project's** identity | Let the agents query the knowledge base (Labs 2 and 3) |
| 5 | Foundry resource | **Cognitive Services User** | **Search service's** identity | Let the knowledge base call your models |
| 6 | Foundry resource | **Foundry User** | You | Create and run agents |
| 7 | Foundry resource | **Foundry Project Manager** | You | Create the project connection in Lab 2 |
| 8 | Foundry resource | **Foundry User** | Foundry **project's** identity | Let the project use its own models and agents |

Assign 1–4 on the search service itself, not on a single knowledge base. *Foundry User* and *Foundry Project Manager* used to be called *Azure AI User* and *Azure AI Project Manager*; you may still see the old names.

### With the CLI

**On the search service**

```bash
az role assignment create --assignee-object-id $ME --assignee-principal-type User --role "Search Service Contributor" --scope $SEARCH_ID
az role assignment create --assignee-object-id $ME --assignee-principal-type User --role "Search Index Data Contributor" --scope $SEARCH_ID
az role assignment create --assignee-object-id $ME --assignee-principal-type User --role "Search Index Data Reader" --scope $SEARCH_ID
az role assignment create --assignee-object-id $PROJECT_MI --assignee-principal-type ServicePrincipal --role "Search Index Data Reader" --scope $SEARCH_ID
```

**On the Foundry resource**

```bash
az role assignment create --assignee-object-id $SEARCH_MI --assignee-principal-type ServicePrincipal --role "Cognitive Services User" --scope $FOUNDRY_ID
az role assignment create --assignee-object-id $ME --assignee-principal-type User --role "Foundry User" --scope $FOUNDRY_ID
az role assignment create --assignee-object-id $ME --assignee-principal-type User --role "Foundry Project Manager" --scope $FOUNDRY_ID
az role assignment create --assignee-object-id $PROJECT_MI --assignee-principal-type ServicePrincipal --role "Foundry User" --scope $FOUNDRY_ID
```

### In the portal

Repeat for each row of the table:

1. Open the resource in the **On this resource** column → **Access control (IAM)** → **Add → Add role assignment**. If that's greyed out, you don't have permission to assign roles.
2. **Role** tab: search for the role, select it, then **Next**.
3. **Members** tab:
   - **For you:** choose **User, group, or service principal → Select members**, and pick your account.
   - **For an identity:** choose **Managed identity → Select members**, and pick it. The search service's identity has the service's name. The project's identity is named `<foundry-resource>/projects/<project>`; the one without `/projects/` belongs to the parent resource and is the wrong one.
4. **Review + assign**.

### Check them

```bash
az role assignment list --scope $SEARCH_ID --query "[].{role:roleDefinitionName, principalId:principalId}" -o table
az role assignment list --scope $FOUNDRY_ID --query "[].{role:roleDefinitionName, principalId:principalId}" -o table
```

Compare the IDs with the ones you printed in 4c. You should see rows 1–4 in the first list and rows 5–8 in the second. Existing resources may list others too.

Roles usually take effect within a few minutes, sometimes ten. If you get a 403 right after assigning, wait and retry. If it continues, check which account the samples use: the setup check in step 8 prints it.

> The labs use `DefaultAzureCredential` throughout. No API keys appear anywhere in the lab code, and you should not put any there. The samples set `AZURE_TOKEN_CREDENTIALS=AzureCliCredential`, so they sign in as your `az login` account. Without that, `DefaultAzureCredential` on an Azure VM uses the VM's own managed identity, which doesn't have these roles.

---

## 6. Set up your laptop

In the **same terminal**, clone the repo:

```bash
git clone https://github.com/nhcloud/microsoft-iq-hands-on.git
cd microsoft-iq-hands-on/Foundry-IQ/src
```

Then set up **one** language.

**Python (PowerShell)**

```powershell
cd python
python -m venv .venv
.venv\Scripts\Activate.ps1
pip install -r requirements.txt
```

If PowerShell blocks the activate script, run `Set-ExecutionPolicy -Scope Process RemoteSigned` and try again.

**Python (Bash)**

```bash
cd python
python -m venv .venv               # python3 on some systems
source .venv/bin/activate          # Git Bash on Windows: source .venv/Scripts/activate
pip install -r requirements.txt
```

**C#**

```bash
cd dotnet
dotnet build
```

Activate the Python environment again whenever you open a new terminal.

> Package versions are pinned in [`requirements.txt`](../src/python/requirements.txt) and [`FoundryIqLab.csproj`](../src/dotnet/FoundryIqLab.csproj). Agentic retrieval is in preview and names move between releases, so don't upgrade before the workshop.

---

## 7. Fill in your `.env` file

In your language folder (`src/python` or `src/dotnet`), copy the template. It's the same for [Python](../src/python/.env.example) and [C#](../src/dotnet/.env.example).

```bash
cp .env.example .env
```

Print your values, still in the same terminal:

```bash
echo "SEARCH_ENDPOINT=https://$SEARCH.search.windows.net"
echo "AOAI_ENDPOINT=https://$FOUNDRY.openai.azure.com"
echo "PROJECT_ENDPOINT=https://$FOUNDRY.services.ai.azure.com/api/projects/$PROJECT"
echo "PROJECT_RESOURCE_ID=$PROJECT_ID"
```

Open `.env` and replace those four lines, then set the model values:

| Setting | Value | Where to find it in the portal |
|---------|-------|--------------------------------|
| `SEARCH_ENDPOINT` | Printed above | Search service → **Overview** → **Url** |
| `AOAI_ENDPOINT` | Printed above, without `/openai/v1` | Foundry resource → **Keys and Endpoint** |
| `PROJECT_ENDPOINT` | Printed above | Foundry project's home page at [ai.azure.com](https://ai.azure.com) |
| `PROJECT_RESOURCE_ID` | Printed above. Starts with `/subscriptions/`, ends with `/projects/<your-project>` | Foundry **project** resource → **JSON View** → **Resource ID** |
| `GPT_DEPLOYMENT` | Your chat **deployment** name: `gpt-5.4-mini` if you followed 3d | Foundry project → your deployments |
| `GPT_MODEL` | The chat **model** name behind it: `gpt-5.4-mini` | Same place |
| `EMBEDDING_DEPLOYMENT` | Your embedding deployment name: `text-embedding-3-large` | Same place |

`PROJECT_ENDPOINT` and `PROJECT_RESOURCE_ID` must point at the **same** project.

Leave the `workshop-*` names as they are. The labs create those resources and cleanup **deletes** them, so never point them at something you want to keep. The `BLOB_*` lines are only for a Lab 1 stretch task; leave them alone for now.

`.env` is already in this repo's `.gitignore`. If you work outside the repo, add it to yours before you forget.

You don't need to create a project connection. Lab 2 creates the one the agents use.

---

## 8. Verify you're ready

From the same folder:

**Python**

```bash
python setup_check.py
```

**C#**

```bash
dotnet run -- setup
```

The last line should say `Ready.` The `signed in as` line must show the account you granted roles to: its object ID is the `me=` value from step 4c. This checks your settings and sign-in, and creates nothing. **It does not check roles**, so make sure you did the check at the end of step 5 as well.

**Common failures**

| Symptom | Fix |
|---------|-----|
| Name already taken, or `CustomDomainInUse` | Someone else has that name. Change `SEARCH` or `FOUNDRY` and run the command again |
| Search service creation fails on capacity | That region is full. Create the service with a different `--location`; the Foundry resource can stay where it is |
| Quota error on a model deployment | Lower `--sku-capacity`, or use a Foundry resource in another region |
| `AuthorizationFailed` on `az role assignment create` | You can't assign roles. You need Owner or User Access Administrator on the resource |
| `MissingSubscription` or a scope starting with `C:/Program Files/Git` | Git Bash rewrote the resource ID. Run `export MSYS_NO_PATHCONV=1` and retry |
| `Missing or unfilled in .env: ...` | Those values are empty or still hold the `<placeholder>`. Also check that `.env` is in `src/python` or `src/dotnet`, and that you're running from that folder |
| Token request fails | Run `az login` again; check you selected the right tenant and subscription |
| 403 later, in the labs | A role is missing or still taking effect, or the samples are signed in as a different account. Compare `signed in as` with [step 5](#5-grant-permissions) |

---

**Done?** Bring the laptop you ran this on. See you there.

Working on the labs well before the session? The search service is billed while it exists, even when idle. [Lab 3's cleanup](lab-3-foundry-agent.md#cleanup) covers removing everything.
