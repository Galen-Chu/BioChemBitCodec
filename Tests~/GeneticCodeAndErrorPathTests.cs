using System;
using System.Collections.Generic;
using System.Linq;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Serialization;
using Xunit;

namespace BioChemBitCodec.Tests
{
    public class GeneticCodeAndErrorPathTests
    {
        private static AquaticGenePreset Coi => AquaticGenePresets.All.Single(p => p.Id == "zebrafish-coi");

        [Fact]
        public void ZebrafishCoi_HasNoFalseStops_UnderItsMitochondrialTable()
        {
            var nuclear = FastaMandalaLoom.Compile(Coi.Fasta); // no ORF: it would end at the first false stop
            Assert.Equal(new[] { 5, 24, 79 }, nuclear.Steps.Where(s => s.AminoAcid.IsStop).Select(s => s.Index));

            Assert.Equal(GeneticCodeTable.VertebrateMitochondrial, Coi.CodeTable);
            var mito = FastaMandalaLoom.Compile(Coi.Fasta, autoOrf: true, codeTable: Coi.CodeTable);
            Assert.Equal(80, mito.Steps.Count);
            Assert.Equal(0, mito.StopCodonCount);
            Assert.DoesNotContain("*", mito.PeptideSequence);
            Assert.Equal('W', mito.PeptideSequence[5]);
            Assert.DoesNotContain(mito.Steps, s => s.TransitionFromPrev == MutationKind.Nonsense || s.TransitionFromPrev == MutationKind.Readthrough);

            var json = (Dictionary<string, object>)MinimalJson.Parse(mito.ToAnimationJson());
            Assert.Equal(2.0, json["geneticCodeTable"]);
            Assert.All(AquaticGenePresets.All.Where(p => p.Id != Coi.Id), p => Assert.Equal(GeneticCodeTable.StandardNuclear, p.CodeTable));
        }

        [Fact]
        public void StopAtTerminator_RespectsTable()
        {
            var rec = FastaParser.Parse("ATGTGAAGAGGG")[0];
            Assert.Equal(2, FastaParser.ExtractCodons(rec, stopAtTerminator: true).Count);
            Assert.Equal(3, FastaParser.ExtractCodons(rec, stopAtTerminator: true, table: GeneticCodeTable.VertebrateMitochondrial).Count);
        }

        [Fact]
        public void ClassifyMutation_RespectsTable()
        {
            byte uga = Codon.Parse("UGA").ToBits(), ugg = Codon.Parse("UGG").ToBits();
            Assert.Equal(MutationKind.Nonsense, BitOperators.ClassifyMutation(ugg, uga));
            Assert.Equal(MutationKind.Synonymous, BitOperators.ClassifyMutation(ugg, uga, table: GeneticCodeTable.VertebrateMitochondrial));
        }

        [Theory]
        [InlineData("ATGNGGAAATTT", "MKF", 1)]
        [InlineData("ATGNNGCTAAA", "ML", 1)] // ATG NNG CTA (AA)
        [InlineData("ATGRYKAAATTT", "MKF", 1)]
        public void AmbiguousBases_DoNotShiftTheReadingFrame(string dna, string expected, int ambiguous)
        {
            var t = FastaMandalaLoom.Compile(dna);
            Assert.Equal(expected, t.PeptideSequence);
            Assert.Equal(ambiguous, t.AmbiguousCodonCount);
            Assert.Equal(MutationKind.Identical, t.Steps[1].TransitionFromPrev); // no transition across an unknown codon
        }

        [Fact]
        public void GcRatio_IgnoresAmbiguousBases() => Assert.Equal(0.5, FastaParser.Parse("GCATNNNN")[0].GcRatio);

        [Theory]
        [InlineData("")]
        [InlineData("   \n ")]
        [InlineData(">header only")]
        [InlineData("NNNNNN")]
        [InlineData("!!! 123 ???")]
        [InlineData(null)]
        public void Fasta_WithoutAnyKnownBase_IsRejected(string text) =>
            Assert.Throws<ArgumentException>(() => FastaMandalaLoom.Compile(text));

        [Theory]
        [InlineData("")]
        [InlineData("{")]
        [InlineData("[1,")]
        [InlineData("[1 2]")]
        [InlineData("{\"a\" 1}")]
        [InlineData("{a:1}")]
        [InlineData("\"abc")]
        [InlineData("\"\\x\"")]
        [InlineData("\"\\u12\"")]
        [InlineData("\"\\uZZZZ\"")]
        [InlineData("-")]
        [InlineData("tru")]
        [InlineData("{} x")]
        public void MalformedJson_ThrowsFormatException(string json) =>
            Assert.Throws<FormatException>(() => MinimalJson.Parse(json));

        [Theory]
        [InlineData("[]")]
        [InlineData("{\"nodes\":[{\"id\":\"a\",\"kind\":\"Nope\"}]}")]
        [InlineData("{\"nodes\":[{\"id\":\"a\",\"kind\":\"99\"}]}")]
        public void CircuitJson_WithInvalidShapeOrKind_ThrowsFormatException(string json) =>
            Assert.Throws<FormatException>(() => CircuitJsonSerializer.FromJson(json));

        private const string NodeA = "{\"id\":\"a\",\"kind\":\"Input\",\"codon\":\"AUG\"}";

        [Theory]
        [InlineData("{}", "no nodes")]
        [InlineData("{\"schemaVersion\":\"2.0\",\"nodes\":[" + NodeA + "]}", "schemaVersion")]
        [InlineData("{\"nodes\":[{\"kind\":\"Input\"}]}", "no id")]
        [InlineData("{\"nodes\":[" + NodeA + "," + NodeA + "]}", "Duplicate")]
        [InlineData("{\"nodes\":[{\"id\":\"a\",\"kind\":\"Input\",\"codon\":\"AXG\"}]}", "not a codon")]
        [InlineData("{\"nodes\":[{\"id\":\"a\",\"kind\":\"FlipLine\",\"lineParam\":7}]}", "lineParam")]
        [InlineData("{\"nodes\":[" + NodeA + "],\"wires\":[{\"from\":\"a\",\"to\":\"ghost\"}]}", "'ghost'")]
        [InlineData("{\"nodes\":[" + NodeA + "],\"wires\":[{\"from\":\"ghost\",\"to\":\"a\"}]}", "'ghost'")]
        [InlineData("{\"nodes\":[" + NodeA + "],\"wires\":[{\"from\":\"a\",\"to\":\"a\",\"slot\":2}]}", "slot")]
        [InlineData("{\"nodes\":[" + NodeA + "],\"victory\":{\"targetCodon\":\"XX\"}}", "not a codon")]
        [InlineData("{\"nodes\":[" + NodeA + "],\"victory\":{\"targetHexagram\":65}}", "targetHexagram")]
        public void CircuitJson_ThatCannotRun_IsRejectedWithReason(string json, string reason) =>
            Assert.Contains(reason, Assert.Throws<FormatException>(() => CircuitJsonSerializer.FromJson(json)).Message);

        [Theory]
        [InlineData("ATGAAATAAGGGCCC", "MK*")]
        [InlineData("CCATGAAATAAGGG", "MK*")]
        [InlineData("AAATAAGGG", "K*G")] // no AUG, so there is no ORF to cut
        public void AutoOrf_EndsAtItsStopCodon(string dna, string peptide) =>
            Assert.Equal(peptide, FastaMandalaLoom.Compile(dna, autoOrf: true).PeptideSequence);

        [Fact]
        public void Loom_WeavesTheSelectedRecord()
        {
            const string fasta = ">first\nATGAAA\n>second\nATGCCCCCC";
            var first = FastaMandalaLoom.Compile(fasta);
            var second = FastaMandalaLoom.Compile(fasta, recordIndex: 1);
            Assert.Equal(("first", "MK", 0, 2), (first.Header, first.PeptideSequence, first.RecordIndex, first.RecordCount));
            Assert.Equal(("second", "MPP", 1, 2), (second.Header, second.PeptideSequence, second.RecordIndex, second.RecordCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => FastaMandalaLoom.Compile(fasta, recordIndex: 2));
        }

        [Fact]
        public void CircuitGraph_RejectsInvalidStructure()
        {
            var g = new CircuitGraph().AddInput("a", "AUG").AddOutput("out");
            Assert.Throws<InvalidOperationException>(() => g.AddOutput("a"));
            Assert.Throws<ArgumentException>(() => g.AddOutput(" "));
            Assert.Throws<KeyNotFoundException>(() => g.Connect("zzz", "out"));
            Assert.Throws<KeyNotFoundException>(() => g.Connect("a", "zzz"));
            Assert.Throws<ArgumentOutOfRangeException>(() => g.Connect("a", "out", 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => g.Connect("a", "out", -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => g.Simulate(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => BitOperators.FlipLine(0, 7));
            Assert.Throws<ArgumentException>(() => Codon.Parse("AXG"));
            Assert.Throws<ArgumentOutOfRangeException>(() => FastaParser.ExtractCodons(FastaParser.Parse("ATG")[0], 3));
        }
    }
}
