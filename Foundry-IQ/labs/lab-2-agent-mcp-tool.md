# Lab 2 — Your agent calls the knowledge base over MCP

**22 minutes** · Python: [`lab2.py`](../src/python/lab2.py) · C#: [`Lab2.cs`](../src/dotnet/Lab2.cs)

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
- `PROJECT_ENDPOINT` and `PROJECT_RESOURCE_ID` in `.env`, both for the same project.
- The Foundry **project's** managed identity is on ([setup step 4b](00-setup.md#4b-the-foundry-projects-identity)) and has its roles. This is the first lab that uses it, so a mistake there shows up here and not in Lab 1. This lab adds rows 4, 6, 7 and 8 of the [permissions table](00-setup.md#5-grant-permissions).

> Every step runs in **Python** or **C#**: same steps, same resource names, so you can even build in one and query from the other. Run Python commands from `Foundry-IQ/src/python` and C# commands from `Foundry-IQ/src/dotnet`. The snippets below are excerpts from [`lab2.py`](../src/python/lab2.py) and [`Lab2.cs`](../src/dotnet/Lab2.cs).

---

## Step 1 — Dial the reasoning effort

*(~7 min)*

Before you wire anything up, understand the knob you're about to set, because the wrong setting here is how you end up paying for the same thinking twice.

Three levels, passed as `retrieval_reasoning_effort` on the request:

| Level | Class | What it does |
|-------|-------|--------------|
| Minimal | `KnowledgeRetrievalMinimalReasoningEffort()` | No LLM query planning. You supply the search intents; it searches and reranks. Fastest, cheapest. |
| Low | `KnowledgeRetrievalLowReasoningEffort()` | Default. An LLM decomposes the question into sub-queries and picks which sources to search. |
| Medium | `KnowledgeRetrievalMediumReasoningEffort()` | Adds an evaluation pass: is this enough to answer? If not, it runs refined queries and searches again. |

Run the same question at all three and compare the time, the activity steps and the references. The sample sends one untimed request first, so connection setup doesn't skew the results:

**Python**

```bash
python lab2.py effort
```

**C#**

```bash
dotnet run -- lab2 effort
```

The request for minimal looks like this:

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
    Intents = { new KnowledgeRetrievalSemanticIntent("your explicit search phrase here") },
    RetrievalReasoningEffort = new KnowledgeRetrievalMinimalReasoningEffort(),
};
```

Swap the effort class to compare — `KnowledgeRetrievalLowReasoningEffort` / `KnowledgeRetrievalMediumReasoningEffort` in both languages.

Note the shape change: **minimal takes `intents`, not `messages`.** You're no longer handing it a conversation to interpret — you're handing it a search to run.

Minimal is usually the quickest because it skips query planning. It isn't free of model calls, though: this knowledge base also writes the answer (`ANSWER_SYNTHESIS`), and that uses a model at every effort level. Times vary, so run it more than once before you draw conclusions.

**Checkpoint 1** — you can state, for your corpus and your question, which effort level you'd ship and why. There's no universally right answer; that's the point.

Here's the thing to carry into the rest of the lab: **if your agent is already planning its queries, paying for low or medium means an LLM plans the query, then another LLM plans it again.** Minimal effort exists precisely for the agent-calls-retrieval case.

---

## Step 2 — Publish the knowledge base as an MCP endpoint

*(~3 min)*

Steps 2 to 4 are one command:

**Python**

```bash
python lab2.py
```

**C#**

```bash
dotnet run -- lab2
```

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

The tool it exposes is `knowledge_base_retrieve`. Any MCP-capable client can call it — which includes agent frameworks you haven't written yet, and desktop MCP clients. That portability is the whole argument for this path.

The agent also needs a way to sign in to that endpoint. The sample creates a **project connection** of type `RemoteTool`, which tells Foundry to call the endpoint as the project's managed identity. There is no key to store. It's one REST call; see `create_connection` in [`lab2.py`](../src/python/lab2.py#L93) or `CreateConnectionAsync` in [`Lab2.cs`](../src/dotnet/Lab2.cs#L88). You don't need to create anything in the portal.

The connection says *who* calls the endpoint. What lets that identity in is the **Search Index Data Reader** role you gave it in setup (row 4).

**Checkpoint 2** — the endpoint URL is printed and the connection is ready.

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
        model=GPT_DEPLOYMENT,
        instructions=(
            "You answer questions about NASA's book Earth at Night, which is in your knowledge base. "
            "It covers what Earth looks like from space at night, and why. "
            "For any question about that, always search the knowledge base before you answer, "
            "and cite what you used. Never say it has nothing relevant unless you have searched. "
            "If a question is not about Earth at night, don't search and don't answer it: "
            "say it is outside your knowledge base."
        ),
        tools=[mcp_kb_tool],
    ),
)
```

**C#**

```csharp
var projectClient = new AIProjectClient(new Uri(projectEndpoint), credential);

var knowledgeTool = ResponseTool.CreateMcpTool(
    serverLabel: "knowledge-base",
    serverUri: new Uri(mcpEndpoint),
    allowedTools: new McpToolFilter { ToolNames = { "knowledge_base_retrieve" } },
    toolCallApprovalPolicy: new McpToolCallApprovalPolicy(
        DefaultMcpToolCallApprovalPolicy.NeverRequireApproval));
knowledgeTool.ProjectConnectionId = projectConnectionName;

var definition = new DeclarativeAgentDefinition(gptDeployment)
{
    Instructions =
        "You answer questions about NASA's book Earth at Night, which is in your knowledge base. " +
        "It covers what Earth looks like from space at night, and why. " +
        "For any question about that, always search the knowledge base before you answer, " +
        "and cite what you used. Never say it has nothing relevant unless you have searched. " +
        "If a question is not about Earth at night, don't search and don't answer it: " +
        "say it is outside your knowledge base.",
    Tools = { knowledgeTool },
};

ProjectsAgentVersion agent = await projectClient.AgentAdministrationClient.CreateAgentVersionAsync(
    "workshop-kb-agent", new ProjectsAgentVersionCreationOptions(definition));
```

One naming difference: Python's `PromptAgentDefinition` is `DeclarativeAgentDefinition` in .NET. They send the same thing.

`require_approval="never"` is what lets the agent call the tool without stopping to ask. In a workshop that's what you want; in production, think about it.

Those instructions are doing real work. They tell the agent **what its knowledge base covers**, because it can't see that for itself. Without that, it sometimes skips the search and still claims to have found nothing. And "don't search and don't answer it" for anything else is the difference between a grounded agent and a confident one.

The sample then asks it two questions. Watch the difference:

1. Something clearly answerable from your documents → it should retrieve.
2. Something clearly outside them ("what's the capital of France?") → a well-instructed agent shouldn't bother retrieving.

**Checkpoint 3** — the agent retrieved for one question and not the other, and you can see which.

---

## Step 4 — Read what came back

*(~4 min)*

Look at the output and find:

- Whether the retrieve tool was invoked at all (`-> agent called ...`).
- What the agent passed as the query — compare it to what the user actually typed. It will often be different, and better.
- The citations in the answer.

**Checkpoint 4** — you can show someone the moment the agent chose to search.

---

## Minimum path

Steps 2, 3 and 4. If you're short on time, skim step 1 and come back to it — but don't skip the comparison entirely, because the effort knob is the lever you'll actually pull in production.

---

## Stretch

**Try minimal effort through the agent.** Your agent is already writing good queries. Set minimal as the knowledge base's default: in `lab1.py`, import `KnowledgeRetrievalMinimalReasoningEffort` alongside the low one and add `retrieval_reasoning_effort=KnowledgeRetrievalMinimalReasoningEffort(),` to `build_knowledge_base`. In `Lab1.cs`, add `RetrievalReasoningEffort = new KnowledgeRetrievalMinimalReasoningEffort(),` to `BuildKnowledgeBase`. Run Lab 1 again to update it, then compare the latency and the answer quality against the default. This is the "pay for reasoning once" idea made concrete.

**Give the agent a second tool.** Add anything — a date function, a calculator. Now the agent is choosing *between* tools, not just deciding whether to search. Watch how your instructions change the choice.

**Point a different MCP client at the endpoint.** The endpoint doesn't care what's calling it. Wire it into another MCP-capable client and get the same grounded answers with no new code on your side.

**Break it on purpose.** Ask something adjacent to your corpus but not in it — close enough to retrieve, not close enough to answer. See whether your agent says "I don't know" or papers over the gap. Then fix it in the instructions.

---

## Troubleshooting

| Symptom | Likely cause |
|---------|--------------|
| Tool is never called, or the agent says it found nothing without searching | Instructions too vague: say what the knowledge base covers and when to search it. Changed the documents? Change the instructions to match, then run the lab again. Even good instructions don't guarantee a search, so check for `-> agent called`. |
| 401/403/405 or `tool_user_error` from the tool | Almost always roles: the Foundry **project's** managed identity needs **Search Index Data Reader** on the search service ([setup step 5](00-setup.md#5-grant-permissions), row 4). Check it wasn't given to the parent Foundry resource's identity instead. Foundry often hides the real error behind a generic one. |
| 403 creating the connection | Your account needs **Foundry Project Manager** on the Foundry resource (row 7). |
| 401 or 403 creating or calling the agent | Your account and the project's identity both need **Foundry User** on the Foundry resource (rows 6 and 8). |
| `Connection ... not found` | `PROJECT_ENDPOINT` and `PROJECT_RESOURCE_ID` point at different projects. |
| 404 at the MCP endpoint | Knowledge base name wrong, or Lab 1 hasn't run against this search service. |
| Agent answers without citations | It retrieved but ignored the result — tighten the instructions to require citations. |
| Approval prompts interrupt the run | `require_approval` isn't set to `"never"`. |

---

## Cleanup

Keep everything — Lab 3 uses the same connection.

---

## What just happened

You stopped calling retrieval and started offering it. The agent now owns the decision about when knowledge is needed, and your knowledge base became a tool that anything speaking MCP can use.

You also defined the plumbing: the tool, the agent, the connection. Foundry ran the agent loop, but because the knowledge base is just an MCP endpoint, an agent built with your own framework could call it the same way. The next lab looks from the other side: an app that knows only the agent's name.
