# Agent First — Workshop Run of Show

**Agent First: A Hands-On Workshop on Grounding Foundry Agents with Foundry IQ**
Two hours · in person · 3 labs

---

## Shape of the session

The deck is delivered in three teaching blocks. Each block sets up the lab that follows it, then you stop talking and they build. Nothing is taught more than ~10 minutes before it gets used.

| # | Segment | Time | Running |
|---|---------|------|---------|
| 1 | Welcome, setup check, what we're building | 10 min | 0:00 – 0:10 |
| 2 | **Slides — Block A:** knowledge, sources, how a knowledge base works | 10 min | 0:10 – 0:20 |
| 3 | **Lab 1** — index → knowledge source → knowledge base → first cited answer | 25 min | 0:20 – 0:45 |
| 4 | **Slides — Block B:** hybrid search, reasoning effort, three ways to wire a KB into an agent | 8 min | 0:45 – 0:53 |
| 5 | **Lab 2** — publish the KB over MCP, let your own agent call it | 22 min | 0:53 – 1:15 |
| 6 | **Slides — Block C:** Foundry Agent Service, output items, who owns the loop | 8 min | 1:15 – 1:23 |
| 7 | **Lab 3** — a Foundry agent that owns its knowledge, called from your code | 22 min | 1:23 – 1:45 |
| 8 | **Conclusion** — the two paths compared, governance, cleanup, Q&A | 15 min | 1:45 – 2:00 |

Setup is pre-work, not lab time. Attendees arrive with the prerequisites in `00-setup.md` already done; segment 1 is a check, not an install.

---

## Deck mapping

`FoundryIQ-Workshop.pptx` — 21 slides, already ordered to this run of show.

| Slides | Segment | What's on them |
|--------|---------|----------------|
| 1–4 | **1. Open** | Title · Foundry IQ section opener · What we'll build in two hours · Before we start: what you need |
| 5–9 | **2. Block A** | Making knowledge agent-ready · Inside a knowledge base · Getting knowledge in · Knowledge sources: indexed or remote · Lab 1 brief |
| 10 | **3. Lab 1** | **LAB 1** divider — 25 min · INDEX · SOURCE · BASE · ASK |
| 11–13 | **4. Block B** | Quality knobs: hybrid search + effort · Using Foundry IQ inside agents · Lab 2 brief |
| 14 | **5. Lab 2** | **LAB 2** divider — 22 min · EFFORT · MCP · TOOL · RUN |
| 15–16 | **6. Block C** | Inside a Foundry agent run · Lab 3 brief |
| 17 | **7. Lab 3** | **LAB 3** divider — 22 min · AGENT · CALL · RUN · ITEMS |
| 18–21 | **8. Conclusion** | Two ways to ground your agent · Governance you get for free · References · Q & A |

The three divider slides carry each lab's objective, time box and "done when" line. Put them up and leave them up — they're the room's clock and its instruction sheet while you walk the tables.

---

## Facilitator notes

**Keep the time boxes.** Each lab has a *Minimum path* section — that's what everyone must finish. The *Stretch* section absorbs the fast people so you aren't pacing to the quickest table.

**Pair up where you can.** Mixed Python/.NET tables work fine. Every lab is a runnable sample in both languages, with the same steps and the same resource names.

**Dry-run both languages before the session.** Run every lab and the cleanup in Python and in C# against the subscription you'll demo from. Package versions are pinned, but the services behind them are in preview and can change.

**Watch for these three stalls** (they account for most lost time):
1. Missing RBAC role assignments — setup step 5 has all eight, with a command to check them. They can take up to ten minutes to take effect. `Ready.` from the setup check doesn't cover roles.
2. The Foundry project's managed identity missing **Search Index Data Reader** on the search service. Lab 1 works, then the agents in Labs 2 and 3 fail with a vague tool error.
3. Region mismatch — the search service must be in a region that supports agentic retrieval.

**Call the checkpoints out loud.** Every lab has numbered checkpoints. Ask for thumbs at each one before moving on; it's faster than discovering at minute 20 that a third of the room is stuck at step 2.

**Cleanup matters.** The last five minutes of segment 8 are for running the teardown in each lab file. Attendees leaving resources running is the thing they'll email you about later.

---

## Files

```
Foundry-IQ/
├── README.md                              ← you are here
├── labs/
│   ├── 00-setup.md                        ← pre-work
│   ├── lab-1-knowledge-base.md
│   ├── lab-2-agent-mcp-tool.md
│   └── lab-3-foundry-agent.md
├── slides/
│   └── FoundryIQ-Workshop.pptx
└── src/
    ├── python/                            ← lab1.py, lab2.py, lab3.py, cleanup.py
    └── dotnet/                            ← the same labs as one C# console app
```

| File | What it is | Who gets it |
|------|-----------|-------------|
| [`README.md`](README.md) | This file — run of show, deck mapping, facilitator notes | You |
| [`labs/00-setup.md`](labs/00-setup.md) | Pre-work: subscription, resources, roles, local env | Attendees, a week out |
| [`labs/lab-1-knowledge-base.md`](labs/lab-1-knowledge-base.md) | Lab 1 — build the knowledge base, get a cited answer | Attendees, on the day |
| [`labs/lab-2-agent-mcp-tool.md`](labs/lab-2-agent-mcp-tool.md) | Lab 2 — publish over MCP, agent calls it as a tool | Attendees, on the day |
| [`labs/lab-3-foundry-agent.md`](labs/lab-3-foundry-agent.md) | Lab 3 — Foundry agent, called from code, read the run | Attendees, on the day |
| [`slides/FoundryIQ-Workshop.pptx`](slides/FoundryIQ-Workshop.pptx) | The deck, ordered to the run of show above | You |
| [`src/`](src/) | Runnable samples for all three labs, Python and C# | Attendees, with the pre-work |

Source material: the three Foundry IQ cookbooks at [github.com/microsoft/iq-series](https://github.com/microsoft/iq-series). The samples in [`src/`](src/) are simplified from them and ported to C#, so attendees don't need to clone the cookbooks. They're worth reading afterwards for blob and web sources.
