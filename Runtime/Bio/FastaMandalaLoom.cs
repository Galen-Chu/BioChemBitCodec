using System;
using System.Collections.Generic;
using System.Text;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Mandala;
using BioChemBitCodec.Serialization;

namespace BioChemBitCodec.Bio
{
    public sealed class CodonTimelineStep
    {
        public int Index { get; }
        public float TimeSec { get; }
        public Codon Codon { get; }
        public byte Bits { get; }
        public HexagramInfo Hexagram { get; }
        public AminoAcidInfo AminoAcid { get; }
        public double GateAngleDeg { get; }
        public int HammingDeltaFromPrev { get; }
        public MutationKind TransitionFromPrev { get; }
        public float CumulativeGcRatio { get; }
        public IReadOnlyList<HdChannel> WindowChannels { get; }
        public MandalaArcStroke Stroke { get; }
        public int FoldSymmetry { get; }
        public float Energy { get; }

        public CodonTimelineStep(
            int index, float timeSec, Codon codon, byte bits, HexagramInfo hexagram,
            AminoAcidInfo aminoAcid, double gateAngleDeg, int hammingDeltaFromPrev,
            MutationKind transitionFromPrev, float cumulativeGcRatio,
            IReadOnlyList<HdChannel> windowChannels, MandalaArcStroke stroke,
            int foldSymmetry, float energy)
        {
            Index = index;
            TimeSec = timeSec;
            Codon = codon;
            Bits = bits;
            Hexagram = hexagram;
            AminoAcid = aminoAcid;
            GateAngleDeg = gateAngleDeg;
            HammingDeltaFromPrev = hammingDeltaFromPrev;
            TransitionFromPrev = transitionFromPrev;
            CumulativeGcRatio = cumulativeGcRatio;
            WindowChannels = windowChannels;
            Stroke = stroke;
            FoldSymmetry = foldSymmetry;
            Energy = energy;
        }
    }

    public sealed class FastaMandalaTimeline
    {
        public string Header { get; }
        public string CodecName { get; }
        public int ReadingFrame { get; }
        public int SlidingWindowSize { get; }
        public float CodonsPerSecond { get; }
        public double TotalGcRatio { get; }
        public string PeptideSequence { get; }
        public int UniqueHexagramCount { get; }
        public int SynonymousTransitionCount { get; }
        public int StopCodonCount { get; }
        public IReadOnlyList<HdChannel> DistinctChannelsIgnited { get; }
        public IReadOnlyList<CodonTimelineStep> Steps { get; }
        public GeneticCodeTable CodeTable { get; }
        /// <summary>In-frame codons left out because they contain an ambiguous base such as N.</summary>
        public int AmbiguousCodonCount { get; }
        /// <summary>Zero-based position of the woven record in the FASTA text.</summary>
        public int RecordIndex { get; }
        /// <summary>Number of records in the FASTA text. Only one of them is woven per timeline.</summary>
        public int RecordCount { get; }

        public float TotalDurationSec => Steps.Count == 0 ? 0f : Steps[Steps.Count - 1].TimeSec + (1f / Math.Max(0.1f, CodonsPerSecond));

        public FastaMandalaTimeline(
            string header, string codecName, int readingFrame, int slidingWindowSize,
            float codonsPerSecond, double totalGcRatio, string peptideSequence,
            int uniqueHexagramCount, int synonymousTransitionCount, int stopCodonCount,
            IReadOnlyList<HdChannel> distinctChannelsIgnited, IReadOnlyList<CodonTimelineStep> steps,
            GeneticCodeTable codeTable = GeneticCodeTable.StandardNuclear, int ambiguousCodonCount = 0,
            int recordIndex = 0, int recordCount = 1)
        {
            Header = header;
            CodecName = codecName;
            ReadingFrame = readingFrame;
            SlidingWindowSize = slidingWindowSize;
            CodonsPerSecond = codonsPerSecond;
            TotalGcRatio = totalGcRatio;
            PeptideSequence = peptideSequence;
            UniqueHexagramCount = uniqueHexagramCount;
            SynonymousTransitionCount = synonymousTransitionCount;
            StopCodonCount = stopCodonCount;
            DistinctChannelsIgnited = distinctChannelsIgnited;
            Steps = steps;
            CodeTable = codeTable;
            AmbiguousCodonCount = ambiguousCodonCount;
            RecordIndex = recordIndex;
            RecordCount = recordCount;
        }

        /// <summary>
        /// Exports a Unity-ready animation keyframe track JSON driving KaleidoscopeMandala.shader
        /// (_Folds, _Energy, _AngleOffset, _ActiveBits, _ChannelCount) frame by frame.
        /// </summary>
        public string ToAnimationJson(bool indented = true)
        {
            var frames = new List<object>(Steps.Count);
            foreach (var s in Steps)
            {
                var chKeys = new List<object>(s.WindowChannels.Count);
                foreach (var ch in s.WindowChannels) chKeys.Add(ch.ToString());

                frames.Add(new Dictionary<string, object>
                {
                    ["index"] = s.Index,
                    ["timeSec"] = Math.Round(s.TimeSec, 4),
                    ["codon"] = s.Codon.Rna,
                    ["bits"] = (int)s.Bits,
                    ["hexagram"] = s.Hexagram.Number,
                    ["hexagramName"] = s.Hexagram.NameZh,
                    ["hexagramNameEn"] = s.Hexagram.NameEn,
                    ["aminoAcid"] = s.AminoAcid.Code3,
                    ["polarity"] = s.AminoAcid.Polarity.ToString(),
                    ["transition"] = s.TransitionFromPrev.ToString(),
                    ["windowChannels"] = chKeys,
                    ["shader"] = new Dictionary<string, object>
                    {
                        ["_Folds"] = s.FoldSymmetry,
                        ["_Energy"] = Math.Round(s.Energy, 4),
                        ["_AngleOffset"] = Math.Round(s.GateAngleDeg * Math.PI / 180.0, 5),
                        ["_ActiveBits"] = (int)s.Bits,
                        ["_ChannelCount"] = s.WindowChannels.Count
                    }
                });
            }

            var channelSummary = new List<object>(DistinctChannelsIgnited.Count);
            foreach (var ch in DistinctChannelsIgnited) channelSummary.Add(ch.ToString());

            var root = new Dictionary<string, object>
            {
                ["schemaVersion"] = "1.0",
                ["kind"] = "FastaMandalaAnimationTrack",
                ["header"] = Header,
                ["codec"] = CodecName,
                ["readingFrame"] = ReadingFrame,
                ["geneticCodeTable"] = (int)CodeTable,
                ["ambiguousCodons"] = AmbiguousCodonCount,
                ["slidingWindowSize"] = SlidingWindowSize,
                ["codonsPerSecond"] = Math.Round(CodonsPerSecond, 3),
                ["totalDurationSec"] = Math.Round(TotalDurationSec, 3),
                ["totalGcRatio"] = Math.Round(TotalGcRatio, 4),
                ["peptide"] = PeptideSequence,
                ["uniqueHexagrams"] = UniqueHexagramCount,
                ["synonymousTransitions"] = SynonymousTransitionCount,
                ["stopCodons"] = StopCodonCount,
                ["channelsIgnited"] = channelSummary,
                ["keyframes"] = frames
            };

            return MinimalJson.Serialize(root, indented);
        }
    }

    /// <summary>
    /// Compiles a FASTA DNA/RNA sequence into a deterministic Kaleidoscope Mandala timeline
    /// with sliding-window Human Design channel detection and Unity shader animation export.
    /// </summary>
    public static class FastaMandalaLoom
    {
        private static readonly int[] AllowedFolds = { 4, 6, 8, 12, 16 };

        /// <summary>Weaves one record of a FASTA text. <paramref name="recordIndex"/> selects it (zero-based).</summary>
        public static FastaMandalaTimeline Compile(
            string fastaText,
            ICodonHexagramCodec codec = null,
            int readingFrame = 0,
            bool autoOrf = false,
            bool stopAtTerminator = false,
            int slidingWindowSize = 4,
            float codonsPerSecond = 2.0f,
            GeneticCodeTable codeTable = GeneticCodeTable.StandardNuclear,
            int recordIndex = 0)
        {
            var records = FastaParser.Parse(fastaText);
            if (records.Count == 0)
                throw new ArgumentException("Input does not contain any valid DNA/RNA bases.", nameof(fastaText));
            if (recordIndex < 0 || recordIndex >= records.Count)
                throw new ArgumentOutOfRangeException(nameof(recordIndex), $"Record index must be 0..{records.Count - 1}.");
            if (!records[recordIndex].HasKnownBases)
                throw new ArgumentException($"Record '{records[recordIndex].Header}' does not contain any valid DNA/RNA bases.", nameof(fastaText));

            return CompileRecord(
                records[recordIndex], codec, readingFrame, autoOrf, stopAtTerminator,
                slidingWindowSize, codonsPerSecond, codeTable, recordIndex, records.Count);
        }

        public static FastaMandalaTimeline CompileRecord(
            FastaRecord record,
            ICodonHexagramCodec codec = null,
            int readingFrame = 0,
            bool autoOrf = false,
            bool stopAtTerminator = false,
            int slidingWindowSize = 4,
            float codonsPerSecond = 2.0f,
            GeneticCodeTable codeTable = GeneticCodeTable.StandardNuclear,
            int recordIndex = 0,
            int recordCount = 1)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            codec = codec ?? BiochemBitCodec.Instance;
            slidingWindowSize = Math.Max(2, Math.Min(16, slidingWindowSize));
            codonsPerSecond = Math.Max(0.1f, codonsPerSecond);

            var frame = FastaParser.ReadFrame(record, readingFrame, autoOrf, stopAtTerminator, codeTable);
            var codons = new List<Codon>(frame.Count);
            var followsGap = new List<bool>(frame.Count);
            int ambiguousCodons = 0;
            bool gap = false;
            foreach (var slot in frame)
            {
                if (!slot.HasValue) { ambiguousCodons++; gap = true; continue; }
                codons.Add(slot.Value);
                followsGap.Add(gap);
                gap = false;
            }
            var steps = new List<CodonTimelineStep>(codons.Count);
            var peptide = new StringBuilder(codons.Count);
            var uniqueHex = new HashSet<int>();
            var ignitedChannelMap = new Dictionary<string, HdChannel>(StringComparer.Ordinal);
            var windowQueue = new Queue<int>();

            int gcSoFar = 0;
            int basesSoFar = 0;
            int synCount = 0;
            int stopCount = 0;
            byte prevBits = 0;
            bool hasPrev = false;
            int denom = Math.Max(1, codons.Count - 1);

            for (int i = 0; i < codons.Count; i++)
            {
                Codon c = codons[i];
                if (followsGap[i]) hasPrev = false; // the neighbour is unknown, so there is no transition to classify
                byte bits = codec.Encode(c);
                HexagramInfo hex = HexagramTable.FromBits(bits);
                AminoAcidInfo aa = GeneticCode.Translate(c, codeTable);
                double angle = RaveMandala.GateCenterAngleDegrees(hex.Number);

                peptide.Append(aa.Code1);
                uniqueHex.Add(hex.Number);
                if (aa.IsStop) stopCount++;

                foreach (char b in c.Rna)
                {
                    basesSoFar++;
                    if (b == 'G' || b == 'C') gcSoFar++;
                }
                float cumGc = basesSoFar > 0 ? (float)gcSoFar / basesSoFar : 0f;

                int hamming = hasPrev ? BitOperators.HammingDistance(prevBits, bits) : 0;
                MutationKind trans = hasPrev ? BitOperators.ClassifyMutation(prevBits, bits, codec, codeTable) : MutationKind.Identical;
                if (hasPrev && trans == MutationKind.Synonymous) synCount++;

                windowQueue.Enqueue(hex.Number);
                while (windowQueue.Count > slidingWindowSize) windowQueue.Dequeue();
                var windowChannels = RaveMandala.ActiveChannels(windowQueue);
                foreach (var ch in windowChannels)
                {
                    string chKey = ch.ToString();
                    if (!ignitedChannelMap.ContainsKey(chKey))
                        ignitedChannelMap[chKey] = ch;
                }

                int yang = BitOperators.YangCount(bits);
                float tNorm = (float)i / denom;
                float radius = 0.20f + 0.72f * tNorm;
                float span = 8f + yang * 4.5f;
                float energy = Math.Min(1f, 0.35f + (yang / 6f) * 0.45f + (windowChannels.Count > 0 ? 0.20f : 0f));
                int foldIdx = Math.Min(AllowedFolds.Length - 1, (int)(cumGc * AllowedFolds.Length));
                int folds = windowChannels.Count > 0 ? Math.Max(12, AllowedFolds[foldIdx]) : AllowedFolds[foldIdx];

                var stroke = new MandalaArcStroke(
                    i,
                    angle - span * 0.5,
                    angle + span * 0.5,
                    Math.Max(0.12f, radius - 0.06f),
                    Math.Min(0.95f, radius + 0.06f),
                    aa.IsStop ? 0.35f : energy,
                    aa.Polarity,
                    hex.Number,
                    isChannelBeam: windowChannels.Count > 0);

                steps.Add(new CodonTimelineStep(
                    i,
                    i / codonsPerSecond,
                    c,
                    bits,
                    hex,
                    aa,
                    angle,
                    hamming,
                    trans,
                    cumGc,
                    windowChannels,
                    stroke,
                    folds,
                    energy));

                prevBits = bits;
                hasPrev = true;
            }

            var distinctChannels = new List<HdChannel>(ignitedChannelMap.Values);
            return new FastaMandalaTimeline(
                record.Header,
                codec is RaveMandalaCodec ? "rave" : "biochem",
                readingFrame,
                slidingWindowSize,
                codonsPerSecond,
                record.GcRatio,
                peptide.ToString(),
                uniqueHex.Count,
                synCount,
                stopCount,
                distinctChannels,
                steps,
                codeTable,
                ambiguousCodons,
                recordIndex,
                recordCount);
        }
    }
}
