# SpriteMotion AI — open task register

Updated 20 December 2026. This file is the source-of-truth task list while GitHub Issues are disabled in this repository.

## P0 — Android build and delivery

- [x] Complete the GitHub Actions Android debug build with OpenBone 0.4.21 (run 50660080173 passed).
- [x] Confirm artifact `spritemotion-android-debug` exists and can be downloaded (artifact 17378869220; expires 3 January 2027).
- [ ] Install the APK on a physical Android 13 phone and record launch/import/export behavior.
- [ ] Add build badge or concise CI status link after a stable green build.

## P1 — Native runtime proof-of-concept

- [x] Implement a full-screen native OpenBoneView player proof-of-concept and SAF document/ZIP project picker (PR #5; pending build/device validation).
- [ ] Add a bundled, permissively licensed .obone fixture with embedded artwork for deterministic smoke testing.
- [x] Implement a narrow Capacitor bridge: open, play, pause/resume, setInput, fire, close and animation events (PR #5; pending CI).
- [x] Validate document-relative asset paths and keep imported projects in app-private storage; ZIP extraction rejects traversal and enforces archive/entry/file/total-size limits (PR #5; pending tests).
- [ ] Add lifecycle, orientation, offline and memory tests.
- [ ] Compare rigid-part rendering and pivots against reference frames.

## P2 — Manual rig editor

- [ ] Add touch canvas pan/zoom and selection.
- [x] Add touch polygon mask authoring and pivot placement with undo for recent edits (PR #7; pending CI/device validation).
- [ ] Add brush/eraser mask refinement and joint/parent hierarchy editing.
- [x] Export versioned rig-project JSON with source hash, dimensions, polygon masks and pivot (PR #7; persistence/reopen still outstanding).
- [ ] Keep Strict Preservation rigid-part-only by default.

## P3 — Animation authoring

- [ ] Add timeline, frame scrubber and keyframe management.
- [ ] Add onion skin and per-part transform editing.
- [ ] Add stable canvas origin, pivot and loop-seam checks.
- [ ] Add adjustable FPS and preview controls.

## P4 — Export

- [ ] Export transparent PNG frame sequences.
- [x] Export horizontal PNG sprite sheets with source-hashed metadata sidecar (PR #7; pending CI/device validation).
- [x] Add animated GIF export with timing, loop intent, transparency and metadata sidecar (PR #7; pending CI/device validation; GIF palette is lossy).
- [ ] Add vertical sprite-sheet layout and verify PNG/GIF timing and alpha in independent applications.
- [ ] Test alpha, timing, large images and memory limits.

## P5 — Optional AI assistance

- [ ] Research and pin Android-compatible pose and segmentation models.
- [ ] Implement suggestion adapters with confidence scores and manual review.
- [ ] Ensure rejection/undo restores prior state.
- [ ] Keep AI-generated pixels and inferred views in Reconstruction only.
- [ ] Document model provenance, license, checksum, storage, privacy and device performance.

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
