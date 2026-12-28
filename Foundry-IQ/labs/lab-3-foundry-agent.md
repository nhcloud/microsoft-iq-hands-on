# Lab 3 — A Foundry agent that owns its knowledge

**22 minutes** · Cookbook 1, final section: *Use with Foundry Agent Service*

---

## What you're building

Same knowledge base. Same job. Different owner of the loop.

In Lab 2 you wrote the agent and wired the tool yourself. Here the agent lives in Microsoft Foundry with its knowledge already attached — you call it, and the retrieval happens inside a run you didn't orchestrate. Then you read the run steps to prove what it did.

```
your code  ──▶  Foundry agent (knowledge attached)  ──▶  retrieval happens inside the run
                              │
                              └──▶  answer + citations + run steps you can inspect
```

**Done when:** you have called a Foundry agent from your own code, and shown — from the run, not from the prose — that it invoked knowledge retrieval.

---

## Before you start

- [Lab 1](lab-1-knowledge-base.md) and [Lab 2](lab-2-agent-mcp-tool.md) complete.
- `PROJECT_ENDPOINT` and `PROJECT_CONNECTION_NAME` in `.env`.

> Code appears in **Python** and **C#**. Python is the verified cookbook path; the C# mirrors it in .NET naming. Run-step APIs in particular move between preview releases — check the shape against your installed package.

---

## Step 1 — Create the agent in Foundry

*(~6 min)*

You can do this in the Foundry portal or from code — do it in the portal if you want to see the shape of the thing, from code if you want it reproducible.

Give the agent:

- A **model** deployment.
- **Instructions** — same discipline as Lab 2: ground your answers, cite what you used, admit what you don't have.
- Its **knowledge** — the knowledge base from Lab 1, wired in as the agent's retrieval tool via the MCP endpoint and your project connection.

From code it's the same `create_version` call you made in Lab 2. The difference isn't the API surface — it's that this agent now exists as a durable, versioned thing in your project that other people and other apps can call, rather than an object that lives in your script.

**Checkpoint 1** — the agent appears in your Foundry project and has knowledge attached.

---

## Step 2 — Try it in the playground

*(~3 min)*

Before writing any code, ask it a question in the Foundry playground. You get the answer, the citations, and a view of the tool calls for free.

This is the fastest feedback loop you have for tuning instructions. Change a line, ask again, see what moves. Do that tuning here, not in code.

**Checkpoint 2** — the playground shows a grounded answer with citations.

---

## Step 3 — Call it from your own code

*(~8 min)*

Now the part that matters: the agent is a service, and your application is a client.

**Python**

```python
project_client = AIProjectClient(
    endpoint=PROJECT_ENDPOINT,
    credential=DefaultAzureCredential(),
)

thread = project_client.agents.threads.create()

project_client.agents.messages.create(
    thread_id=thread.id,
    role="user",
    content="Why is the Nile visible from space at night?",
)

run = project_client.agents.runs.create_and_process(
    thread_id=thread.id,
    agent_id=agent.id,
)
print(run.status)
```

**C#**

```csharp
var projectClient = new AIProjectClient(
    new Uri(projectEndpoint), new DefaultAzureCredential());

var thread = await projectClient.Agents.Threads.CreateAsync();

await projectClient.Agents.Messages.CreateAsync(
    threadId: thread.Value.Id,
    role: "user",
    content: "Why is the Nile visible from space at night?");

var run = await projectClient.Agents.Runs.CreateAndProcessAsync(
    threadId: thread.Value.Id,
    agentId: agent.Id);

Console.WriteLine(run.Value.Status);
```

Notice what you did *not* write: no retrieval call, no query planning, no citation assembly, no decision about whether this turn needs knowledge. You sent a question and got an answer.

**Checkpoint 3** — you have the answer text printed from your own script.

---

## Step 4 — Read the run

*(~5 min)*

This is the lab. Anyone can get an answer; the question is whether you can show where it came from.

**Python**

```python
for step in project_client.agents.run_steps.list(
        thread_id=thread.id, run_id=run.id):
    print(step.type, step.step_details)      # tool_calls → knowledge_base_retrieve
```

**C#**

```csharp
await foreach (var step in projectClient.Agents.RunSteps.GetRunStepsAsync(
                   threadId: thread.Value.Id, runId: run.Value.Id))
{
    Console.WriteLine($"{step.Type} {step.StepDetails}");  // tool_calls → knowledge_base_retrieve
}
```

Inspect the run's steps and find:

| What to look for | Why it matters |
|------------------|----------------|
| The tool invocation | Proves retrieval actually happened, rather than the model recalling something plausible |
| The query the agent sent | Usually a rewrite of the user's words — often sharper |
| The references returned | The documents that grounded the answer |
| Timing per step | Where the latency actually goes |

Cross-check against the **activity log** on the knowledge base side from Lab 1. Between the two, you have an end-to-end account: what the user asked, what the agent decided to search for, which sources were hit, and what came back.

That account is what you hand a reviewer who asks why your agent said what it said.

**Checkpoint 4** — you can produce, from the run, evidence that retrieval occurred and name the documents it used.

---

## Minimum path

Steps 1, 3 and 4. The playground (step 2) is optional if you're behind, but it's the fastest way to fix bad instructions.

---

## Stretch

**Version it.** Change the instructions and create a new version of the agent. Ask the same question against both. Agent definitions being versioned artifacts — rather than code you redeploy — is a quietly large operational difference.

**Multi-turn.** Ask a follow-up that only makes sense in context ("and the one before that?"). Watch how the retrieval query gets rewritten using the conversation, not just the latest message.

**Make it choose.** Add a second knowledge source to the knowledge base (if you did Lab 1's blob stretch, you already have one). Ask questions that should hit each, and verify from the activity log that irrelevant sources weren't searched.

**Swap the effort.** Set retrieval to minimal on the knowledge base and re-run. Your agent already plans queries — does the answer get worse, or just cheaper?

---

## Troubleshooting

| Symptom | Likely cause |
|---------|--------------|
| Agent runs but never retrieves | Knowledge not actually attached, or instructions don't direct it to use the knowledge base. |
| 403 from the agent's run | The role assignment that lets the agent's identity reach the search service — the one that quietly needs to exist on the data plane, not just the control plane. |
| Works in the playground, fails from code | You're authenticating as yourself in the playground. Check `DefaultAzureCredential` is picking up the right identity in your script. |
| Run completes with an empty answer | Retrieval returned nothing — check the knowledge base directly with the Lab 1 client to isolate which half is broken. |
| Can't find run steps | API surface differs by SDK version; check the cookbook's agent section for your version. |

---

## The comparison

You've now built the same capability twice. Fill this in from your own experience before we discuss it:

| | **[Lab 2](lab-2-agent-mcp-tool.md)** — your code + MCP tool | **Lab 3** — Foundry agent + attached knowledge |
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

```python
# delete in this order — dependents first
index_client.delete_knowledge_base(KNOWLEDGE_BASE_NAME)
index_client.delete_knowledge_source(knowledge_source=KNOWLEDGE_SOURCE_NAME)
index_client.delete_index(INDEX_NAME)
```

**C#**

```csharp
// delete in this order — dependents first
await indexClient.DeleteKnowledgeBaseAsync(knowledgeBaseName);
await indexClient.DeleteKnowledgeSourceAsync(knowledgeSourceName);
await indexClient.DeleteIndexAsync(indexName);
```

Then, in the portal:

- Delete the agents you created (Lab 2 and Lab 3).
- If you created a storage container for the Lab 1 stretch, delete it.
- If you spun up the search service and Foundry project just for this workshop, delete the whole resource group — it's the only way to be sure.

Keeping it? Fine — but set a calendar reminder. A forgotten search service is a quiet monthly bill.

---

## What just happened

Over three labs you built a knowledge base, published it as a tool, and put two different kinds of agent in front of it. The retrieval never changed. What changed each time was who decided to call it.

That's the whole idea: grounding is not something you bolt onto an agent at the end. It's a tool the agent reaches for, and your job is to decide who holds the handle.
