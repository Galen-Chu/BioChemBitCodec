using System;
using System.Collections.Generic;
using BioChemBitCodec.Core;
using BioChemBitCodec.Serialization;

namespace BioChemBitCodec.Circuits
{
    public sealed class PuzzleLevel
    {
        public int Number { get; }
        public string Id { get; }
        public string TitleZh { get; }
        public string TitleEn { get; }
        public string PromptZh { get; }
        public string PromptEn { get; }
        public Func<CircuitGraph> BuildReferenceSolution { get; }
        public Func<CircuitSimulationResult, bool> VerifyVictory { get; }

        /// <summary>Gate kinds the player may place, including distractors.</summary>
        public IReadOnlyList<GateKind> Palette { get; }

        /// <summary>Most gates the player may place: the number used by the reference solution.</summary>
        public int GateLimit { get; }

        /// <summary>True for levels made from a circuit document instead of the eight built-in ones.</summary>
        public bool IsCustom => _document != null;

        private readonly Func<CircuitVictoryRule> _victoryRule;
        private CircuitDocument _document;

        /// <summary>Returns a fresh, serializable victory rule so exported JSON / ScriptableObjects stay winnable and losable.</summary>
        public CircuitVictoryRule CreateVictoryRule() => _victoryRule?.Invoke();

        /// <summary>Converts the reference solution (including its victory rule) into a portable circuit document.</summary>
        /// <remarks>A custom level returns a copy of its own document; the arguments apply to built-in levels.</remarks>
        public CircuitDocument ToDocument(bool useEnglish = false, int maxTicks = 12, int foldSymmetry = 12)
        {
            if (_document != null) return Copy(_document);
            CircuitDocument doc = CircuitDocument.FromGraph(
                BuildReferenceSolution(), Id, GetTitle(useEnglish), GetPrompt(useEnglish),
                BiochemBitCodec.Instance, maxTicks, foldSymmetry, CreateVictoryRule());
            doc.Palette.AddRange(Palette);
            return doc;
        }

        /// <summary>
        /// Makes a playable level from a designed circuit. The circuit is the solution: its inputs and outputs stay on the
        /// board, its gates set the gate limit and, together with <see cref="CircuitDocument.Palette"/>, the gates on offer.
        /// Throws <see cref="FormatException"/> with the reason when the player could not solve it, or has nothing to solve.
        /// </summary>
        public static PuzzleLevel FromDocument(CircuitDocument document, int number = 1)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            CircuitDocument doc = Copy(document);
            if (doc.Victory == null) throw new FormatException("The circuit has no victory rule.");

            bool checksOutput = !string.IsNullOrWhiteSpace(doc.Victory.TargetCodon) || doc.Victory.TargetHexagram.HasValue ||
                                !string.IsNullOrWhiteSpace(doc.Victory.TargetAminoAcid);
            if (checksOutput && !doc.Nodes.Exists(n => n.Id == doc.Victory.TargetOutputNode && n.Kind == GateKind.Output))
                throw new FormatException($"The victory rule reads '{doc.Victory.TargetOutputNode}', which is not an output node.");

            var kinds = new SortedSet<GateKind>(doc.Palette);
            foreach (var node in doc.Nodes)
                if (node.Kind != GateKind.Input && node.Kind != GateKind.Output) kinds.Add(node.Kind);

            var level = new PuzzleLevel(
                number, doc.Id, doc.Title, doc.Title, doc.Description,
                () => doc.ToGraph(), result => result.Converged && doc.Victory.Evaluate(result),
                doc.Description, () => Copy(doc).Victory, new List<GateKind>(kinds).ToArray())
            { _document = doc };

            var session = new PuzzleSession(level);
            if (session.IsSolved) throw new FormatException("The level is already solved before any gate is placed.");
            session.PlaceSolution();
            if (!session.IsSolved)
                throw new FormatException("The circuit does not meet its own victory rule when a player builds it. Gates cannot start active.");
            return level;
        }

        private static CircuitDocument Copy(CircuitDocument doc) => CircuitJsonSerializer.FromJson(CircuitJsonSerializer.ToJson(doc));

        public string GetTitle(bool useEnglish) => useEnglish ? TitleEn : TitleZh;
        public string GetPrompt(bool useEnglish) => useEnglish ? PromptEn : PromptZh;

        public PuzzleLevel(
            int number, string id, string titleEn, string titleZh, string promptZh,
            Func<CircuitGraph> buildReferenceSolution,
            Func<CircuitSimulationResult, bool> verifyVictory,
            string promptEn = "",
            Func<CircuitVictoryRule> victoryRule = null,
            params GateKind[] palette)
        {
            Number = number;
            Id = id;
            TitleEn = titleEn;
            TitleZh = titleZh;
            PromptZh = promptZh;
            PromptEn = string.IsNullOrEmpty(promptEn) ? promptZh : promptEn;
            BuildReferenceSolution = buildReferenceSolution;
            VerifyVictory = verifyVictory;
            _victoryRule = victoryRule;
            Palette = palette;
            foreach (var node in buildReferenceSolution().Nodes.Values)
                if (node.Kind != GateKind.Input && node.Kind != GateKind.Output) GateLimit++;
        }
    }

    /// <summary>
    /// 8 progressive, QA-verified puzzle levels introducing DNA codons, I Ching 6-bit operators,
    /// Wobble synonymous shortcuts, Astrological Aspect logic gates, and Human Design channel ignition.
    /// </summary>
    public static class PuzzleLevels
    {
        public static IReadOnlyList<PuzzleLevel> All { get; } = new List<PuzzleLevel>
        {
            new PuzzleLevel(
                1, "cuo-complement",
                "Mirror Strand", "錯卦互補鏈",
                "將起始密碼子 AUG（#25 天雷無妄）轉為互補股 UAC（#46 地風升，酪胺酸 Tyr）。",
                () => new CircuitGraph()
                    .AddInput("in", "AUG")
                    .AddGate("cuo", GateKind.CuoNot)
                    .AddOutput("out")
                    .Connect("in", "cuo")
                    .Connect("cuo", "out"),
                res => res.FinalSnapshot.Nodes.TryGetValue("out", out var o) &&
                       o.Codon.Rna == "UAC" && o.Hexagram.Number == 46,
                "Invert start codon AUG (#25 Innocence) through Cuo (NOT) into its Watson-Crick complement UAC (#46 Pushing Upward, Tyr).",
                () => new CircuitVictoryRule { TargetCodon = "UAC", TargetHexagram = 46 },
                GateKind.CuoNot, GateKind.ZongReverse, GateKind.FlipLine
            ),
            new PuzzleLevel(
                2, "wobble-synonymous",
                "Silent Top Line", "上爻擺動・同義捷徑",
                "對 UUU（苯丙胺酸 Phe）施作單爻變換，改變卦象但維持相同胺基酸（同義突變）。",
                () => new CircuitGraph()
                    .AddInput("in", "UUU")
                    .AddGate("wobble", GateKind.FlipLine, lineParam: 6)
                    .AddOutput("out")
                    .Connect("in", "wobble")
                    .Connect("wobble", "out"),
                res => res.FinalSnapshot.Nodes.TryGetValue("out", out var o) &&
                       res.FinalSnapshot.Nodes.TryGetValue("in", out var i) &&
                       o.Hexagram.Number != i.Hexagram.Number &&
                       o.AminoAcid.Code3 == "Phe" &&
                       o.MutationFromInputA == MutationKind.Identical // Output copies wobble
                       && res.FinalSnapshot.Nodes.TryGetValue("wobble", out var w) &&
                       w.MutationFromInputA == MutationKind.Synonymous,
                "Flip the top line (Line 6) of UUU (Phe) to transform the hexagram and Mandala geometry while preserving Phe via 3rd-base Wobble.",
                () => new CircuitVictoryRule { TargetCodon = "UUC", TargetAminoAcid = "Phe" },
                GateKind.FlipLine, GateKind.CuoNot, GateKind.ZongReverse
            ),
            new PuzzleLevel(
                3, "escape-lethal-stop",
                "Rescue From Stop", "一爻回生・逃離終止碼",
                "UGA 為終止密碼子（STOP）；僅翻轉最頂端上爻即可救回色胺酸 Trp（UGG）。",
                () => new CircuitGraph()
                    .AddInput("in", "UGA")
                    .AddGate("rescue", GateKind.FlipLine, lineParam: 6)
                    .AddOutput("out")
                    .Connect("in", "rescue")
                    .Connect("rescue", "out"),
                res => res.FinalSnapshot.Nodes.TryGetValue("out", out var o) &&
                       !o.AminoAcid.IsStop && o.AminoAcid.Code3 == "Trp",
                "UGA is a STOP codon; flip only the top line (Line 6) to rescue Tryptophan (UGG, Trp).",
                () => new CircuitVictoryRule { TargetAminoAcid = "Trp" },
                GateKind.FlipLine, GateKind.CuoNot, GateKind.HuNuclear
            ),
            new PuzzleLevel(
                4, "nuclear-hexagram",
                "Nuclear Core", "互卦抽核",
                "自 #25 天雷無妄（AUG）抽取互卦（中四爻重組），觀測內部潛藏卦象 #53 風山漸。",
                () => new CircuitGraph()
                    .AddInput("in", "AUG")
                    .AddGate("hu", GateKind.HuNuclear)
                    .AddOutput("out")
                    .Connect("in", "hu")
                    .Connect("hu", "out"),
                res => res.FinalSnapshot.Nodes.TryGetValue("out", out var o) &&
                       o.Hexagram.Number == 53,
                "Extract the Nuclear Hexagram (Hu) from #25 Innocence (AUG) to reveal its hidden core #53 Development.",
                () => new CircuitVictoryRule { TargetHexagram = 53 },
                GateKind.HuNuclear, GateKind.ZongReverse, GateKind.CuoNot, GateKind.FlipLine
            ),
            new PuzzleLevel(
                5, "opposition-xor",
                "Opposition Synthesis", "對相 180°・乾坤融合",
                "以對相閘（XOR）融合 AUG 與 UAC，驗證互補雙股對衝產生純陽 #1 乾為天（GGG，Gly）。",
                () => new CircuitGraph()
                    .AddInput("a", "AUG")
                    .AddInput("b", "UAC")
                    .AddGate("xor", GateKind.OppositionXor)
                    .AddOutput("out")
                    .Connect("a", "xor", 0)
                    .Connect("b", "xor", 1)
                    .Connect("xor", "out"),
                res => res.FinalSnapshot.Nodes.TryGetValue("out", out var o) &&
                       o.Hexagram.Number == 1 && o.Codon.Rna == "GGG",
                "Combine complementary strands AUG and UAC via Opposition (180° XOR) to synthesize pure Yang #1 The Creative (GGG, Gly).",
                () => new CircuitVictoryRule { TargetCodon = "GGG", TargetHexagram = 1 },
                GateKind.OppositionXor, GateKind.ConjunctionAnd, GateKind.SextileXnor
            ),
            new PuzzleLevel(
                6, "zong-inversion",
                "Inverted Polarity", "綜卦顛倒",
                "將 #11 地天泰 施作綜卦（上下反轉）化為 #12 天地否，觀察陰陽極性反轉。",
                () => new CircuitGraph()
                    .AddInput("in", BiochemBitCodec.Instance.ToCodon(11).Rna)
                    .AddGate("zong", GateKind.ZongReverse)
                    .AddOutput("out")
                    .Connect("in", "zong")
                    .Connect("zong", "out"),
                res => res.FinalSnapshot.Nodes.TryGetValue("out", out var o) &&
                       o.Hexagram.Number == 12,
                "Apply Zong (6-bit reversal) to #11 Peace to invert it into #12 Standstill.",
                () => new CircuitVictoryRule { TargetHexagram = 12 },
                GateKind.ZongReverse, GateKind.HuNuclear, GateKind.FlipLine
            ),
            new PuzzleLevel(
                7, "channel-34-57-power",
                "Channel of Power", "點亮力量通道 34-57",
                "自閘門 34（雷天大壯）出發，經符陣推演出閘門 57（巽為風），同時接通人類圖 34-57 通道並定義薦骨與直覺中心。",
                () =>
                {
                    // #34 = 0b001_111 (15) -> #57 = 0b110_110 (54); XOR mask = 0b111_001 (57) -> flips lines 1,4,5,6
                    // Clean 2-gate solution: Input(#34) + Input(#34 ^ #57) -> OppositionXor -> #57!
                    byte b34 = HexagramTable.FromNumber(34).Bits;
                    byte b57 = HexagramTable.FromNumber(57).Bits;
                    byte key = (byte)(b34 ^ b57);
                    return new CircuitGraph()
                        .AddInput("g34", BiochemBitCodec.Instance.Decode(b34).Rna)
                        .AddInput("key", BiochemBitCodec.Instance.Decode(key).Rna)
                        .AddGate("xor", GateKind.OppositionXor)
                        .AddOutput("out")
                        .Connect("g34", "xor", 0)
                        .Connect("key", "xor", 1)
                        .Connect("xor", "out");
                },
                res =>
                {
                    bool hasChannel = false;
                    foreach (var ch in res.FinalSnapshot.CompletedChannels)
                        if (ch.GateA == 34 && ch.GateB == 57) hasChannel = true;
                    return hasChannel &&
                           res.FinalSnapshot.DefinedCenters is HashSet<BodyCenter> set &&
                           set.Contains(BodyCenter.Sacral) && set.Contains(BodyCenter.Spleen);
                },
                "Start from Gate 34 (Power of the Great) and XOR with a phase key to emit Gate 57 (The Gentle Wind), igniting Human Design Channel 34-57 (Sacral–Spleen).",
                () => new CircuitVictoryRule { TargetHexagram = 57, RequiredChannel = "34-57" },
                GateKind.OppositionXor, GateKind.TrineOr, GateKind.ConjunctionAnd
            ),
            new PuzzleLevel(
                8, "tri-strand-mandala",
                "Tri-Strand Brainwave", "三股共鳴・點亮腦波通道 20-57",
                "將起始碼 AUG（#25）分流至錯卦（#46）與互卦（#53）：兩者以三分相（OR）合流得 #57 巽為風，同時將 #53 翻轉三爻得 #20 風地觀，點亮人類圖 20-57 腦波通道。",
                () => new CircuitGraph()
                    .AddInput("start", "AUG")
                    .AddGate("cuo", GateKind.CuoNot)
                    .AddGate("hu", GateKind.HuNuclear)
                    .AddGate("trine", GateKind.TrineOr)
                    .AddGate("flip3", GateKind.FlipLine, lineParam: 3)
                    .AddOutput("out")
                    .Connect("start", "cuo")
                    .Connect("start", "hu")
                    .Connect("cuo", "trine", 0)
                    .Connect("hu", "trine", 1)
                    .Connect("hu", "flip3")
                    .Connect("trine", "out"),
                res =>
                {
                    bool has2057 = false;
                    foreach (var ch in res.FinalSnapshot.CompletedChannels)
                        if (ch.GateA == 20 && ch.GateB == 57) has2057 = true;
                    return res.Converged &&
                           has2057 &&
                           res.FinalSnapshot.Nodes.TryGetValue("out", out var o) &&
                           o.Hexagram.Number == 57;
                },
                "Branch AUG (#25) into Cuo (#46) and Hu (#53); merge via Trine (120° OR) to reach #57 while flipping Line 3 on #53 to emit #20, igniting Channel 20-57 (Brainwave).",
                () => new CircuitVictoryRule { TargetHexagram = 57, RequiredChannel = "20-57" },
                GateKind.CuoNot, GateKind.HuNuclear, GateKind.FlipLine, GateKind.TrineOr, GateKind.OppositionXor
            )
        };
    }
}
