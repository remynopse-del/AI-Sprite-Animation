# Sprite Pose Agent → AI Sprite Animation adapter

## Integration

Sprite Pose Agent exports JSON schema `0.1` from its **Export JSON** action. The current export contains:

- `animation`, `frameCount`, `fps`
- `canvas.width/height`, `baseline`, `pivot`
- sequential `frames[]` with `head`, `neck`, `hip`, left/right elbows, hands, knees and feet.

The importer lives in `package/Editor/PoseAgentJson.cs` and is called from the existing `AIPoseImporter.ImportFile` path. It validates the schema and frame structure, scales the 320×320 pose coordinates uniformly into the target rig's pixel space, derives the OpenPose body-18 keypoints using the same shoulder/hip/face construction as the source app, and calls the existing `OpenPoseMapper.Map`.

The result is rig pose data only. It does not read Sprite Pose Agent's ComfyUI-generated character redraws, and it does not modify the source sprite, rig mask, palette or renderer.

## Use it in Unity

1. Open **Tools → AI Sprite Animation**.
2. Set **Animation Method** to **AI Pose + Rig**.
3. Select the original sprite.
4. Select the animation preset that matches the animation name in the Sprite Pose Agent JSON (for example, select Walk for a `walk` export).
5. Ensure a rig exists. If not, open **Tools → AI Sprite Animation → Sprite Rig Editor**, create a starting rig, and refine its joints and part masks.
6. In **Pose Generation**, choose **Import JSON...** and select the downloaded `.json` export.
7. The importer detects schema `0.1`, imports the keypoints, reads FPS from the export, and uses the selected preset's loop setting.
8. The sequence goes through the package's normal validation, constraints, smoothing and quantisation. A rejected sequence is not saved.
9. Choose **Preview Poses** to inspect the original sprite animated by the rig.
10. Choose **Build Animation** to render frames, import them as sprites and create the AnimationClip. This uses saved poses and does not require ComfyUI.

The existing import action still supports the package's own pose JSON and OpenPose keypoint JSON formats.

## Mapping conventions

- Pose Agent's `r*` points map to OpenPose's right side; `l*` points map to OpenPose's left side.
- Shoulders are estimated at 34% of the neck-to-elbow vector, matching the source app's skeleton drawing.
- The hip point is expanded to two nearby hip points; knees and feet map to knee and ankle keypoints.
- Nose, eyes and ears are derived from the head-to-neck vector, matching the source app's ControlNet skeleton construction.
- Coordinates are scaled uniformly and centred in the rig canvas; no non-uniform stretching is applied.
- Facing-left handling is delegated to the existing OpenPose mapper.
- Pose intensity scales joint rotations only. Root travel and hop remain unchanged, matching the saved-pose provider semantics.

These are retargeting estimates from Pose Agent's simplified skeleton. There are no independent shoulder, hip-side, wrist-orientation or toe joints in the source format. Weapon orientation, hair motion and some secondary details remain derived by the existing mapper.

## Validation and limitations

The source format is a simplified 2D pose sketch, not a complete motion-capture skeleton. The mapper's inferred shoulders, hips and face points are estimates. A rig must be reviewed and its part masks refined for the specific sprite before trusting the animation.

The pure-math test harness includes:
- a two-frame schema 0.1 import fixture;
- frame count, FPS and animation metadata checks;
- finite pose output checks;
- `IRigPoseProvider` resampling and intensity checks;
- root/hop intensity invariance;
- rejection of unsupported schema versions.

The harness depends on the Unity 6000.6.0f1 `UnityEngine.CoreModule.dll` path recorded in `tools/posetests/posetests.csproj`. It has not been executed in this integration session. The importer must still be run in a real Unity project and visually reviewed against a real sprite before this PR is marked ready.
