# OpenHands execution environment setup

This guide prepares an isolated coding-agent runtime. It does not connect the runtime to the task queue automatically.

## Important device note

The Android phone can be used to manage GitHub and review PRs, but it should not host multiple coding agents or Android builds. Run the worker runtime on a trusted cloud VM or computer with Docker/container isolation. Do not expose the runtime directly to the public internet.

## Recommended first deployment

1. Create a small Linux VM or trusted always-on computer.
2. Install Docker with its standard non-root security configuration.
3. Follow the official OpenHands self-hosting and Agent Server documentation:
   - https://github.com/OpenHands/OpenHands
   - https://github.com/OpenHands/docs/blob/main/sdk/arch/agent-server.mdx
4. Start the Agent Server bound to localhost first. The official SDK docs show:
   `python -m openhands.agent_server --host 127.0.0.1 --port 8000`
5. Before allowing any remote client, set a strong session API key and stable secret key in the server environment:
   - `OH_SESSION_API_KEYS_0`
   - `OH_SECRET_KEY`
6. Keep the service behind a private network or TLS reverse proxy and firewall. Never expose an unauthenticated agent server: it can execute commands and access its workspace.
7. Create a separate ephemeral container/worktree for each coding task. Mount only the SpriteMotion AI checkout and only the task-owned directories.
8. Use a GitHub App or fine-grained token scoped to this repository. Prefer read-only for research and QA; grant branch/PR writes only to coding workers.
9. Keep secrets out of agent prompts, source files and logs. Inject provider credentials only into the runtime's secret store.
10. Start with a read-only research task, then a disposable branch task. Verify that a worker cannot access other repositories, user photos, signing keys, or protected branches.

## Provider configuration

OpenHands supports configurable model providers. Select a model/provider compatible with the current OpenHands SDK and the project's budget. Keep provider credentials on the VM; do not put them in GitHub files or ChatGPT messages.

## Dispatch remains intentionally disabled

The current orchestrator only validates plans, records tasks in SQLite and supports explicit human approval. The OpenHands adapter, per-task container provisioner, GitHub App integration and audit-event ingestion are not yet implemented. Do not treat installing OpenHands as automatic authorization to dispatch work.
