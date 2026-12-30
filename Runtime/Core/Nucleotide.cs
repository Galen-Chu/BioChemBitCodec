using System;

namespace BioChemBitCodec.Core
{
    /// <summary>
    /// Four RNA/DNA nucleotides encoded on two orthogonal biochemical axes:
    /// Purine/Pyrimidine (structure: A,G=1; U,C=0) and Keto/Amino (functional group: G,U=1; A,C=0).
    /// Under this encoding, bitwise inversion (~bits &amp; 0b11) is exact Watson-Crick complementarity (G↔C, A↔U).
    /// </summary>
    public enum Nucleotide : byte
    {
        /// <summary>Cytosine — Pyrimidine (0), Amino (0) → 00 (太陰)</summary>
        C = 0b00,

        /// <summary>Uracil / Thymine — Pyrimidine (0), Keto (1) → 01 (少陰)</summary>
        U = 0b01,

        /// <summary>Adenine — Purine (1), Amino (0) → 10 (少陽)</summary>
        A = 0b10,

        /// <summary>Guanine — Purine (1), Keto (1) → 11 (太陽)</summary>
        G = 0b11
    }

    /// <summary>
    /// Helper operations for biochemical 2-bit nucleotides and 3-base codons.
    /// </summary>
    public static class NucleotideExtensions
    {
        public static bool IsPurine(this Nucleotide n) => (((byte)n >> 1) & 1) == 1;

        public static bool IsKeto(this Nucleotide n) => ((byte)n & 1) == 1;

        /// <summary>True for G/C (3 hydrogen bonds), false for A/U (2 hydrogen bonds).</summary>
        public static bool IsStrongHydrogenBond(this Nucleotide n) => n == Nucleotide.G || n == Nucleotide.C;

        /// <summary>Exact Watson-Crick complement via 2-bit NOT: G↔C, A↔U.</summary>
        public static Nucleotide Complement(this Nucleotide n) => (Nucleotide)((~(byte)n) & 0b11);

        public static char ToRnaChar(this Nucleotide n)
        {
            switch (n)
            {
                case Nucleotide.C: return 'C';
                case Nucleotide.U: return 'U';
                case Nucleotide.A: return 'A';
                case Nucleotide.G: return 'G';
                default: throw new ArgumentOutOfRangeException(nameof(n), n, null);
            }
        }

        public static char ToDnaChar(this Nucleotide n) => n == Nucleotide.U ? 'T' : n.ToRnaChar();

        public static string ToSiXiangZh(this Nucleotide n)
        {
            switch (n)
            {
                case Nucleotide.G: return "太陽";
                case Nucleotide.A: return "少陽";
                case Nucleotide.U: return "少陰";
                case Nucleotide.C: return "太陰";
                default: return "?";
            }
        }

        public static Nucleotide ParseBase(char ch)
        {
            switch (char.ToUpperInvariant(ch))
            {
                case 'C': return Nucleotide.C;
                case 'U':
                case 'T': return Nucleotide.U;
                case 'A': return Nucleotide.A;
                case 'G': return Nucleotide.G;
                default:
                    throw new ArgumentException($"Invalid nucleotide character '{ch}'. Expected A, U/T, G, or C.", nameof(ch));
            }
        }
    }

    /// <summary>
    /// Immutable 3-nucleotide codon (64 states, 6 bits).
    /// </summary>
    public readonly struct Codon : IEquatable<Codon>
    {
        public Nucleotide Base1 { get; }
        public Nucleotide Base2 { get; }
        public Nucleotide Base3 { get; }

        public Codon(Nucleotide base1, Nucleotide base2, Nucleotide base3)
        {
            Base1 = base1;
            Base2 = base2;
            Base3 = base3;
        }

        public static Codon Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length != 3)
            {
                throw new ArgumentException($"Codon must be exactly 3 bases, got '{text}'.", nameof(text));
            }
            string s = text.Trim();
            return new Codon(
                NucleotideExtensions.ParseBase(s[0]),
                NucleotideExtensions.ParseBase(s[1]),
                NucleotideExtensions.ParseBase(s[2]));
        }

        /// <summary>RNA representation (e.g., "AUG").</summary>
        public string Rna => new string(new[] { Base1.ToRnaChar(), Base2.ToRnaChar(), Base3.ToRnaChar() });

        /// <summary>DNA representation (e.g., "ATG").</summary>
        public string Dna => new string(new[] { Base1.ToDnaChar(), Base2.ToDnaChar(), Base3.ToDnaChar() });

        /// <summary>Watson-Crick complement codon (5'→3' position-wise complement, e.g., AUG → UAC).</summary>
        public Codon Complement() => new Codon(Base1.Complement(), Base2.Complement(), Base3.Complement());

        /// <summary>Reverse-complement anticodon (3'→5' antiparallel, e.g., AUG → CAU).</summary>
        public Codon ReverseComplement() => new Codon(Base3.Complement(), Base2.Complement(), Base1.Complement());

        /// <summary>
        /// Packs the codon into 6 bits (bit 0 = bottom line 初爻 .. bit 5 = top line 上爻):
        /// (bit 0, bit 1) = (Purine1, Keto1), (bit 2, bit 3) = (Purine2, Keto2), (bit 4, bit 5) = (Purine3, Keto3).
        /// </summary>
        public byte ToBits()
        {
            int b0 = Base1.IsPurine() ? 1 : 0;
            int b1 = Base1.IsKeto() ? 1 : 0;
            int b2 = Base2.IsPurine() ? 1 : 0;
            int b3 = Base2.IsKeto() ? 1 : 0;
            int b4 = Base3.IsPurine() ? 1 : 0;
            int b5 = Base3.IsKeto() ? 1 : 0;
            return (byte)(b0 | (b1 << 1) | (b2 << 2) | (b3 << 3) | (b4 << 4) | (b5 << 5));
        }

        public static Codon FromBits(byte bits)
        {
            int v = bits & 0b111111;
            Nucleotide n1 = (Nucleotide)(((v & 1) << 1) | ((v >> 1) & 1));
            Nucleotide n2 = (Nucleotide)((((v >> 2) & 1) << 1) | ((v >> 3) & 1));
            Nucleotide n3 = (Nucleotide)((((v >> 4) & 1) << 1) | ((v >> 5) & 1));
            return new Codon(n1, n2, n3);
        }

        public bool Equals(Codon other) => Base1 == other.Base1 && Base2 == other.Base2 && Base3 == other.Base3;
        public override bool Equals(object obj) => obj is Codon other && Equals(other);
        public override int GetHashCode() => ToBits();
        public override string ToString() => Rna;
        public static bool operator ==(Codon left, Codon right) => left.Equals(right);
        public static bool operator !=(Codon left, Codon right) => !left.Equals(right);
    }
}
