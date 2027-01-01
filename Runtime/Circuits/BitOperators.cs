using System;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Circuits
{
    /// <summary>Biochemical effect of transforming one 6-bit codon state into another.</summary>
    public enum MutationKind
    {
        Identical,
        /// <summary>Different codon/hexagram, identical amino acid (e.g., Wobble transition).</summary>
        Synonymous,
        /// <summary>Different amino acid.</summary>
        Missense,
        /// <summary>Amino acid mutated into a premature STOP codon.</summary>
        Nonsense,
        /// <summary>STOP codon rescued into a coding amino acid.</summary>
        Readthrough,
        /// <summary>Start codon AUG mutated into a different amino acid.</summary>
        StartLoss
    }

    /// <summary>Unary and binary 6-bit sigil circuit gate types.</summary>
    public enum GateKind
    {
        Input,
        Output,
        /// <summary>錯卦 (6-bit NOT) = Watson-Crick Complement.</summary>
        CuoNot,
        /// <summary>綜卦 (6-bit reverse: lines 1..6 → 6..1).</summary>
        ZongReverse,
        /// <summary>互卦 (Nuclear hexagram: lines [2,3,4] lower + [3,4,5] upper).</summary>
        HuNuclear,
        /// <summary>動爻 (Single-line bit flip, parameter Line 1..6).</summary>
        FlipLine,
        /// <summary>合相 0° (Bitwise AND).</summary>
        ConjunctionAnd,
        /// <summary>對相 180° (Bitwise XOR).</summary>
        OppositionXor,
        /// <summary>三分相 120° (Bitwise OR).</summary>
        TrineOr,
        /// <summary>四分相 90° (Bitwise NAND).</summary>
        SquareNand,
        /// <summary>六分相 60° (Bitwise XNOR).</summary>
        SextileXnor
    }

    /// <summary>
    /// Pure 6-bit I Ching × Molecular Biology × Astrological Aspect operators.
    /// All outputs are strictly masked to 6 bits (0..63).
    /// </summary>
    public static class BitOperators
    {
        public const byte Mask6 = 0b111111;

        /// <summary>錯卦 (NOT): inverts all 6 lines. Under BiochemBitCodec, exact Watson-Crick complement.</summary>
        public static byte Cuo(byte bits) => (byte)((~bits) & Mask6);

        /// <summary>綜卦 (Reverse): flips hexagram upside-down (bit 0↔5, 1↔4, 2↔3).</summary>
        public static byte Zong(byte bits)
        {
            int v = bits & Mask6;
            int r = 0;
            for (int i = 0; i < 6; i++)
            {
                if (((v >> i) & 1) != 0)
                    r |= 1 << (5 - i);
            }
            return (byte)r;
        }

        /// <summary>互卦 (Nuclear): lower = lines 2,3,4 (bits 1,2,3); upper = lines 3,4,5 (bits 2,3,4).</summary>
        public static byte Hu(byte bits)
        {
            int v = bits & Mask6;
            int lower = (v >> 1) & 0b111; // bits 1,2,3
            int upper = (v >> 2) & 0b111; // bits 2,3,4
            return (byte)((upper << 3) | lower);
        }

        /// <summary>動爻 (Single-line bit flip): 1-based line 1..6 (line 6 = Wobble transition bit).</summary>
        public static byte FlipLine(byte bits, int oneBasedLine)
        {
            if (oneBasedLine < 1 || oneBasedLine > 6)
                throw new ArgumentOutOfRangeException(nameof(oneBasedLine), "Line must be 1..6.");
            return (byte)((bits ^ (1 << (oneBasedLine - 1))) & Mask6);
        }

        /// <summary>合相 0° — Bitwise AND.</summary>
        public static byte ConjunctionAnd(byte a, byte b) => (byte)((a & b) & Mask6);

        /// <summary>對相 180° — Bitwise XOR.</summary>
        public static byte OppositionXor(byte a, byte b) => (byte)((a ^ b) & Mask6);

        /// <summary>三分相 120° — Bitwise OR.</summary>
        public static byte TrineOr(byte a, byte b) => (byte)((a | b) & Mask6);

        /// <summary>四分相 90° — Bitwise NAND.</summary>
        public static byte SquareNand(byte a, byte b) => (byte)((~(a & b)) & Mask6);

        /// <summary>六分相 60° — Bitwise XNOR.</summary>
        public static byte SextileXnor(byte a, byte b) => (byte)((~(a ^ b)) & Mask6);

        /// <summary>Number of Yang lines (set bits, 0..6).</summary>
        public static int YangCount(byte bits)
        {
            int v = bits & Mask6;
            int count = 0;
            while (v != 0)
            {
                count += v & 1;
                v >>= 1;
            }
            return count;
        }

        /// <summary>Hamming distance (number of changing lines 動爻數, 0..6) between two states.</summary>
        public static int HammingDistance(byte a, byte b) => YangCount((byte)((a ^ b) & Mask6));

        /// <summary>Evaluates a gate against 1 or 2 6-bit inputs.</summary>
        public static byte Evaluate(GateKind kind, byte a, byte b = 0, int lineParam = 6)
        {
            switch (kind)
            {
                case GateKind.Input:
                case GateKind.Output:
                    return (byte)(a & Mask6);
                case GateKind.CuoNot:
                    return Cuo(a);
                case GateKind.ZongReverse:
                    return Zong(a);
                case GateKind.HuNuclear:
                    return Hu(a);
                case GateKind.FlipLine:
                    return FlipLine(a, lineParam);
                case GateKind.ConjunctionAnd:
                    return ConjunctionAnd(a, b);
                case GateKind.OppositionXor:
                    return OppositionXor(a, b);
                case GateKind.TrineOr:
                    return TrineOr(a, b);
                case GateKind.SquareNand:
                    return SquareNand(a, b);
                case GateKind.SextileXnor:
                    return SextileXnor(a, b);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>Classifies the biochemical mutation produced when state transitions from before → after.</summary>
        public static MutationKind ClassifyMutation(
            byte beforeBits, byte afterBits, ICodonHexagramCodec codec = null,
            GeneticCodeTable table = GeneticCodeTable.StandardNuclear)
        {
            byte a = (byte)(beforeBits & Mask6);
            byte b = (byte)(afterBits & Mask6);
            if (a == b) return MutationKind.Identical;

            codec = codec ?? BiochemBitCodec.Instance;
            Codon cBefore = codec.Decode(a);
            Codon cAfter = codec.Decode(b);
            AminoAcidInfo aaBefore = GeneticCode.Translate(cBefore, table);
            AminoAcidInfo aaAfter = GeneticCode.Translate(cAfter, table);

            if (GeneticCode.IsStartCodon(cBefore, table) && !GeneticCode.IsStartCodon(cAfter, table))
                return aaAfter.IsStop ? MutationKind.Nonsense : MutationKind.StartLoss;
            if (!aaBefore.IsStop && aaAfter.IsStop)
                return MutationKind.Nonsense;
            if (aaBefore.IsStop && !aaAfter.IsStop)
                return MutationKind.Readthrough;
            return aaBefore.Code1 == aaAfter.Code1 ? MutationKind.Synonymous : MutationKind.Missense;
        }
    }
}
