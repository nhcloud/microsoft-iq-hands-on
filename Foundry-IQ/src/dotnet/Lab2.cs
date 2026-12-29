using System.Diagnostics;
using System.Net.Http.Json;
using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.Search.Documents.KnowledgeBases;
using Azure.Search.Documents.KnowledgeBases.Models;
using OpenAI.Responses;

namespace FoundryIqLab;

/// <summary>Lab 2 — publish the knowledge base over MCP and let an agent decide when to call it.</summary>
static class Lab2
{
    const string Instructions =
        "You answer questions about NASA's book Earth at Night, which is in your knowledge base. " +
        "It covers what Earth looks like from space at night, and why. " +
        "For any question about that, always search the knowledge base before you answer, " +
        "and cite what you used. Never say it has nothing relevant unless you have searched. " +
        "If a question is not about Earth at night, don't search and don't answer it: " +
        "say it is outside your knowledge base.";

    public static async Task CompareEffortAsync()
    {
        const string question = "Why is the Nile visible from space at night?";
        var client = new KnowledgeBaseRetrievalClient(
            new Uri(Settings.SearchEndpoint), Settings.KnowledgeBaseName, Settings.Credential);

        // Minimal does no LLM planning, so it takes the searches to run ("intents").
        // Low and medium take a conversation ("messages") and plan the searches themselves.
        var intent = new KnowledgeRetrievalSemanticIntent(question);
        var message = new KnowledgeBaseMessage([new KnowledgeBaseMessageTextContent(question)]) { Role = "user" };

        (string Name, KnowledgeBaseRetrievalRequest Request)[] runs =
        [
            ("minimal", new() { Intents = { intent }, IncludeActivity = true,
                RetrievalReasoningEffort = new KnowledgeRetrievalMinimalReasoningEffort() }),
            ("low", new() { Messages = { message }, IncludeActivity = true,
                RetrievalReasoningEffort = new KnowledgeRetrievalLowReasoningEffort() }),
            ("medium", new() { Messages = { message }, IncludeActivity = true,
                RetrievalReasoningEffort = new KnowledgeRetrievalMediumReasoningEffort() }),
        ];

        // Untimed warm-up, so sign-in and connection setup don't count against the first run
        await client.RetrieveAsync(runs[0].Request);

        Console.WriteLine($"{"effort",-10}{"seconds",-10}{"activity",-10}references");
        foreach (var (name, request) in runs)
        {
            var timer = Stopwatch.StartNew();
            KnowledgeBaseRetrievalResponse result = await client.RetrieveAsync(request);
            Console.WriteLine(
                $"{name,-10}{timer.Elapsed.TotalSeconds,-10:F1}{result.Activity.Count,-10}{result.References.Count}");
        }
    }

    public static async Task RunAsync()
    {
        Console.WriteLine($"MCP endpoint: {Settings.McpEndpoint}");
        await CreateConnectionAsync();
        Console.WriteLine($"Connection '{Settings.ProjectConnectionName}' ready");

        var project = new AIProjectClient(new Uri(Settings.ProjectEndpoint), Settings.Credential);
        ProjectsAgentVersion agent = await project.AgentAdministrationClient.CreateAgentVersionAsync(
            Settings.Lab2Agent, new ProjectsAgentVersionCreationOptions(BuildAgent()));
        Console.WriteLine($"Agent '{agent.Name}' version {agent.Version} ready");

        var responses = project.ProjectOpenAIClient.GetProjectResponsesClientForAgent(new AgentReference(agent.Name));
        string[] questions =
        [
            "Why is the Nile visible from space at night?", // in the documents
            "What is the capital of France?",               // not in the documents
        ];
        foreach (var question in questions)
        {
            ResponseResult response = await responses.CreateResponseAsync(question);
            Console.WriteLine($"\n=== {question}");
            var calls = response.OutputItems.OfType<McpToolCallItem>().ToList();
            foreach (var call in calls)
                Console.WriteLine($"-> agent called {call.ToolName} with {call.ToolArguments}");
            if (calls.Count == 0)
                Console.WriteLine("-> agent did not call retrieval");
            Console.WriteLine(response.GetOutputText());
        }
    }

    /// <summary>Let the Foundry project call the MCP endpoint as its own managed identity.</summary>
    static async Task CreateConnectionAsync()
    {
        using var arm = await Settings.CreateArmClientAsync();
        var response = await arm.PutAsJsonAsync(Settings.ConnectionUrl, new
        {
            properties = new
            {
                authType = "ProjectManagedIdentity",
                category = "RemoteTool",
                target = Settings.McpEndpoint,
                isSharedToAll = true,
                audience = "https://search.azure.com/",
                metadata = new { ApiType = "Azure" },
            },
        });
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"Creating the connection failed ({(int)response.StatusCode}): {await response.Content.ReadAsStringAsync()}");
    }

    public static DeclarativeAgentDefinition BuildAgent()
    {
        var knowledgeTool = ResponseTool.CreateMcpTool(
            serverLabel: "knowledge-base",
            serverUri: new Uri(Settings.McpEndpoint),
            allowedTools: new McpToolFilter { ToolNames = { "knowledge_base_retrieve" } },
            toolCallApprovalPolicy: new McpToolCallApprovalPolicy(DefaultMcpToolCallApprovalPolicy.NeverRequireApproval));
        knowledgeTool.ProjectConnectionId = Settings.ProjectConnectionName;

        return new DeclarativeAgentDefinition(Settings.GptDeployment)
        {
            Instructions = Instructions,
            Tools = { knowledgeTool },
        };
    }
}
