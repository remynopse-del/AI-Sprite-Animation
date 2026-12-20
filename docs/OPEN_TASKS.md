# SpriteMotion AI — open task register

Updated 20 December 2026. This file is the source-of-truth task list while GitHub Issues are disabled.

## P0 — Android build and delivery

- [x] Complete the GitHub Actions Android debug build with OpenBone 0.4.21 (run 50660080173 passed).
- [x] Confirm artifact `spritemotion-android-debug` exists and can be downloaded (artifact 17378869220; expires 3 January 2027).
- [ ] Install the APK on a physical Android 13 phone and record launch/import/export behavior.
- [ ] Add build badge or concise CI status link after a stable green build.

## P1 — Native runtime proof-of-concept

- [ ] Host OpenBoneView in a native Android screen.
- [ ] Load a bundled, permissively licensed sample .obone document.
- [ ] Implement a narrow Capacitor bridge: load, play, pause, setInput, fire, release and events.
- [ ] Validate all asset paths and keep projects in app-private storage.
- [ ] Add lifecycle, orientation, offline and memory tests.
- [ ] Compare rigid-part rendering and pivots against reference frames.

## P2 — Manual rig editor

- [x] Define touch-first editor vertical slice, preservation invariants and acceptance tests in [TOUCH_EDITOR_V1.md](rig-editor/TOUCH_EDITOR_V1.md).
- [ ] Implement touch canvas pan/zoom and selection.
- [ ] Add brush/eraser and polygon mask authoring for body parts.
- [ ] Add joint and pivot handles with undo/redo.
- [ ] Save/reopen a versioned project and preserve original source hash.
- [ ] Keep Strict Preservation rigid-part-only by default.

## P3 — Animation authoring

- [ ] Add timeline, frame scrubber and keyframe management.
- [ ] Add onion skin and per-part transform editing.
- [ ] Add stable canvas origin, pivot and loop-seam checks.
- [ ] Add adjustable FPS and preview controls.

## P4 — Export

- [x] Define v1 metadata shape, preservation rules and decode-based validation matrix in [EXPORT_METADATA_V1.md](export-contract/EXPORT_METADATA_V1.md).
- [ ] Export transparent PNG frame sequences.
- [ ] Export horizontal/vertical sprite sheets.
- [ ] Export animated GIF with timing and loop controls.
- [ ] Implement versioned metadata JSON including frame dimensions, pivot, FPS and source hash.
- [ ] Test alpha, timing, large images and memory limits.

## P5 — Optional AI assistance

- [x] Prepare an initial Android pose/segmentation candidate shortlist and device evaluation protocol in [MODEL_EVALUATION.md](ai-model-evaluation/MODEL_EVALUATION.md).
- [ ] Pin exact Android-compatible pose and segmentation model versions after license and checksum verification.
- [ ] Implement suggestion adapters with confidence scores and manual review.
- [ ] Ensure rejection/undo restores prior state.
- [ ] Keep AI-generated pixels and inferred views in Reconstruction only.
- [ ] Complete model provenance, license, checksum, storage, privacy and device-performance measurements.

## P6 — Release gates

- [ ] Run browser/PWA tests.
- [ ] Run .NET pose-import harness against a real Unity installation.
- [ ] Verify Unity Editor import, preview and AnimationClip generation with real sprites.
- [ ] Run OpenBone JVM and Android conformance tests.
- [ ] Test on a physical Android phone, including offline use and low-memory behavior.
- [ ] Verify exported GIF/sprite sheets in independent applications.
- [ ] Keep PR draft until all gates are evidenced.

## Agent handoff

Read `AGENTS.md` before taking a task. Work one priority slice per branch/PR. Never claim device, Unity or runtime tests passed unless the run/report is available.

GitHub Issues are currently disabled for this repository, and the GitHub connector rejected the `copilot` assignee. No coding-agent assignment was therefore created. This backlog is kept in-repository until repository Issues/Copilot coding-agent access is enabled.
