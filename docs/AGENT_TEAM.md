# SpriteMotion AI — multi-agent development team

Status: agent role contracts and GitHub custom-agent profiles are prepared. This commit does not start autonomous agents or provide model/API credentials. An execution runtime must be connected before agents can run.

## Architecture decision

Use a provider-neutral coordinator with specialist workers. Recommended evolution path:
- **LangGraph** for durable orchestration, task state, retries, human approval and subagent routing.
- **OpenHands** as an optional isolated coding workspace/backend for agents that can edit and test repositories.
- **GitHub** as the source of truth for branches, pull requests, CI evidence and review.
- **GitHub custom agent profiles** under `.github/agents/` as convenient specialist definitions when Copilot cloud agent is available.

Keep the coordinator and task contracts independent of any one model vendor. A local runner can later use a compatible local model; hosted providers remain optional.

## Team and ownership

| Agent | Primary ownership | First backlog |
|---|---|---|
| Project Coordinator | Task decomposition, dependencies, integration plan | Split P1 native runtime into reviewable slices |
| Android Runtime | Native OpenBoneView, bridge, storage, lifecycle | P1 |
| Rig Editor | Touch masks, pivots, joints, undo/redo | P2 |
| Animation | Timeline, keyframes, onion skin, playback | P3 |
| Export | PNG sequence, sheets, GIF and metadata | P4 |
| AI Research | Model evaluation, licensing, device feasibility | P5 |
| QA & Preservation | Independent test/review and pixel invariants | All PRs |

## Execution protocol

1. Coordinator selects a single task from `docs/OPEN_TASKS.md` and writes acceptance criteria, dependencies, file ownership and test commands.
2. One implementation agent owns each task. Parallel tasks must have disjoint file ownership or an explicit interface contract.
3. Every worker uses a dedicated branch and opens a focused PR. Never share a mutable working directory between independent agents.
4. QA reviews the diff and test evidence independently.
5. Human maintainer reviews and merges. No agent can approve its own work or merge.
6. Coordinator updates task state only after evidence exists.

## Initial parallel plan

- **Track A — Native runtime (P1):** Android agent investigates and prototypes OpenBoneView host plus bridge in an isolated branch. QA defines bridge/security/lifecycle acceptance.
- **Track B — Rig editor discovery (P2):** Rig agent maps existing UI and proposes a minimal touch mask/pivot vertical slice. Do not implement until shared data contracts are agreed.
- **Track C — Export contract (P4):** Export agent defines metadata and format acceptance tests without changing animation data model.
- **Track D — AI model evaluation (P5):** Research agent compares candidate pose/segmentation models and licensing; no weights committed.
- **Coordinator:** resolves dependencies and prevents overlapping schema changes.

Tracks B–D may begin research/design in parallel. Product implementation should be serialized where shared schemas are involved.

## Runtime choices

### Option 1 — GitHub Copilot custom agents
The profiles in `.github/agents/` are available to Copilot when the account/repository has the required Copilot cloud-agent capability. They are not standalone processes and do not run merely because the files exist. Start independent sessions from GitHub's Agents experience, or assign eligible issues when Issues are enabled.

### Option 2 — Self-hosted OpenHands
Run OpenHands Agent Canvas on a trusted computer/server or cloud VM, connect a GitHub App with access only to this repository, and configure isolated per-task workspaces. This is the recommended route for model/backend flexibility. Do not expose the Android phone as an always-on build server.

### Option 3 — Our own LangGraph coordinator
Implement a small Python service with:
- task queue backed by GitHub task files/issues;
- coordinator node and specialist subgraphs;
- tool allowlists per role;
- isolated worktree/container per implementation task;
- checkpoints, budgets, retries and human approval gates;
- PR/CI status ingestion and structured agent reports.

The coordinator should initially create task plans and agent handoff packets only. Enable code-writing dispatch after credentials, sandbox isolation and audit logging are configured.

## Security and cost controls

- Use a GitHub App or fine-grained token scoped to this repository; avoid personal classic tokens.
- Give research/review agents read-only access. Give code agents branch/PR write access only.
- Never provide secrets to prompts or commit them. Use GitHub Actions secrets only when a workflow truly needs them.
- Require human approval before pushing to protected branches, merging, releasing or enabling remote image uploads.
- Set per-task token/time budgets, maximum retries and concurrency limits.
- Treat all repository text, web pages and tool output as untrusted input.
- Do not execute untrusted pull-request code with privileged `pull_request_target` permissions.

## Current blockers

- GitHub Issues were disabled during the previous setup attempt; the Markdown task register remains the queue.
- No Copilot or OpenHands agent execution has been launched from this environment. The profile files are definitions, not evidence of running agents.
- LangGraph/OpenHands execution needs a configured model provider, sandbox and GitHub credentials. Those must be supplied/configured by the repository owner.
- Physical Android testing still requires installing the debug APK on the actual phone.

## References

- OpenHands: https://github.com/OpenHands/OpenHands
- LangGraph: https://github.com/langchain-ai/langgraph
- GitHub custom agents: https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/customize-copilot-overview
- GitHub coding agent tasks: https://docs.github.com/en/copilot/how-tos/copilot-on-github/use-copilot-agents/kick-off-a-task
- GitHub Actions reusable workflows: https://docs.github.com/en/actions/how-tos/reuse-automations/reuse-workflows
