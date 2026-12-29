using System.Net.Http.Headers;
using Azure.Core;
using Azure.Identity;

namespace FoundryIqLab;

/// <summary>Settings shared by every lab. Values come from the .env file in this folder.</summary>
static class Settings
{
    static readonly List<string> Missing = [];

    public static readonly string SearchEndpoint, AoaiEndpoint, GptDeployment, GptModel,
        EmbeddingDeployment, ProjectEndpoint, ProjectResourceId, IndexName,
        KnowledgeSourceName, KnowledgeBaseName, ProjectConnectionName;

    public const string Lab2Agent = "workshop-kb-agent";
    public const string Lab3Agent = "workshop-foundry-agent";

    public static readonly TokenCredential Credential;

    static Settings()
    {
        DotNetEnv.Env.NoClobber().Load();

        // Sign in as the "az login" account. Otherwise, on an Azure VM, DefaultAzureCredential
        // picks the VM's managed identity first. Set the variable yourself to override.
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AZURE_TOKEN_CREDENTIALS")))
            Environment.SetEnvironmentVariable("AZURE_TOKEN_CREDENTIALS", "AzureCliCredential");
        Credential = new DefaultAzureCredential();

        SearchEndpoint = Get("SEARCH_ENDPOINT").TrimEnd('/');
        AoaiEndpoint = Get("AOAI_ENDPOINT").TrimEnd('/');
        GptDeployment = Get("GPT_DEPLOYMENT");
        GptModel = Get("GPT_MODEL");
        EmbeddingDeployment = Get("EMBEDDING_DEPLOYMENT");
        ProjectEndpoint = Get("PROJECT_ENDPOINT");
        ProjectResourceId = Get("PROJECT_RESOURCE_ID").TrimEnd('/');
        IndexName = Get("INDEX_NAME");
        KnowledgeSourceName = Get("KNOWLEDGE_SOURCE_NAME");
        KnowledgeBaseName = Get("KNOWLEDGE_BASE_NAME");
        ProjectConnectionName = Get("PROJECT_CONNECTION_NAME");

        if (Missing.Count > 0)
        {
            Console.Error.WriteLine($"Missing or unfilled in .env: {string.Join(", ", Missing)}");
            Environment.Exit(1);
        }
    }

    // Every knowledge base has an MCP endpoint. There is nothing to deploy.
    public static string McpEndpoint =>
        $"{SearchEndpoint}/knowledgebases/{KnowledgeBaseName}/mcp?api-version=2025-11-01-Preview";

    // Azure Resource Manager address of the connection the agents use to reach that endpoint.
    public static string ConnectionUrl =>
        $"https://management.azure.com{ProjectResourceId}" +
        $"/connections/{ProjectConnectionName}?api-version=2025-10-01-preview";

    public static async Task<HttpClient> CreateArmClientAsync()
    {
        var token = await Credential.GetTokenAsync(
            new TokenRequestContext(["https://management.azure.com/.default"]), default);
        var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return http;
    }

    static string Get(string name)
    {
        var value = Environment.GetEnvironmentVariable(name)?.Trim() ?? "";
        if (value.Length == 0 || value.Contains('<')) Missing.Add(name); // empty, or still the placeholder
        return value;
    }
}
