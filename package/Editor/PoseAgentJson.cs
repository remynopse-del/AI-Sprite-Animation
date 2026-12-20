using System;
using System.Collections.Generic;
using UnityEngine;

namespace AISpriteAnimation
{
    /// <summary>
    /// Imports the pose JSON exported by Sprite Pose Agent (schemaVersion 0.1) and converts its
    /// editable 320x320 skeleton keypoints into the package's existing OpenPose -> RigPose mapper.
    /// It never reads or writes sprite pixels; the existing SpriteRig renderer remains responsible
    /// for rendering the original character pixels.
    /// </summary>
    public static class PoseAgentJson
    {
        public sealed class Sequence : IRigPoseProvider
        {
            public string animation;
            public int frameCount;
            public float fps;
            public int canvasWidth, canvasHeight;
            public float baseline;
            public Vector2 pivot;
            public RigPose[] poses;

            /// <summary>Resamples imported poses into the package's standard pose-provider contract.</summary>
            public RigPose[] GetPoses(string requestedAnimation, int outputFrameCount, int cycle, float intensity)
            {
                if (poses == null || poses.Length == 0) throw new InvalidOperationException("The imported pose sequence is empty.");
                if (outputFrameCount <= 0) return Array.Empty<RigPose>();
                int sourceCount = poses.Length;
                bool looping = cycle > 0;
                int loopFrames = Mathf.Max(1, cycle);
                var output = new RigPose[outputFrameCount];
                for (int i = 0; i < outputFrameCount; i++)
                {
                    float sourcePosition = looping
                        ? (i % loopFrames) * sourceCount / (float)loopFrames
                        : (outputFrameCount <= 1 ? 0f : i * (sourceCount - 1f) / (outputFrameCount - 1f));
                    int a = Mathf.Clamp(Mathf.FloorToInt(sourcePosition), 0, sourceCount - 1);
                    int b = looping ? (a + 1) % sourceCount : Mathf.Min(a + 1, sourceCount - 1);
                    float t = sourcePosition - Mathf.Floor(sourcePosition);
                    var p = new RigPose();
                    for (int part = 0; part < RigDefinition.PartCount; part++)
                    {
                        float degrees = Mathf.LerpAngle(poses[a].angle[part] * Mathf.Rad2Deg,
                            poses[b].angle[part] * Mathf.Rad2Deg, t);
                        p.angle[part] = degrees * Mathf.Deg2Rad * intensity;
                        Vector2 shift = Vector2.LerpUnclamped(poses[a].shift[part], poses[b].shift[part], t) * intensity;
                        p.shift[part] = new Vector2Int(Mathf.RoundToInt(shift.x), Mathf.RoundToInt(shift.y));
                    }
                    // Match AIPoseProvider semantics: intensity scales joint rotations only, not root travel or hop.
                    p.root = Vector2.LerpUnclamped(poses[a].root, poses[b].root, t);
                    p.hop = Mathf.LerpUnclamped(poses[a].hop, poses[b].hop, t);
                    output[i] = p;
                }
                return output;
            }
        }

        private static readonly string[] RequiredPoints =
        {
            "head", "neck", "hip", "lElbow", "lHand", "rElbow", "rHand",
            "lKnee", "lFoot", "rKnee", "rFoot"
        };

        /// <summary>
        /// Parses Sprite Pose Agent's Export JSON. Coordinates are uniformly scaled into the rig's
        /// pixel space, preserving proportions, then passed to OpenPoseMapper. The result is pose
        /// data only: call the package's normal validation/constraint stages before rendering.
        /// </summary>
        public static Sequence Import(string json, RigDefinition rig, bool facingLeft = false,
            OpenPoseMapperSettings mapperSettings = null)
        {
            if (rig == null) throw new ArgumentNullException(nameof(rig));
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("Pose JSON is empty.");

            object parsed = MiniJson.Parse(json);
            var root = parsed as Dictionary<string, object>;
            if (root == null) throw new FormatException("Pose Agent export must be a JSON object.");

            string schema = ReadString(root, "schemaVersion");
            if (schema != "0.1") throw new FormatException("Unsupported Sprite Pose Agent schemaVersion: " + schema);

            string animation = ReadString(root, "animation").ToLowerInvariant();
            if (string.IsNullOrEmpty(animation)) throw new FormatException("Pose Agent export has no animation name.");

            var canvas = ReadObject(root, "canvas");
            int canvasWidth = ReadInt(canvas, "width");
            int canvasHeight = ReadInt(canvas, "height");
            if (canvasWidth <= 0 || canvasHeight <= 0) throw new FormatException("Pose canvas dimensions must be positive.");

            int declaredCount = ReadInt(root, "frameCount");
            float fps = ReadFloat(root, "fps");
            if (declaredCount <= 0 || fps <= 0f || float.IsNaN(fps) || float.IsInfinity(fps))
                throw new FormatException("Pose frameCount and fps must be positive.");

            var frameObjects = root.TryGetValue("frames", out object framesValue) ? framesValue as List<object> : null;
            if (frameObjects == null || frameObjects.Count != declaredCount)
                throw new FormatException("Pose frameCount does not match the frames array.");

            float scale = Mathf.Min(rig.width / (float)canvasWidth, rig.height / (float)canvasHeight);
            if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale))
                throw new FormatException("Rig dimensions are invalid.");
            float offsetX = (rig.width - canvasWidth * scale) * 0.5f;
            float offsetY = (rig.height - canvasHeight * scale) * 0.5f;

            var mapped = new List<OpenPoseFrame>(frameObjects.Count);
            for (int i = 0; i < frameObjects.Count; i++)
            {
                var frame = frameObjects[i] as Dictionary<string, object>;
                if (frame == null) throw new FormatException("Frame " + i + " is not an object.");
                if (ReadInt(frame, "index") != i) throw new FormatException("Frame indices must be sequential and start at zero.");

                var points = new Dictionary<string, Vector2>();
                foreach (string key in RequiredPoints)
                    points[key] = Transform(ReadVector(frame, key), scale, offsetX, offsetY);

                mapped.Add(ToOpenPose(points));
            }

            var poses = OpenPoseMapper.Map(rig, mapped, animation, facingLeft,
                animation != "attack" && animation != "jump" && animation != "death", mapperSettings);

            return new Sequence
            {
                animation = animation,
                frameCount = poses.Length,
                fps = fps,
                canvasWidth = canvasWidth,
                canvasHeight = canvasHeight,
                baseline = root.TryGetValue("baseline", out object baseline) ? Number(baseline, "baseline") * scale + offsetY : rig.groundY,
                pivot = root.TryGetValue("pivot", out object pivotValue)
                    ? Transform(ReadVectorValue(pivotValue, "pivot"), scale, offsetX, offsetY)
                    : new Vector2(rig.width * 0.5f, rig.groundY),
                poses = poses
            };
        }

        private static OpenPoseFrame ToOpenPose(Dictionary<string, Vector2> p)
        {
            var f = new OpenPoseFrame();
            float radius = Mathf.Max(12f, Vector2.Distance(p["head"], p["neck"]) * 0.58f);
            Vector2 nose = p["head"] + new Vector2(0f, radius * 0.15f);
            Vector2 rShoulder = Vector2.Lerp(p["neck"], p["rElbow"], 0.34f);
            Vector2 lShoulder = Vector2.Lerp(p["neck"], p["lElbow"], 0.34f);
            Vector2 rHip = p["hip"] + new Vector2(6f, 0f);
            Vector2 lHip = p["hip"] - new Vector2(6f, 0f);

            Set(f, 0, nose);
            Set(f, 1, p["neck"]);
            Set(f, 2, rShoulder); Set(f, 3, p["rElbow"]); Set(f, 4, p["rHand"]);
            Set(f, 5, lShoulder); Set(f, 6, p["lElbow"]); Set(f, 7, p["lHand"]);
            Set(f, 8, rHip); Set(f, 9, p["rKnee"]); Set(f, 10, p["rFoot"]);
            Set(f, 11, lHip); Set(f, 12, p["lKnee"]); Set(f, 13, p["lFoot"]);
            Set(f, 14, nose + new Vector2(radius * 0.28f, -radius * 0.18f));
            Set(f, 15, nose + new Vector2(-radius * 0.28f, -radius * 0.18f));
            Set(f, 16, nose + new Vector2(radius * 0.62f, 0f));
            Set(f, 17, nose + new Vector2(-radius * 0.62f, 0f));
            return f;
        }

        private static void Set(OpenPoseFrame frame, int index, Vector2 point)
        {
            frame.point[index] = point;
            frame.confidence[index] = 1f;
        }

        private static Vector2 Transform(Vector2 p, float scale, float ox, float oy) =>
            new Vector2(p.x * scale + ox, p.y * scale + oy);

        private static string ReadString(Dictionary<string, object> obj, string key)
        {
            if (!obj.TryGetValue(key, out object value) || !(value is string s))
                throw new FormatException("Missing or invalid string field: " + key);
            return s;
        }

        private static int ReadInt(Dictionary<string, object> obj, string key)
        {
            if (!obj.TryGetValue(key, out object value)) throw new FormatException("Missing field: " + key);
            double n = Number(value, key);
            if (Math.Abs(n - Math.Round(n)) > 0.0001 || n < int.MinValue || n > int.MaxValue)
                throw new FormatException("Field must be an integer: " + key);
            return (int)n;
        }

        private static float ReadFloat(Dictionary<string, object> obj, string key)
        {
            if (!obj.TryGetValue(key, out object value)) throw new FormatException("Missing field: " + key);
            return (float)Number(value, key);
        }

        private static double Number(object value, string key)
        {
            if (!(value is double n) || double.IsNaN(n) || double.IsInfinity(n))
                throw new FormatException("Missing or invalid number field: " + key);
            return n;
        }

        private static Dictionary<string, object> ReadObject(Dictionary<string, object> obj, string key)
        {
            if (!obj.TryGetValue(key, out object value) || !(value is Dictionary<string, object> result))
                throw new FormatException("Missing or invalid object field: " + key);
            return result;
        }

        private static Vector2 ReadVector(Dictionary<string, object> obj, string key)
        {
            if (!obj.TryGetValue(key, out object value)) throw new FormatException("Missing point: " + key);
            return ReadVectorValue(value, key);
        }

        private static Vector2 ReadVectorValue(object value, string key)
        {
            if (value is List<object> a && a.Count == 2)
                return new Vector2((float)Number(a[0], key + "[0]"), (float)Number(a[1], key + "[1]"));
            if (value is Dictionary<string, object> point
                && point.TryGetValue("x", out object x) && point.TryGetValue("y", out object y))
                return new Vector2((float)Number(x, key + ".x"), (float)Number(y, key + ".y"));
            throw new FormatException("Point must be a two-number array or an {x,y} object: " + key);
        }
    }
}
