using System;
using System.Collections.Generic;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Serialization
{
    public sealed class CircuitNodeDto
    {
        public string Id { get; set; }
        public GateKind Kind { get; set; }
        public string Codon { get; set; } // Optional for Input nodes (preferred human-readable form)
        public byte Bits { get; set; }
        public int LineParam { get; set; } = 6;
        public bool StartActive { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
    }

    public sealed class CircuitWireDto
    {
        public string From { get; set; }
        public string To { get; set; }
        public int Slot { get; set; }
    }

    public sealed class CircuitVictoryRule
    {
        public string TargetOutputNode { get; set; } = "out";
        public string TargetCodon { get; set; }
        public int? TargetHexagram { get; set; }
        public string TargetAminoAcid { get; set; }
        public string RequiredChannel { get; set; } // e.g. "20-57"

        public bool IsEmpty =>
            string.IsNullOrWhiteSpace(TargetCodon) &&
            !TargetHexagram.HasValue &&
            string.IsNullOrWhiteSpace(TargetAminoAcid) &&
            string.IsNullOrWhiteSpace(RequiredChannel);

        public bool Evaluate(CircuitSimulationResult sim)
        {
            if (sim == null) return false;
            if (IsEmpty) return true;

            var snap = sim.FinalSnapshot;
            string outId = string.IsNullOrWhiteSpace(TargetOutputNode) ? "out" : TargetOutputNode;

            if (!string.IsNullOrWhiteSpace(TargetCodon) || TargetHexagram.HasValue || !string.IsNullOrWhiteSpace(TargetAminoAcid))
            {
                if (!snap.Nodes.TryGetValue(outId, out var st)) return false;

                if (!string.IsNullOrWhiteSpace(TargetCodon))
                {
                    var expected = Codon.Parse(TargetCodon);
                    if (!st.Codon.Equals(expected)) return false;
                }
                if (TargetHexagram.HasValue && st.Hexagram.Number != TargetHexagram.Value)
                    return false;
                if (!string.IsNullOrWhiteSpace(TargetAminoAcid) &&
                    !string.Equals(st.AminoAcid.Code3, TargetAminoAcid, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(st.AminoAcid.Code1.ToString(), TargetAminoAcid, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            if (!string.IsNullOrWhiteSpace(RequiredChannel))
            {
                bool found = false;
                foreach (var ch in snap.CompletedChannels)
                {
                    if (string.Equals(ch.ToString(), RequiredChannel.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Portable JSON document representing a custom Sigil Circuit level shared between
    /// the interactive Web Node Editor and Unity (CodonMandalaController).
    /// </summary>
    public sealed class CircuitDocument
    {
        public const string CurrentSchemaVersion = "1.0";

        public string SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string Id { get; set; } = "custom-circuit";
        public string Title { get; set; } = "Custom Sigil Circuit";
        public string Description { get; set; } = string.Empty;
        public string Codec { get; set; } = "biochem"; // "biochem" or "rave"
        public int MaxTicks { get; set; } = 12;
        public int FoldSymmetry { get; set; } = 12;
        public List<CircuitNodeDto> Nodes { get; set; } = new List<CircuitNodeDto>();
        public List<CircuitWireDto> Wires { get; set; } = new List<CircuitWireDto>();
        public CircuitVictoryRule Victory { get; set; }
        /// <summary>Gates offered to the player besides those of the solution. Optional.</summary>
        public List<GateKind> Palette { get; set; } = new List<GateKind>();

        public ICodonHexagramCodec ResolveCodec() =>
            string.Equals(Codec, "rave", StringComparison.OrdinalIgnoreCase)
                ? (ICodonHexagramCodec)RaveMandalaCodec.Instance
                : BiochemBitCodec.Instance;

        public CircuitGraph ToGraph(ICodonHexagramCodec overrideCodec = null)
        {
            ICodonHexagramCodec codec = overrideCodec ?? ResolveCodec();
            var graph = new CircuitGraph();

            foreach (var n in Nodes)
            {
                byte bits = n.Bits;
                if (!string.IsNullOrWhiteSpace(n.Codon))
                    bits = codec.Encode(Codon.Parse(n.Codon));

                graph.AddNode(new CircuitNode(
                    n.Id,
                    n.Kind,
                    bits,
                    n.LineParam <= 0 ? 6 : n.LineParam,
                    n.StartActive || n.Kind == GateKind.Input));
            }

            foreach (var w in Wires)
            {
                graph.Connect(w.From, w.To, w.Slot);
            }

            return graph;
        }

        public CircuitSimulationResult Simulate(ICodonHexagramCodec overrideCodec = null)
        {
            ICodonHexagramCodec codec = overrideCodec ?? ResolveCodec();
            return ToGraph(codec).Simulate(Math.Max(1, MaxTicks), codec);
        }

        public static CircuitDocument FromGraph(
            CircuitGraph graph,
            string id = "custom-circuit",
            string title = "Custom Sigil Circuit",
            string description = "",
            ICodonHexagramCodec codec = null,
            int maxTicks = 12,
            int foldSymmetry = 12,
            CircuitVictoryRule victory = null)
        {
            if (graph == null) throw new ArgumentNullException(nameof(graph));
            codec = codec ?? BiochemBitCodec.Instance;

            var doc = new CircuitDocument
            {
                Id = id,
                Title = title,
                Description = description ?? string.Empty,
                Codec = codec is RaveMandalaCodec ? "rave" : "biochem",
                MaxTicks = maxTicks,
                FoldSymmetry = foldSymmetry,
                Victory = victory
            };

            // Assign deterministic layered (x, y) coordinates so exported levels look clean in the Node Editor
            var inputs = new List<CircuitNode>();
            var gates = new List<CircuitNode>();
            var outputs = new List<CircuitNode>();

            foreach (var kv in graph.Nodes)
            {
                if (kv.Value.Kind == GateKind.Input) inputs.Add(kv.Value);
                else if (kv.Value.Kind == GateKind.Output) outputs.Add(kv.Value);
                else gates.Add(kv.Value);
            }

            AddColumn(doc.Nodes, inputs, 90f, codec);
            AddColumn(doc.Nodes, gates, 300f, codec);
            AddColumn(doc.Nodes, outputs, 520f, codec);

            foreach (var w in graph.Wires)
            {
                doc.Wires.Add(new CircuitWireDto
                {
                    From = w.FromNodeId,
                    To = w.ToNodeId,
                    Slot = w.InputSlot
                });
            }

            return doc;
        }

        private static void AddColumn(List<CircuitNodeDto> target, List<CircuitNode> col, float x, ICodonHexagramCodec codec)
        {
            float spacing = 96f;
            float startY = 80f;
            for (int i = 0; i < col.Count; i++)
            {
                var n = col[i];
                target.Add(new CircuitNodeDto
                {
                    Id = n.Id,
                    Kind = n.Kind,
                    Codon = n.Kind == GateKind.Input ? codec.Decode(n.InitialBits).Rna : null,
                    Bits = n.InitialBits,
                    LineParam = n.LineParam,
                    StartActive = n.StartActive,
                    X = x + (col.Count > 3 && i % 2 == 1 ? 65f : 0f),
                    Y = startY + i * spacing
                });
            }
        }
    }

    public static class CircuitJsonSerializer
    {
        public static string ToJson(CircuitDocument doc, bool indented = true)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            var nodesList = new List<object>(doc.Nodes.Count);
            foreach (var n in doc.Nodes)
            {
                var nodeObj = new Dictionary<string, object>
                {
                    ["id"] = n.Id,
                    ["kind"] = n.Kind.ToString(),
                    ["bits"] = (int)n.Bits,
                    ["lineParam"] = n.LineParam,
                    ["startActive"] = n.StartActive,
                    ["x"] = Math.Round(n.X, 1),
                    ["y"] = Math.Round(n.Y, 1)
                };
                if (!string.IsNullOrWhiteSpace(n.Codon))
                    nodeObj["codon"] = n.Codon;
                nodesList.Add(nodeObj);
            }

            var wiresList = new List<object>(doc.Wires.Count);
            foreach (var w in doc.Wires)
            {
                wiresList.Add(new Dictionary<string, object>
                {
                    ["from"] = w.From,
                    ["to"] = w.To,
                    ["slot"] = w.Slot
                });
            }

            var root = new Dictionary<string, object>
            {
                ["schemaVersion"] = string.IsNullOrWhiteSpace(doc.SchemaVersion) ? CircuitDocument.CurrentSchemaVersion : doc.SchemaVersion,
                ["id"] = doc.Id ?? "custom-circuit",
                ["title"] = doc.Title ?? "Custom Sigil Circuit",
                ["description"] = doc.Description ?? string.Empty,
                ["codec"] = string.IsNullOrWhiteSpace(doc.Codec) ? "biochem" : doc.Codec,
                ["maxTicks"] = doc.MaxTicks,
                ["foldSymmetry"] = doc.FoldSymmetry,
                ["nodes"] = nodesList,
                ["wires"] = wiresList
            };

            if (doc.Palette.Count > 0)
            {
                var palette = new List<object>(doc.Palette.Count);
                foreach (var kind in doc.Palette) palette.Add(kind.ToString());
                root["palette"] = palette;
            }

            if (doc.Victory != null && !doc.Victory.IsEmpty)
            {
                var v = new Dictionary<string, object>
                {
                    ["targetOutputNode"] = string.IsNullOrWhiteSpace(doc.Victory.TargetOutputNode) ? "out" : doc.Victory.TargetOutputNode
                };
                if (!string.IsNullOrWhiteSpace(doc.Victory.TargetCodon)) v["targetCodon"] = doc.Victory.TargetCodon;
                if (doc.Victory.TargetHexagram.HasValue) v["targetHexagram"] = doc.Victory.TargetHexagram.Value;
                if (!string.IsNullOrWhiteSpace(doc.Victory.TargetAminoAcid)) v["targetAminoAcid"] = doc.Victory.TargetAminoAcid;
                if (!string.IsNullOrWhiteSpace(doc.Victory.RequiredChannel)) v["requiredChannel"] = doc.Victory.RequiredChannel;
                root["victory"] = v;
            }

            return MinimalJson.Serialize(root, indented);
        }

        /// <summary>Reads and validates a circuit. Throws <see cref="FormatException"/> naming the first problem found.</summary>
        public static CircuitDocument FromJson(string json)
        {
            var root = MinimalJson.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("Circuit JSON root must be an object.");

            var doc = new CircuitDocument
            {
                SchemaVersion = GetString(root, "schemaVersion", CircuitDocument.CurrentSchemaVersion),
                Id = GetString(root, "id", "custom-circuit"),
                Title = GetString(root, "title", "Custom Sigil Circuit"),
                Description = GetString(root, "description", string.Empty),
                Codec = GetString(root, "codec", "biochem"),
                MaxTicks = GetInt(root, "maxTicks", 12),
                FoldSymmetry = GetInt(root, "foldSymmetry", 12)
            };

            if (root.TryGetValue("nodes", out var nodesObj) && nodesObj is List<object> nodeList)
            {
                foreach (var item in nodeList)
                {
                    var d = item as Dictionary<string, object>;
                    if (d == null) continue;
                    GateKind kind = ParseKind(GetString(d, "kind", "Output"));

                    doc.Nodes.Add(new CircuitNodeDto
                    {
                        Id = GetString(d, "id", string.Empty),
                        Kind = kind,
                        Codon = GetString(d, "codon", null),
                        Bits = (byte)(GetInt(d, "bits", 0) & BitOperators.Mask6),
                        LineParam = GetInt(d, "lineParam", 6),
                        StartActive = GetBool(d, "startActive", kind == GateKind.Input),
                        X = (float)GetDouble(d, "x", 0),
                        Y = (float)GetDouble(d, "y", 0)
                    });
                }
            }

            if (root.TryGetValue("wires", out var wiresObj) && wiresObj is List<object> wireList)
            {
                foreach (var item in wireList)
                {
                    var d = item as Dictionary<string, object>;
                    if (d == null) continue;
                    doc.Wires.Add(new CircuitWireDto
                    {
                        From = GetString(d, "from", string.Empty),
                        To = GetString(d, "to", string.Empty),
                        Slot = GetInt(d, "slot", 0)
                    });
                }
            }

            if (root.TryGetValue("palette", out var paletteObj) && paletteObj is List<object> paletteList)
                foreach (var item in paletteList) doc.Palette.Add(ParseKind(item as string));

            if (root.TryGetValue("victory", out var vObj) && vObj is Dictionary<string, object> vd)
            {
                doc.Victory = new CircuitVictoryRule
                {
                    TargetOutputNode = GetString(vd, "targetOutputNode", "out"),
                    TargetCodon = GetString(vd, "targetCodon", null),
                    TargetHexagram = vd.ContainsKey("targetHexagram") && vd["targetHexagram"] != null
                        ? (int?)GetInt(vd, "targetHexagram", 0)
                        : null,
                    TargetAminoAcid = GetString(vd, "targetAminoAcid", null),
                    RequiredChannel = GetString(vd, "requiredChannel", null)
                };
            }

            Validate(doc);
            return doc;
        }

        // Everything here would otherwise only fail, or silently do nothing, once the circuit is simulated
        private static void Validate(CircuitDocument doc)
        {
            string major = CircuitDocument.CurrentSchemaVersion.Split('.')[0];
            if (doc.SchemaVersion.Split('.')[0] != major)
                throw new FormatException($"Unsupported schemaVersion '{doc.SchemaVersion}', expected {CircuitDocument.CurrentSchemaVersion}.");
            if (doc.Nodes.Count == 0) throw new FormatException("The circuit has no nodes.");

            var ids = new HashSet<string>();
            foreach (var n in doc.Nodes)
            {
                if (string.IsNullOrWhiteSpace(n.Id)) throw new FormatException("A node has no id.");
                if (!ids.Add(n.Id)) throw new FormatException($"Duplicate node id '{n.Id}'.");
                if (!string.IsNullOrWhiteSpace(n.Codon)) CheckCodon(n.Codon, $"Node '{n.Id}'");
                if (n.Kind == GateKind.FlipLine && n.LineParam > 6)
                    throw new FormatException($"Node '{n.Id}' has lineParam {n.LineParam}, expected 1..6.");
            }

            foreach (var w in doc.Wires)
            {
                if (!ids.Contains(w.From)) throw new FormatException($"A wire starts at unknown node '{w.From}'.");
                if (!ids.Contains(w.To)) throw new FormatException($"A wire ends at unknown node '{w.To}'.");
                if (w.Slot < 0 || w.Slot > 1)
                    throw new FormatException($"The wire '{w.From}' -> '{w.To}' has slot {w.Slot}, expected 0 or 1.");
            }

            foreach (var kind in doc.Palette)
                if (kind == GateKind.Input || kind == GateKind.Output)
                    throw new FormatException($"The palette contains '{kind}', which is not a gate.");

            if (doc.Victory == null) return;
            if (!string.IsNullOrWhiteSpace(doc.Victory.TargetCodon)) CheckCodon(doc.Victory.TargetCodon, "victory.targetCodon");
            if (doc.Victory.TargetHexagram < 1 || doc.Victory.TargetHexagram > 64)
                throw new FormatException($"victory.targetHexagram is {doc.Victory.TargetHexagram}, expected 1..64.");
        }

        private static GateKind ParseKind(string text)
        {
            if (string.Equals(text, "ZongRev", StringComparison.OrdinalIgnoreCase)) return GateKind.ZongReverse; // legacy Web Node Editor name
            if (!Enum.TryParse<GateKind>(text, ignoreCase: true, out var kind) || !Enum.IsDefined(typeof(GateKind), kind))
                throw new FormatException($"Unknown GateKind '{text}'.");
            return kind;
        }

        private static void CheckCodon(string codon, string where)
        {
            try { Codon.Parse(codon); }
            catch (ArgumentException) { throw new FormatException($"{where}: '{codon}' is not a codon."); }
        }

        private static string GetString(Dictionary<string, object> d, string key, string fallback) =>
            d.TryGetValue(key, out var val) && val is string s ? s : fallback;

        private static int GetInt(Dictionary<string, object> d, string key, int fallback) =>
            d.TryGetValue(key, out var val) && val is double num ? (int)Math.Round(num) : fallback;

        private static double GetDouble(Dictionary<string, object> d, string key, double fallback) =>
            d.TryGetValue(key, out var val) && val is double num ? num : fallback;

        private static bool GetBool(Dictionary<string, object> d, string key, bool fallback) =>
            d.TryGetValue(key, out var val) && val is bool b ? b : fallback;
    }
}
