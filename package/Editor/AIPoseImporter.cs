using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AISpriteAnimation
{
    /// <summary>
    /// Brings poses made elsewhere into the pipeline: pose JSON (the format of <see cref="AIPoseAsset.ToJson"/>) or OpenPose keypoint JSON
    /// (ComfyUI POSE_KEYPOINT output of SDPose/DWPose, classic OpenPose files, text-to-motion projected to a side view...).
    /// A keypoint file with enough frames is treated as a clip of a moving person, exactly like a clip the SDPose backend generates itself:
    /// facing and limb labels are repaired and the best animation is cut out (SDPose -> OpenPose JSON -> mapper -> pose asset).
    /// Imported data goes through exactly the same validation and smoothing as the output of the built-in generator, and is saved as an
    /// <see cref="AIPoseAsset"/> so Preview Poses / Build Animation work the same way.
    /// </summary>
    public static class AIPoseImporter
    {
        /// <summary>Throws <see cref="PoseRejectedException"/> when the data cannot be repaired into a usable animation (nothing is saved then).</summary>
        public static AIPoseAsset ImportFile(string path, SourceSprite source, AIAnimationSettings settings, SpriteRigAsset rigAsset, AnimationPreset preset, int fps, bool cutAnimationFromClip = true)
        {
            string text = File.ReadAllText(path);
            object root = MiniJson.Parse(text);
            bool isSpritePoseAgentJson = root is Dictionary<string, object> agent
                && agent.TryGetValue("schemaVersion", out object schemaValue)
                && schemaValue is string schema && schema == "0.1"
                && agent.ContainsKey("frames") && !agent.ContainsKey("people");
            bool hasSchemaVersion = root is Dictionary<string, object> versioned && versioned.ContainsKey("schemaVersion");
            if (hasSchemaVersion && !isSpritePoseAgentJson)
                throw new FormatException("Unsupported Sprite Pose Agent JSON schema version. This importer supports schema 0.1.");

            bool isPoseJson = root is Dictionary<string, object> d && d.ContainsKey("frames") && !d.ContainsKey("people");

            var asset = AIPoseAsset.NewTransient(source, preset.name);
            asset.loop = preset.loop;
            asset.fps = fps;
            if (isSpritePoseAgentJson)
            {
                bool facingLeft = settings.facing == SpriteFacing.Left;
                PoseAgentJson.Sequence sequence = PoseAgentJson.Import(text, rigAsset.definition, facingLeft);
                if (!string.Equals(sequence.animation, preset.poseKind, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(sequence.animation, preset.name, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The JSON contains '" + sequence.animation
                        + "' motion, but the selected preset is '" + preset.name
                        + "'. Select the matching animation preset and import again.");
                asset.animation = preset.name;
                asset.fps = Mathf.Clamp(Mathf.RoundToInt(sequence.fps), 1, 60);
                asset.SetSource(sequence.poses);
                asset.backend = "Sprite Pose Agent JSON import (PoseAgentJson + OpenPoseMapper)";
                asset.notes = "Imported schema 0.1 pose keypoints. Canvas " + sequence.canvasWidth + "x" + sequence.canvasHeight
                    + ", baseline " + sequence.baseline.ToString("0.##") + ", pivot " + sequence.pivot
                    + ". Source pixels were not imported or modified.";
            }
            else if (isPoseJson)
            {
                asset.sourceFrames = AIPoseAsset.ParseJson(text, out _, out int jsonFps, out bool jsonLoop);
                asset.fps = jsonFps; asset.loop = jsonLoop;
                asset.backend = "pose JSON import";
            }
            else
            {
                List<OpenPoseFrame> keypoints = OpenPoseJson.Parse(text);
                bool facingLeft = settings.facing == SpriteFacing.Left;
                if (cutAnimationFromClip && keypoints.Count >= 6)
                {
                    SDPoseCandidate clip = SDPoseAnalysis.Analyze(rigAsset.definition, keypoints, preset.poseKind, asset.loop, preset.frames, facingLeft);
                    if (clip.Extraction == null || !clip.Extraction.Ok) throw new PoseRejectedException(new PoseReport { Rejected = true, Errors = { "No usable " + preset.poseKind + " motion in the keypoint clip: " + clip.Verdict } });
                    asset.SetSource(clip.Extraction.Poses);
                    asset.notes = "Imported clip: " + clip.Verdict + ". " + clip.Extraction.Notes;
                    asset.backend = "OpenPose keypoint clip import (OpenPoseMapper + MotionCycleExtractor)";
                }
                else
                {
                    if (facingLeft) OpenPoseTracking.Mirror(keypoints);
                    asset.SetSource(OpenPoseMapper.Map(rigAsset.definition, keypoints, preset.poseKind, facingLeft, asset.loop));
                    asset.backend = "OpenPose keypoint import (OpenPoseMapper)";
                }
            }
            asset.rigAssetPath = AssetDatabase.GetAssetPath(rigAsset);
            asset.rigSignature = AIPoseAsset.SignatureOf(rigAsset.definition);
            asset.createdUtc = DateTime.UtcNow.ToString("o");
            asset.notes = (asset.notes ?? "") + " Imported from " + Path.GetFileName(path) + ".";
            asset.motionSource = "Imported";
            asset.isAiMotion = false;   // the origin of imported data is unknown to the package
            asset.BuildFinal(rigAsset.definition, settings.poseCleanup,
                ProceduralRigPoses.Instance.GetPoses(preset.poseKind, asset.sourceFrames.Count, asset.sourceFrames.Count,
                    preset.rigIntensity));   // throws PoseRejectedException: nothing has been written yet
            return asset.SaveAs(source, settings);
        }
    }
}
