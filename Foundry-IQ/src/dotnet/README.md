# C# samples

One console app, one file per lab. Needs the .NET 10 SDK.

```bash
cp .env.example .env               # then fill it in
az login
dotnet run -- setup                # creates nothing
```

| Command | What it does |
|---------|--------------|
| `dotnet run -- lab1 ["question"]` | Index → knowledge source → knowledge base → cited answer |
| `dotnet run -- lab2 effort` | Compare minimal, low and medium reasoning effort |
| `dotnet run -- lab2` | Publish over MCP, let an agent decide when to call it |
| `dotnet run -- lab3 create` | Create the Foundry agent (or a new version of it) |
| `dotnet run -- lab3 ask ["question"]` | Call the agent and read what it did |
| `dotnet run -- cleanup` | Delete everything the labs created |

Run them from this folder, in order, with the guides in [`../../labs/`](../../labs/). The Python
version in [`../python/`](../python/) does the same things under the same names.

Ported from the Python [microsoft/iq-series](https://github.com/microsoft/iq-series) cookbooks.

**Never commit `.env`.** It is gitignored at the repo root; keep it that way.
