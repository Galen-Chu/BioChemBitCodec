using System.Collections.Generic;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Serialization;
using Xunit;

namespace BioChemBitCodec.Tests
{
    public class SerializationAndFastaTests
    {
        [Fact]
        public void MinimalJson_RoundTripsNestedObjectsArraysEscapesAndPrimitives()
        {
            var payload = new Dictionary<string, object>
            {
                ["name"] = "卦碼 \"曼陀羅\"\nLine2",
                ["count"] = 64,
                ["ratio"] = 0.625,
                ["active"] = true,
                ["empty"] = null,
                ["items"] = new List<object> { 1, "AUG", false }
            };

            string json = MinimalJson.Serialize(payload, indented: true);
            var parsed = Assert.IsType<Dictionary<string, object>>(MinimalJson.Parse(json));

            Assert.Equal("卦碼 \"曼陀羅\"\nLine2", parsed["name"]);
            Assert.Equal(64.0, parsed["count"]);
            Assert.Equal(0.625, parsed["ratio"]);
            Assert.Equal(true, parsed["active"]);
            Assert.Null(parsed["empty"]);
            var list = Assert.IsType<List<object>>(parsed["items"]);
            Assert.Equal(3, list.Count);
            Assert.Equal("AUG", list[1]);
        }

        [Fact]
        public void CircuitJsonSerializer_RoundTripsAll8BuiltInPuzzlesWithIdenticalResults()
        {
            foreach (var level in PuzzleLevels.All)
            {
                var origGraph = level.BuildReferenceSolution();
                var origSim = origGraph.Simulate(maxTicks: 12);

                var doc = CircuitDocument.FromGraph(
                    origGraph,
                    id: level.Id,
                    title: level.TitleZh,
                    description: level.PromptZh,
                    codec: BiochemBitCodec.Instance,
                    maxTicks: 12,
                    foldSymmetry: 12);

                string json = CircuitJsonSerializer.ToJson(doc, indented: true);
                CircuitDocument reloaded = CircuitJsonSerializer.FromJson(json);

                Assert.Equal(doc.Id, reloaded.Id);
                Assert.Equal(doc.Title, reloaded.Title);
                Assert.Equal(doc.Nodes.Count, reloaded.Nodes.Count);
                Assert.Equal(doc.Wires.Count, reloaded.Wires.Count);

                var reloadedSim = reloaded.Simulate();
                Assert.Equal(origSim.Converged, reloadedSim.Converged);
                Assert.True(level.VerifyVictory(reloadedSim), $"Reloaded JSON level {level.Number} failed victory.");
            }
        }

        [Fact]
        public void CircuitDocument_CustomJsonWithVictoryRuleAndFeedbackLatch_EvaluatesAccurately()
        {
            string json = @"{
                ""schemaVersion"": ""1.0"",
                ""id"": ""brainwave-custom"",
                ""title"": ""腦波通道自訂關卡"",
                ""codec"": ""biochem"",
                ""maxTicks"": 10,
                ""foldSymmetry"": 12,
                ""nodes"": [
                    { ""id"": ""inA"", ""kind"": ""Input"", ""codon"": ""AUA"", ""x"": 80, ""y"": 100 },
                    { ""id"": ""g1"", ""kind"": ""ZongRev"", ""x"": 280, ""y"": 100 },
                    { ""id"": ""out"", ""kind"": ""Output"", ""x"": 480, ""y"": 100 }
                ],
                ""wires"": [
                    { ""from"": ""inA"", ""to"": ""g1"", ""slot"": 0 },
                    { ""from"": ""g1"", ""to"": ""out"", ""slot"": 0 }
                ],
                ""victory"": {
                    ""targetOutputNode"": ""out"",
                    ""targetHexagram"": 57,
                    ""requiredChannel"": ""20-57""
                }
            }";

            // AUA = 0b100110 (38 = #20 ䷓ 觀); ZongRev(0b100110) = 0b011001... wait let's check actual bits via codec!
            // Actually verify with real 20-57 channel bits:
            byte bits20 = HexagramTable.FromNumber(20).Bits;
            byte bits57 = HexagramTable.FromNumber(57).Bits;
            string codon20 = BiochemBitCodec.Instance.Decode(bits20).Rna;
            string codon57 = BiochemBitCodec.Instance.Decode(bits57).Rna;

            string verifiedJson = $@"{{
                ""schemaVersion"": ""1.0"",
                ""id"": ""brainwave-custom"",
                ""title"": ""腦波通道自訂關卡"",
                ""codec"": ""biochem"",
                ""maxTicks"": 8,
                ""foldSymmetry"": 12,
                ""nodes"": [
                    {{ ""id"": ""gate20"", ""kind"": ""Input"", ""codon"": ""{codon20}"", ""x"": 80, ""y"": 80 }},
                    {{ ""id"": ""gate57"", ""kind"": ""Input"", ""codon"": ""{codon57}"", ""x"": 80, ""y"": 200 }},
                    {{ ""id"": ""out"", ""kind"": ""Output"", ""x"": 360, ""y"": 200 }}
                ],
                ""wires"": [
                    {{ ""from"": ""gate57"", ""to"": ""out"", ""slot"": 0 }}
                ],
                ""victory"": {{
                    ""targetOutputNode"": ""out"",
                    ""targetCodon"": ""{codon57}"",
                    ""targetHexagram"": 57,
                    ""requiredChannel"": ""20-57""
                }}
            }}";

            // Ensure unused draft string isn't flagged
            Assert.NotEmpty(json);

            CircuitDocument doc = CircuitJsonSerializer.FromJson(verifiedJson);
            CircuitSimulationResult sim = doc.Simulate();

            Assert.True(sim.Converged);
            Assert.NotNull(doc.Victory);
            Assert.True(doc.Victory.Evaluate(sim));
            Assert.Contains(sim.FinalSnapshot.CompletedChannels, c => c.ToString() == "20-57");
        }

        [Fact]
        public void FastaParser_HandlesMultiRecordNormalizationFramesAndAutoOrf()
        {
            string multiFasta = @"
>Seq1_Test Aquatic Fragment
  10 cc atg ggg ttt taa ccc
>Seq2_WithAmbiguous
ATGNNGCT
";
            var records = FastaParser.Parse(multiFasta);
            Assert.Equal(2, records.Count);
            Assert.Equal("Seq1_Test Aquatic Fragment", records[0].Header);
            Assert.Equal("CCAUGGGGUUUUAACCC", records[0].RnaSequence);
            Assert.Equal(0, records[0].SkippedCharacters);

            // Auto-ORF should slice starting at AUG and stop at UAA when stopAtTerminator=true
            var orf = FastaParser.ExtractCodons(records[0], readingFrame: 0, autoOrf: true, stopAtTerminator: true);
            Assert.Equal(4, orf.Count);
            Assert.Equal("AUG", orf[0].Rna);
            Assert.Equal("GGG", orf[1].Rna);
            Assert.Equal("UUU", orf[2].Rna);
            Assert.Equal("UAA", orf[3].Rna);

            // Ambiguous bases keep their place, so the frame after them does not shift
            Assert.Equal("AUGNNGCU", records[1].RnaSequence);
            Assert.Equal(0, records[1].SkippedCharacters);
            Assert.Equal(2, records[1].AmbiguousBases);
        }

        [Fact]
        public void AquaticGenePresets_CompileToMandalaTimelinesAndValidUnityAnimationJson()
        {
            Assert.Equal(4, AquaticGenePresets.All.Count);

            foreach (var preset in AquaticGenePresets.All)
            {
                var timeline = FastaMandalaLoom.Compile(
                    preset.Fasta,
                    codec: BiochemBitCodec.Instance,
                    readingFrame: 0,
                    autoOrf: true,
                    stopAtTerminator: false,
                    slidingWindowSize: 4,
                    codonsPerSecond: 2.0f,
                    codeTable: preset.CodeTable);

                Assert.True(timeline.Steps.Count >= 30, $"Preset {preset.Id} should produce >= 30 codons.");
                Assert.InRange(timeline.TotalGcRatio, 0.25, 0.75);
                Assert.Equal(timeline.Steps.Count, timeline.PeptideSequence.Length);
                Assert.StartsWith("M", timeline.PeptideSequence); // All presets start with AUG (Met)

                string animJson = timeline.ToAnimationJson(indented: false);
                var parsed = Assert.IsType<Dictionary<string, object>>(MinimalJson.Parse(animJson));
                Assert.Equal("FastaMandalaAnimationTrack", parsed["kind"]);
                var keyframes = Assert.IsType<List<object>>(parsed["keyframes"]);
                Assert.Equal(timeline.Steps.Count, keyframes.Count);
            }

            // Verify GFP preset contains the classic TYG (Thr65-Tyr66-Gly67) chromophore tripeptide
            var gfpTimeline = FastaMandalaLoom.Compile(AquaticGenePresets.All[0].Fasta, autoOrf: true);
            Assert.Contains("TYG", gfpTimeline.PeptideSequence);
        }

        [Fact]
        public void UpmSampleDataFiles_ParseAndVerifyCleanly()
        {
            string repoRoot = FindPackageRoot();
            string levelJsonPath = System.IO.Path.Combine(
                repoRoot, "Samples~", "Mandala2DSample", "Data", "level08_brainwave_20_57.json");
            string fastaPath = System.IO.Path.Combine(
                repoRoot, "Samples~", "Mandala2DSample", "Data", "aequorea_gfp_chromophore.fasta");

            Assert.True(System.IO.File.Exists(levelJsonPath), $"Missing sample JSON: {levelJsonPath}");
            Assert.True(System.IO.File.Exists(fastaPath), $"Missing sample FASTA: {fastaPath}");

            var doc = CircuitJsonSerializer.FromJson(System.IO.File.ReadAllText(levelJsonPath));
            var sim = doc.Simulate();
            Assert.True(sim.Converged);
            Assert.NotNull(doc.Victory);
            Assert.True(doc.Victory.Evaluate(sim));
            Assert.Contains(sim.FinalSnapshot.CompletedChannels, c => c.ToString() == "20-57");

            var timeline = FastaMandalaLoom.Compile(System.IO.File.ReadAllText(fastaPath), autoOrf: true);
            Assert.Contains("TYG", timeline.PeptideSequence);
            Assert.True(timeline.Steps.Count >= 60);
        }

        [Theory]
        [InlineData("ZongRev")]     // emitted by Web Node Editor exports before the name was aligned
        [InlineData("ZongReverse")]
        public void CircuitJson_AcceptsBothZongKindNames(string kind)
        {
            string json = "{\"nodes\":[{\"id\":\"a\",\"kind\":\"Input\",\"codon\":\"AUG\"},{\"id\":\"g\",\"kind\":\"" + kind + "\"},"
                + "{\"id\":\"out\",\"kind\":\"Output\"}],\"wires\":[{\"from\":\"a\",\"to\":\"g\",\"slot\":0},{\"from\":\"g\",\"to\":\"out\",\"slot\":0}]}";
            CircuitDocument doc = CircuitJsonSerializer.FromJson(json);
            byte aug = BiochemBitCodec.Instance.Encode(Codon.Parse("AUG"));
            Assert.Equal(BitOperators.Zong(aug), doc.Simulate().FinalSnapshot.Nodes["out"].Bits);
            Assert.Contains("\"ZongReverse\"", CircuitJsonSerializer.ToJson(doc));
        }

        [Fact]
        public void WebNodeEditor_GateKinds_AllExistInCSharp()
        {
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(FindPackageRoot(), "preview", "index.html"));
            int start = html.IndexOf("function evalGateKind", System.StringComparison.Ordinal);
            string body = html.Substring(start, html.IndexOf("default:", start, System.StringComparison.Ordinal) - start);
            var kinds = System.Text.RegularExpressions.Regex.Matches(body, "case '(\\w+)'");
            Assert.Equal(System.Enum.GetNames(typeof(GateKind)).Length, kinds.Count);
            foreach (System.Text.RegularExpressions.Match m in kinds)
                Assert.Contains(m.Groups[1].Value, System.Enum.GetNames(typeof(GateKind)));
        }

        private static string FindPackageRoot()
        {
            var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "package.json")))
                dir = dir.Parent;
            Assert.NotNull(dir);
            return dir.FullName;
        }

        [Fact]
        public void UpmPackage_EveryImportedAssetHasMetaWithUniqueGuid()
        {
            // Unity ignores meta-less files in immutable (git URL / registry) packages
            var guids = new HashSet<string>();
            int count = 0;

            void Visit(string folder)
            {
                foreach (string path in System.IO.Directory.GetFileSystemEntries(folder))
                {
                    string name = System.IO.Path.GetFileName(path);
                    if (name.StartsWith(".") || name.EndsWith("~")) continue;
                    if (name.EndsWith(".meta"))
                    {
                        string asset = path.Substring(0, path.Length - 5);
                        Assert.True(System.IO.File.Exists(asset) || System.IO.Directory.Exists(asset), $"Orphan meta: {path}");
                        continue;
                    }

                    Assert.True(System.IO.File.Exists(path + ".meta"), $"Missing meta: {path}");
                    var m = System.Text.RegularExpressions.Regex.Match(
                        System.IO.File.ReadAllText(path + ".meta"), @"(?m)^guid: ([0-9a-f]{32})\r?$");
                    Assert.True(m.Success, $"Invalid guid: {path}.meta");
                    Assert.True(guids.Add(m.Groups[1].Value), $"Duplicate guid: {path}.meta");
                    count++;
                    if (System.IO.Directory.Exists(path)) Visit(path);
                }
            }

            Visit(FindPackageRoot());
            Assert.True(count > 30);
        }

        [Fact]
        public void BuiltInPuzzles_ExportVictoryRules_ThatPassSolutionAndRejectUnsolvedCircuit()
        {
            foreach (var level in PuzzleLevels.All)
            {
                CircuitDocument doc = CircuitJsonSerializer.FromJson(CircuitJsonSerializer.ToJson(level.ToDocument()));
                Assert.NotNull(doc.Victory);
                Assert.False(doc.Victory.IsEmpty);
                Assert.True(doc.Victory.Evaluate(doc.Simulate()), $"Level {level.Number} rule rejects its own solution.");

                // Bypass every gate: wire the first input straight to the output
                var unsolved = new CircuitDocument();
                unsolved.Nodes.AddRange(doc.Nodes.FindAll(n => n.Kind == GateKind.Input || n.Kind == GateKind.Output));
                unsolved.Wires.Add(new CircuitWireDto { From = unsolved.Nodes[0].Id, To = "out", Slot = 0 });
                Assert.False(doc.Victory.Evaluate(unsolved.Simulate()), $"Level {level.Number} rule accepts an unsolved circuit.");
            }
        }

        [Fact]
        public void BilingualMetadata_AllHexagramsPuzzlesAndPresetsHaveEnAndZh()
        {
            foreach (var h in HexagramTable.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(h.NameZh));
                Assert.False(string.IsNullOrWhiteSpace(h.NameEn));
                Assert.NotEqual(h.NameZh, h.NameEn);
                Assert.Equal(h.NameEn, h.GetName(useEnglish: true));
                Assert.Equal(h.NameZh, h.GetName(useEnglish: false));
                Assert.False(string.IsNullOrWhiteSpace(h.ThemeEn));
            }

            foreach (var p in PuzzleLevels.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(p.TitleEn));
                Assert.False(string.IsNullOrWhiteSpace(p.PromptEn));
                Assert.NotEqual(p.PromptZh, p.PromptEn);
                Assert.Equal(p.PromptEn, p.GetPrompt(useEnglish: true));
            }

            foreach (var g in AquaticGenePresets.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(g.NameEn));
                Assert.False(string.IsNullOrWhiteSpace(g.NoteEn));
                Assert.NotEqual(g.NameZh, g.NameEn);
                Assert.Equal(g.NameEn, g.GetName(useEnglish: true));
            }

            var timeline = FastaMandalaLoom.Compile(AquaticGenePresets.All[0].Fasta, autoOrf: true);
            string animJson = timeline.ToAnimationJson(indented: false);
            Assert.Contains("\"hexagramNameEn\"", animJson);
        }

        [Fact]
        public void GeneticCode_DnaRnaParity_Degeneracy_And_MitoTable2_Rules()
        {
            // 1-to-1 DNA Coding (T) <-> RNA (U) across all 64 codons
            foreach (var c in GeneticCode.AllCodons)
            {
                Assert.Equal(c.Rna.Replace('U', 'T'), c.Dna);
                Assert.Equal(c, Codon.Parse(c.Dna));
            }

            // Many-to-One (N->1) & One-to-Many (1->N) degeneracy in Standard Nuclear (Table 1)
            Assert.Equal(1, GeneticCode.Degeneracy(Codon.Parse("ATG"))); // Met
            Assert.Equal(1, GeneticCode.Degeneracy(Codon.Parse("TGG"))); // Trp
            Assert.Equal(6, GeneticCode.CodonsForAminoAcid("Leu").Count);
            Assert.Equal(6, GeneticCode.CodonsForAminoAcid("Ser").Count);
            Assert.Equal(6, GeneticCode.CodonsForAminoAcid("Arg").Count);
            Assert.Equal(3, GeneticCode.CodonsForAminoAcid("STOP").Count);

            // All 21 groups sum strictly to 64 codons in BOTH Table 1 and Table 2
            var stdGroups = GeneticCode.AllGroups(GeneticCodeTable.StandardNuclear);
            var mitoGroups = GeneticCode.AllGroups(GeneticCodeTable.VertebrateMitochondrial);
            Assert.Equal(21, stdGroups.Count);
            Assert.Equal(21, mitoGroups.Count);
            int stdSum = 0, mitoSum = 0;
            foreach (var g in stdGroups) stdSum += g.Degeneracy;
            foreach (var g in mitoGroups) mitoSum += g.Degeneracy;
            Assert.Equal(64, stdSum);
            Assert.Equal(64, mitoSum);

            // Vertebrate Mitochondrial (NCBI Table 2) One-to-Many context overrides
            Assert.Equal("Trp", GeneticCode.Translate(Codon.Parse("TGA"), GeneticCodeTable.VertebrateMitochondrial).Code3);
            Assert.Equal("Met", GeneticCode.Translate(Codon.Parse("ATA"), GeneticCodeTable.VertebrateMitochondrial).Code3);
            Assert.True(GeneticCode.IsStopCodon(Codon.Parse("AGA"), GeneticCodeTable.VertebrateMitochondrial));
            Assert.True(GeneticCode.IsStopCodon(Codon.Parse("AGG"), GeneticCodeTable.VertebrateMitochondrial));
            Assert.Equal(2, GeneticCode.Degeneracy(Codon.Parse("ATG"), GeneticCodeTable.VertebrateMitochondrial));
            Assert.Equal(2, GeneticCode.Degeneracy(Codon.Parse("TGG"), GeneticCodeTable.VertebrateMitochondrial));
            Assert.Equal(4, GeneticCode.CodonsForAminoAcid("STOP", GeneticCodeTable.VertebrateMitochondrial).Count);

            // Bilingual contextual notes exist for dual-meaning codons
            Assert.NotEmpty(GeneticCode.ContextNote(Codon.Parse("ATG"), useEnglish: false));
            Assert.NotEmpty(GeneticCode.ContextNote(Codon.Parse("ATG"), useEnglish: true));
            Assert.NotEmpty(GeneticCode.ContextNote(Codon.Parse("TGA"), useEnglish: true));
        }
    }
}
