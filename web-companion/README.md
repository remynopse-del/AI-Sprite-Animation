# SpriteMotion AI — Android browser companion (prototype)

This is a static browser prototype for phones and desktop browsers. The Capacitor bridge is bundled at build time; the browser runtime remains local-first and does not require a backend.

## Publish to GitHub Pages
1. In the repository, open **Settings → Pages**.
2. Set the build/deployment source to **GitHub Actions**.
3. Open **Actions → Deploy SpriteMotion PWA to GitHub Pages**.
4. Choose **Run workflow** and select the `integration/spritemotion-ai` branch.
5. When deployment succeeds, open the page URL shown in the workflow summary.

The deployment workflow is manual so experimental changes are not published automatically.

## Install on Android
1. Open the published page in Chrome on Android.
2. Use Chrome menu → **Install app** or **Add to Home screen** when offered.
3. Open SpriteMotion from the home screen. The static app shell can load offline after its first successful visit; image files remain local and are not stored by the service worker.

The native Android OpenBone bridge accepts documents already stored under the app-private `files/projects/` directory. The picker copies a selected `.obone`/`.obonb` document or extracts a ZIP project there. A ZIP must contain exactly one `.obone`/`.obonb` document plus any relative texture, sound and font files. Extraction rejects path traversal and enforces archive, entry, per-file and total-size limits. The bridge validates paths, limits file sizes, disables audio by default and exposes only playback/input/trigger controls. The PWA does not install Unity Editor or add limb rigging. It is the lightweight preview/export shell only. A Capacitor Android debug APK can be built by the repository's **Build SpriteMotion Android APK** GitHub Actions workflow; see `docs/ANDROID_BUILD_AND_DEVICE_TESTS.md` for phone download and installation steps.

## Current capabilities
- Load a PNG, WebP, or JPEG locally in the browser.
- Preview simple idle, walk, run, jump, and attack motion presets.
- Adjust frame count (4–24), preview speed, and motion strength.
- Export a transparent horizontal PNG sprite sheet.
- Export animated GIFs with frame timing, loop intent, transparency and a metadata sidecar.
- Manually author polygon part masks and a source-coordinate pivot using touch or mouse.
- Undo recent rig edits and export a versioned Strict Preservation rig-project JSON sidecar with source SHA-256.
- In the Android app, select an `.obone`/`.obonb` file or ZIP project and open it in the native OpenBone player.
- Uses nearest-neighbour rendering for the sprite source; never uploads or overwrites the original image.

## Important limits
GIF exports use a shared palette capped at 255 opaque colours plus a transparent index, so colour quantization can alter source colours; PNG is the lossless-colour option. GIF export is limited to 4 million total frame pixels to protect Android memory. The mask editor stores polygon/pivot metadata only; it does not yet cut parts into independent layers, define joint hierarchies or render articulated limb animation. GIF exports use a global palette capped at 255 opaque colours plus transparency, so colour quantization can alter colours; PNG is the lossless-colour option. GIF export is limited to 4 million total frame pixels for Android memory. This is a whole-image motion prototype, not a full articulated sprite animator. It cannot separate limbs, reveal hidden pixels, create a true back view, or guarantee a seamless loop for arbitrary source images. Whole-image translation is deliberately conservative. Use the Unity package's rig editor for independent limbs, joints, foot planting, and source-pixel-preserving articulated motion.

## Next integration milestones
1. Add a shared rig/pose JSON schema and validate exports against the Unity importer.
2. Add browser rig authoring (manual masks, joints, pivots, baseline) before attempting automated segmentation.
3. Add per-frame pose editing, onion-skin, frame rejection, and metadata manifest.
4. Add optional hosted rendering only after the browser-only flow is reliable. Heavy diffusion inference belongs on a server/desktop GPU, not a low-power phone.
5. Capacitor 8 Android packaging is now configured; a GitHub Actions workflow builds a debug APK for device testing. OpenBone remains a separately gated native runtime integration.

## Security and privacy
All image processing in this prototype is client-side. No analytics, remote scripts, external fonts, or upload endpoint are included. The service worker caches only the static app shell, not user-selected images.


Android CI note: the debug APK workflow uses setup-android v4 and explicitly installs platform-tools, Android API 36 and Build Tools 36.0.0. It publishes the APK as a GitHub Actions artifact. See the Android build guide for installation steps.


The Android CI build now resolves and compiles the OpenBone 0.4.21 Android runtime dependency as part of the debug APK build. This is dependency/build integration only; the native preview bridge and touch rig authoring UI remain future milestones.
