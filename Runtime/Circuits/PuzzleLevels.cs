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

        /// <summary>True for levels made from a circuit document instead of the built-in ones.</summary>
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
    /// Twelve progressive, QA-verified puzzle levels introducing DNA codons, I Ching 6-bit operators,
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
            ),
            new PuzzleLevel(
                9, "square-mirror",
                "Square Mirror", "四分相自照",
                "這一關沒有錯卦閘。將 AUG（#25 天雷無妄）同時接到四分相閘（NAND）的兩個輸入埠，映出互補股 UAC（#46 地風升）。",
                () => new CircuitGraph()
                    .AddInput("a", "AUG")
                    .AddGate("self", GateKind.SquareNand)
                    .AddOutput("out")
                    .Connect("a", "self", 0)
                    .Connect("a", "self", 1)
                    .Connect("self", "out"),
                res => Meets(res, new CircuitVictoryRule { TargetCodon = "UAC", TargetHexagram = 46 }),
                "There is no Cuo gate here. Feed AUG (#25 Innocence) into both inputs of a Square gate (90° NAND) to mirror it into its complement UAC (#46 Pushing Upward).",
                () => new CircuitVictoryRule { TargetCodon = "UAC", TargetHexagram = 46 },
                GateKind.SquareNand, GateKind.ConjunctionAnd, GateKind.TrineOr
            ),
            new PuzzleLevel(
                10, "sextile-inspiration",
                "Where Strands Agree", "六分相・點亮啟發通道 1-8",
                "以六分相（XNOR）找出 UUU（#64 火水未濟）與 AAC（#36 地火明夷）相同的爻，得到 #8 水地比；再用四分相（NAND）化為純陽 #1 乾為天，點亮人類圖 1-8 啟發通道。",
                () => new CircuitGraph()
                    .AddInput("a", "UUU")
                    .AddInput("b", "AAC")
                    .AddGate("agree", GateKind.SextileXnor)
                    .AddGate("square", GateKind.SquareNand)
                    .AddOutput("out")
                    .Connect("a", "agree", 0)
                    .Connect("b", "agree", 1)
                    .Connect("a", "square", 0)
                    .Connect("agree", "square", 1)
                    .Connect("square", "out"),
                res => Meets(res, new CircuitVictoryRule { TargetHexagram = 1, RequiredChannel = "1-8" }),
                "Use Sextile (60° XNOR) to find where UUU (#64 Before Completion) and AAC (#36 Darkening of the Light) agree: #8 Holding Together. Then reach pure Yang #1 The Creative via Square (90° NAND), igniting Channel 1-8 (Inspiration).",
                () => new CircuitVictoryRule { TargetHexagram = 1, RequiredChannel = "1-8" },
                GateKind.SextileXnor, GateKind.SquareNand, GateKind.ConjunctionAnd, GateKind.TrineOr
            ),
            new PuzzleLevel(
                11, "double-square-mutation",
                "Two Squares Make a Union", "負負得正・點亮突變通道 3-60",
                "起始碼 AUG（#25 天雷無妄）與 GCA（#60 水澤節）共有的陽爻就是 #3 水雷屯（ACA）。這裡沒有合相閘（AND），請用四分相（NAND）組出它，點亮人類圖 3-60 突變通道。",
                () => new CircuitGraph()
                    .AddInput("a", "AUG")
                    .AddInput("b", "GCA")
                    .AddGate("square", GateKind.SquareNand)
                    .AddGate("undo", GateKind.SquareNand)
                    .AddOutput("out")
                    .Connect("a", "square", 0)
                    .Connect("b", "square", 1)
                    .Connect("square", "undo", 0)
                    .Connect("square", "undo", 1)
                    .Connect("undo", "out"),
                res => Meets(res, new CircuitVictoryRule { TargetHexagram = 3, RequiredChannel = "3-60" }),
                "The Yang lines shared by start codon AUG (#25 Innocence) and GCA (#60 Limitation) form #3 Difficulty at the Beginning (ACA). There is no Conjunction gate (AND): build it from Square gates (90° NAND) to ignite Channel 3-60 (Mutation).",
                () => new CircuitVictoryRule { TargetHexagram = 3, RequiredChannel = "3-60" },
                GateKind.SquareNand, GateKind.TrineOr, GateKind.SextileXnor
            ),
            new PuzzleLevel(
                12, "four-squares",
                "Four Squares", "四重四分相・點亮抽象通道 47-64",
                "用四個四分相閘（NAND）重現對相（XOR）：由 UUU（#64 火水未濟）與 CCG（#20 風地觀）得到 UUA（#47 澤水困），點亮人類圖 47-64 抽象通道。",
                () => new CircuitGraph()
                    .AddInput("a", "UUU")
                    .AddInput("b", "CCG")
                    .AddGate("base", GateKind.SquareNand)
                    .AddGate("left", GateKind.SquareNand)
                    .AddGate("right", GateKind.SquareNand)
                    .AddGate("join", GateKind.SquareNand)
                    .AddOutput("out")
                    .Connect("a", "base", 0)
                    .Connect("b", "base", 1)
                    .Connect("a", "left", 0)
                    .Connect("base", "left", 1)
                    .Connect("base", "right", 0)
                    .Connect("b", "right", 1)
                    .Connect("left", "join", 0)
                    .Connect("right", "join", 1)
                    .Connect("join", "out"),
                res => Meets(res, new CircuitVictoryRule { TargetCodon = "UUA", TargetHexagram = 47, RequiredChannel = "47-64" }),
                "Rebuild Opposition (XOR) from four Square gates (90° NAND): turn UUU (#64 Before Completion) and CCG (#20 Contemplation) into UUA (#47 Oppression), igniting Channel 47-64 (Abstraction).",
                () => new CircuitVictoryRule { TargetCodon = "UUA", TargetHexagram = 47, RequiredChannel = "47-64" },
                GateKind.SquareNand, GateKind.ConjunctionAnd
            )
        };

        private static bool Meets(CircuitSimulationResult result, CircuitVictoryRule rule) => result.Converged && rule.Evaluate(result);
    }
}
