# SpriteMotion AI Agent Orchestrator (MVP)

This is the first executable orchestration layer: deterministic task validation, dependency planning, write-scope conflict avoidance, and a local SQLite approval ledger.

**It does not call an LLM, launch OpenHands, execute shell commands, push commits, or merge pull requests.** Worker dispatch stays disabled until a sandboxed runtime, provider credentials, scoped GitHub App permissions and audit logging are configured.

## Install (Python 3.11+)

```bash
python -m venv .venv
. .venv/bin/activate
pip install -e .
```

Optional LangGraph runtime dependency (for the next durable workflow layer):

```bash
pip install -e '.[langgraph]'
```

## Plan the initial parallel work

```bash
spritemotion-agents plan tasks.json
```

Independent tasks are grouped into waves. Dependencies and overlapping path ownership are respected. The initial plan separates Android runtime, rig-editor discovery, export contract and AI model research.

## Record tasks and approvals

```bash
spritemotion-agents enqueue tasks.json
spritemotion-agents list
spritemotion-agents approve P1-native-openbone-host --actor YOUR_GITHUB_HANDLE
```

The queue records human approval only. Approval is not a dispatch command and does not start a coding agent.

## Tests

```bash
python -m unittest discover -s tests -v
```

## Security model

- Coordinator, research and QA roles are read-only.
- A task declares owned paths; parallel tasks with overlapping paths are serialized.
- Path traversal and unrelated project roots are rejected.
- No worker can merge, release, change branch protections or access secrets.
- Human approval is recorded before any future dispatch stage.
- Never commit API keys, user images or model weights.
- Keep each coding agent in a separate ephemeral container/worktree.
- OpenHands Agent Server must be bound to localhost for local-only use, or protected by session API keys, TLS/private networking and a firewall when remote.

## Next integration stage

Connect the queue to a LangGraph state machine with durable checkpoints and approval interrupts, then implement an OpenHands SDK/Agent Server adapter using one isolated workspace per task. Do not enable that adapter until sandbox and GitHub permissions are tested.
