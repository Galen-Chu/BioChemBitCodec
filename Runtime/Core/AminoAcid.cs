using System;
using System.Collections.Generic;

namespace BioChemBitCodec.Core
{
    /// <summary>Biochemical side-chain polarity group used for Mandala visual &amp; puzzle semantics.</summary>
    public enum AminoPolarity
    {
        Hydrophobic,
        Polar,
        PositiveCharged,
        NegativeCharged,
        Special,
        Stop
    }

    /// <summary>Standard Genetic Code amino acid / stop signal descriptor.</summary>
    public sealed class AminoAcidInfo
    {
        public string Code3 { get; }
        public char Code1 { get; }
        public string NameEn { get; }
        public string NameZh { get; }
        public AminoPolarity Polarity { get; }
        public bool IsStop => Polarity == AminoPolarity.Stop;

        public AminoAcidInfo(string code3, char code1, string nameEn, string nameZh, AminoPolarity polarity)
        {
            Code3 = code3;
            Code1 = code1;
            NameEn = nameEn;
            NameZh = nameZh;
            Polarity = polarity;
        }

        public override string ToString() => $"{Code3} ({Code1})";
    }

    /// <summary>Standard NCBI Table 1 genetic code translation (64 RNA codons → 20 amino acids + STOP).</summary>
    public static class GeneticCode
    {
        public static readonly AminoAcidInfo Phe = new AminoAcidInfo("Phe", 'F', "Phenylalanine", "苯丙胺酸", AminoPolarity.Hydrophobic);
        public static readonly AminoAcidInfo Leu = new AminoAcidInfo("Leu", 'L', "Leucine", "白胺酸", AminoPolarity.Hydrophobic);
        public static readonly AminoAcidInfo Ile = new AminoAcidInfo("Ile", 'I', "Isoleucine", "異白胺酸", AminoPolarity.Hydrophobic);
        public static readonly AminoAcidInfo Met = new AminoAcidInfo("Met", 'M', "Methionine (Start)", "甲硫胺酸（起始）", AminoPolarity.Hydrophobic);
        public static readonly AminoAcidInfo Val = new AminoAcidInfo("Val", 'V', "Valine", "纈胺酸", AminoPolarity.Hydrophobic);
        public static readonly AminoAcidInfo Ser = new AminoAcidInfo("Ser", 'S', "Serine", "絲胺酸", AminoPolarity.Polar);
        public static readonly AminoAcidInfo Pro = new AminoAcidInfo("Pro", 'P', "Proline", "脯胺酸", AminoPolarity.Special);
        public static readonly AminoAcidInfo Thr = new AminoAcidInfo("Thr", 'T', "Threonine", "蘇胺酸", AminoPolarity.Polar);
        public static readonly AminoAcidInfo Ala = new AminoAcidInfo("Ala", 'A', "Alanine", "丙胺酸", AminoPolarity.Hydrophobic);
        public static readonly AminoAcidInfo Tyr = new AminoAcidInfo("Tyr", 'Y', "Tyrosine", "酪胺酸", AminoPolarity.Polar);
        public static readonly AminoAcidInfo His = new AminoAcidInfo("His", 'H', "Histidine", "組胺酸", AminoPolarity.PositiveCharged);
        public static readonly AminoAcidInfo Gln = new AminoAcidInfo("Gln", 'Q', "Glutamine", "麩醯胺酸", AminoPolarity.Polar);
        public static readonly AminoAcidInfo Asn = new AminoAcidInfo("Asn", 'N', "Asparagine", "天門冬醯胺", AminoPolarity.Polar);
        public static readonly AminoAcidInfo Lys = new AminoAcidInfo("Lys", 'K', "Lysine", "離胺酸", AminoPolarity.PositiveCharged);
        public static readonly AminoAcidInfo Asp = new AminoAcidInfo("Asp", 'D', "Aspartate", "天門冬胺酸", AminoPolarity.NegativeCharged);
        public static readonly AminoAcidInfo Glu = new AminoAcidInfo("Glu", 'E', "Glutamate", "麩胺酸", AminoPolarity.NegativeCharged);
        public static readonly AminoAcidInfo Cys = new AminoAcidInfo("Cys", 'C', "Cysteine", "半胱胺酸", AminoPolarity.Special);
        public static readonly AminoAcidInfo Trp = new AminoAcidInfo("Trp", 'W', "Tryptophan", "色胺酸", AminoPolarity.Hydrophobic);
        public static readonly AminoAcidInfo Arg = new AminoAcidInfo("Arg", 'R', "Arginine", "精胺酸", AminoPolarity.PositiveCharged);
        public static readonly AminoAcidInfo Gly = new AminoAcidInfo("Gly", 'G', "Glycine", "甘胺酸", AminoPolarity.Special);
        public static readonly AminoAcidInfo Stop = new AminoAcidInfo("STOP", '*', "Stop Codon", "終止密碼子", AminoPolarity.Stop);

        private static readonly Dictionary<string, AminoAcidInfo> Table = new Dictionary<string, AminoAcidInfo>(64)
        {
            ["UUU"] = Phe, ["UUC"] = Phe, ["UUA"] = Leu, ["UUG"] = Leu,
            ["CUU"] = Leu, ["CUC"] = Leu, ["CUA"] = Leu, ["CUG"] = Leu,
            ["AUU"] = Ile, ["AUC"] = Ile, ["AUA"] = Ile, ["AUG"] = Met,
            ["GUU"] = Val, ["GUC"] = Val, ["GUA"] = Val, ["GUG"] = Val,

            ["UCU"] = Ser, ["UCC"] = Ser, ["UCA"] = Ser, ["UCG"] = Ser,
            ["CCU"] = Pro, ["CCC"] = Pro, ["CCA"] = Pro, ["CCG"] = Pro,
            ["ACU"] = Thr, ["ACC"] = Thr, ["ACA"] = Thr, ["ACG"] = Thr,
            ["GCU"] = Ala, ["GCC"] = Ala, ["GCA"] = Ala, ["GCG"] = Ala,

            ["UAU"] = Tyr, ["UAC"] = Tyr, ["UAA"] = Stop, ["UAG"] = Stop,
            ["CAU"] = His, ["CAC"] = His, ["CAA"] = Gln, ["CAG"] = Gln,
            ["AAU"] = Asn, ["AAC"] = Asn, ["AAA"] = Lys, ["AAG"] = Lys,
            ["GAU"] = Asp, ["GAC"] = Asp, ["GAA"] = Glu, ["GAG"] = Glu,

            ["UGU"] = Cys, ["UGC"] = Cys, ["UGA"] = Stop, ["UGG"] = Trp,
            ["CGU"] = Arg, ["CGC"] = Arg, ["CGA"] = Arg, ["CGG"] = Arg,
            ["AGU"] = Ser, ["AGC"] = Ser, ["AGA"] = Arg, ["AGG"] = Arg,
            ["GGU"] = Gly, ["GGC"] = Gly, ["GGA"] = Gly, ["GGG"] = Gly,
        };

        public static AminoAcidInfo Translate(Codon codon) => Table[codon.Rna];

        public static AminoAcidInfo Translate(string codonText) => Translate(Codon.Parse(codonText));

        public static bool IsStartCodon(Codon codon) => codon.Rna == "AUG";

        public static bool IsStopCodon(Codon codon) => Translate(codon).IsStop;

        public static IReadOnlyList<Codon> AllCodons
        {
            get
            {
                var list = new List<Codon>(64);
                Nucleotide[] order = { Nucleotide.C, Nucleotide.U, Nucleotide.A, Nucleotide.G };
                foreach (var a in order)
                    foreach (var b in order)
                        foreach (var c in order)
                            list.Add(new Codon(a, b, c));
                return list;
            }
        }
    }
}
