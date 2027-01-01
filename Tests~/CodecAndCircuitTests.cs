using System.Collections.Generic;
using System.Linq;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Mandala;
using Xunit;

namespace BioChemBitCodec.Tests
{
    public class CodecAndCircuitTests
    {
        [Fact]
        public void All64Codons_BijectTo64UniqueBitsAnd64Hexagrams()
        {
            var codec = BiochemBitCodec.Instance;
            var codons = GeneticCode.AllCodons;
            Assert.Equal(64, codons.Count);

            var seenBits = new HashSet<byte>();
            var seenHex = new HashSet<int>();

            foreach (var c in codons)
            {
                byte bits = codec.Encode(c);
                Assert.InRange(bits, (byte)0, (byte)63);
                Assert.True(seenBits.Add(bits), $"Duplicate bits for {c}");
                Assert.Equal(c, codec.Decode(bits));

                var hex = codec.ToHexagram(c);
                Assert.True(seenHex.Add(hex.Number), $"Duplicate hexagram #{hex.Number}");
                Assert.Equal(c, codec.ToCodon(hex.Number));
                Assert.Equal(bits, hex.Bits);
            }

            Assert.Equal(64, seenBits.Count);
            Assert.Equal(64, seenHex.Count);
        }

        [Fact]
        public void CuoNot_IsExactWatsonCrickComplement_ForAll64Codons()
        {
            var codec = BiochemBitCodec.Instance;
            foreach (var c in GeneticCode.AllCodons)
            {
                byte bits = codec.Encode(c);
                byte cuoBits = BitOperators.Cuo(bits);
                Codon decoded = codec.Decode(cuoBits);
                Assert.Equal(c.Complement(), decoded);
            }
        }

        [Fact]
        public void TopLineFlip_IsExactWobbleTransition_WithExpectedSynonymousRatio()
        {
            var codec = BiochemBitCodec.Instance;
            int synonymousTransitions = 0;
            int totalPairs = 0;

            // Iterate over 32 canonical pairs where bit 5 (Keto of Base 3) == 0
            for (byte bits = 0; bits < 32; bits++)
            {
                byte flipped = BitOperators.FlipLine(bits, 6);
                Codon a = codec.Decode(bits);
                Codon b = codec.Decode(flipped);

                // Base 1 and Base 2 must remain identical; Base 3 transitions C↔U or A↔G
                Assert.Equal(a.Base1, b.Base1);
                Assert.Equal(a.Base2, b.Base2);
                Assert.Equal(a.Base3.IsPurine(), b.Base3.IsPurine());
                Assert.NotEqual(a.Base3.IsKeto(), b.Base3.IsKeto());

                totalPairs++;
                if (GeneticCode.Translate(a).Code1 == GeneticCode.Translate(b).Code1)
                    synonymousTransitions++;
            }

            Assert.Equal(32, totalPairs);
            // In NCBI Table 1, 29 of 32 wobble-transition pairs share the same amino acid/STOP:
            // only 3 pairs differ: AUA(Ile)↔AUG(Met), UGA(STOP)↔UGG(Trp), and wait: UAA(STOP)↔UAG(STOP) is synonymous!
            // Let's verify exact count = 30 (all 32 except AUA↔AUG and UGA↔UGG)!
            Assert.Equal(30, synonymousTransitions);

            // Verify the two iconic life-or-death single top-line flips:
            Assert.Equal(MutationKind.StartLoss, BitOperators.ClassifyMutation(
                codec.Encode(Codon.Parse("AUG")),
                BitOperators.FlipLine(codec.Encode(Codon.Parse("AUG")), 6)));
            Assert.Equal(MutationKind.Nonsense, BitOperators.ClassifyMutation(
                codec.Encode(Codon.Parse("UGG")),
                BitOperators.FlipLine(codec.Encode(Codon.Parse("UGG")), 6)));
            Assert.Equal(MutationKind.Readthrough, BitOperators.ClassifyMutation(
                codec.Encode(Codon.Parse("UGA")),
                BitOperators.FlipLine(codec.Encode(Codon.Parse("UGA")), 6)));
        }

        [Fact]
        public void CanonicalLandmarks_MatchBiochemicalAndIChingSemantics()
        {
            var codec = BiochemBitCodec.Instance;

            var ggg = codec.ToHexagram(Codon.Parse("GGG"));
            Assert.Equal(1, ggg.Number);
            Assert.Equal("乾為天", ggg.NameZh);
            Assert.Equal("Gly", GeneticCode.Translate("GGG").Code3);

            var ccc = codec.ToHexagram(Codon.Parse("CCC"));
            Assert.Equal(2, ccc.Number);
            Assert.Equal("坤為地", ccc.NameZh);
            Assert.Equal("Pro", GeneticCode.Translate("CCC").Code3);

            var aug = codec.ToHexagram(Codon.Parse("AUG"));
            Assert.Equal(25, aug.Number);
            Assert.Equal("天雷無妄", aug.NameZh);
            Assert.True(GeneticCode.IsStartCodon(Codon.Parse("AUG")));

            var uac = codec.ToHexagram(Codon.Parse("UAC"));
            Assert.Equal(46, uac.Number);
            Assert.Equal("地風升", uac.NameZh);
            Assert.Equal(uac.Bits, BitOperators.Cuo(aug.Bits));

            // Nuclear hexagram of #25 天雷無妄 is #53 風山漸
            var hu25 = HexagramTable.FromBits(BitOperators.Hu(aug.Bits));
            Assert.Equal(53, hu25.Number);
            Assert.Equal("風山漸", hu25.NameZh);
        }

        [Fact]
        public void HexagramTable_All64TrigramPairsExactAndDistinct()
        {
            Assert.Equal(64, HexagramTable.All.Count);
            Assert.Equal(64, HexagramTable.All.Select(h => h.Number).Distinct().Count());
            Assert.Equal(64, HexagramTable.All.Select(h => h.Bits).Distinct().Count());

            // Spot-check classic pairs to prevent shifted trigram bugs
            Assert.Equal(11, HexagramTable.FromTrigrams(Trigram.Kun, Trigram.Qian).Number);  // 地天泰
            Assert.Equal(12, HexagramTable.FromTrigrams(Trigram.Qian, Trigram.Kun).Number);  // 天地否
            Assert.Equal(63, HexagramTable.FromTrigrams(Trigram.Kan, Trigram.Li).Number);    // 水火既濟
            Assert.Equal(64, HexagramTable.FromTrigrams(Trigram.Li, Trigram.Kan).Number);    // 火水未濟
            Assert.Equal(29, HexagramTable.FromTrigrams(Trigram.Kan, Trigram.Kan).Number);   // 坎為水
            Assert.Equal(52, HexagramTable.FromTrigrams(Trigram.Gen, Trigram.Gen).Number);   // 艮為山
            Assert.Equal(57, HexagramTable.FromTrigrams(Trigram.Xun, Trigram.Xun).Number);   // 巽為風
            Assert.Equal(58, HexagramTable.FromTrigrams(Trigram.Dui, Trigram.Dui).Number);   // 兌為澤
        }

        [Fact]
        public void RaveMandala_CanonicalGeometry_36Channels_9Centers_And_CodecAlignment()
        {
            Assert.Equal(64, RaveMandala.GateOrder.Length);
            Assert.Equal(Enumerable.Range(1, 64), RaveMandala.GateOrder.OrderBy(x => x));
            Assert.Equal(36, RaveMandala.Channels.Count);
            Assert.All(RaveMandala.Channels, ch => Assert.NotEqual(ch.CenterA, ch.CenterB));

            // Canonical ephemeris boundaries (matching TASK-Schedule)
            Assert.Equal((41, 1), RaveMandala.GateLineFromLongitude(302.0));
            Assert.Equal((60, 6), RaveMandala.GateLineFromLongitude(301.99));
            Assert.Equal((25, 2), RaveMandala.GateLineFromLongitude(0.0));

            // Gate 57 belongs to Spleen (not Solar Plexus)
            Assert.Equal(BodyCenter.Spleen, RaveMandala.CenterOf(57));

            // Model B codec aligns AUG Start Codon -> Gate 41 and is bijective across all 64
            var rave = RaveMandalaCodec.Instance;
            Assert.Equal(41, rave.ToHexagram(Codon.Parse("AUG")).Number);
            Assert.Equal(64, GeneticCode.AllCodons.Select(c => rave.ToHexagram(c).Number).Distinct().Count());
            foreach (var c in GeneticCode.AllCodons)
                Assert.Equal(c, rave.Decode(rave.Encode(c)));
        }

        [Fact]
        public void BitOperators_SatisfyAlgebraicInvolutionsAndIdentities()
        {
            for (byte x = 0; x < 64; x++)
            {
                Assert.Equal(x, BitOperators.Cuo(BitOperators.Cuo(x)));
                Assert.Equal(x, BitOperators.Zong(BitOperators.Zong(x)));
                Assert.Equal(63, BitOperators.OppositionXor(x, BitOperators.Cuo(x)));
                Assert.Equal(0, BitOperators.ConjunctionAnd(x, BitOperators.Cuo(x)));
                Assert.Equal(63, BitOperators.TrineOr(x, BitOperators.Cuo(x)));
                for (int line = 1; line <= 6; line++)
                {
                    byte flipped = BitOperators.FlipLine(x, line);
                    Assert.Equal(1, BitOperators.HammingDistance(x, flipped));
                    Assert.Equal(x, BitOperators.FlipLine(flipped, line));
                }
            }
        }

        [Fact]
        public void AllPuzzleLevels_ReferenceSolutionsConvergeAndVerifyVictory()
        {
            Assert.Equal(12, PuzzleLevels.All.Count);
            foreach (var level in PuzzleLevels.All)
            {
                var graph = level.BuildReferenceSolution();
                var result = graph.Simulate(maxTicks: 12, codec: BiochemBitCodec.Instance);
                Assert.True(result.Converged, $"Level {level.Number} ({level.Id}) failed to converge.");
                Assert.True(level.VerifyVictory(result), $"Level {level.Number} ({level.Id}) failed victory check.");

                var mandala = MandalaFieldEmitter.Emit(result);
                Assert.InRange(mandala.FoldSymmetry, 4, 16);
                Assert.NotEmpty(mandala.Strokes);
            }
        }

        [Fact]
        public void FeedbackOscillator_TerminatesAtMaxTicks_AndWeavesRichMandala()
        {
            // A seeded feedback oscillator: seed (AUG #25) XOR cuo (initial 000000) -> cuo (CuoNot) -> xor
            // Cycles periodically (#25 -> #1 -> #2 -> #46 ...) without converging
            var osc = new CircuitGraph()
                .AddInput("seed", "AUG")
                .AddGate("xor", GateKind.OppositionXor)
                .AddGate("cuo", GateKind.CuoNot, startActive: true)
                .Connect("seed", "xor", 0)
                .Connect("cuo", "xor", 1)
                .Connect("xor", "cuo", 0);

            var res = osc.Simulate(maxTicks: 8);
            Assert.False(res.Converged);
            Assert.Equal(9, res.History.Count); // tick 0..8
            var frame = MandalaFieldEmitter.Emit(res, overrideFolds: 12);
            Assert.Equal(12, frame.FoldSymmetry);
            Assert.True(frame.Strokes.Count >= 10);
        }
    }
}
