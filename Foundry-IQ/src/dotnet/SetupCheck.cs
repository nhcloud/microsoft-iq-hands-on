using System.Buffers.Text;
using System.Text.Json;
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
        var token = default(AccessToken);
        foreach (var scope in scopes)
        {
            token = await Settings.Credential.GetTokenAsync(new TokenRequestContext([scope]), default);
            Console.WriteLine($"token acquired: {scope}");
        }

        // The roles in the setup guide must belong to this account
        var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(token.Token.Split('.')[1])).RootElement;
        var name = claims.TryGetProperty("unique_name", out var user) ? user.GetString() : "not a user account";
        Console.WriteLine($"signed in as: {name} (object ID {claims.GetProperty("oid")})");
        Console.WriteLine($"search:  {Settings.SearchEndpoint}");
        Console.WriteLine($"project: {Settings.ProjectEndpoint}");
        Console.WriteLine("Ready.");
    }
}
