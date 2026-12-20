# SpriteMotion AI — integration architecture

Status: integration design committed on the `integration/spritemotion-ai` branch. This is a plan and interface contract, not a claim that the five projects have already been merged into one executable.

## Product rule

**Do not redesign the source sprite. Animate it.**

The source image is immutable. The default path must move the original source pixels through a rig and must not use diffusion, repainting, palette invention, or automatic face/clothing edits. Every output keeps a link to its source asset and records which stages touched it.

Two explicit modes:

- **Strict Preservation (default):** pixel/part rigging, procedural or manually edited poses, deterministic rendering, optional optical-flow in-betweens only after approval. No generative redraw.
- **Reconstruction (opt-in):** infer missing body parts, unseen angles, or occluded pixels. This is a separate, reviewable branch of work. It may invent details and must never overwrite the source or be labelled pixel-exact.

## Repository roles

| Repository | Use in SpriteMotion AI | Do not use it for |
|---|---|---|
| [AI-Sprite-Animation](https://github.com/remynopse-del/AI-Sprite-Animation) | Primary pixel-preserving rig, pose provider interface, frame renderer, Unity AnimationClip export | Claiming a flattened sprite contains hidden pixels or that all views can be recovered exactly |
| [sprite-pose-agent](https://github.com/remynopse-del/sprite-pose-agent) | Browser pose-study UI, canonical pose templates, frame timing, keyframe editing, sheet review | Treating its generative ComfyUI output as strict-preservation output |
| [sprite-stack-animation](https://github.com/remynopse-del/sprite-stack-animation) | Reference implementation for distance-driven gait, planted feet, two-bone IK, browser canvas rendering | Automatic conversion of any arbitrary flat sprite into correctly shaded 3D slices |
| [bitmapflow](https://github.com/remynopse-del/bitmapflow) | Optional post-process to create in-betweens from approved adjacent frames | Generating a new action from one still, reconstructing unseen views, or guaranteeing clean pixel art |
| [comfyui-ipadapter](https://github.com/remynopse-del/comfyui-ipadapter) | Optional reference conditioning inside a separately labelled reconstruction workflow | Identity guarantee or pixel preservation |

## Pipeline

1. **Ingest and protect**
   - Accept PNG first; optionally GIF, WEBP, JPG and sprite sheets.
   - Preserve the original file byte-for-byte; calculate a SHA-256 digest.
   - Record dimensions, alpha presence, palette, bounding box, pivot and baseline.
   - Never write generated frames over the source path.

2. **Character inspection**
   - Show source, transparent checkerboard, nearest-neighbour zoom and palette.
   - Let the user confirm view direction, body type, animation target and whether the sprite is pixel art.
   - Warn when the sprite is too small, occluded, or flattened for reliable part separation.

3. **Rig authoring (primary engine)**
   - Reuse AI-Sprite-Animation's rig data: part masks, joints, pivots, ground line and parent hierarchy.
   - Provide manual mask painting and joint placement; auto-rig is only a starting suggestion.
   - Allow overlapping near/far limbs and custom part masks.
   - Save a reusable rig asset next to, but separate from, the source sprite.

4. **Pose planning**
   - Use sprite-pose-agent templates as editable pose-study data.
   - Convert its normalized joint coordinates to the primary rig's joint coordinate space.
   - Keep baseline, pivot, frame count, FPS, loop flag and action phase metadata.
   - Validate pose reach, joint limits, foot contact and silhouette before rendering.
   - Keep manual keyframes authoritative; generated poses are proposals until approved.

5. **Deterministic rendering**
   - Feed procedural or approved pose data through the existing rig pose-provider interface.
   - Render from original part pixels using nearest-neighbour sampling and source palette constraints.
   - Preserve alpha, stable pivot, common frame bounds and baseline.
   - Export a frame manifest with per-frame pose, timing, source digest and renderer version.

6. **Optional in-betweening**
   - Only run Bitmapflow on an already approved frame sequence.
   - Default to zero in-betweens until the user enables it.
   - Compare every generated in-between against its two keyframes; reject frames with palette drift, alpha halos, silhouette breaks or excessive pixel displacement.
   - Keep original keyframes unchanged and mark interpolated frames in metadata.

7. **Optional view reconstruction**
   - Treat front/back/three-quarter views as a distinct reconstruction task.
   - Use reference conditioning (IPAdapter) only in Reconstruction mode.
   - Ask for an existing front/back reference whenever available; do not claim that a side view uniquely determines the hidden side.
   - Produce a candidate sheet with uncertainty/review flags. The user approves a candidate before it can become a new source view and rig.
   - After approval, rig that view independently. Do not simply mirror asymmetric clothing, hair, weapons or accessories.

8. **Review and export**
   - Preview at native scale and enlarged nearest-neighbour scale.
   - Provide onion-skin, contact sheet, loop playback, baseline/pivot drift checks and frame rejection.
   - Export transparent PNG frames, GIF, horizontal/vertical sprite sheets, JSON metadata and (where supported) Unity AnimationClip.
   - Package exports with a manifest and preserve the untouched source.

## Shared data contract (v1)

Each character asset should have:

- `source`: original filename, SHA-256, width, height, alpha, palette and source view.
- `rig`: schema version, parts/masks, joints, pivots, hierarchy, ground line and facing direction.
- `animation`: action ID, frame count, FPS, loop, keyframes and pose-source label.
- `frames[]`: frame index, relative path, pose data, baseline, pivot, generated/interpolated/approved flags.
- `provenance`: engine/version, model/workflow IDs if any, settings, warnings and approval state.

Pose source labels: `procedural`, `manual`, `pose-agent-template`, `ai-pose-retarget`, `optical-flow`, `reconstruction`. Never merge these labels into a generic "AI generated" field.

## Quality gates

A Strict Preservation export is blocked unless:

- source digest is unchanged;
- every opaque output colour belongs to the source palette (unless the source uses true-colour art and the user explicitly allows it);
- alpha remains binary for pixel art, unless the source itself uses soft alpha;
- no output frame silently drops a part or changes the character's silhouette beyond the declared rig motion;
- all frames share a stable pivot and baseline;
- every interpolated frame is distinguishable from hand-authored keyframes in metadata.

For a flattened single sprite, moving whole-image transforms can create a simple idle/bob, but convincing limb motion needs segmentation and rigging. A back view or hidden body part cannot be recovered as fact from a single front/side image; reconstruction is an estimate.

## Android and deployment

### Browser companion prototype

A dependency-free prototype now lives in `web-companion/`. It loads a sprite locally in a mobile browser, previews simple whole-image idle/walk/run/jump/attack motion, and exports a transparent horizontal PNG sprite sheet. It has no backend, analytics, remote scripts, or model dependency. This is a usability foothold, not articulated animation: it does not segment limbs, create hidden pixels, or replace the Unity rig editor. A GitHub Actions smoke check validates the UI contract and JavaScript syntax; its first run is pending.

The user-facing experience should be browser-first and responsive. The current Sprite Pose Agent prototype can be opened in a modern browser for pose planning, but its local ComfyUI path is documented for Windows. The AI-Sprite-Animation Unity editor package is documented/tested on Windows 11 with Unity 6000.6; it is not an Android app.

Therefore:
- Android phone = upload, pose editing, preview, approve, download and project management through a hosted web front end.
- Heavy rendering/ComfyUI = hosted worker or desktop/cloud machine; do not assume a Samsung A32 can run large diffusion models locally.
- Native Android app/APK is a later milestone, after the web pipeline and server API are stable. No APK is claimed to exist yet.

## Licence and model policy

- Preserve each upstream project's licence and notices when code is reused.
- AI-Sprite-Animation and sprite-stack-animation declare MIT in their upstream repositories.
- Bitmapflow declares MIT for code; bundled example art has separate licences.
- ComfyUI IPAdapter declares GPL-3.0; integrating or distributing its code has GPL obligations. Prefer documenting it as an external ComfyUI dependency rather than copying it into a differently licensed core.
- Check the current licence and model terms for every checkpoint, ControlNet, pose model and training dataset before download or redistribution. Do not commit model weights to Git.


## Supporting tool audit notes

- **Bitmapflow** is a standalone Godot GUI app. Its README describes Windows/Linux executables and a source build requiring Godot 3.2.3+, Rust nightly and OpenCV 4.x. It estimates optical flow and warns that in-betweens often need hand editing. Treat it as an optional manual post-process, not an always-on server worker or Android-native component.
- **Sprite Stack Animation** is a browser canvas renderer for hand-authored PNG slices. Its gait uses distance-driven stepping, planted feet and two-bone IK. It is useful for characters designed as separate strips, but does not recover parts from one flattened sprite.
- **ComfyUI IPAdapter** is an optional custom-node dependency for image-reference conditioning. It is only used in Reconstruction mode; it cannot guarantee exact identity or pixel preservation. Model weights and their terms must be handled separately.

## Implementation milestones

### M0 — Baseline and safety
- Freeze the five forks at recorded commit SHAs.
- Add source digest, immutable input handling and export manifest.
- Run upstream tests/build checks before adapting code.

### M1 — Strict Preservation MVP
- Reuse the primary rig editor and deterministic renderer.
- Validate one side-view humanoid sprite with idle, walk, run, jump, attack and hurt.
- Export PNG frames, GIF and sprite sheet with stable baseline/pivot.

### M2 — Browser pose-study workflow
- [x] Confirm the current Sprite Pose Agent schema 0.1 export format.
- [x] Add `PoseAgentJson.Import` to convert the exported keypoints to the existing OpenPose mapper and `RigPose` data.
- [x] Add a two-frame adapter fixture to the pure-math test harness.
- [x] Add a reproducible Windows test runner and instructions using the repository's `player_front_48.raw` fixture and an auto-generated rig.
- [ ] Run the harness on a machine with .NET 8 and Unity 6000.6.0f1 installed; this session has no .NET compiler or Unity installation.
- [x] Connect schema 0.1 imports to the existing AI Animation window's Import JSON action, alongside its Preview Poses and Build Animation actions.
- [ ] Verify the importer in Unity 6000.6 with a real sprite and visually approve/reject the generated sequence.
- [ ] Add direct browser-to-Unity transfer after a secure service boundary exists.

### M3 — Optional smoothing and expanded rigs
- [x] Document a safe manual Bitmapflow post-process workflow. Its upstream project is a standalone Godot GUI application with Windows/Linux releases, not a documented headless worker or Android library; do not make it a runtime dependency. See [`integration/BITMAPFLOW_MANUAL_WORKFLOW.md`](../blob/integration/spritemotion-ai/integration/BITMAPFLOW_MANUAL_WORKFLOW.md).
- [ ] Implement an automated frame export/import bridge only if a stable CLI or separately supported optical-flow backend is selected.
- [ ] Export approved keyframes as original-resolution PNGs, let the user process them externally, then re-import the candidate sequence for palette/alpha/silhouette QA before approval.
- [ ] Add reusable profiles for non-humanoid characters and custom limb counts.
- [ ] Keep sprite-stack as an optional browser renderer for characters authored as PNG slices; it is not a converter for arbitrary flattened sprites.

### M4 — Reconstruction and multi-view
- [ ] Keep IPAdapter/ComfyUI as an opt-in external dependency; the IPAdapter fork is a custom-node integration and model files must be installed separately.
- [ ] Generate candidate views with explicit uncertainty and manual approval.
- [ ] Rig each approved view separately and test rotations between known views.

### M5 — Android-ready hosted product
- Responsive browser interface, resumable uploads, job queue, storage and downloads.
- Add authentication/quotas and secure per-user asset isolation.
- Evaluate APK only after web workflows are reliable.

## Current audit result

All five expected forks exist under `remynopse-del` and point to the intended upstream repositories. The GitHub compare checks reported the forks' `main` branches identical to upstream `main` at audit time; this integration branch is therefore deliberately isolated from upstream-tracking `main`. The source-level adapter (`PoseAgentJson.cs`) and import routing (`AIPoseImporter.cs`) are implemented in this branch. Sprite Pose Agent schema 0.1 exports now flow through the existing AI Animation window's Import JSON action, are saved as motion-only `AIPoseAsset` data, and use the existing validation, preview and AnimationClip build workflow. The pure-math harness contains adapter fixtures but has not been run in this session; the Unity Editor path still needs real-sprite verification. No upstream source repository has been merged or copied wholesale into the core, and no model weights have been downloaded.
