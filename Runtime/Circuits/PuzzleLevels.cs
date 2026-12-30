using System;
using System.Collections.Generic;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Circuits
{
    public sealed class PuzzleLevel
    {
        public int Number { get; }
        public string Id { get; }
        public string TitleZh { get; }
        public string TitleEn { get; }
        public string PromptZh { get; }
        public Func<CircuitGraph> BuildReferenceSolution { get; }
        public Func<CircuitSimulationResult, bool> VerifyVictory { get; }

        public PuzzleLevel(
            int number, string id, string titleEn, string titleZh, string promptZh,
            Func<CircuitGraph> buildReferenceSolution,
            Func<CircuitSimulationResult, bool> verifyVictory)
        {
            Number = number;
            Id = id;
            TitleEn = titleEn;
            TitleZh = titleZh;
            PromptZh = promptZh;
            BuildReferenceSolution = buildReferenceSolution;
            VerifyVictory = verifyVictory;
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
                       o.Codon.Rna == "UAC" && o.Hexagram.Number == 46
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
                       w.MutationFromInputA == MutationKind.Synonymous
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
                       !o.AminoAcid.IsStop && o.AminoAcid.Code3 == "Trp"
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
                       o.Hexagram.Number == 53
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
                       o.Hexagram.Number == 1 && o.Codon.Rna == "GGG"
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
                       o.Hexagram.Number == 12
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
                }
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
                }
            )
        };
    }
}
