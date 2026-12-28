# Lab 2 — Your agent calls the knowledge base over MCP

**22 minutes** · Cookbook 3: `Foundry-IQ/3-Foundry-IQ-Querying-the-Multi-Source-AI-Knowledge-Bases`

---

## What you're building

In Lab 1 *you* called retrieval. That's the part that doesn't survive contact with a real agent: you don't know in advance which turn needs knowledge, or what the question will be by the time the conversation reaches it.

So in this lab you hand the knowledge base to the agent and get out of the way. The agent decides whether to search, what to search for, and what to do with the citations.

```
your agent  ──calls──▶  MCP endpoint  ──▶  knowledge base  ──▶  cited answer
```

**Done when:** you have asked your agent a question, and can point at the moment in the output where *the agent* — not you — decided to call retrieval.

---

## Before you start

- [Lab 1](lab-1-knowledge-base.md) complete; your knowledge base answers questions.
- `KNOWLEDGE_BASE_NAME` and `SEARCH_ENDPOINT` in `.env`.

> Code appears in **Python** and **C#**. Python is the verified cookbook path; the C# mirrors it in .NET naming. Both SDKs are preview — trust IntelliSense over this file when a name differs.

---

## Step 1 — Dial the reasoning effort

*(~7 min)*

Before you wire anything up, understand the knob you're about to set, because the wrong setting here is how you end up paying for the same thinking twice.

Three levels, passed as `retrieval_reasoning_effort` on the request:

| Level | Class | What it does |
|-------|-------|--------------|
| Minimal | `KnowledgeRetrievalMinimalReasoningEffort()` | No LLM planning. You supply the search intents; it searches and reranks. Fastest, cheapest. |
| Low | `KnowledgeRetrievalLowReasoningEffort()` | Default. An LLM decomposes the question into sub-queries and picks which sources to search. |
| Medium | `KnowledgeRetrievalMediumReasoningEffort()` | Adds an evaluation pass: is this enough to answer? If not, it runs refined queries and searches again. |

Run the same question at all three. Time each one, and read the activity log each time.

**Python**

```python
# minimal: you provide the intents, no LLM planning happens
KnowledgeBaseRetrievalRequest(
    intents=[
        KnowledgeRetrievalSemanticIntent(search="your explicit search phrase here")
    ],
    retrieval_reasoning_effort=KnowledgeRetrievalMinimalReasoningEffort(),
)
```

**C#**

```csharp
// minimal: you provide the intents, no LLM planning happens
var request = new KnowledgeBaseRetrievalRequest
{
    Intents =
    {
        new KnowledgeRetrievalSemanticIntent("your explicit search phrase here")
    },
    RetrievalReasoningEffort = new KnowledgeRetrievalMinimalReasoningEffort(),
};
```

Swap the effort class to compare — `KnowledgeRetrievalLowReasoningEffort` / `KnowledgeRetrievalMediumReasoningEffort` in both languages.

Note the shape change: **minimal takes `intents`, not `messages`.** You're no longer handing it a conversation to interpret — you're handing it a search to run.

**Checkpoint 1** — you can state, for your corpus and your question, which effort level you'd ship and why. There's no universally right answer; that's the point.

Here's the thing to carry into the rest of the lab: **if your agent is already planning its queries, paying for low or medium means an LLM plans the query, then another LLM plans it again.** Minimal effort exists precisely for the agent-calls-retrieval case.

---

## Step 2 — Publish the knowledge base as an MCP endpoint

*(~3 min)*

Your knowledge base already has an MCP endpoint. You don't deploy anything — you just address it:

**Python**

```python
mcp_endpoint = (
    f"{SEARCH_ENDPOINT}/knowledgebases/{KNOWLEDGE_BASE_NAME}"
    f"/mcp?api-version=2025-11-01-Preview"
)
```

**C#**

```csharp
var mcpEndpoint =
    $"{searchEndpoint}/knowledgebases/{knowledgeBaseName}" +
    $"/mcp?api-version=2025-11-01-Preview";
```

> The api-version moves. Take the current one from the cookbook you cloned rather than from this file.

The tool it exposes is `knowledge_base_retrieve`. Any MCP-capable client can call it — which includes agent frameworks you haven't written yet, and desktop MCP clients. That portability is the whole argument for this path.

**Checkpoint 2** — you have the endpoint URL assembled and printed.

---

## Step 3 — Give it to an agent as a tool

*(~8 min)*

Now register that endpoint as a tool on an agent and let the agent drive.

**Python**

```python
mcp_kb_tool = MCPTool(
    server_label="knowledge-base",
    server_url=mcp_endpoint,
    require_approval="never",
    allowed_tools=["knowledge_base_retrieve"],
    project_connection_id=PROJECT_CONNECTION_NAME,
)

agent = project_client.agents.create_version(
    agent_name="workshop-kb-agent",
    definition=PromptAgentDefinition(
        model=MODEL_DEPLOYMENT,
        instructions=(
            "You answer questions about the documents in your knowledge base. "
            "Always cite what you used. If the knowledge base has nothing relevant, "
            "say so plainly rather than answering from general knowledge."
        ),
        tools=[mcp_kb_tool],
    ),
)
```

**C#**

```csharp
var projectClient = new AIProjectClient(
    new Uri(projectEndpoint), new DefaultAzureCredential());

var mcpKbTool = new MCPTool(
    serverLabel: "knowledge-base",
    serverUrl: new Uri(mcpEndpoint))
{
    RequireApproval     = "never",
    AllowedTools        = { "knowledge_base_retrieve" },
    ProjectConnectionId = projectConnectionName,
};

var agent = await projectClient.Agents.CreateVersionAsync(
    agentName: "workshop-kb-agent",
    definition: new PromptAgentDefinition(modelDeployment)
    {
        Instructions =
            "You answer questions about the documents in your knowledge base. " +
            "Always cite what you used. If the knowledge base has nothing relevant, " +
            "say so plainly rather than answering from general knowledge.",
        Tools = { mcpKbTool },
    });
```

`require_approval="never"` is what lets the agent call the tool without stopping to ask. In a workshop that's what you want; in production, think about it.

Those instructions are doing real work. "Say so plainly rather than answering from general knowledge" is the difference between a grounded agent and a confident one.

Now ask it two questions and watch the difference:

1. Something clearly answerable from your documents → it should retrieve.
2. Something clearly outside them ("what's the capital of France?") → a well-instructed agent shouldn't bother retrieving.

**Checkpoint 3** — the agent retrieved for one question and not the other, and you can see which.

---

## Step 4 — Read what came back

*(~4 min)*

Look at the answer and find:

- Whether the retrieve tool was invoked at all.
- What the agent passed as the query — compare it to what the user actually typed. It will often be different, and better.
- The references that came back with the answer.

**Checkpoint 4** — you can show someone the moment the agent chose to search.

---

## Minimum path

Steps 2, 3 and 4. If you're short on time, skim step 1 and come back to it — but don't skip the comparison entirely, because the effort knob is the lever you'll actually pull in production.

---

## Stretch

**Try minimal effort through the agent.** Your agent is already writing good queries. Configure retrieval at minimal and compare the latency and the answer quality against the default. This is the "pay for reasoning once" idea made concrete.

**Give the agent a second tool.** Add anything — a date function, a calculator. Now the agent is choosing *between* tools, not just deciding whether to search. Watch how your instructions change the choice.

**Point a different MCP client at the endpoint.** The endpoint doesn't care what's calling it. Wire it into another MCP-capable client and get the same grounded answers with no new code on your side.

**Break it on purpose.** Ask something adjacent to your corpus but not in it — close enough to retrieve, not close enough to answer. See whether your agent says "I don't know" or papers over the gap. Then fix it in the instructions.

---

## Troubleshooting

| Symptom | Likely cause |
|---------|--------------|
| Tool is never called | Instructions too vague, or the question doesn't read as a knowledge question. Be explicit: "use the knowledge base for anything about X". |
| 401/403 at the MCP endpoint | The project connection isn't right, or the agent's identity lacks data-plane access to the search service. |
| 404 at the MCP endpoint | Knowledge base name wrong, or the api-version is stale. |
| Agent answers without citations | It retrieved but ignored the result — tighten the instructions to require citations. |
| Approval prompts interrupt the run | `require_approval` isn't set to `"never"`. |

---

## Cleanup

Keep the agent — Lab 3 compares against it.

---

## What just happened

You stopped calling retrieval and started offering it. The agent now owns the decision about when knowledge is needed, and your knowledge base became a tool that anything speaking MCP can use.

You also wrote the plumbing yourself: the tool definition, the agent definition, the connection. The next lab asks what happens when Foundry owns that instead.
