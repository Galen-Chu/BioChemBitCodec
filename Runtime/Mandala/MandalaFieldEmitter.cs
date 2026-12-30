using System;
using System.Collections.Generic;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Mandala
{
    /// <summary>
    /// Normalized polar stroke primitive emitted by a circuit tick for Unity Shader / Mesh / Canvas rendering.
    /// </summary>
    public readonly struct MandalaArcStroke
    {
        public int Tick { get; }
        public double AngleStartDeg { get; }
        public double AngleEndDeg { get; }
        public float InnerRadius { get; }   // 0.0 .. 1.0
        public float OuterRadius { get; }   // 0.0 .. 1.0
        public float Intensity { get; }     // 0.0 .. 1.0
        public AminoPolarity Polarity { get; }
        public int HexagramNumber { get; }
        public bool IsChannelBeam { get; }

        public MandalaArcStroke(
            int tick, double angleStartDeg, double angleEndDeg,
            float innerRadius, float outerRadius, float intensity,
            AminoPolarity polarity, int hexagramNumber, bool isChannelBeam)
        {
            Tick = tick;
            AngleStartDeg = angleStartDeg;
            AngleEndDeg = angleEndDeg;
            InnerRadius = innerRadius;
            OuterRadius = outerRadius;
            Intensity = intensity;
            Polarity = polarity;
            HexagramNumber = hexagramNumber;
            IsChannelBeam = isChannelBeam;
        }
    }

    public sealed class MandalaFrameSpec
    {
        public int FoldSymmetry { get; }
        public float RotationOffsetDeg { get; }
        public float EnergyLevel { get; }
        public IReadOnlyList<MandalaArcStroke> Strokes { get; }

        public MandalaFrameSpec(
            int foldSymmetry, float rotationOffsetDeg, float energyLevel,
            IReadOnlyList<MandalaArcStroke> strokes)
        {
            FoldSymmetry = foldSymmetry;
            RotationOffsetDeg = rotationOffsetDeg;
            EnergyLevel = energyLevel;
            Strokes = strokes;
        }
    }

    /// <summary>
    /// Pure C# generative Kaleidoscope Mandala emitter.
    /// Transforms deterministic Sigil Circuit ticks into normalized polar geometry and fold parameters
    /// so Unity's KaleidoscopeMandala.shader and the web prototype share identical mathematical choreography.
    /// </summary>
    public static class MandalaFieldEmitter
    {
        private static readonly int[] AllowedFolds = { 4, 6, 8, 12, 16 };

        public static MandalaFrameSpec Emit(CircuitSimulationResult sim, int? overrideFolds = null)
        {
            if (sim == null) throw new ArgumentNullException(nameof(sim));

            var strokes = new List<MandalaArcStroke>();
            int totalYang = 0;
            int totalNodes = 0;
            int maxTick = Math.Max(1, sim.History.Count - 1);

            foreach (var snap in sim.History)
            {
                float tickRadius = 0.22f + 0.68f * ((float)snap.Tick / maxTick);

                foreach (var kv in snap.Nodes)
                {
                    NodeTickState st = kv.Value;
                    double angle = RaveMandala.GateCenterAngleDegrees(st.Hexagram.Number);
                    int yang = BitOperators.YangCount(st.Bits);
                    totalYang += yang;
                    totalNodes++;

                    float span = 8.0f + yang * 4.5f;
                    float rIn = Math.Max(0.12f, tickRadius - 0.08f);
                    float rOut = Math.Min(0.95f, tickRadius + 0.06f);
                    float intensity = st.AminoAcid.IsStop ? 0.35f : (0.55f + 0.075f * yang);

                    strokes.Add(new MandalaArcStroke(
                        snap.Tick, angle - span * 0.5, angle + span * 0.5,
                        rIn, rOut, Math.Min(1.0f, intensity),
                        st.AminoAcid.Polarity, st.Hexagram.Number, isChannelBeam: false));
                }

                foreach (var ch in snap.CompletedChannels)
                {
                    double a1 = RaveMandala.GateCenterAngleDegrees(ch.GateA);
                    double a2 = RaveMandala.GateCenterAngleDegrees(ch.GateB);
                    strokes.Add(new MandalaArcStroke(
                        snap.Tick, a1, a2,
                        0.15f, 0.90f, 1.0f,
                        AminoPolarity.Special, ch.GateA, isChannelBeam: true));
                }
            }

            float avgYang = totalNodes > 0 ? (float)totalYang / (totalNodes * 6.0f) : 0.5f;
            int folds = overrideFolds ?? AllowedFolds[Math.Min(AllowedFolds.Length - 1, (int)(avgYang * AllowedFolds.Length))];
            float rot = (sim.FinalSnapshot.CompletedChannels.Count * 15.0f) % 360.0f;

            return new MandalaFrameSpec(folds, rot, avgYang, strokes);
        }
    }
}
