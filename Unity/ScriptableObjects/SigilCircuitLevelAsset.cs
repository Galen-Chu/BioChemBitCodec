using System;
using System.Collections.Generic;
using UnityEngine;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Serialization;

namespace BioChemBitCodec.Unity
{
    [Serializable]
    public struct UnityCircuitNode
    {
        public string id;
        public GateKind kind;
        public string codon;
        [Range(0, 63)] public byte bits;
        [Range(1, 6)] public int lineParam;
        public bool startActive;
        public Vector2 editorPosition;
    }

    [Serializable]
    public struct UnityCircuitWire
    {
        public string fromNodeId;
        public string toNodeId;
        [Range(0, 1)] public int inputSlot;
    }

    [Serializable]
    public struct UnityVictoryRule
    {
        public bool enabled;
        public string targetOutputNode;
        public string targetCodon;
        [Range(0, 64)] public int targetHexagram; // 0 = unset
        public string targetAminoAcid;
        public string requiredChannel; // e.g. "20-57"
    }

    /// <summary>
    /// Native Unity ScriptableObject asset representing a playable Sigil Circuit puzzle or Mandala generator.
    /// Round-trips losslessly with CircuitDocument JSON exported from the Web Node Editor.
    /// </summary>
    [CreateAssetMenu(
        fileName = "NewSigilCircuitLevel",
        menuName = "BioChemBitCodec/Sigil Circuit Level",
        order = 1)]
    public sealed class SigilCircuitLevelAsset : ScriptableObject
    {
        [Header("Metadata")]
        public string levelId = "custom-circuit";
        public string title = "自訂符陣關卡";
        [TextArea(2, 4)] public string description;

        [Header("Simulation & Mandala")]
        public bool useRaveMandalaCodec = false;
        [Range(1, 64)] public int maxTicks = 12;
        [Range(4, 16)] public int foldSymmetry = 12;

        [Header("Circuit Graph")]
        public List<UnityCircuitNode> nodes = new List<UnityCircuitNode>();
        public List<UnityCircuitWire> wires = new List<UnityCircuitWire>();

        [Header("Puzzle")]
        [Tooltip("Gates offered to the player besides those used by the circuit above, which is the solution.")]
        public List<GateKind> palette = new List<GateKind>();

        [Header("Victory Rule (needed to play the circuit as a puzzle)")]
        public UnityVictoryRule victory = new UnityVictoryRule { targetOutputNode = "out" };

        public ICodonHexagramCodec ResolveCodec() => useRaveMandalaCodec
            ? (ICodonHexagramCodec)RaveMandalaCodec.Instance
            : BiochemBitCodec.Instance;

        public CircuitDocument ToDocument()
        {
            var doc = new CircuitDocument
            {
                SchemaVersion = CircuitDocument.CurrentSchemaVersion,
                Id = string.IsNullOrWhiteSpace(levelId) ? name : levelId,
                Title = string.IsNullOrWhiteSpace(title) ? name : title,
                Description = description ?? string.Empty,
                Codec = useRaveMandalaCodec ? "rave" : "biochem",
                MaxTicks = Mathf.Max(1, maxTicks),
                FoldSymmetry = Mathf.Clamp(foldSymmetry, 4, 16)
            };

            foreach (var n in nodes)
            {
                doc.Nodes.Add(new CircuitNodeDto
                {
                    Id = n.id,
                    Kind = n.kind,
                    Codon = string.IsNullOrWhiteSpace(n.codon) ? null : n.codon.Trim().ToUpperInvariant(),
                    Bits = (byte)(n.bits & BitOperators.Mask6),
                    LineParam = n.lineParam <= 0 ? 6 : n.lineParam,
                    StartActive = n.startActive || n.kind == GateKind.Input,
                    X = n.editorPosition.x,
                    Y = n.editorPosition.y
                });
            }

            foreach (var w in wires)
            {
                doc.Wires.Add(new CircuitWireDto
                {
                    From = w.fromNodeId,
                    To = w.toNodeId,
                    Slot = Mathf.Clamp(w.inputSlot, 0, 1)
                });
            }

            doc.Palette.AddRange(palette);

            if (victory.enabled)
            {
                doc.Victory = new CircuitVictoryRule
                {
                    TargetOutputNode = string.IsNullOrWhiteSpace(victory.targetOutputNode) ? "out" : victory.targetOutputNode,
                    TargetCodon = string.IsNullOrWhiteSpace(victory.targetCodon) ? null : victory.targetCodon.Trim().ToUpperInvariant(),
                    TargetHexagram = victory.targetHexagram >= 1 && victory.targetHexagram <= 64 ? (int?)victory.targetHexagram : null,
                    TargetAminoAcid = string.IsNullOrWhiteSpace(victory.targetAminoAcid) ? null : victory.targetAminoAcid.Trim(),
                    RequiredChannel = string.IsNullOrWhiteSpace(victory.requiredChannel) ? null : victory.requiredChannel.Trim()
                };
            }

            return doc;
        }

        public void PopulateFromDocument(CircuitDocument doc)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));
            levelId = doc.Id;
            title = doc.Title;
            description = doc.Description;
            useRaveMandalaCodec = string.Equals(doc.Codec, "rave", StringComparison.OrdinalIgnoreCase);
            maxTicks = Mathf.Max(1, doc.MaxTicks);
            foldSymmetry = Mathf.Clamp(doc.FoldSymmetry, 4, 16);

            nodes.Clear();
            foreach (var n in doc.Nodes)
            {
                nodes.Add(new UnityCircuitNode
                {
                    id = n.Id,
                    kind = n.Kind,
                    codon = n.Codon ?? string.Empty,
                    bits = n.Bits,
                    lineParam = n.LineParam <= 0 ? 6 : n.LineParam,
                    startActive = n.StartActive || n.Kind == GateKind.Input,
                    editorPosition = new Vector2(n.X, n.Y)
                });
            }

            wires.Clear();
            foreach (var w in doc.Wires)
            {
                wires.Add(new UnityCircuitWire
                {
                    fromNodeId = w.From,
                    toNodeId = w.To,
                    inputSlot = w.Slot
                });
            }

            palette = new List<GateKind>(doc.Palette);

            if (doc.Victory != null && !doc.Victory.IsEmpty)
            {
                victory = new UnityVictoryRule
                {
                    enabled = true,
                    targetOutputNode = string.IsNullOrWhiteSpace(doc.Victory.TargetOutputNode) ? "out" : doc.Victory.TargetOutputNode,
                    targetCodon = doc.Victory.TargetCodon ?? string.Empty,
                    targetHexagram = doc.Victory.TargetHexagram ?? 0,
                    targetAminoAcid = doc.Victory.TargetAminoAcid ?? string.Empty,
                    requiredChannel = doc.Victory.RequiredChannel ?? string.Empty
                };
            }
            else
            {
                victory = new UnityVictoryRule { enabled = false, targetOutputNode = "out" };
            }
        }

        public string ToJson(bool indented = true) => CircuitJsonSerializer.ToJson(ToDocument(), indented);
    }
}
