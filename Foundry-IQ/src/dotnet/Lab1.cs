using System.ClientModel.Primitives;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Azure.Search.Documents.KnowledgeBases;
using Azure.Search.Documents.KnowledgeBases.Models;

namespace FoundryIqLab;

/// <summary>Lab 1 — index -> knowledge source -> knowledge base -> cited answer.</summary>
static class Lab1
{
    // NASA "Earth at Night", already chunked and embedded with text-embedding-3-large
    const string DataUrl =
        "https://raw.githubusercontent.com/Azure-Samples/azure-search-sample-data/" +
        "main/nasa-e-book/earth-at-night-json/documents.json";

    public const string DefaultQuestion =
        "Why is the Nile visible from space at night, and how does that compare to the Sahara?";

    record Page(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("page_chunk")] string Chunk,
        [property: JsonPropertyName("page_embedding_text_3_large")] float[] Embedding,
        [property: JsonPropertyName("page_number")] int PageNumber);

    public static async Task RunAsync(string question)
    {
        var indexClient = new SearchIndexClient(new Uri(Settings.SearchEndpoint), Settings.Credential);

        Console.WriteLine($"1. Index '{Settings.IndexName}'");
        await indexClient.CreateOrUpdateIndexAsync(BuildIndex());
        await UploadDocumentsAsync(indexClient.GetSearchClient(Settings.IndexName));

        Console.WriteLine($"2. Knowledge source '{Settings.KnowledgeSourceName}'");
        await indexClient.CreateOrUpdateKnowledgeSourceAsync(BuildKnowledgeSource());

        Console.WriteLine($"3. Knowledge base '{Settings.KnowledgeBaseName}'");
        await indexClient.CreateOrUpdateKnowledgeBaseAsync(BuildKnowledgeBase());

        Console.WriteLine($"4. Asking: {question}");
        var retrievalClient = new KnowledgeBaseRetrievalClient(
            new Uri(Settings.SearchEndpoint), Settings.KnowledgeBaseName, Settings.Credential);
        KnowledgeBaseRetrievalResponse result = await retrievalClient.RetrieveAsync(BuildRequest(question));
        Print(result);
    }

    public static SearchIndex BuildIndex() => new(Settings.IndexName)
    {
        Fields =
        {
            new SearchField("id", SearchFieldDataType.String) { IsKey = true, IsFilterable = true },
            new SearchField("page_chunk", SearchFieldDataType.String) { IsSearchable = true },
            new SearchField("page_embedding_text_3_large", SearchFieldDataType.Collection(SearchFieldDataType.Single))
            {
                IsSearchable = true,
                IsStored = false,
                VectorSearchDimensions = 3072,
                VectorSearchProfileName = "vector-profile",
            },
            new SearchField("page_number", SearchFieldDataType.Int32) { IsFilterable = true },
        },
        VectorSearch = new VectorSearch
        {
            Algorithms = { new HnswAlgorithmConfiguration("hnsw") },
            Profiles = { new VectorSearchProfile("vector-profile", "hnsw") { VectorizerName = "openai-vectorizer" } },
            // Lets the search service embed each query for us
            Vectorizers =
            {
                new AzureOpenAIVectorizer("openai-vectorizer")
                {
                    Parameters = new AzureOpenAIVectorizerParameters
                    {
                        ResourceUri = new Uri(Settings.AoaiEndpoint),
                        DeploymentName = Settings.EmbeddingDeployment,
                        ModelName = "text-embedding-3-large",
                    },
                },
            },
        },
        // Not optional: agentic retrieval requires a semantic configuration
        SemanticSearch = new SemanticSearch
        {
            DefaultConfigurationName = "semantic-config",
            Configurations =
            {
                new SemanticConfiguration("semantic-config", new SemanticPrioritizedFields
                {
                    ContentFields = { new SemanticField("page_chunk") },
                }),
            },
        },
    };

    public static SearchIndexKnowledgeSource BuildKnowledgeSource() => new(
        Settings.KnowledgeSourceName,
        new SearchIndexKnowledgeSourceParameters(Settings.IndexName)
        {
            SourceDataFields =
            {
                new SearchIndexFieldReference("id"),
                new SearchIndexFieldReference("page_number"),
            },
        })
    {
        Description = "NASA Earth at Night data",
    };

    public static KnowledgeBase BuildKnowledgeBase() => new(
        Settings.KnowledgeBaseName,
        [new KnowledgeSourceReference(Settings.KnowledgeSourceName)])
    {
        Models =
        {
            new KnowledgeBaseAzureOpenAIModel(new AzureOpenAIVectorizerParameters
            {
                ResourceUri = new Uri(Settings.AoaiEndpoint),
                DeploymentName = Settings.GptDeployment,
                ModelName = Settings.GptModel,
            }),
        },
        OutputMode = KnowledgeRetrievalOutputMode.AnswerSynthesis,
        AnswerInstructions = "Provide a concise, informative answer grounded in the retrieved documents.",
    };

    public static KnowledgeBaseRetrievalRequest BuildRequest(string question) => new()
    {
        Messages =
        {
            new KnowledgeBaseMessage([new KnowledgeBaseMessageTextContent(question)]) { Role = "user" },
        },
        KnowledgeSourceParams =
        {
            new SearchIndexKnowledgeSourceParams(Settings.KnowledgeSourceName)
            {
                IncludeReferences = true,
                IncludeReferenceSourceData = true,
            },
        },
        IncludeActivity = true,
        RetrievalReasoningEffort = new KnowledgeRetrievalLowReasoningEffort(),
    };

    static async Task UploadDocumentsAsync(SearchClient searchClient)
    {
        using var http = new HttpClient();
        var pages = await http.GetFromJsonAsync<Page[]>(DataUrl) ?? [];

        foreach (var batch in pages.Chunk(50)) // small batches keep requests under 16 MB
            await searchClient.UploadDocumentsAsync(batch, new IndexDocumentsOptions { ThrowOnAnyError = true });

        Console.WriteLine($"   {pages.Length} documents uploaded");
    }

    public static void Print(KnowledgeBaseRetrievalResponse result)
    {
        Console.WriteLine("\n=== Answer ===");
        foreach (var message in result.Response)
            foreach (var content in message.Content.OfType<KnowledgeBaseMessageTextContent>())
                Console.WriteLine(content.Text);

        Console.WriteLine("\n=== References ===");
        foreach (var reference in result.References)
        {
            var fields = reference.SourceData.Select(field => $"\"{field.Key}\": {field.Value}");
            Console.WriteLine($"[{reference.Id}] {{{string.Join(", ", fields)}}}");
        }

        Console.WriteLine("\n=== Activity ===");
        foreach (var activity in result.Activity)
            Console.WriteLine(ModelReaderWriter.Write(activity));
    }
}
