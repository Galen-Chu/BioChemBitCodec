using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Serialization;
using BioChemBitCodec.Unity;

namespace BioChemBitCodec.Editor
{
    /// <summary>
    /// Unity Editor productivity menu for BioChemBitCodec:
    /// 1-click 2D Mandala Scene creation (URP 2D &amp; Built-in compatible),
    /// Web Node Editor JSON -> ScriptableObject importer, and built-in asset generator.
    /// </summary>
    public static class BioChemBitCodecEditorMenu
    {
        private const string GeneratedRoot = "Assets/BioChemBitCodec";

        [MenuItem("BioChemBitCodec/1. Setup 2D Mandala Scene (URP & Built-in)", priority = 1)]
        public static void SetupMandalaScene()
        {
            Shader shader = Shader.Find("BioChemBitCodec/KaleidoscopeMandala");
            if (shader == null)
            {
                EditorUtility.DisplayDialog(
                    "Shader Not Found",
                    "Could not locate 'BioChemBitCodec/KaleidoscopeMandala'. Make sure the package finished importing.",
                    "OK");
                return;
            }

            EnsureFolder(GeneratedRoot);
            EnsureFolder($"{GeneratedRoot}/Materials");

            string matPath = $"{GeneratedRoot}/Materials/CopperplateMandala.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
                AssetDatabase.SaveAssets();
            }

            // Configure orthographic camera for crisp 2D etching canvas
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.045f, 0.055f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);

            // Create centered 10x10 Mandala Quad
            GameObject quad = GameObject.Find("BioChemBitCodec_MandalaCanvas");
            if (quad == null)
            {
                quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "BioChemBitCodec_MandalaCanvas";
                UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            }
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(9.2f, 9.2f, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;

            // Attach Controller + Fixed-FPS Recorder Hook
            // TryGetComponent instead of '??': UnityEngine.Object's fake-null bypasses the C# null-coalescing operator
            if (!quad.TryGetComponent(out CodonMandalaController controller))
                controller = quad.AddComponent<CodonMandalaController>();
            controller.MandalaMaterial = mat;
            if (quad.GetComponent<MandalaRecorderHook>() == null)
                quad.AddComponent<MandalaRecorderHook>();
            if (quad.GetComponent<MandalaStrokeRenderer>() == null)
                quad.AddComponent<MandalaStrokeRenderer>();

            EditorUtility.SetDirty(controller);
            Selection.activeGameObject = quad;
            Debug.Log("[BioChemBitCodec] 2D Mandala Scene ready! Press Play or pair MandalaRecorderHook with Unity Recorder for 60fps MP4 capture.");
        }

        [MenuItem("BioChemBitCodec/2. Import Circuit JSON as ScriptableObject...", priority = 2)]
        public static void ImportCircuitJsonAsset()
        {
            string filePath = EditorUtility.OpenFilePanel("Import BioChemBitCodec Circuit JSON", "", "json");
            if (!string.IsNullOrEmpty(filePath)) ImportCircuitJsonAsset(filePath);
        }

        /// <summary>Imports one circuit file as an asset. Shows a dialog and returns null when the file is not a usable circuit.</summary>
        public static SigilCircuitLevelAsset ImportCircuitJsonAsset(string filePath)
        {
            CircuitDocument doc;
            try
            {
                doc = CircuitJsonSerializer.FromJson(File.ReadAllText(filePath));
            }
            catch (Exception e) when (e is FormatException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[BioChemBitCodec] Could not import '{filePath}': {e.Message}");
                EditorUtility.DisplayDialog("Import Failed", $"{Path.GetFileName(filePath)}\n\n{e.Message}", "OK");
                return null;
            }

            EnsureFolder(GeneratedRoot);
            EnsureFolder($"{GeneratedRoot}/Levels");

            string safeName = SanitizeFileName(string.IsNullOrWhiteSpace(doc.Id) ? Path.GetFileNameWithoutExtension(filePath) : doc.Id);
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{GeneratedRoot}/Levels/{safeName}.asset");

            var asset = ScriptableObject.CreateInstance<SigilCircuitLevelAsset>();
            asset.PopulateFromDocument(doc);
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
            Debug.Log($"[BioChemBitCodec] Imported '{doc.Title}' ({doc.Nodes.Count} nodes, {doc.Wires.Count} wires) -> {assetPath}");
            return asset;
        }

        [MenuItem("BioChemBitCodec/3. Generate Built-in 8 Levels + 4 Aquatic FASTA Assets", priority = 3)]
        public static void GenerateBuiltInAssets()
        {
            EnsureFolder(GeneratedRoot);
            EnsureFolder($"{GeneratedRoot}/Levels");
            EnsureFolder($"{GeneratedRoot}/Fasta");

            int levelCount = 0;
            foreach (var level in PuzzleLevels.All)
            {
                string path = $"{GeneratedRoot}/Levels/Level{level.Number:00}_{SanitizeFileName(level.Id)}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<SigilCircuitLevelAsset>(path);
                bool isNew = asset == null;
                if (isNew) asset = ScriptableObject.CreateInstance<SigilCircuitLevelAsset>();

                asset.PopulateFromDocument(level.ToDocument());
                if (isNew) AssetDatabase.CreateAsset(asset, path);
                else EditorUtility.SetDirty(asset);
                levelCount++;
            }

            int fastaCount = 0;
            foreach (var preset in AquaticGenePresets.All)
            {
                string path = $"{GeneratedRoot}/Fasta/{SanitizeFileName(preset.Id)}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<FastaSequenceAsset>(path);
                bool isNew = asset == null;
                if (isNew) asset = ScriptableObject.CreateInstance<FastaSequenceAsset>();

                asset.PopulateFromPreset(preset);
                if (isNew) AssetDatabase.CreateAsset(asset, path);
                else EditorUtility.SetDirty(asset);
                fastaCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BioChemBitCodec] Generated {levelCount} SigilCircuitLevelAssets and {fastaCount} Aquatic FastaSequenceAssets under {GeneratedRoot}/.");
        }

        [MenuItem("BioChemBitCodec/4. Setup Playable Puzzle Scene", priority = 4)]
        public static void SetupPuzzleScene() => CreatePuzzleScene();

        /// <summary>Sets up the puzzle scene and adds a level asset to it. Throws FormatException when it cannot be played.</summary>
        public static void AddToPuzzleScene(SigilCircuitLevelAsset level)
        {
            PuzzleLevel.FromDocument(level.ToDocument());
            PuzzleGameController puzzle = CreatePuzzleScene();
            if (puzzle == null) return;

            var serialized = new SerializedObject(puzzle);
            SerializedProperty levels = serialized.FindProperty("customLevels");
            for (int i = 0; i < levels.arraySize; i++)
                if (levels.GetArrayElementAtIndex(i).objectReferenceValue == level) return;
            levels.arraySize++;
            levels.GetArrayElementAtIndex(levels.arraySize - 1).objectReferenceValue = level;
            serialized.ApplyModifiedProperties();
        }

        private static PuzzleGameController CreatePuzzleScene()
        {
            SetupMandalaScene();
            GameObject canvas = GameObject.Find("BioChemBitCodec_MandalaCanvas");
            if (canvas == null) return null;

            GameObject game = GameObject.Find("BioChemBitCodec_PuzzleGame");
            if (game == null) game = new GameObject("BioChemBitCodec_PuzzleGame");
            if (!game.TryGetComponent(out PuzzleGameController puzzle))
                puzzle = game.AddComponent<PuzzleGameController>();

            var serialized = new SerializedObject(puzzle);
            serialized.FindProperty("mandala").objectReferenceValue = canvas.GetComponent<CodonMandalaController>();
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(puzzle);
            Selection.activeGameObject = game;
            Debug.Log("[BioChemBitCodec] Puzzle scene ready! Press Play to solve the levels.");
            return puzzle;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static string SanitizeFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "circuit";
            foreach (char c in Path.GetInvalidFileNameChars())
                raw = raw.Replace(c, '_');
            return raw.Replace(' ', '_');
        }
    }
}
