# Lab 3 — A Foundry agent that owns its knowledge

**22 minutes** · Python: [`lab3.py`](../src/python/lab3.py) · C#: [`Lab3.cs`](../src/dotnet/Lab3.cs)

---

## What you're building

Same knowledge base. Same job. This time you look at it from the calling application's side.

In Lab 2 one script did everything: it created the connection, defined the agent and asked the questions. Here those jobs are separate. You create the agent once, with its knowledge attached, and then your application calls it by name. The retrieval happens inside a run you didn't orchestrate. Then you read the run's output items to prove what it did.

```
your code  ──▶  Foundry agent (knowledge attached)  ──▶  retrieval happens inside the run
                              │
                              └──▶  answer + citations + output items you can inspect
```

**Done when:** you have called a Foundry agent from your own code, and shown — from the run, not from the prose — that it invoked knowledge retrieval.

---

## Before you start

- [Lab 1](lab-1-knowledge-base.md) and [Lab 2](lab-2-agent-mcp-tool.md) complete.
- Lab 2's connection still in place. This agent reuses it.
- No new identities or permissions. This lab uses the same ones as Lab 2.

> Every step runs in **Python** or **C#**: same steps, same resource names, so you can even build in one and query from the other. Run Python commands from `Foundry-IQ/src/python` and C# commands from `Foundry-IQ/src/dotnet`. The snippets below are excerpts from [`lab3.py`](../src/python/lab3.py) and [`Lab3.cs`](../src/dotnet/Lab3.cs).

> **Seen older samples that use threads, runs and run steps?** That was the previous agents API. The current SDKs use **conversations** and **responses**, and what used to be run steps are now the response's **output items**.

---

## Step 1 — Create the agent in Foundry

*(~6 min)*

You'll create it from code, so it's reproducible, then look at it in the portal. The code gives the agent:

- A **model** deployment.
- **Instructions** — same discipline as Lab 2: ground your answers, cite what you used, admit what you don't have.
- Its **knowledge** — the knowledge base from Lab 1, wired in as the agent's retrieval tool via the MCP endpoint and your project connection.

**Python**

```bash
python lab3.py create
```

**C#**

```bash
dotnet run -- lab3 create
```

From code it's the same create-version call you made in Lab 2. It even reuses Lab 2's agent definition, and Foundry runs the loop for both. What changes is how you treat it: a durable, versioned thing in your project that other people and other apps can call, separate from the code that calls it.

**Checkpoint 1** — sign in to [ai.azure.com](https://ai.azure.com), pick your project, and open its list of agents. `workshop-foundry-agent` is there, with the knowledge base's MCP tool attached.

---

## Step 2 — Try it in the playground

*(~3 min)*

Before writing any code, open `workshop-foundry-agent` in the Foundry portal and ask it a question in the playground: *Why is the Nile visible from space at night?* You get the answer, the citations, and a view of the tool calls for free.

This is the fastest feedback loop you have for tuning instructions. Change a line, ask again, see what moves. Do that tuning here, not in code.

**Checkpoint 2** — the playground shows a grounded answer with citations.

---

## Step 3 — Call it from your own code

*(~8 min)*

Now the part that matters: the agent is a service, and your application is a client.

**Python**

```bash
python lab3.py ask
```

**C#**

```bash
dotnet run -- lab3 ask
```

The code behind it needs only the agent's name.

**Python**

```python
openai = project.get_openai_client()
conversation = openai.conversations.create()

response = openai.responses.create(
    conversation=conversation.id,
    input="Why is the Nile visible from space at night?",
    extra_body={
        "agent_reference": {"name": "workshop-foundry-agent", "type": "agent_reference"}
    },
)
print(response.output_text)
```

**C#**

```csharp
var openAI = project.ProjectOpenAIClient;
var conversation = (await openAI.GetProjectConversationsClient().CreateProjectConversationAsync()).Value;

var responses = openAI.GetProjectResponsesClientForAgent(
    new AgentReference("workshop-foundry-agent"), conversation.Id);

ResponseResult response = await responses.CreateResponseAsync(
    "Why is the Nile visible from space at night?");
Console.WriteLine(response.GetOutputText());
```

Notice what you did *not* write: no retrieval call, no query planning, no citation assembly, no decision about whether this turn needs knowledge. You sent a question and got an answer.

The sample also asks a follow-up in the same conversation ("Summarize that..."), which only makes sense because the agent remembers the first turn.

**Checkpoint 3** — you have the answer text printed from your own script.

---

## Step 4 — Read the run

*(~5 min)*

This is the lab. Anyone can get an answer; the question is whether you can show where it came from.

The sample prints this under *What the agent did*.

**Python**

```python
for item in response.output:
    print(item.type)                      # mcp_list_tools, mcp_call, message
    if item.type == "mcp_call":
        print(item.name, item.arguments)  # knowledge_base_retrieve, and the query it wrote
        print(item.output)                # what came back
```

**C#**

```csharp
foreach (var item in response.OutputItems)
{
    Console.WriteLine(item.Kind);
    if (item is McpToolCallItem call)
    {
        Console.WriteLine($"{call.ToolName} {call.ToolArguments}");  // the query it wrote
        Console.WriteLine(call.ToolOutput);                          // what came back
    }
}
```

Go through the output items and find:

| What to look for | Why it matters |
|------------------|----------------|
| The tool invocation | Proves retrieval actually happened, rather than the model recalling something plausible |
| The query the agent sent | Usually a rewrite of the user's words — often sharper |
| The references returned | The documents that grounded the answer |

Cross-check against the **activity log** on the knowledge base side from Lab 1. Between the two, you have an end-to-end account: what the user asked, what the agent decided to search for, which sources were hit, and what came back.

That account is what you hand a reviewer who asks why your agent said what it said.

**Checkpoint 4** — you can produce, from the run, evidence that retrieval occurred and name the documents it used.

---

## Minimum path

Steps 1, 3 and 4. The playground (step 2) is optional if you're behind, but it's the fastest way to fix bad instructions.

---

## Stretch

**Version it.** Change the instructions in `lab2.py` / `Lab2.cs` (both labs share them) and run `create` again. You get a new version of the same agent. Ask the same question against both. Agent definitions being versioned artifacts — rather than code you redeploy — is a quietly large operational difference.

**Multi-turn.** Change the follow-up to one that needs a new search ("and how does that compare to the Amazon?"). Watch how the retrieval query gets rewritten using the conversation, not just the latest message.

**Make it choose.** Add a second knowledge source to the knowledge base (if you did Lab 1's blob stretch, you already have one). Ask questions that should hit each, and verify from the activity log that irrelevant sources weren't searched.

**Swap the effort.** Set retrieval to minimal on the knowledge base ([Lab 2's stretch](lab-2-agent-mcp-tool.md#stretch) shows how) and re-run. Your agent already plans queries — does the answer get worse, or just cheaper?

---

## Troubleshooting

| Symptom | Likely cause |
|---------|--------------|
| Agent runs but never retrieves, or says it found nothing with no `mcp_call` in the output | Ask again first. If it keeps happening, the knowledge isn't attached, or the instructions don't say what the knowledge base covers. Fix them in `lab2.py` / `Lab2.cs`, then run `create` again. |
| 401/403/405 or `tool_user_error` in the run | The Foundry **project's** managed identity needs **Search Index Data Reader** on the search service ([setup step 5](00-setup.md#5-grant-permissions), row 4). |
| Works in the playground, fails from code | The playground uses your portal sign-in. Run the setup check and see that `signed in as` shows the same account. |
| Run completes with an empty answer | Retrieval returned nothing — check the knowledge base directly with the Lab 1 client to isolate which half is broken. |
| No `threads` or `runs` on the client | Those belong to the previous agents API. Use conversations and responses, as above. |

---

## The comparison

In both labs, Foundry ran the agent loop. The real choice is whether to keep it that way, or to run the loop in your own agent framework and call the knowledge base's MCP endpoint from there. Lab 2 showed that the endpoint makes this possible. Fill this in before we discuss it:

| | **Your own agent** + MCP tool | **Foundry agent** + attached knowledge |
|---|---|---|
| Who owns the loop | | |
| Tuning retrieval parameters | | |
| Portability across frameworks | | |
| Auth and connection wiring | | |
| Code you maintain | | |
| When you'd choose it | | |

There isn't a winner. There's a question — *how much of this do you want to own?* — and two honest answers.

---

## Cleanup

Run this at the end of the session. These resources cost money while they exist.

**Python**

```bash
python cleanup.py
```

**C#**

```bash
dotnet run -- cleanup
```

It deletes both agents, the connection, the knowledge base, the knowledge source and the index, in that order: dependents first. It deletes whatever the names in `.env` point to, and it's safe to run twice.

Then, if it applies:

- If you did the Lab 1 blob stretch, delete the `workshop-blob-ks` knowledge source and the storage account.

**Created everything just for this workshop?** Delete the whole resource group; it's the only way to be sure. This **permanently deletes everything in it**, so list the contents first:

```bash
az resource list --resource-group rg-foundry-iq-workshop --query "[].{name:name, type:type}" -o table
az group delete --name rg-foundry-iq-workshop
```

A deleted Foundry resource keeps its name reserved for a while. To reuse the name, purge it: `az cognitiveservices account purge --name <foundry> --resource-group rg-foundry-iq-workshop --location <region>`.

**Used resources you already had?** Don't delete the group. Remove only the role assignments you added in [setup step 5](00-setup.md#5-grant-permissions): in the portal, open each resource → **Access control (IAM) → Role assignments**, select them, and choose **Delete**. At least remove row 4, which lets every agent in the project that uses its identity read every index on that search service.

Keeping it? Fine — but set a calendar reminder. A forgotten search service is a quiet monthly bill.

---

## What just happened

Over three labs you built a knowledge base, published it as a tool, and called it three ways: directly from your code, through an agent you had just defined, and from an app that knew only an agent's name. The knowledge base never changed. What changed was who decided to call it.

That's the whole idea: grounding is not something you bolt onto an agent at the end. It's a tool the agent reaches for, and your job is to decide who holds the handle.
