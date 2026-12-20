# SpriteMotion AI — repository instructions

Read `AGENTS.md`, `docs/OPEN_TASKS.md`, and the relevant architecture documents before changing code.

## Product invariants
- Strict Preservation is the default: never redraw, recolour, regenerate, or silently deform the source sprite.
- Keep original source bytes immutable; record SHA-256, dimensions, alpha, palette and pivot.
- Strict mode uses approved masks, rigid transforms and nearest-neighbour rendering.
- Generated pixels, hidden-part guesses and unseen views belong only to opt-in Reconstruction, with provenance and explicit approval.
- Local-first by default. Remote inference requires explicit user action and a privacy notice.
- Do not touch Jiggle Physics Workflow or LAW Dungeon.

## Working rules
- Take one bounded task from `docs/OPEN_TASKS.md`; inspect existing interfaces before adding new ones.
- Use a dedicated branch and a focused pull request. Avoid overlapping file ownership with other agents.
- Add tests with the implementation; report commands and actual results.
- Do not claim Unity, emulator, or physical-device tests passed unless they were run.
- Never commit credentials, signing keys, model weights, or user images.
- Do not merge PRs or weaken branch protections. Human approval is required.
- Update the task register and relevant documentation in the same PR.
