using System;
using System.Collections.Generic;
using System.Text;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Bio
{
    public sealed class FastaRecord
    {
        public string Header { get; }
        /// <summary>Normalized bases A/C/G/U, with 'N' holding the place of every IUPAC ambiguity code.</summary>
        public string RnaSequence { get; }
        /// <summary>Characters that are not nucleotide codes at all and were dropped.</summary>
        public int SkippedCharacters { get; }
        /// <summary>Ambiguous bases (N, R, Y, ...) kept as 'N' so the reading frame does not shift.</summary>
        public int AmbiguousBases { get; }
        public bool HasKnownBases => RnaSequence.Length > AmbiguousBases;

        public FastaRecord(string header, string rnaSequence, int skippedCharacters)
        {
            Header = string.IsNullOrWhiteSpace(header) ? "Unnamed Sequence" : header.Trim();
            RnaSequence = rnaSequence ?? string.Empty;
            SkippedCharacters = skippedCharacters;
            foreach (char c in RnaSequence)
                if (c == 'N') AmbiguousBases++;
        }

        public double GcRatio
        {
            get
            {
                int known = RnaSequence.Length - AmbiguousBases;
                if (known == 0) return 0.0;
                int gc = 0;
                foreach (char c in RnaSequence)
                    if (c == 'G' || c == 'C') gc++;
                return (double)gc / known;
            }
        }
    }

    public sealed class AquaticGenePreset
    {
        public string Id { get; }
        public string NameZh { get; }
        public string NameEn { get; }
        public string Species { get; }
        public string Note { get; }
        public string NoteEn { get; }
        public string Fasta { get; }
        /// <summary>NCBI translation table this gene must be read with.</summary>
        public GeneticCodeTable CodeTable { get; }

        public string GetName(bool useEnglish) => useEnglish ? NameEn : NameZh;
        public string GetNote(bool useEnglish) => useEnglish ? NoteEn : Note;

        public AquaticGenePreset(
            string id, string nameZh, string species, string note, string fasta,
            string nameEn = "", string noteEn = "",
            GeneticCodeTable codeTable = GeneticCodeTable.StandardNuclear)
        {
            Id = id;
            NameZh = nameZh;
            NameEn = string.IsNullOrEmpty(nameEn) ? nameZh : nameEn;
            Species = species;
            Note = note;
            NoteEn = string.IsNullOrEmpty(noteEn) ? note : noteEn;
            Fasta = fasta;
            CodeTable = codeTable;
        }
    }

    /// <summary>
    /// Parses single- or multi-record FASTA text (or raw DNA/RNA strings) into normalized RNA codons.
    /// Supports reading frame selection (0, 1, 2) and optional automatic ORF slicing (first AUG to its in-frame STOP).
    /// </summary>
    public static class FastaParser
    {
        public static IReadOnlyList<FastaRecord> Parse(string input)
        {
            var records = new List<FastaRecord>();
            if (string.IsNullOrWhiteSpace(input)) return records;

            string currentHeader = null;
            var seq = new StringBuilder();
            int skipped = 0;

            string[] lines = input.Replace("\r\n", "\n").Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == ';') continue;

                if (line[0] == '>')
                {
                    if (currentHeader != null || seq.Length > 0)
                    {
                        records.Add(new FastaRecord(currentHeader ?? "Sequence", seq.ToString(), skipped));
                        seq.Clear();
                        skipped = 0;
                    }
                    currentHeader = line.Substring(1).Trim();
                    continue;
                }

                if (currentHeader == null) currentHeader = "Raw Sequence";

                foreach (char ch in line)
                {
                    if (char.IsWhiteSpace(ch) || char.IsDigit(ch) || ch == '-' || ch == '*')
                        continue;

                    char upper = char.ToUpperInvariant(ch);
                    switch (upper)
                    {
                        case 'A': seq.Append('A'); break;
                        case 'C': seq.Append('C'); break;
                        case 'G': seq.Append('G'); break;
                        case 'U':
                        case 'T': seq.Append('U'); break;
                        case 'N': case 'R': case 'Y': case 'S': case 'W': case 'K':
                        case 'M': case 'B': case 'D': case 'H': case 'V':
                            seq.Append('N'); break;
                        default:
                            skipped++;
                            break;
                    }
                }
            }

            if (currentHeader != null || seq.Length > 0)
            {
                records.Add(new FastaRecord(currentHeader ?? "Sequence", seq.ToString(), skipped));
            }

            return records;
        }

        /// <summary>
        /// Reads codons in frame. Codons containing an ambiguous base are omitted without shifting the frame.
        /// With <paramref name="autoOrf"/> reading starts at the first AUG and ends at the first in-frame STOP (included);
        /// without any AUG the whole frame is read.
        /// </summary>
        public static IReadOnlyList<Codon> ExtractCodons(
            FastaRecord record,
            int readingFrame = 0,
            bool autoOrf = false,
            bool stopAtTerminator = false,
            GeneticCodeTable table = GeneticCodeTable.StandardNuclear)
        {
            var codons = new List<Codon>();
            foreach (var c in ReadFrame(record, readingFrame, autoOrf, stopAtTerminator, table))
                if (c.HasValue) codons.Add(c.Value);
            return codons;
        }

        /// <summary>In-frame codons where null marks a codon that cannot be resolved because of an ambiguous base.</summary>
        internal static List<Codon?> ReadFrame(
            FastaRecord record, int readingFrame, bool autoOrf, bool stopAtTerminator, GeneticCodeTable table)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (readingFrame < 0 || readingFrame > 2)
                throw new ArgumentOutOfRangeException(nameof(readingFrame), "Reading frame must be 0, 1, or 2.");

            string rna = record.RnaSequence;
            int start = readingFrame;

            if (autoOrf)
            {
                int augIdx = rna.IndexOf("AUG", start, StringComparison.Ordinal);
                if (augIdx >= 0)
                {
                    start = augIdx;
                    stopAtTerminator = true;
                }
            }

            var codons = new List<Codon?>();
            for (int i = start; i + 2 < rna.Length; i += 3)
            {
                string triplet = rna.Substring(i, 3);
                if (triplet.IndexOf('N') >= 0)
                {
                    codons.Add(null);
                    continue;
                }

                Codon c = Codon.Parse(triplet);
                codons.Add(c);
                if (stopAtTerminator && GeneticCode.IsStopCodon(c, table))
                    break;
            }

            return codons;
        }
    }

    /// <summary>
    /// Curated aquatic biology gene fragments for testing and creative Mandala weaving.
    /// </summary>
    public static class AquaticGenePresets
    {
        public static readonly IReadOnlyList<AquaticGenePreset> All = new List<AquaticGenePreset>
        {
            new AquaticGenePreset(
                "gfp-chromophore",
                "維多利亞水母 GFP 發光團核心",
                "Aequorea victoria",
                "包含綠色螢光蛋白 Thr65-Tyr66-Gly67 (TYG) 發光核心片段，極性與芳香族節奏鮮明",
                ">Aequorea_victoria_GFP_chromophore_region (51..78)\n" +
                "ATGAGTAAAGGAGAAGAACTTTTCACTGGAGTTGTCCCAATTCTTGTTGAATTAGATGGT\n" +
                "GATGTTAATGGGCACAAATTTTCTGTCAGTGGAGAGGGTGAAGGTGATGCAACATACGGA\n" +
                "AAACTTACCCTTAAATTTATTTGCACTACTGGAAAACTACCTGTTCCATGGCCAACACTT\n" +
                "GTCACTACTTTCACTTATGGTGTTCAATGCTTTTCAAGATACCCAGATCATATGAAATAA",
                "Jellyfish GFP Chromophore Core",
                "Green Fluorescent Protein fragment containing the TYG chromophore motif with distinct polar/aromatic rhythm."
            ),
            new AquaticGenePreset(
                "zebrafish-coi",
                "斑馬魚 COI 粒線體條碼片段",
                "Danio rerio",
                "水生生物經典 DNA Barcoding 標記基因，富含疏水跨膜螺旋密碼子",
                ">Danio_rerio_COI_barcode_fragment\n" +
                "ATGACAATTACCCGATGATTCTTTTCTACCAATCACAAAGATATCGGCACCCTTTATCTA\n" +
                "GTATTTGGTGCCTGAGCCGGAATAGTAGGAACCGCCCTAAGCCTCCTCATTCGAGCTGAA\n" +
                "CTTAGCCAACCCGGAGCACTTCTAGGAGATGATCAAATTTATAATGTAATCGTCACTGCC\n" +
                "CACGCCTTCGTAATAATTTTCTTTATAGTAATACCAATTATGATTGGAGGCTTTGGATGA",
                "Zebrafish COI Mitochondrial Barcode",
                "Classic aquatic DNA barcoding marker rich in hydrophobic transmembrane helix codons.",
                GeneticCodeTable.VertebrateMitochondrial
            ),
            new AquaticGenePreset(
                "clownfish-rh1",
                "小丑魚視紫質 Rhodopsin (RH1)",
                "Amphiprion ocellaris",
                "珊瑚礁魚類藍綠光視覺受體片段，跨膜序列呈現規律極性波段",
                ">Amphiprion_ocellaris_RH1_opsin_motif\n" +
                "ATGAACGGCACAGAGGGCCCATACTTCTACGTGCCCATGTCCAATGCCACTGGGGTGGTG\n" +
                "AGGAGCCCCTACGAGTACCCCCAGTACTACCTGGTCAACCCTGCAGCCTACGCCTTCATG\n" +
                "GGCGCCTTCATGTTCTTCCTCATCATCACAGGCTTCCCCATCAACTTCATCACCCTCTAC\n" +
                "GTCACCATCGAGCACAAGAAGCTGCGCACCCCCCTCAACTACATCCTGCTCAACCTGTAG",
                "Clownfish Rhodopsin (RH1) Opsin",
                "Reef fish visual photopigment receptor motif exhibiting periodic polar transmembrane waves."
            ),
            new AquaticGenePreset(
                "aquatic-channel-motif",
                "人類圖共振合成基因（多通道點火）",
                "Synthetic BioChemBitCodec",
                "刻意編排的起止讀碼框，沿途連續點亮腦波 20-57、突變 3-60、創造 1-8 與覺察通道",
                ">BioChemBitCodec_Harmonic_Channel_Motif\n" +
                "ATGCGTCAGATGTACGTAGGTTGGCCGAAATTTGGCAGTCAGATGCTACGTCAGGCTATG\n" +
                "CGTACTAGTCGATACGTTAGCCTGGACCGTTATGACAGCTTCGAGCGTTAATAA",
                "Harmonic Channel Resonance Motif",
                "Engineered reading frame that sequentially ignites Human Design channels along the Mandala timeline."
            )
        };
    }
}
