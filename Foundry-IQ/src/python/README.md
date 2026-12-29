# Python samples

```bash
python -m venv .venv
source .venv/bin/activate          # Windows: .venv\Scripts\activate
pip install -r requirements.txt

cp .env.example .env               # then fill it in
az login
python setup_check.py              # creates nothing
```

| Command | What it does |
|---------|--------------|
| `python lab1.py ["question"]` | Index → knowledge source → knowledge base → cited answer |
| `python lab2.py effort` | Compare minimal, low and medium reasoning effort |
| `python lab2.py` | Publish over MCP, let an agent decide when to call it |
| `python lab3.py create` | Create the Foundry agent (or a new version of it) |
| `python lab3.py ask ["question"]` | Call the agent and read what it did |
| `python cleanup.py` | Delete everything the labs created |

Run them in order, with the guides in [`../../labs/`](../../labs/). The C# version in
[`../dotnet/`](../dotnet/) does the same things under the same names.

Simplified from the [microsoft/iq-series](https://github.com/microsoft/iq-series) cookbooks.

**Never commit `.env`.** It is gitignored at the repo root; keep it that way.
