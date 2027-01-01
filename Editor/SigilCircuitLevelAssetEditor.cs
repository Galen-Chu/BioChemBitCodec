using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Serialization;
using BioChemBitCodec.Unity;

namespace BioChemBitCodec.Editor
{
    [CustomEditor(typeof(SigilCircuitLevelAsset))]
    public sealed class SigilCircuitLevelAssetEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var asset = (SigilCircuitLevelAsset)target;
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("BioChemBitCodec Tools", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("▶ Run Verification Test"))
                {
                    CircuitDocument doc = asset.ToDocument();
                    CircuitSimulationResult sim = doc.Simulate();
                    bool passed = doc.Victory == null || doc.Victory.Evaluate(sim);
                    string outSummary = sim.FinalSnapshot.Nodes.TryGetValue(
                        doc.Victory?.TargetOutputNode ?? "out", out var st)
                        ? $"#{st.Hexagram.Number} {st.Hexagram.NameZh} ({st.Codon.Rna} / {st.AminoAcid.Code3})"
                        : "(no 'out' node)";

                    Debug.Log(
                        $"[BioChemBitCodec QA] '{asset.title}' | Converged={sim.Converged} | " +
                        $"Victory={passed} | Output={outSummary} | Channels={sim.FinalSnapshot.CompletedChannels.Count}");
                }

                if (GUILayout.Button("⬇ Export Web JSON..."))
                {
                    string savePath = EditorUtility.SaveFilePanel(
                        "Export Sigil Circuit JSON",
                        "",
                        $"{asset.levelId}.json",
                        "json");
                    if (!string.IsNullOrEmpty(savePath))
                    {
                        File.WriteAllText(savePath, asset.ToJson(indented: true));
                        Debug.Log($"[BioChemBitCodec] Exported '{asset.title}' JSON -> {savePath}");
                    }
                }
            }

            if (GUILayout.Button("Add to Puzzle Scene"))
            {
                try
                {
                    BioChemBitCodecEditorMenu.AddToPuzzleScene(asset);
                }
                catch (FormatException e)
                {
                    EditorUtility.DisplayDialog("Level Cannot Be Played", e.Message, "OK");
                }
            }
        }
    }
}
