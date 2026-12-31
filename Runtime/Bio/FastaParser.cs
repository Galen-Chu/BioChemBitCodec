using System;
using System.Collections.Generic;
using System.Text;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Bio
{
    public sealed class FastaRecord
    {
        public string Header { get; }
        public string RnaSequence { get; }
        public int SkippedCharacters { get; }

        public FastaRecord(string header, string rnaSequence, int skippedCharacters)
        {
            Header = string.IsNullOrWhiteSpace(header) ? "Unnamed Sequence" : header.Trim();
            RnaSequence = rnaSequence ?? string.Empty;
            SkippedCharacters = skippedCharacters;
        }

        public double GcRatio
        {
            get
            {
                if (RnaSequence.Length == 0) return 0.0;
                int gc = 0;
                foreach (char c in RnaSequence)
                    if (c == 'G' || c == 'C') gc++;
                return (double)gc / RnaSequence.Length;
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

        public string GetName(bool useEnglish) => useEnglish ? NameEn : NameZh;
        public string GetNote(bool useEnglish) => useEnglish ? NoteEn : Note;

        public AquaticGenePreset(
            string id, string nameZh, string species, string note, string fasta,
            string nameEn = "", string noteEn = "")
        {
            Id = id;
            NameZh = nameZh;
            NameEn = string.IsNullOrEmpty(nameEn) ? nameZh : nameEn;
            Species = species;
            Note = note;
            NoteEn = string.IsNullOrEmpty(noteEn) ? note : noteEn;
            Fasta = fasta;
        }
    }

    /// <summary>
    /// Parses single- or multi-record FASTA text (or raw DNA/RNA strings) into normalized RNA codons.
    /// Supports reading frame selection (0, 1, 2) and optional automatic ORF slicing (first AUG to STOP).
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

        public static IReadOnlyList<Codon> ExtractCodons(
            FastaRecord record,
            int readingFrame = 0,
            bool autoOrf = false,
            bool stopAtTerminator = false)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (readingFrame < 0 || readingFrame > 2)
                throw new ArgumentOutOfRangeException(nameof(readingFrame), "Reading frame must be 0, 1, or 2.");

            string rna = record.RnaSequence;
            int start = readingFrame;

            if (autoOrf)
            {
                int augIdx = rna.IndexOf("AUG", start, StringComparison.Ordinal);
                if (augIdx >= 0) start = augIdx;
            }

            var codons = new List<Codon>();
            for (int i = start; i + 2 < rna.Length; i += 3)
            {
                Codon c = Codon.Parse(rna.Substring(i, 3));
                codons.Add(c);
                if (stopAtTerminator && GeneticCode.Translate(c).IsStop)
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
                "Classic aquatic DNA barcoding marker rich in hydrophobic transmembrane helix codons."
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
