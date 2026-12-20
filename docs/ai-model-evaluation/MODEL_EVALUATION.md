# Android pose and segmentation model evaluation

Status: research shortlist and evaluation protocol. This is not a production model selection, and no model weights are vendored or downloaded by this change.

## Product constraints

- Android-first, with the current target including Android 13 devices.
- Prefer local inference so source photos/sprites do not need to leave the device.
- Strict Preservation remains the default. A model may suggest landmarks or masks, but it must never edit source pixels or commit an accepted rig change without explicit user confirmation.
- AI outputs are overlays/proposals with confidence, model identity, version and provenance. The user can edit, reject or undo them.
- Pose estimation is not a substitute for sprite rigging: a predicted human skeleton is approximate, does not identify exact cut-out boundaries, and does not recover occluded pixels or unseen views.
- Keep model assets optional and downloadable separately; do not add weights to the Git repository or the APK until size, licence and performance have been measured.

## Candidate shortlist

| Candidate | What it provides | Best use in SpriteMotion | Main limitation | Status |
|---|---|---|---|---|
| MediaPipe Pose Landmarker — Lite | 33 body landmarks; optional per-person confidence segmentation mask | Initial body-joint suggestions and rough torso/limb pivot hints | Human pose model; not suitable for quadrupeds, stylized sprites, exact pixel joints or hidden geometry | First candidate for device benchmark |
| MediaPipe Pose Landmarker — Full | Same landmark interface, larger/accuracy-oriented model variant | Quality comparison on devices with headroom | Higher compute/memory expected; exact device cost must be measured | Benchmark against Lite |
| MediaPipe Pose Landmarker — Heavy | Same landmark interface, highest-capacity listed variant | Optional quality ceiling for offline evaluation | Likely poor default for mid-range phones; benchmark before any inclusion | Research only |
| MediaPipe Image Segmenter — person/background or multi-class human model | Pixel-aligned category/confidence masks; model choice determines labels | Initial person cut-out or hair/face/skin/clothing/accessory proposals | Whole-person masks do not split a person into independently animatable rigid limbs; model-specific labels and licensing must be checked | First candidate for mask benchmark |
| MediaPipe Interactive Segmenter | User-guided segmentation from interaction strokes | Possible future refine-a-mask workflow | Adds interaction and integration complexity; not a rig or joint estimator | Defer until manual mask editor exists |

## Evidence from upstream documentation

### Pose Landmarker

The official Google AI Edge documentation describes still-image, video and live-stream input; 33 normalized body landmarks; world landmarks; and an optional per-pixel person confidence mask. It lists Lite, Full and Heavy bundles and gives input tensor shapes, but the exact shipped model-file size and on-device performance must be measured for the chosen asset/version.

Android Java setup currently documents the `com.google.mediapipe:tasks-vision` dependency and a `.task` model asset. The project must pin an exact dependency version and exact model file revision/checksum during implementation rather than use `latest.release` in a reproducible build.

### Image Segmenter

The official Image Segmenter documentation describes category masks (uint8) and confidence masks (float32), with Android support for IMAGE, VIDEO and LIVE_STREAM modes. Available model families include person/background segmentation and more detailed human-part categories such as hair, face, skin, clothing and accessories. The output is pixel-aligned to the input, but category semantics depend on the selected model.

A whole-person mask is useful for rough foreground separation, not for authoring upper-arm, forearm, thigh or lower-leg pieces. Manual editing remains mandatory for a usable articulated sprite.

### Licensing

Do not infer the model-weight licence from the SDK/library licence. Before pinning any model, record the exact model-card licence and attribution requirements, redistribution terms, source URL, revision and SHA-256. If those cannot be verified, treat the model as user-downloaded/local-only and do not bundle it.

## Recommended staged selection

1. **Prototype:** evaluate Pose Landmarker Lite for landmarks and optional person mask. Run the same fixed test set through Full; include Heavy only as a quality/latency upper bound.
2. **Mask prototype:** evaluate an Image Segmenter person/background model and a multi-class human-part model. Compare boundary quality and whether labels map usefully to the intended editor workflow.
3. **Manual-first integration:** show predicted landmarks/masks as a translucent overlay. Convert accepted landmarks to candidate pivot suggestions only; require the user to place/confirm each pivot and author/confirm each part mask.
4. **Preservation gate:** never use a predicted mask to synthesize missing pixels. Never deform a source image in Strict Preservation. A rejected suggestion must leave source bytes and existing rig metadata unchanged.
5. **On-device gate:** benchmark on the actual target Android handset and at least one lower-memory device before shipping. Record cold start, warm inference latency, peak memory, APK/download size, CPU/GPU delegate behavior, thermal impact and battery use.
6. **Fallback:** if model load/inference fails or is unavailable offline, manual mask and pivot authoring must remain fully usable.

## Evaluation dataset and metrics

Use only licensed/public test images or images the user explicitly chooses for local testing. Keep personal photos out of CI, agent logs and the repository. Include:
- front, side and three-quarter human sprites;
- pixel-art and hand-drawn styles;
- small sprites and high-resolution character sheets;
- occluded limbs, long hair, loose clothing and accessories;
- non-human/quadruped examples as negative tests.

Measure:
- landmark error in source pixels against manually labelled joints;
- landmark visibility/confidence calibration and missing-joint rate;
- mask IoU and boundary F-score against hand-labelled masks;
- false foreground/background pixels at hair, transparent edges and narrow gaps;
- repeatability across repeated runs and supported devices;
- cold/warm latency, peak memory, package/download size and thermal stability.

Do not use a single confidence threshold as an automatic acceptance decision. Show low-confidence or ambiguous areas for manual correction.

## Required implementation records before model pinning

- [ ] Exact Maven artifact version and transitive dependency report.
- [ ] Exact model download URL, revision and SHA-256.
- [ ] Model card, licence, attribution and redistribution decision for each weight file.
- [ ] Lite/Full/Heavy and segmenter size measurements.
- [ ] Android API/device compatibility and CPU/GPU benchmark results.
- [ ] Human-reviewed evaluation report on the fixed test set.
- [ ] Local-only storage, deletion and crash-log privacy review.
- [ ] Manual fallback and undo/reject acceptance tests.

## Upstream references

- Pose Landmarker overview and model variants: https://developers.google.com/edge/mediapipe/solutions/vision/pose_landmarker
- Pose Landmarker Android Java example: https://developers.google.com/edge/mediapipe/solutions/vision/pose_landmarker?tab=Android+%28Java%29
- Image Segmenter overview and model families: https://developers.google.com/edge/mediapipe/solutions/vision/image_segmenter
- MediaPipe Tasks Vision Android source: https://github.com/google-ai-edge/mediapipe
