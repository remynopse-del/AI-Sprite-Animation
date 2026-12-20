using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AISpriteAnimation
{
    /// <summary>
    /// Imports Sprite Pose Agent JSON as a validated AIPoseAsset. The imported data contains motion only;
    /// the original sprite pixels are rendered later by SpriteRig.
    /// </summary>
    public sealed class PoseAgentImportWindow : EditorWindow
    {
        [SerializeField] private UnityEngine.Object sourceObject;
        [SerializeField] private TextAsset jsonAsset;
        [SerializeField] private string jsonFilePath = "";
        [SerializeField] private string animationOverride = "";
        [SerializeField] private bool loop = true;
        [SerializeField] private bool useProjectFacing = true;
        [SerializeField] private bool facingLeft;
        [SerializeField] private bool openPreview = true;
        [SerializeField] private Vector2 scroll;

        private SourceSprite source;
        private SpriteRigAsset rig;
        private string status = "";
        private MessageType statusType = MessageType.Info;
        private AIPoseAsset importedAsset;

        [MenuItem("Tools/AI Sprite Animation/Import Sprite Pose Agent JSON")]
        public static void Open()
        {
            var window = GetWindow<PoseAgentImportWindow>("Pose Agent Import");
            window.minSize = new Vector2(420, 420);
            if (SourceSprite.IsValidSelection(Selection.activeObject))
                window.SetSource(Selection.activeObject);
            window.Show();
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Sprite Pose Agent → Original-Pixel Rig", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Import pose keyframes only. This does not import AI-redrawn images or alter the source sprite. " +
                "The final animation is rendered by the existing SpriteRig renderer after validation and constraints.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            var picked = EditorGUILayout.ObjectField("Source Sprite", sourceObject, typeof(UnityEngine.Object), false);
            if (EditorGUI.EndChangeCheck() && picked != sourceObject)
                SetSource(picked);

            jsonAsset = (TextAsset)EditorGUILayout.ObjectField("Pose JSON TextAsset", jsonAsset, typeof(TextAsset), false);
            EditorGUILayout.BeginHorizontal();
            jsonFilePath = EditorGUILayout.TextField("JSON file", jsonFilePath);
            if (GUILayout.Button("Browse…", GUILayout.Width(80)))
            {
                string selected = EditorUtility.OpenFilePanel("Select Sprite Pose Agent JSON", string.IsNullOrEmpty(jsonFilePath) ? Application.dataPath : Path.GetDirectoryName(jsonFilePath), "json");
                if (!string.IsNullOrEmpty(selected)) jsonFilePath = selected;
            }
            EditorGUILayout.EndHorizontal();

            animationOverride = EditorGUILayout.TextField(new GUIContent("Animation override", "Leave empty to use the animation name in the JSON export."), animationOverride);
            loop = EditorGUILayout.Toggle("Loop animation", loop);
            useProjectFacing = EditorGUILayout.Toggle("Use project facing setting", useProjectFacing);
            using (new EditorGUI.DisabledScope(useProjectFacing))
                facingLeft = EditorGUILayout.Toggle("Facing left", facingLeft);
            openPreview = EditorGUILayout.Toggle("Open preview after import", openPreview);

            EditorGUILayout.Space(8);
            DrawRigStatus();

            using (new EditorGUI.DisabledScope(source == null || !HasJson()))
            {
                if (GUILayout.Button("Import, Validate and Save Pose Asset", GUILayout.Height(34)))
                    ImportAndSave();
            }

            if (importedAsset != null)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.ObjectField("Saved Pose Asset", importedAsset, typeof(AIPoseAsset), false);
                if (GUILayout.Button("Open Rig Preview"))
                    SpriteRigEditorWindow.OpenPosePreview(sourceObject, importedAsset);
            }
            if (!string.IsNullOrEmpty(status))
                EditorGUILayout.HelpBox(status, statusType);

            EditorGUILayout.EndScrollView();
        }

        private bool HasJson()
        {
            return jsonAsset != null || (!string.IsNullOrWhiteSpace(jsonFilePath) && File.Exists(jsonFilePath));
        }

        private void SetSource(UnityEngine.Object obj)
        {
            sourceObject = obj;
            source = null;
            rig = null;
            importedAsset = null;
            status = "";
            if (obj == null) return;

            var settings = AIAnimationSettings.GetOrCreate();
            if (!SourceSprite.TryResolve(obj, settings, out source, out string error))
            {
                status = error;
                statusType = MessageType.Error;
                return;
            }
            rig = SpriteRigAsset.FindFor(source, settings);
        }

        private void DrawRigStatus()
        {
            if (source == null)
            {
                EditorGUILayout.HelpBox("Choose a valid sprite or texture asset first.", MessageType.Warning);
                return;
            }
            if (rig == null)
            {
                EditorGUILayout.HelpBox("No rig exists for this sprite. Create one, then refine its joints and part masks in Sprite Rig Editor before importing.", MessageType.Warning);
                if (GUILayout.Button("Create Starting Rig"))
                {
                    try
                    {
                        rig = SpriteRigAsset.CreateAuto(source, AIAnimationSettings.GetOrCreate());
                        Selection.activeObject = rig;
                        SpriteRigEditorWindow.Open(sourceObject);
                        status = "Starting rig created. Refine the part masks and joints, then return here to import the pose JSON.";
                        statusType = MessageType.Info;
                    }
                    catch (Exception ex)
                    {
                        status = "Could not create rig: " + ex.Message;
                        statusType = MessageType.Error;
                    }
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Rig found: " + AssetDatabase.GetAssetPath(rig) + ". Review its joints and part masks before importing.", MessageType.Info);
                if (GUILayout.Button("Edit Rig"))
                    SpriteRigEditorWindow.Open(sourceObject);
            }
        }

        private void ImportAndSave()
        {
            importedAsset = null;
            try
            {
                if (source == null) throw new InvalidOperationException("Select a valid source sprite.");
                if (rig == null || !rig.Matches(source)) throw new InvalidOperationException("Create or repair the rig before importing poses.");

                string json = jsonAsset != null ? jsonAsset.text : File.ReadAllText(jsonFilePath);
                bool left = useProjectFacing
                    ? AIAnimationSettings.GetOrCreate().facing == SpriteFacing.Left
                    : facingLeft;

                var sequence = PoseAgentJson.Import(json, rig.definition, left);
                string animation = string.IsNullOrWhiteSpace(animationOverride)
                    ? sequence.animation
                    : animationOverride.Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(animation))
                    throw new FormatException("The JSON export does not contain an animation name.");

                var settings = AIAnimationSettings.GetOrCreate();
                var transient = AIPoseAsset.NewTransient(source, animation);
                transient.loop = loop;
                transient.fps = Mathf.Clamp(Mathf.RoundToInt(sequence.fps), 1, 60);
                transient.rigAssetPath = AssetDatabase.GetAssetPath(rig);
                transient.rigSignature = AIPoseAsset.SignatureOf(rig.definition);
                transient.backend = "Sprite Pose Agent JSON";
                transient.motionSource = "Imported";
                transient.isAiMotion = false;
                transient.notes = "Imported keypoint motion from Sprite Pose Agent schema 0.1. Source sprite pixels are not included in this asset.";
                transient.SetSource(sequence.poses);

                RigPose[] reference = ProceduralRigPoses.Instance.GetPoses(
                    animation, sequence.poses.Length, Mathf.Max(1, sequence.poses.Length), 1f);
                var cleaned = transient.BuildFinal(rig.definition,
                    settings.poseCleanup != null ? settings.poseCleanup : new PoseCleanupSettings(), reference);

                string path = AIPoseAsset.AssetPathFor(source, settings, animation);
                var existing = AssetDatabase.LoadAssetAtPath<AIPoseAsset>(path);
                if (existing != null && !EditorUtility.DisplayDialog(
                    "Replace existing pose asset?",
                    "An animation pose asset already exists at:\n" + path + "\n\nReplace it with this imported sequence? The existing asset will be updated in place.",
                    "Replace", "Cancel"))
                {
                    DestroyImmediate(transient);
                    status = "Import cancelled. The existing pose asset was left unchanged.";
                    statusType = MessageType.Info;
                    return;
                }

                int importedFps = transient.fps;
                int importedFrames = cleaned.Poses.Length;
                int correctedFrames = cleaned.Report.CorrectedFrameCount;
                importedAsset = transient.SaveAs(source, settings);
                Selection.activeObject = importedAsset;
                EditorGUIUtility.PingObject(importedAsset);
                status = "Imported and validated " + importedFrames + " frames at " + importedFps +
                    " FPS. " + correctedFrames + " frame(s) required correction. Saved: " +
                    AssetDatabase.GetAssetPath(importedAsset);
                statusType = MessageType.Info;

                if (openPreview)
                    SpriteRigEditorWindow.OpenPosePreview(sourceObject, importedAsset);
            }
            catch (Exception ex)
            {
                status = importedAsset != null
                    ? "Pose asset was saved, but a later preview step failed: " + ex.Message
                    : "Import failed; no replacement pose asset was saved. " + ex.Message;
                statusType = MessageType.Error;
                Debug.LogException(ex);
            }
        }
    }
}
