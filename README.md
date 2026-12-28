# Microsoft IQ — Hands-On Workshops

Community workshop materials for the Microsoft IQ platform: slides, lab guides and starter code you can run against your own Azure subscription.

> Not affiliated with or endorsed by Microsoft. These are community materials built from the public Microsoft Learn documentation and the [microsoft/iq-series](https://github.com/microsoft/iq-series) cookbooks.

---

## Workshops

| Workshop | Length | Labs | Status |
|----------|--------|------|--------|
| [**Foundry IQ**](Foundry-IQ/) — Agent First: grounding Foundry agents with Foundry IQ | 2 hours | 3 | Ready |
| Web IQ | — | — | Planned |
| Work IQ | — | — | Planned |
| Fabric IQ | — | — | Planned |

---

## Foundry IQ — Agent First

**A hands-on workshop on grounding Microsoft Foundry agents with Foundry IQ.**

You build a knowledge base over your own documents, publish it as an MCP endpoint, and put two different kinds of agent in front of it — then compare who should own the retrieval loop.

| | |
|---|---|
| **Run of show** | [Foundry-IQ/README.md](Foundry-IQ/README.md) |
| **Pre-work** (send to attendees ahead of time) | [Foundry-IQ/labs/00-setup.md](Foundry-IQ/labs/00-setup.md) |
| **Lab 1** — index → knowledge source → knowledge base | [Foundry-IQ/labs/lab-1-knowledge-base.md](Foundry-IQ/labs/lab-1-knowledge-base.md) |
| **Lab 2** — publish over MCP, agent calls it as a tool | [Foundry-IQ/labs/lab-2-agent-mcp-tool.md](Foundry-IQ/labs/lab-2-agent-mcp-tool.md) |
| **Lab 3** — a Foundry agent that owns its knowledge | [Foundry-IQ/labs/lab-3-foundry-agent.md](Foundry-IQ/labs/lab-3-foundry-agent.md) |
| **Slides** | [Foundry-IQ/slides/](Foundry-IQ/slides/) |
| **Starter code** | [Foundry-IQ/src/](Foundry-IQ/src/) — Python and C# |

---

## What you need

- An Azure subscription you can create resources in — and assign roles in.
- A laptop with Python 3.10+ or .NET 8+.
- About 40 minutes of setup **before** the session. Full instructions in the pre-work above.

All code uses `DefaultAzureCredential`. No API keys appear anywhere in this repo, and none should.

---

## Repository layout

```
microsoft-iq-hands-on/
├── README.md               ← you are here
└── Foundry-IQ/
    ├── README.md           ← run of show and facilitator notes
    ├── labs/               ← the lab guides attendees follow
    ├── slides/             ← the deck
    └── src/
        ├── python/         ← Python starter: .env.example, requirements
        └── dotnet/         ← C# starter: .env.example, project notes
```

Each workshop folder follows the same shape. When Web IQ, Work IQ and Fabric IQ land, they'll look identical.

---

## Source material

The labs are built on the Microsoft IQ series cookbooks. Clone them alongside this repo — they are the source of truth for API shapes, which move while these SDKs are in preview:

```bash
git clone https://github.com/microsoft/iq-series.git
```

| Cookbook | Used by |
|----------|---------|
| `Foundry-IQ/1-Foundry-IQ-Unlocking-Knowledge-for-Agents` | Lab 1, Lab 3 |
| `Foundry-IQ/2-Foundry-IQ-Building-the-Data-Pipeline-with-Knowledge-Sources` | Lab 1 stretch |
| `Foundry-IQ/3-Foundry-IQ-Querying-the-Multi-Source-AI-Knowledge-Bases` | Lab 2 |

Also useful: [Get started with Foundry IQ](https://learn.microsoft.com/en-us/training/modules/get-started-foundry-iq/) on Microsoft Learn.

---

## Running this workshop yourself

The materials are written to be delivered by someone other than me. The run of show has timings, checkpoints and the three failure modes that eat the most time. If you run it, two asks:

1. Send the pre-work a week out. Setup during the session is what kills the schedule.
2. Dry-run the C# path if you expect .NET attendees — the cookbooks are Python, and the C# in the labs mirrors them rather than being transcribed from a verified sample.

---

## Delivered

| Date | Event | Tag |
|------|-------|-----|
| _TBD_ | _TBD_ | `foundry-iq-yyyy-mm-location` |

Tagging a release per delivery means attendees can get the files exactly as they were on the day.

---

## Author

**Udaiappa Ramachandran (Udai)** — CTO/CSO, Akumina · Microsoft MVP (AI)
[udai.io](https://udai.io) · [linkedin.com/in/udair](https://linkedin.com/in/udair) · [meetup.com/nashuaug](https://meetup.com/nashuaug) · [youtube.com/@nhcloud](https://youtube.com/@nhcloud)
