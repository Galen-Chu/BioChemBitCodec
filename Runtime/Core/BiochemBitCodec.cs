using System;
using System.Collections.Generic;

namespace BioChemBitCodec.Core
{
    /// <summary>
    /// Pluggable mapping strategy between 64 DNA/RNA codons, 6-bit signals,
    /// 64 I Ching hexagrams, amino acids, and Rave Mandala coordinates.
    /// </summary>
    public interface ICodonHexagramCodec
    {
        string CodecId { get; }
        string DisplayName { get; }
        bool PreservesWatsonCrickAsBitwiseNot { get; }

        byte Encode(Codon codon);
        Codon Decode(byte bits);
        HexagramInfo ToHexagram(Codon codon);
        Codon ToCodon(int hexagramNumber);
        AminoAcidInfo Translate(byte bits);
        double ToMandalaAngleDegrees(int hexagramNumber);
    }

    /// <summary>
    /// Model A (Default): Biochemical Dual-Axis 6-bit Strict Isomorphism.
    /// Encodes each base as (Purine, Keto): G=11, A=10, U=01, C=00, stacked bottom-to-top.
    /// Guarantees:
    ///   - Cuo (6-bit NOT) == exact Watson-Crick complement (64/64)
    ///   - Top-line flip (bit 5) == 3rd-position Wobble transition (A↔G, C↔U; 28/32 synonymous)
    ///   - GGG = #1 乾為天 (Gly), CCC = #2 坤為地 (Pro), AUG = #25 天雷無妄 (Met Start)
    /// </summary>
    public sealed class BiochemBitCodec : ICodonHexagramCodec
    {
        public static readonly BiochemBitCodec Instance = new BiochemBitCodec();

        public string CodecId => "biochem-bit-v1";
        public string DisplayName => "BiochemBitCodec (Purine × Keto 6-bit Isomorphism)";
        public bool PreservesWatsonCrickAsBitwiseNot => true;

        public byte Encode(Codon codon) => codon.ToBits();

        public Codon Decode(byte bits) => Codon.FromBits(bits);

        public HexagramInfo ToHexagram(Codon codon) => HexagramTable.FromBits(codon.ToBits());

        public Codon ToCodon(int hexagramNumber) => Codon.FromBits(HexagramTable.FromNumber(hexagramNumber).Bits);

        public AminoAcidInfo Translate(byte bits) => GeneticCode.Translate(Codon.FromBits(bits));

        public double ToMandalaAngleDegrees(int hexagramNumber) => RaveMandala.GateStartLongitude(hexagramNumber);
    }

    /// <summary>Human Design 9 BodyGraph Energy Centers.</summary>
    public enum BodyCenter
    {
        Head,
        Ajna,
        Throat,
        G,
        Heart,
        Sacral,
        SolarPlexus,
        Spleen,
        Root
    }

    public readonly struct HdChannel : IEquatable<HdChannel>
    {
        public int GateA { get; }
        public int GateB { get; }
        public BodyCenter CenterA { get; }
        public BodyCenter CenterB { get; }

        public HdChannel(int gateA, int gateB, BodyCenter centerA, BodyCenter centerB)
        {
            GateA = Math.Min(gateA, gateB);
            GateB = Math.Max(gateA, gateB);
            CenterA = centerA;
            CenterB = centerB;
        }

        public bool Equals(HdChannel other) => GateA == other.GateA && GateB == other.GateB;
        public override bool Equals(object obj) => obj is HdChannel other && Equals(other);
        public override int GetHashCode() => (GateA << 8) | GateB;
        public override string ToString() => $"{GateA}-{GateB}";
    }

    /// <summary>
    /// Model B: Canonical Human Design Rave Mandala geometry (64 gates starting at 302° / 2° Aquarius,
    /// 5.625° per gate, 9 BodyGraph centers, 36 channels) aligned with TASK-Schedule.
    /// </summary>
    public static class RaveMandala
    {
        public const double StartLongitudeDeg = 302.0; // 2° Aquarius (Gate 41)
        public const double GateArcDeg = 5.625;        // 360 / 64

        public static readonly int[] GateOrder =
        {
            41, 19, 13, 49, 30, 55, 37, 63, 22, 36, 25, 17, 21, 51, 42,  3,
            27, 24,  2, 23,  8, 20, 16, 35, 45, 12, 15, 52, 39, 53, 62, 56,
            31, 33,  7,  4, 29, 59, 40, 64, 47,  6, 46, 18, 48, 57, 32, 50,
            28, 44,  1, 43, 14, 34,  9,  5, 26, 11, 10, 58, 38, 54, 61, 60,
        };

        private static readonly Dictionary<int, int> GateToWheelIndex = new Dictionary<int, int>(64);
        private static readonly Dictionary<int, BodyCenter> GateToCenter = new Dictionary<int, BodyCenter>(64);
        private static readonly List<HdChannel> AllChannels = new List<HdChannel>(36);

        static RaveMandala()
        {
            for (int i = 0; i < GateOrder.Length; i++)
                GateToWheelIndex[GateOrder[i]] = i;

            void RegCenter(BodyCenter center, params int[] gates)
            {
                foreach (int g in gates) GateToCenter[g] = center;
            }

            RegCenter(BodyCenter.Head,        64, 61, 63);
            RegCenter(BodyCenter.Ajna,        47, 24, 4, 17, 43, 11);
            RegCenter(BodyCenter.Throat,      62, 23, 56, 35, 12, 45, 33, 8, 31, 20, 16);
            RegCenter(BodyCenter.G,           7, 1, 13, 25, 46, 2, 15, 10);
            RegCenter(BodyCenter.Heart,       21, 40, 26, 51);
            RegCenter(BodyCenter.Sacral,      34, 5, 14, 29, 59, 9, 3, 42, 27);
            RegCenter(BodyCenter.SolarPlexus, 36, 22, 37, 6, 49, 55, 30);
            RegCenter(BodyCenter.Spleen,      48, 57, 44, 50, 32, 28, 18);
            RegCenter(BodyCenter.Root,        53, 60, 52, 19, 39, 41, 58, 38, 54);

            (int, int)[] pairs =
            {
                (1, 8), (2, 14), (3, 60), (4, 63), (5, 15), (6, 59), (7, 31), (9, 52),
                (10, 20), (10, 34), (10, 57), (11, 56), (12, 22), (13, 33), (16, 48),
                (17, 62), (18, 58), (19, 49), (20, 34), (20, 57), (21, 45), (23, 43),
                (24, 61), (25, 51), (26, 44), (27, 50), (28, 38), (29, 46), (30, 41),
                (32, 54), (34, 57), (35, 36), (37, 40), (39, 55), (42, 53), (47, 64),
            };
            foreach (var p in pairs)
            {
                AllChannels.Add(new HdChannel(p.Item1, p.Item2, GateToCenter[p.Item1], GateToCenter[p.Item2]));
            }
        }

        public static IReadOnlyList<HdChannel> Channels => AllChannels;

        public static int WheelIndex(int gate) => GateToWheelIndex[gate];

        public static double GateStartLongitude(int gate) =>
            (StartLongitudeDeg + GateToWheelIndex[gate] * GateArcDeg) % 360.0;

        public static double GateCenterAngleDegrees(int gate) =>
            (GateToWheelIndex[gate] + 0.5) * GateArcDeg;

        public static BodyCenter CenterOf(int gate) => GateToCenter[gate];

        /// <summary>Converts ecliptic longitude (0..360°) to (Gate 1..64, Line 1..6).</summary>
        public static (int Gate, int Line) GateLineFromLongitude(double lonDeg)
        {
            double offset = ((lonDeg - StartLongitudeDeg) % 360.0 + 360.0) % 360.0;
            int idx = (int)(offset / GateArcDeg);
            int gate = GateOrder[idx % 64];
            double frac = offset - idx * GateArcDeg;
            int line = Math.Min(6, Math.Max(1, (int)(frac / GateArcDeg * 6.0) + 1));
            return (gate, line);
        }

        /// <summary>Returns all channels completed by the active set of gate numbers (1..64).</summary>
        public static List<HdChannel> ActiveChannels(IEnumerable<int> activeGates)
        {
            var set = new HashSet<int>(activeGates);
            var hit = new List<HdChannel>();
            foreach (var ch in AllChannels)
            {
                if (set.Contains(ch.GateA) && set.Contains(ch.GateB))
                    hit.Add(ch);
            }
            return hit;
        }

        /// <summary>Returns all BodyGraph centers defined by the completed channels.</summary>
        public static HashSet<BodyCenter> DefinedCenters(IEnumerable<HdChannel> channels)
        {
            var defined = new HashSet<BodyCenter>();
            foreach (var ch in channels)
            {
                defined.Add(ch.CenterA);
                defined.Add(ch.CenterB);
            }
            return defined;
        }
    }

    /// <summary>
    /// Model B Codec wrapper: maps codons via wheel-order rotation aligned with Gate 41 = Start Codon AUG,
    /// while exposing Rave Mandala angles, channels, and centers.
    /// </summary>
    public sealed class RaveMandalaCodec : ICodonHexagramCodec
    {
        public static readonly RaveMandalaCodec Instance = new RaveMandalaCodec();

        private readonly Dictionary<byte, int> _bitsToGate = new Dictionary<byte, int>(64);
        private readonly Dictionary<int, byte> _gateToBits = new Dictionary<int, byte>(64);

        private RaveMandalaCodec()
        {
            // Align AUG (Start Codon) to Gate 41 (Rave New Year wheel index 0),
            // mapping the 64 biochemical 6-bit states cyclically onto RaveMandala.GateOrder.
            byte augBits = Codon.Parse("AUG").ToBits();
            for (int offset = 0; offset < 64; offset++)
            {
                byte bits = (byte)((augBits + offset) & 0b111111);
                int gate = RaveMandala.GateOrder[offset];
                _bitsToGate[bits] = gate;
                _gateToBits[gate] = bits;
            }
        }

        public string CodecId => "rave-mandala-v1";
        public string DisplayName => "RaveMandalaCodec (Gate 41 = AUG Start Alignment)";
        public bool PreservesWatsonCrickAsBitwiseNot => false;

        public byte Encode(Codon codon) => HexagramTable.FromNumber(_bitsToGate[codon.ToBits()]).Bits;

        public Codon Decode(byte bits)
        {
            int gate = HexagramTable.FromBits(bits).Number;
            return Codon.FromBits(_gateToBits[gate]);
        }

        public HexagramInfo ToHexagram(Codon codon) => HexagramTable.FromNumber(_bitsToGate[codon.ToBits()]);

        public Codon ToCodon(int hexagramNumber) => Codon.FromBits(_gateToBits[hexagramNumber]);

        public AminoAcidInfo Translate(byte bits) => GeneticCode.Translate(Decode(bits));

        public double ToMandalaAngleDegrees(int hexagramNumber) => RaveMandala.GateStartLongitude(hexagramNumber);
    }
}
