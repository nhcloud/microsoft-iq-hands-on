# C# starter

```bash
dotnet new console -n FoundryIqLab
cd FoundryIqLab

dotnet add package Azure.Search.Documents --prerelease
dotnet add package Azure.AI.Projects --prerelease
dotnet add package Azure.Identity
dotnet add package DotNetEnv          # so the same .env file works

cp ../.env.example .env               # then fill it in
az login
```

Verify your setup with the C# snippet in [`../../labs/00-setup.md`](../../labs/00-setup.md) before the session.

## A caveat worth reading

The Microsoft cookbooks are Python. The C# in the lab guides mirrors the same objects and the
same call sequence in .NET naming conventions — it is the shape you are aiming for, not a
transcript of a verified sample. Both SDKs are in preview and the .NET surface can lag or differ.

Let IntelliSense correct the details. The structure holds; the names may not.

If you get a working C# path end to end, a PR adding it here would help the next person.

**Never commit `.env`.**
