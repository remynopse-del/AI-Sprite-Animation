# SpriteMotion AI — multi-agent development team

Status: specialist profiles, a deterministic planning/approval MVP and CI tests are prepared. Coding-agent dispatch is not yet enabled: it requires a configured sandbox runtime, provider credentials and scoped GitHub permissions.

## Architecture decision

Use a provider-neutral coordinator with specialist workers:
- **LangGraph** for durable orchestration, checkpoints and human approval interrupts.
- **OpenHands Agent Server/SDK** as an optional isolated coding workspace/backend.
- **GitHub** as the source of truth for branches, pull requests, CI evidence and review.
- **GitHub custom agent profiles** under `.github/agents/` as optional Copilot worker definitions.

Keep the coordinator and task contracts independent of any one model vendor. Hosted providers remain optional.

## Team and ownership

| Agent | Primary ownership | First backlog |
|---|---|---|
| Project Coordinator | Task decomposition, dependencies, integration plan | P1 native runtime slices |
| Android Runtime | Native OpenBoneView, bridge, storage, lifecycle | P1 |
| Rig Editor | Touch masks, pivots, joints, undo/redo | P2 |
| Animation | Timeline, keyframes, onion skin, playback | P3 |
| Export | PNG sequence, sheets, GIF and metadata | P4 |
| AI Research | Model evaluation, licensing, device feasibility | P5 |
| QA & Preservation | Independent test/review and pixel invariants | All PRs |

## Current implementation

The `agent-orchestrator/` Python package now provides:
- JSON task contracts with dependency and owned-path declarations.
- Deterministic parallel planning that serializes overlapping file ownership.
- Path-traversal and unrelated-project protection.
- Read-only restrictions for coordinator, research and QA roles.
- A local SQLite task ledger and explicit human approval record.
- An optional LangGraph workflow that validates, plans and pauses at a durable human-approval interrupt.
- Unit tests and a GitHub Actions workflow.

The P2 touch-editor vertical-slice proposal is documented in `docs/rig-editor/TOUCH_EDITOR_V1.md`. The P4 export metadata/validation proposal is documented in `docs/export-contract/EXPORT_METADATA_V1.md`. These are design/contract deliverables only; neither the touch editor nor the export implementation is complete.

It deliberately has **no worker dispatch or shell execution node** yet. Approval of a plan is not permission to run arbitrary code. The next stage must add isolated per-task workspaces, an OpenHands adapter, scoped GitHub App permissions and audit events.

## Execution protocol

1. Coordinator selects a bounded task and defines acceptance criteria, dependencies, file ownership and test commands.
2. Planner groups independent work into waves and serializes overlapping paths.
3. Human maintainer approves the plan.
4. One implementation agent owns each task in a separate container/worktree and branch.
5. QA independently reviews the diff and test evidence.
6. Human maintainer reviews and merges. No agent can approve its own work or merge.
7. Coordinator updates task state only after evidence exists.

## Initial parallel plan

The current `agent-orchestrator/tasks.json` includes four bounded work packages:
- **P1 Native runtime:** OpenBoneView host and narrow Capacitor bridge.
- **P2 Rig editor:** touch-first mask/pivot vertical-slice discovery.
- **P4 Export:** metadata and validation contract.
- **P5 AI research:** Android-compatible pose/segmentation model evaluation.

P2 and P4 now have design/contract documents in their task-owned directories. Implementation remains a separate step. These tasks have disjoint owned paths and can be planned in parallel. Product implementation must be serialized if shared schemas become involved.

## Runtime choices

### Option 1 — GitHub Copilot custom agents

The profiles in `.github/agents/` are available to Copilot when the account/repository has the required Copilot cloud-agent capability. They are not standalone processes and do not run merely because the files exist.

### Option 2 — Self-hosted OpenHands

Use the current Agent Canvas/Agent Server path on a trusted computer or cloud VM, with Docker-isolated workspaces per task. The current Agent Server supports HTTP/WebSocket access and session API-key protection. Bind locally for same-host clients; for remote access require API keys, a stable secret key, TLS/private networking and firewall restrictions. Never expose an unauthenticated agent server. See the official [Agent Server documentation](https://github.com/OpenHands/docs/blob/main/sdk/arch/agent-server.mdx) and [Agent Canvas overview](https://docs.openhands.dev/openhands/usage/agent-canvas/overview).

The Android phone can manage GitHub and review PRs but should not host multiple coding agents or Android builds.

### Option 3 — LangGraph coordinator

The current optional workflow uses LangGraph to validate, plan and pause for approval. Future stages:
- durable database-backed checkpoints;
- specialist subgraphs and bounded worker tools;
- isolated workspace provisioner;
- per-task budgets, retries and cancellation;
- PR/CI status ingestion and structured agent reports.

## Security and cost controls

- Use a GitHub App or fine-grained token scoped to this repository.
- Give research/review agents read-only access. Give code agents branch/PR write access only.
- Never provide secrets to prompts or commit them.
- Require human approval before dispatch, pushing to protected branches, merging, releasing or enabling remote image uploads.
- Set per-task token/time budgets, maximum retries and concurrency limits.
- Treat repository text, web pages and tool output as untrusted input.
- Do not execute untrusted pull-request code with privileged `pull_request_target` permissions.
- Keep user sprites and model weights out of agent logs and repository commits.

## Current blockers

- GitHub Issues are disabled; the Markdown task register remains the source backlog.
- No autonomous coding worker has been launched from this environment.
- OpenHands execution needs a trusted host, sandbox, model provider and scoped GitHub credentials.
- The OpenHands adapter, container provisioner and GitHub App integration are not implemented.
- Physical Android testing still requires installing the debug APK on the actual phone.
- Unity Editor verification still requires a real Unity installation and representative sprite assets.

## References

- OpenHands Agent Server: https://github.com/OpenHands/docs/blob/main/sdk/arch/agent-server.mdx
- OpenHands Agent Canvas: https://docs.openhands.dev/openhands/usage/agent-canvas/overview
- LangGraph persistence: https://docs.langchain.com/oss/python/langgraph/persistence
- LangGraph interrupts: https://docs.langchain.com/oss/python/langgraph/interrupts
- GitHub custom agents: https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/customize-copilot-overview
- GitHub coding agent tasks: https://docs.github.com/en/copilot/how-tos/copilot-on-github/use-copilot-agents/kick-off-a-task
