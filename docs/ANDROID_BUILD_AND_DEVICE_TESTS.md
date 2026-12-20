# SpriteMotion AI — Android implementation and device workflow

Status: native OpenBone player, touch rig metadata authoring, PNG/GIF export and CI packaging are implemented in draft PR #7. The combined Android emulator smoke test is being added; physical-device verification remains outstanding.

## Decision

Use a shared web/native architecture:

- Capacitor 8 packages the existing dependency-light browser companion as an Android application.
- OpenBone 0.4.21 is integrated as a native playback proof-of-concept through a dedicated Capacitor plugin. It is not yet the authoritative articulated editor or renderer.
- The existing Unity rig and renderer remain the authoritative Strict Preservation implementation until the OpenBone adapter proves pixel-level equivalence.
- Hosted GPU processing is optional and used only for opt-in Intelligent Reconstruction. The Android client should remain useful without a GPU backend or account.

This avoids attempting to run Unity Editor, CUDA/PyTorch, ComfyUI or large diffusion models on the phone.

## Android user experience

1. Home / project list: create project, open local sprite, recent exports.
2. Import: Android photo picker or file picker; accept PNG/WebP/JPEG. Keep source bytes immutable.
3. Sprite inspection: show dimensions, alpha bounds, palette, pivot and source SHA-256.
4. Mode selection:
   - Strict Preservation: manual part masks, joints, pivots, rigid transforms, nearest-neighbour sampling and no generated redraws.
   - Intelligent Reconstruction: suggested segmentation, pose inference, hidden-part completion and alternate-view generation; every inferred result is reviewable and stored separately.
5. Rig workspace: touch-friendly zoom/pan, large handles, undo/redo, part visibility, joint and pivot editing.
6. Timeline: frame scrubber, onion skin, keyframe editing, loop preview, contact/foot-lock review.
7. Export: transparent PNG frames, GIF, horizontal/vertical sprite sheets and metadata JSON. Preserve frame origin and pivot across all frames.
8. Project save: local project bundle with source asset, rig, poses, review decisions and export manifest.

## Preservation contract

- Never modify or replace the imported source.
- Record source hash, width, height, alpha mode, palette and pivot.
- Strict mode uses explicit part masks and rigid transforms by default. Weighted mesh deformation is disabled unless the user opts in and a visual conformance test passes.
- Do not invent hidden pixels in Strict mode. If a limb or surface is hidden, show the limitation and ask for a source view or switch to Reconstruction mode.
- Keep generated frames and masks separate from source data.
- Use nearest-neighbour rendering for pixel art; make filtering a deliberate project setting.
- Keep a stable canvas and skeleton origin so animation frames do not jitter.

See [OPENBONE_ANDROID_INTEGRATION.md](OPENBONE_ANDROID_INTEGRATION.md) for the native player bridge, SAF import, security limits and remaining adapter gates. The APK workflow bundles the JS bridge, adds OpenBone 0.4.21, compiles the native plugin and runs an emulator launch smoke test.

## OpenBone proof-of-concept status

Implemented in draft PR #7:
1. Native Capacitor plugin registers OpenBoneView and opens a full-screen player dialog.
2. Android Storage Access Framework picker imports one .obone/.obonb document or a ZIP containing exactly one document plus relative assets.
3. Imported files are copied into app-private project storage; ZIP extraction enforces path, entry-count, compressed-size and expanded-size limits.
4. Bridge exposes open, setInput, fire, play, pause, resume, close and animation-event callbacks. Audio is disabled by default.
5. Android CI compiles the plugin and runs a launch smoke test on an API 35 emulator.

Still required:
- Load a known licensed fixture and verify actual playback, input, event and asset resolution.
- Test screen rotation, background/foreground lifecycle and offline use.
- Compare rendered frames and pivots against known references.
- Run OpenBone Android/JVM conformance tests.
- Install and test on a physical Android phone.
- Implement the shared rig/pose adapter only after the rendering conformance gate passes.

The native runtime is a player proof-of-concept, not a full phone-friendly articulated rig editor.

## AI assistance on Android

Use on-device inference only for lightweight, supported tasks and only after measuring memory, latency and battery on target devices.

- Pose landmarks: optional MediaPipe Pose Landmarker to suggest joint positions.
- Segmentation: optional interactive/person segmentation to suggest masks.
- User confirms or edits all masks and pivots before Strict mode accepts them.
- Reconstruction: submit only after explicit user action, with clear disclosure of remote processing and a separate output branch.
- Never make cloud connectivity a requirement for manual rigging, editing or export.

Model files must be version-pinned, checksum-verified and separately licensed. Download models on demand; do not bundle large weights into the base app.

## Capacitor setup

The repository now includes package.json and capacitor.config.json.

For local development, use Node.js 22+, Android Studio 2025.2.1 or newer, and Android SDK API 24 or newer. Android Studio installs the appropriate JDK for you; Capacitor 8 supports Android 7+.

    npm install
    npx cap add android
    npx cap sync android
    npx cap open android

In Android Studio, build a debug APK first and install it on the physical device. After changes to web-companion/, run:

    npx cap sync android

A GitHub Actions workflow at .github/workflows/android-apk.yml generates the Android project, bundles the native bridge, builds a debug APK, runs an emulator launch smoke test and uploads the artifact spritemotion-android-debug for 14 days. This allows an Android-only user to retrieve a cloud-built APK from the Actions run without installing Android Studio on the phone. The generated android/ project is intentionally not committed yet; CI regenerates it from the Capacitor configuration so the native project cannot drift silently.

## Get the cloud-built APK from an Android phone

1. Open the repository on GitHub and select **Actions**.
2. Open the latest successful **Build SpriteMotion Android APK** run for PR #7 / the integrated development branch.
3. Wait for the job to complete successfully.
4. In **Artifacts**, download **spritemotion-android-debug**.
5. Extract the ZIP and open app-debug.apk. Android may ask you to allow installs from that browser/file manager; only proceed if the artifact came from this repository's successful workflow run.
6. Install and run the app, then report crashes, import/export issues and screenshots.

This debug build is for testing, not a signed Play Store release. A release build needs a protected signing key and a separate release workflow.

## Physical Android acceptance checklist

- [ ] Installs and launches on Android 13 / Samsung Galaxy A32 class device.
- [ ] Imports a large PNG through Android picker without crashing.
- [ ] Handles transparent PNG and WebP correctly.
- [ ] Undo/redo, zoom and pan work with touch.
- [ ] Screen rotation and app background/restore do not lose edits.
- [ ] Low-memory handling gives a clear message rather than silently corrupting work.
- [ ] Strict mode leaves source pixels unchanged.
- [ ] Rigged animation has stable pivots and no frame-to-frame canvas jitter.
- [ ] GIF and sprite-sheet exports reopen correctly in a second app.
- [ ] Offline manual editing and export work after initial app installation.
- [ ] Reconstruction is clearly marked and never silently overwrites Strict mode.
- [ ] Battery, memory and export time are recorded for representative projects.

## Current limitations

- The current PWA preview still moves a flattened sprite as one image; it is not a limb rig.
- Capacitor configuration is committed; CI generates the Android platform project on each build.
- OpenBone 0.4.21, the native OpenBoneView player and Capacitor bridge compile into the debug APK. The combined PR #7 build includes the touch rig metadata editor and GIF/PNG export; the latest APK artifact is available from its successful Actions run.
- No physical Android test has been run in this environment.
- The Unity editor and C# harness still require a computer with the matching Unity/.NET toolchain.
