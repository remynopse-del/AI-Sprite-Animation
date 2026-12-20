# SpriteMotion AI — research and integration decision (20 December 2026)

## Executive decision

Keep the existing AI-Sprite-Animation rig as the **pixel-preserving reference path**. Do not replace it with a generative animation model. For the Android/browser direction, evaluate OpenBone as the first external skeletal-editor/runtime candidate and keep the current web companion as the lightweight local preview/export shell until an actual mobile test is completed.

The current browser prototype moves a flattened image as one object. It is not a limb rig and must not be presented as one.

## Research findings

### OpenBone — strongest integration candidate to prototype

The project describes a permissively licensed MIT editor and runtimes, a browser editor, weighted meshes, IK, constraints, onion skin, graph/dopesheet editing, foot locking, loop finding, sprite-sequence attachments, and exports including GIF/APNG/PNG/sprite sheets. Its runtime targets include web, Unity, Java/Android, Flutter, and other engines. The project also publishes a conformance suite intended to keep runtimes frame-consistent.

Official sources:
- https://github.com/UXCentury/open-bone
- https://openbone.io/

Why it matters:
- It addresses the missing browser rig-authoring and runtime layer much more directly than building a skeletal editor from scratch.
- Its Android/JVM and Flutter runtimes offer a potential route to a native Android player later.
- MIT licensing is a useful starting point, but each dependency, bundled example asset, and version must still be checked before redistribution.

Risks / validation still required:
- The public docs do not establish that the editor is comfortable on a narrow phone touchscreen. Treat browser editing on Android as unverified.
- Weighted mesh deformation can alter source pixel geometry; strict pixel identity requires a rigid-part / nearest-neighbour / no-redraw profile and visual conformance tests.
- OpenBone project files are not the same as this Unity package's rig data. A deliberate adapter and round-trip tests are needed.
- Do not vendor the full project or copy its code into this repository until a version is pinned, license/dependency audit completed, and a small proof-of-concept imported and rendered.

### Bone 2D

A browser editor with bones, weighted meshes, IK, timeline and export to Spine 4.3 / GIF / video is described by its project site. Its local-only browser approach is attractive, but the current research does not establish a runtime or integration route as broad as OpenBone's. Keep it as a secondary benchmark, not the first dependency.

Source: https://iamgatz.github.io/Bone-2D/

### SpriteForge

A local browser editor with bone hierarchy, mesh attachments, keyframes, Spine-style export and a standalone player. Its README explicitly describes the mobile/touch editor as not on the roadmap. That makes it a weaker fit for the Android-first authoring requirement, though its project format and WebGL implementation are useful references.

Source: https://github.com/Wilson-Cheng/SpriteForge

### Existing SpriteMotion repositories and forks

- `AI-Sprite-Animation`: primary source-pixel rig, deterministic renderer and Unity output. Keep this authoritative for Strict Preservation.
- `sprite-pose-agent`: pose/keyframe authoring and JSON interchange; keep generated redraws out of Strict Preservation.
- `bitmapflow`: optional interpolation of already approved adjacent frames, not motion generation from one still.
- `sprite-stack-animation`: useful gait / IK / browser rendering reference for slice-authored characters, not a general flattened-sprite converter.
- `comfyui-ipadapter`: optional identity/reference conditioning in a separate Reconstruction mode only.
- Other previously audited forks (Pixelorama, LibreSprite, Krita AI Diffusion, ComfyUI, ProPainter, RIFE, rembg, segmentation/pose tools) remain optional specialist tools, not runtime dependencies. Their branch states and upstream changes need a fresh per-repository audit before code is merged.

## Integration architecture

1. Source file is immutable; record SHA-256, dimensions, alpha, palette and pivot.
2. User-authored part masks and joints remain the source of truth for pixel-preserving rigs.
3. Pose Agent JSON remains a pose interchange format; map into the primary rig and validate joint limits / baseline / foot contacts.
4. OpenBone is a candidate optional authoring/runtime adapter, not the new source of truth.
5. Export both a common frame manifest and the existing Unity AnimationClip path.
6. Reconstruction (hidden views, missing limbs, generative redraw) is opt-in and stored separately from strict output.

## PWA / Android strategy

The browser companion is now being made installable as a Progressive Web App with an offline app shell. PWA installation does not make the existing Unity editor run on Android and does not add articulated limb animation. The PWA's offline cache is only for the static shell; user images are not cached by the service worker.

## Test gates

- Browser static checks and JavaScript syntax: automated in GitHub Actions.
- PWA manifest and service-worker presence: automated in GitHub Actions.
- Android Chrome install/offline test: manual on a real device.
- Unity 6000.6 import, preview, build and visual preservation: manual.
- OpenBone adapter: not started; first create a tiny fixture rig and compare rendered frames before adopting.
- No APK, cloud backend or model weights are part of this milestone.

## Audit of connected user forks (available repositories)

The following connected forks were inspected at their named refs during this pass. This is not a claim that every fork in the account was exhaustively audited.

- `remynopse-del/sprite-pose-agent@main` reports v1.3.1. Its actual `app.js` JSON export writes `schemaVersion: "0.1"`, `animation`, `frameCount`, `fps`, `canvas.width/height`, `baseline`, `pivot`, and indexed `frames` with the 11 named joints. This matches the field contract expected by `PoseAgentJson`; the C# test harness includes a representative export-shaped fixture. The separate `pose-library/walk.json` is a template metadata file, not the complete export.
- `remynopse-del/ProPainter@cloud-gpu-deploy` is a Gradio/Hugging Face-style deployment branch and still documents CUDA/PyTorch model requirements. It is a potential hosted video inpainting/interpolation experiment, not a lightweight Android client-side feature or an articulated sprite rig. Preserve the user's branch and changes; do not replace it with upstream.
- `remynopse-del/Pixelorama@starlink/integration-notes` describes a Godot 4.8-based pixel-art editor with web builds and frame/layer animation. Use it for manual pixel cleanup and sprite-sheet QA, not as a skeletal runtime.
- `remynopse-del/rembg@main` supports CPU/GPU background removal through Python/ONNX Runtime. Treat it as an optional segmentation pre-process; it cannot identify correct limb boundaries or reconstruct hidden pixels.
- `remynopse-del/ECCV2022-RIFE@main` is an optical-flow video frame interpolation model. It can create in-betweens from two frames, but it may distort pixel edges, palette and silhouette; it belongs only in the optional reviewed post-process lane.
- `remynopse-del/ComfyUI@master` and the related IPAdapter/pose workflow are optional reconstruction infrastructure. Keep them out of the default pixel-preserving path.
- `LibreSprite`, `Pixelorama-MCP`, `LibreSprite-MCP`, and other art-editor forks are authoring/cleanup tools. They should not be imported as runtime dependencies without a specific integration need.

## Verified browser milestone

The companion now has a PWA manifest, SVG app icon and service worker that caches only the static app shell. User image files are not written into the service-worker cache. GitHub Actions run 50659377433 passed the PWA manifest checks, page JavaScript syntax check and service-worker syntax check. This is a CI smoke test, not a physical Android installation test.
