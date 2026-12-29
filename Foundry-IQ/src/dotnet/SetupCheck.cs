using Azure.Core;

namespace FoundryIqLab;

/// <summary>Pre-work check: is .env filled in, and can we sign in? Creates nothing.</summary>
static class SetupCheck
{
    public static async Task RunAsync()
    {
        string[] scopes =
        [
            "https://search.azure.com/.default",
            "https://ai.azure.com/.default",
            "https://management.azure.com/.default",
        ];
        foreach (var scope in scopes)
        {
            await Settings.Credential.GetTokenAsync(new TokenRequestContext([scope]), default);
            Console.WriteLine($"token acquired: {scope}");
        }

        Console.WriteLine($"search:  {Settings.SearchEndpoint}");
        Console.WriteLine($"project: {Settings.ProjectEndpoint}");
        Console.WriteLine("Ready.");
    }
}
