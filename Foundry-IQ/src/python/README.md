# Python starter

```bash
python -m venv .venv
source .venv/bin/activate          # Windows: .venv\Scripts\activate

pip install azure-search-documents --pre
pip install -r requirements.txt

cp .env.example .env               # then fill it in
az login
```

Verify your setup with the script in [`../../labs/00-setup.md`](../../labs/00-setup.md) before the session.

The lab code itself lives in the Microsoft cookbook notebooks — clone
[microsoft/iq-series](https://github.com/microsoft/iq-series) and run the cells while following
the lab guides in [`../../labs/`](../../labs/).

**Never commit `.env`.** It is gitignored at the repo root; keep it that way.
