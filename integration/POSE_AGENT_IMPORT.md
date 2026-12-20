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


## Existing Unity Editor import workflow

The adapter is connected to the package's existing **Import JSON...** action in the **AI Sprite Animation** window; a second import window is intentionally not added.

1. Open **Tools → AI Sprite Animation**.
2. Set the animation method to **AI Pose + Rig**.
3. Select the original sprite and choose the relevant animation preset.
4. Ensure a rig exists. If not, open **Tools → AI Sprite Animation → Sprite Rig Editor**, create a starting rig, and refine its joints and part masks.
5. In the Pose Generation section, choose **Import JSON...** and select the downloaded Sprite Pose Agent `.json` export.
6. The importer detects schema `0.1`, reads the animation name and FPS from the export, maps its keypoints into the current rig, and applies the selected preset's loop setting.
7. The existing pose validation and constraint pipeline runs. A rejected sequence is not saved.
8. Use **Preview Poses** to inspect the original sprite animated by the rig. Then use **Build Animation** to render and import frames and create the AnimationClip. This does not require ComfyUI.

The import action also continues to accept the package's existing pose JSON and OpenPose keypoint JSON formats. Sprite Pose Agent's generated character redraws are not imported by this route: only motion keypoints are used.

### What has and has not been tested

The adapter is included in the pure-math test harness, and the existing Unity import action now routes schema 0.1 exports through it. The test harness and Unity Editor workflow have not been run in this session. A real sprite still needs to be imported, its rig reviewed, and the resulting motion visually checked in Unity 6000.6 before this PR is marked ready.
