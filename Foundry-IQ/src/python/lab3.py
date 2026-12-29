"""Lab 3 — a Foundry agent that owns its knowledge, called from your code.

Run lab2.py first: it creates the project connection this agent uses.

    python lab3.py create                create the agent (or a new version of it)
    python lab3.py ask                   ask the default question
    python lab3.py ask "your question"   ask your own
"""
import sys

from azure.ai.projects import AIProjectClient

from common import LAB3_AGENT, PROJECT_ENDPOINT, credential
from lab2 import build_agent

DEFAULT_QUESTION = "Why is the Nile visible from space at night?"

project = AIProjectClient(endpoint=PROJECT_ENDPOINT, credential=credential)


def create() -> None:
    agent = project.agents.create_version(agent_name=LAB3_AGENT, definition=build_agent())
    print(f"Agent '{agent.name}' version {agent.version} is in your Foundry project")


def ask(question: str) -> None:
    # The client knows only the agent's name: no tools, no prompt, no retrieval code.
    openai = project.get_openai_client()
    agent = {"agent_reference": {"name": LAB3_AGENT, "type": "agent_reference"}}
    conversation = openai.conversations.create()

    # The second question only makes sense in the context of the first.
    for text in (question, "Summarize that in one sentence, and name the pages you used."):
        response = openai.responses.create(
            conversation=conversation.id, input=text, extra_body=agent
        )
        print(f"\n=== {text}\n{response.output_text}")

        print(f"\n--- What the agent did (status: {response.status})")
        for item in response.output:
            print("*", item.type)
            if item.type == "mcp_call":
                print("    tool:     ", item.name)
                print("    query:    ", item.arguments)
                print("    error:    ", item.error or "none")
                print("    retrieved:", (item.output or "")[:500])


if __name__ == "__main__":
    command = sys.argv[1] if len(sys.argv) > 1 else ""
    if command == "create":
        create()
    elif command == "ask":
        ask(sys.argv[2] if len(sys.argv) > 2 else DEFAULT_QUESTION)
    else:
        sys.exit(__doc__)
