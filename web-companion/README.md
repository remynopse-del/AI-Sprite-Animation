# SpriteMotion AI — Android browser companion (prototype)

This is a dependency-free, static browser prototype for phones and desktop browsers.

## Run it
Open `index.html` in a modern browser, or publish this folder with GitHub Pages. It requires no build step, account, API key, server, or model download.

## Install on Android

1. Publish the `web-companion/` folder on an HTTPS static host (GitHub Pages is suitable).
2. Open the published page in Chrome on Android.
3. Use Chrome menu → **Install app** or **Add to Home screen** when offered.
4. Open SpriteMotion from the home screen. The static app shell can load offline after its first successful visit; image files remain local and are not stored by the service worker.

The PWA does not install Unity Editor or add limb rigging. It is the lightweight preview/export shell only.

## Current capabilities
- Load a PNG, WebP, or JPEG locally in the browser.
- Preview simple idle, walk, run, jump, and attack motion presets.
- Adjust frame count (4–24), preview speed, and motion strength.
- Export a transparent horizontal PNG sprite sheet.
- Uses nearest-neighbour rendering for the sprite source; never uploads or overwrites the original image.

## Important limits
This is a whole-image motion prototype, not a full articulated sprite animator. It cannot separate limbs, reveal hidden pixels, create a true back view, or guarantee a seamless loop for arbitrary source images. Whole-image translation is deliberately conservative. Use the Unity package's rig editor for independent limbs, joints, foot planting, and source-pixel-preserving articulated motion.

## Next integration milestones
1. Add a shared rig/pose JSON schema and validate exports against the Unity importer.
2. Add browser rig authoring (manual masks, joints, pivots, baseline) before attempting automated segmentation.
3. Add per-frame pose editing, onion-skin, frame rejection, and metadata manifest.
4. Add optional hosted rendering only after the browser-only flow is reliable. Heavy diffusion inference belongs on a server/desktop GPU, not a low-power phone.
5. Build a native Android wrapper only after the web workflow and API are stable.

## Security and privacy
All image processing in this prototype is client-side. No analytics, remote scripts, external fonts, or upload endpoint are included.
