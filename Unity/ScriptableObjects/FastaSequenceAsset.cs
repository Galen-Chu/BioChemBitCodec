using UnityEngine;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Unity
{
    /// <summary>
    /// Native Unity ScriptableObject storing a DNA/RNA FASTA sequence and Mandala weaving parameters.
    /// </summary>
    [CreateAssetMenu(
        fileName = "NewFastaSequence",
        menuName = "BioChemBitCodec/FASTA Sequence Asset",
        order = 2)]
    public sealed class FastaSequenceAsset : ScriptableObject
    {
        [Header("Biological Metadata")]
        public string presetId = "custom-fasta";
        public string titleZh = "自訂基因序列";
        public string species = "Danio rerio";
        [TextArea(2, 4)] public string notes;

        [Header("FASTA / DNA / RNA Sequence")]
        [TextArea(6, 18)] public string fastaText = ">Custom_Sequence\nATGCGTCAGATGTACGTAGGTTGGCCGAAATTTGGCAGTCAGTAA";

        [Header("Loom Parameters")]
        [Tooltip("Which record to weave when the text holds several (0 = first).")]
        [Min(0)] public int recordIndex = 0;
        public bool useRaveMandalaCodec = false;
        [Tooltip("Use VertebrateMitochondrial (NCBI Table 2) for genes such as fish COI.")]
        public GeneticCodeTable geneticCodeTable = GeneticCodeTable.StandardNuclear;
        [Range(0, 2)] public int readingFrame = 0;
        [Tooltip("Read from the first AUG to its in-frame STOP.")]
        public bool autoOrf = true;
        public bool stopAtTerminator = false;
        [Range(2, 12)] public int slidingWindowSize = 4;
        [Range(0.25f, 12f)] public float codonsPerSecond = 2.0f;

        public ICodonHexagramCodec ResolveCodec() => useRaveMandalaCodec
            ? (ICodonHexagramCodec)RaveMandalaCodec.Instance
            : BiochemBitCodec.Instance;

        public FastaMandalaTimeline CompileTimeline()
        {
            return FastaMandalaLoom.Compile(
                fastaText,
                ResolveCodec(),
                readingFrame,
                autoOrf,
                stopAtTerminator,
                slidingWindowSize,
                codonsPerSecond,
                geneticCodeTable,
                recordIndex);
        }

        public void PopulateFromPreset(AquaticGenePreset preset)
        {
            if (preset == null) return;
            presetId = preset.Id;
            titleZh = preset.NameZh;
            species = preset.Species;
            notes = preset.Note;
            fastaText = preset.Fasta;
            geneticCodeTable = preset.CodeTable;
            recordIndex = 0;
            readingFrame = 0;
            autoOrf = true;
            slidingWindowSize = 4;
            codonsPerSecond = 2.0f;
        }
    }
}
