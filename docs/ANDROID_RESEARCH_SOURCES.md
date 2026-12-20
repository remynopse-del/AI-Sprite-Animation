# Android platform research sources

Research reviewed 20 December 2026.

## App packaging

- Capacitor PWA / native architecture: https://capacitorjs.com/docs/v8/web/progressive-web-apps
- Android PWA installation guidance: https://support.google.com/chrome/answer/9658361
- Chromium Android WebAPK and Trusted Web Activity architecture: https://chromium.googlesource.com/chromium/src/+/main/components/webapps/docs/android_architecture.md

Decision: use Capacitor for a distributable Android app, while retaining the PWA as the low-friction web version. Chrome PWA installation remains a useful interim delivery method, not the final native packaging strategy.

## Articulated animation

- OpenBone project: https://github.com/UXCentury/open-bone
- OpenBone overview and MIT licensing: https://openbone.io/
- OpenBone Android/JVM runtime: https://openbone.io/runtimes/java/
- OpenBone install/version guidance: https://openbone.io/getting-started/install/
- OpenBone export formats and Android WebView packs: https://openbone.io/reference/engine-exports/

Decision: evaluate the Android runtime at version 0.4.21. The Android runtime is not the same thing as the editor; phone-friendly authoring still needs a touch-optimized UI and a deliberate integration.

## On-device vision

- MediaPipe Android Pose Landmarker sample: https://github.com/google-ai-edge/mediapipe-samples/tree/main/examples/pose_landmarker/android
- MediaPipe Android interactive segmentation sample: https://github.com/google-ai-edge/mediapipe-samples/tree/main/examples/interactive_segmentation/android
- MediaPipe Image Segmenter: https://developers.google.com/edge/mediapipe/solutions/vision/image_segmenter
- MediaPipe Tasks platform support: https://developers.google.com/edge/mediapipe/solutions

Decision: use these as optional suggestion engines for joint and mask proposals. Human pose detection does not directly produce a correct 2D sprite rig, and person segmentation does not reliably separate overlapping limbs. User correction remains mandatory.

## Device compatibility

The published MediaPipe Android examples document Android 9+ and current SDK/JDK build requirements. These are sample-app prerequisites, not a blanket compatibility guarantee for every SpriteMotion dependency. Test on the user's actual Android 13 device before setting final minimum SDK and performance targets.
