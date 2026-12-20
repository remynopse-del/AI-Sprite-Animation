# Agent instructions — SpriteMotion AI

This repository is a local-first 2D sprite animation project. Read the relevant project docs before changing code:

- `docs/SPRITEMOTION_AI_INTEGRATION.md`
- `docs/ANDROID_BUILD_AND_DEVICE_TESTS.md`
- `docs/OPENBONE_ANDROID_INTEGRATION.md`
- `docs/RESEARCH_AND_INTEGRATION_DECISION.md`
- `integration/POSE_AGENT_IMPORT.md`

## Non-negotiable product contract

1. **Strict Preservation is the default.** Never redraw, recolour, regenerate, or silently alter the imported source sprite.
2. Store the original source bytes immutably and record SHA-256, dimensions, alpha mode, palette and pivot.
3. Strict mode uses explicit user-approved masks, rigid part transforms and nearest-neighbour rendering. Do not introduce mesh deformation without a separate opt-in and visual conformance tests.
4. Hidden pixels and unseen angles cannot be recovered from a flat image. Ask for more source views or clearly mark generated content as Reconstruction.
5. Reconstruction outputs, masks and inferred geometry must remain separate from the original asset and must be reviewable/rejectable.
6. Keep all image processing local by default. Remote processing requires explicit user action and a clear privacy notice.
7. Keep the PWA fallback usable without native plugins, cloud inference or an account.
8. Do not merge or modify unrelated Jiggle Physics Workflow or LAW Dungeon projects.

## Engineering rules

- Inspect existing architecture before creating parallel systems.
- Prefer small, versioned adapters over replacing the Unity importer or existing rig.
- Pin native and model dependencies; check Android min/target SDK, licence and ABI compatibility.
- Validate file names, paths, archive entries and image dimensions. Never expose arbitrary filesystem access to JavaScript.
- Use app-private storage for imported projects.
- Add automated tests for every parser, transformation, export and lifecycle change.
- Test on emulator and physical Android device where possible; state clearly which was actually tested.
- Do not mark a task complete based only on compilation if runtime behavior is part of acceptance.
- Do not commit secrets, signing keys, model weights or user images.
- Do not merge the draft PR until the documented release gates pass.

## Required task workflow

For each task:
1. Read the linked docs and inspect current implementation.
2. Create a dedicated branch and focused PR.
3. State assumptions and any source-data limitations.
4. Implement tests before or alongside code.
5. Run relevant browser, Unity, Android and OpenBone checks.
6. Report exact commands, CI run URLs, test results, and untested device checks.
7. Update `docs/OPEN_TASKS.md` and related documentation.
8. Keep changes isolated; do not rewrite unrelated files.

## Priority order

P0: produce a reproducible Android APK build and artifact.
P1: native OpenBoneView proof-of-concept and safe Capacitor bridge.
P2: manual masks/parts, pivots, joints, undo/redo.
P3: timeline, onion skin and keyframes.
P4: PNG/GIF/sprite-sheet exports with pivot metadata.
P5: optional segmentation/pose suggestion adapters with human approval.
P6: physical Android, Unity and cross-format conformance testing.
