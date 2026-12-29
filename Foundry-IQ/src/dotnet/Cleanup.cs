using System.ClientModel;
using System.Net;
using Azure;
using Azure.AI.Projects;
using Azure.Search.Documents.Indexes;

namespace FoundryIqLab;

/// <summary>Delete everything the labs created. Safe to run twice.</summary>
static class Cleanup
{
    public static async Task RunAsync()
    {
        var agents = new AIProjectClient(new Uri(Settings.ProjectEndpoint), Settings.Credential).AgentAdministrationClient;
        var indexClient = new SearchIndexClient(new Uri(Settings.SearchEndpoint), Settings.Credential);

        // Dependents first
        await DeleteAsync("agent", Settings.Lab2Agent, name => agents.DeleteAgentAsync(name));
        await DeleteAsync("agent", Settings.Lab3Agent, name => agents.DeleteAgentAsync(name));

        using (var arm = await Settings.CreateArmClientAsync())
        {
            var response = await arm.DeleteAsync(Settings.ConnectionUrl);
            if (response.StatusCode != HttpStatusCode.NotFound) response.EnsureSuccessStatusCode();
            Console.WriteLine($"deleted   connection '{Settings.ProjectConnectionName}'");
        }

        await DeleteAsync("knowledge base", Settings.KnowledgeBaseName, name => indexClient.DeleteKnowledgeBaseAsync(name));
        await DeleteAsync("knowledge source", Settings.KnowledgeSourceName, name => indexClient.DeleteKnowledgeSourceAsync(name));
        await DeleteAsync("index", Settings.IndexName, name => indexClient.DeleteIndexAsync(name, CancellationToken.None));
    }

    static async Task DeleteAsync(string label, string name, Func<string, Task> action)
    {
        try
        {
            await action(name);
            Console.WriteLine($"deleted   {label} '{name}'");
        }
        // The search client throws RequestFailedException, the Foundry client ClientResultException
        catch (Exception e) when (e is RequestFailedException { Status: 404 } or ClientResultException { Status: 404 })
        {
            Console.WriteLine($"not found {label} '{name}'");
        }
    }
}
