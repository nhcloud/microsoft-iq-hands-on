using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using OpenAI.Responses;

namespace FoundryIqLab;

/// <summary>
/// Lab 3 — a Foundry agent that owns its knowledge, called from your code.
/// Run lab2 first: it creates the project connection this agent uses.
/// </summary>
static class Lab3
{
    public const string DefaultQuestion = "Why is the Nile visible from space at night?";

    static readonly AIProjectClient Project = new(new Uri(Settings.ProjectEndpoint), Settings.Credential);

    public static async Task CreateAsync()
    {
        ProjectsAgentVersion agent = await Project.AgentAdministrationClient.CreateAgentVersionAsync(
            Settings.Lab3Agent, new ProjectsAgentVersionCreationOptions(Lab2.BuildAgent()));
        Console.WriteLine($"Agent '{agent.Name}' version {agent.Version} is in your Foundry project");
    }

    public static async Task AskAsync(string question)
    {
        // The client knows only the agent's name: no tools, no prompt, no retrieval code.
        var openAI = Project.ProjectOpenAIClient;
        var conversation = (await openAI.GetProjectConversationsClient().CreateProjectConversationAsync()).Value;
        var responses = openAI.GetProjectResponsesClientForAgent(
            new AgentReference(Settings.Lab3Agent), conversation.Id);

        // The second question only makes sense in the context of the first.
        foreach (var text in new[] { question, "Summarize that in one sentence, and name the pages you used." })
        {
            ResponseResult response = await responses.CreateResponseAsync(text);
            Console.WriteLine($"\n=== {text}\n{response.GetOutputText()}");

            Console.WriteLine($"\n--- What the agent did (status: {response.Status})");
            foreach (var item in response.OutputItems)
            {
                Console.WriteLine($"* {item.Kind}");
                if (item is McpToolCallItem call)
                {
                    var output = call.ToolOutput ?? "";
                    Console.WriteLine($"    tool:      {call.ToolName}");
                    Console.WriteLine($"    query:     {call.ToolArguments}");
                    Console.WriteLine($"    error:     {call.Error?.ToString() ?? "none"}");
                    Console.WriteLine($"    retrieved: {output[..Math.Min(500, output.Length)]}");
                }
            }
        }
    }
}
