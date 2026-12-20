# Sprite Pose Agent → AI Sprite Animation adapter

This adapter is implemented in `package/Editor/PoseAgentJson.cs` on the `integration/spritemotion-ai` branch.

## What it does

Sprite Pose Agent already exports JSON from its **Export JSON** button. Its current export is schema `0.1`:

- `animation`, `frameCount`, `fps`
- `canvas.width/height`, `baseline`, `pivot`
- ordered `frames[]` with `head`, `neck`, `hip`, left/right elbows, hands, knees and feet.

The importer validates the schema, dimensions, frame count, sequential indices and required keypoints. It converts the points to OpenPose body-18 keypoints using the same shoulder/hip/face-point construction as Sprite Pose Agent's ControlNet preview, uniformly scales the 320×320 pose canvas into the target rig's pixel space, then calls the existing `OpenPoseMapper.Map`.

The output is an array of `RigPose` values. It does not touch the sprite, its source image, part masks, rig asset, palette or renderer. The existing `SpriteRig.Render` remains the only frame renderer.

## Import API

```csharp
var sequence = PoseAgentJson.Import(
    jsonText,
    rigDefinition,
    facingLeft: false,
    mapperSettings: new OpenPoseMapperSettings());

RigPose[] poses = sequence.poses;
float fps = sequence.fps;

// Or use the sequence directly wherever an IRigPoseProvider is accepted:
RigPose[] resampled = sequence.GetPoses("walk", 8, 8, 0.75f);
```

The imported `Sequence` implements `IRigPoseProvider`, resamples cyclic or one-shot sequences, and applies the requested intensity. Call the package's usual `PoseValidator` and `PoseConstraints` pipeline before passing imported poses to the renderer. Do not render unvalidated third-party pose data.

## Mapping conventions

- Pose Agent's `r*` points map to OpenPose's right side; `l*` points map to OpenPose's left side.
- Shoulders are estimated at 34% of the neck-to-elbow vector, matching the source app's skeleton drawing.
- The hip point is expanded to two nearby hip points; knees and feet map to knee and ankle keypoints.
- Nose, eyes and ears are derived from the head-to-neck vector, matching the source app's ControlNet skeleton construction.
- Coordinates are scaled uniformly and centred in the rig canvas; no non-uniform stretching is applied.
- `facingLeft` is handled by the existing OpenPose mapper, not by altering source pixels.

These are retargeting estimates from Pose Agent's simplified skeleton. They are not a complete anatomical capture: there are no independent shoulder, hip-side, wrist-orientation or toe joints in the source format. Weapon orientation, hair motion and some secondary details therefore remain derived by the existing mapper.

## Validation and current limitations

The pure-math test harness now includes a two-frame schema-0.1 import case and checks metadata, frame count and finite rig channels. The harness depends on the Unity 6000.6.0f1 `UnityEngine.CoreModule.dll` path recorded in `tools/posetests/posetests.csproj`; it must be run on a machine with that Unity installation. No successful test run is claimed from this integration session.

The importer currently targets the current Sprite Pose Agent export schema `0.1`. If that app changes its JSON field names or coordinate conventions, update the adapter and fixture together.

## Manual workflow

1. Open the Sprite Pose Agent web app.
2. Upload the sprite and build/edit the motion plan.
3. Export JSON. For the strict pixel-preserving path, use this JSON pose data—not its ComfyUI-generated redraw frames.
4. In the Unity project that has this package installed, call `PoseAgentJson.Import` from an editor importer or a future UI integration.
5. Review the mapped skeleton/poses and run the standard pose validation and constraints.
6. Preview and approve the animation.
7. Build frames through the existing rig renderer and export PNG/GIF/sprite sheet as supported by the host project.

The current milestone provides the data adapter and test fixture. A clickable in-editor import UI, full browser-to-Unity transfer, and an Android-hosted backend remain future implementation work.


## Unity Editor import window

A Unity Editor import window is now included at `package/Editor/PoseAgentImportWindow.cs`.

Open it from **Tools → AI Sprite Animation → Import Sprite Pose Agent JSON**.

1. Select the original sprite asset.
2. Assign the exported JSON as a TextAsset, or browse to the downloaded `.json` file.
3. Confirm loop and facing settings. The animation name and FPS are read from the export unless an animation-name override is supplied.
4. If no rig exists, choose **Create Starting Rig**, then open **Sprite Rig Editor** and refine the joints and part masks. Do not skip this review for a detailed character.
5. Choose **Import, Validate and Save Pose Asset**.
6. The importer stores motion-only data in an `AIPoseAsset`, runs the package's `PoseCleanup` validation/constraint pipeline, and saves only if the sequence is accepted. Existing pose assets are replaced only after a confirmation prompt.
7. The optional preview opens the existing Sprite Rig Editor's AI pose preview. Use the package's existing Build Animation workflow after approving the motion.

The importer never reads generated character frames from Sprite Pose Agent and never writes to the source sprite. It imports the JSON pose keypoints only.

### What has and has not been tested

The importer and adapter source are committed, and the pure-math harness contains a schema 0.1 fixture. This environment did not run Unity or the Unity-backed .NET harness. Therefore the Editor window is implementation-complete as a first-pass UI, but it is not yet verified against a live Unity project or a real sprite. The preview/build button path should be exercised manually in Unity 6000.6 before this PR is marked ready.
