# OpenBone Android runtime integration plan

Research verified against UXCentury/open-bone on 20 December 2026.

## What is available

OpenBone's Java runtime contains a native Android module with a Kotlin `OpenBoneView`. It loads `.obone` / `.obonb` files, supports animation playback, state machines, input values, triggers, events, audio, and pointer input. The upstream project reports 102 conformance cases across 23 files passing on both JVM and Android emulator.

Maven artifacts (MIT project; check dependency transitive licences before release):

```kotlin
repositories { mavenCentral() }

dependencies {
    implementation("io.openbone:openbone-runtime:0.4.21")
    implementation("io.openbone:openbone-scripting:0.4.21")
    implementation("io.openbone:openbone-android:0.4.21")
}
```

The `openbone-android` artifact includes the runtime and scripting dependency. OpenBone requires Android SDK platform 36 for its Android library build and Java 17+ to run Gradle.

## Minimal native preview integration

The upstream Kotlin API is documented as:

```kotlin
val view = OpenBoneView(context)
view.load(
    assets.open("character/character.obone").readBytes(),
    ImageSource.assets(assets, "character"),
    SoundSource.assets(assets, "character")
)
view.useStateMachine("character")
view.fit = OpenBoneView.Fit.CONTAIN
view.onEvent { event -> /* route to SpriteMotion event layer */ }
view["walk"] = true
view.fire("attack")
```

For imported projects, SpriteMotion must use app-private storage and a document-scoped asset resolver rather than Android asset paths. Validate every referenced texture, sound and font before loading. Never accept arbitrary filesystem paths from an untrusted project.

## Integration sequence

1. **Dependency/build gate:** resolve and compile `io.openbone:openbone-android:0.4.21` in the generated Capacitor Android project. This is now added to the APK workflow.
2. **Preview proof:** create a small native test screen hosting `OpenBoneView`, load an MIT-licensed sample document and prove animation playback on emulator and physical device.
3. **Capacitor bridge:** expose a narrow plugin for load, play, setInput, fire, pause, release and events. Keep file IO and document validation native; do not expose arbitrary Java/Kotlin reflection or script evaluation to JavaScript.
4. **Project format adapter:** define a SpriteMotion project manifest containing immutable source image hash, canvas size, source pivot, part-to-image references, rig metadata, OpenBone document path, mode, export settings and review history. Version it independently from OpenBone.
5. **Strict Preservation profile:** use image attachments as rigid parts, explicit pivots, nearest-neighbour sampling, no mesh deformation and no AI redraw. Validate source image hashes and per-frame visual diffs.
6. **Reconstruction profile:** permit weighted meshes and generated patches only in a separate, reviewable output branch. Keep source and generated pixels separately addressable.
7. **Touch authoring:** implement large touch handles, pinch zoom, pan, selection, undo/redo and timeline controls in SpriteMotion's UI. OpenBoneView is a runtime view, not a complete mobile rig editor.
8. **Conformance:** run OpenBone's JVM and Android tests, then SpriteMotion-specific tests for pivot stability, alpha, source immutability, loop seams and pixel-art filtering.

## Pixel preservation and OpenBone

OpenBone supports weighted meshes and free-form deformation, but these can interpolate or distort source pixels. Strict mode must avoid those features by default. Use separate rigid image attachments, disable smoothing, preserve nearest-neighbour sampling and reject transformations that introduce resampling beyond the defined pixel-art contract. If an animation needs a limb that is hidden behind the torso, request another source angle or move to Reconstruction mode.

## Current status

- Android packaging via Capacitor 8 is configured.
- The APK workflow now adds the OpenBone Android Maven dependency to the generated app Gradle file before building.
- A first native bridge proof-of-concept now lives under `native/android/`: Capacitor registers an OpenBone plugin, a system document picker copies one `.obone`/`.obonb` file into app-private storage, and the native player opens it in a full-screen dialog.\n- The picker also accepts a ZIP project containing exactly one `.obone`/`.obonb` document and its relative assets. Extraction rejects path traversal and caps compressed size, entry count, per-file size and total expanded size. It exposes bounded playback/input/trigger controls and relays animation events.\n- The Android APK workflow copies and compiles these native sources. This is a draft implementation pending CI, emulator, and physical-device validation.
- The OpenBone runtime dependency build is awaiting a successful GitHub Actions run.
- Physical device testing and the mobile authoring UI remain outstanding.

## Sources

- https://github.com/UXCentury/open-bone
- https://openbone.io/runtimes/java/
- https://openbone.io/reference/engine-exports/
- https://capacitorjs.com/docs/v8/android
