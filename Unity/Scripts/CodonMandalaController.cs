using UnityEngine;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Mandala;
using BioChemBitCodec.Serialization;

namespace BioChemBitCodec.Unity
{
    public enum MandalaPlaybackMode
    {
        BuiltInPuzzle = 0,
        CustomCircuitJson = 1,
        FastaSequenceLoom = 2,
        ScriptableObjectLevel = 3,
        ScriptableObjectFasta = 4,
        /// <summary>Driven from code through LoadSimulation.</summary>
        Simulation = 5
    }

    /// <summary>
    /// Unity MonoBehaviour bridge connecting the pure C# BioChemBitCodec simulation
    /// (built-in puzzles, ScriptableObject assets, Web Node Editor JSON circuits, or FASTA DNA sequences)
    /// to a material running KaleidoscopeMandala.shader.
    /// </summary>
    public sealed class CodonMandalaController : MonoBehaviour
    {
        [Header("Mode & Codec")]
        [SerializeField] private MandalaPlaybackMode playbackMode = MandalaPlaybackMode.BuiltInPuzzle;
        [SerializeField] private bool useRaveMandalaCodec = false;
        [Range(1, 8)] [SerializeField] private int puzzleNumber = 8;
        [SerializeField] private int maxTicks = 12;

        [Header("ScriptableObject Assets (Recommended in Unity)")]
        [SerializeField] private SigilCircuitLevelAsset levelAsset;
        [SerializeField] private FastaSequenceAsset fastaAsset;

        [Header("Raw JSON / FASTA TextAssets")]
        [Tooltip("Drop a .json file exported from the Web Node Editor here.")]
        [SerializeField] private TextAsset customCircuitJson;
        [Tooltip("Drop a .fasta / .txt DNA or RNA sequence file here.")]
        [SerializeField] private TextAsset fastaSequenceAsset;
        [SerializeField] private GeneticCodeTable fastaGeneticCode = GeneticCodeTable.StandardNuclear;
        [Tooltip("Which record to weave when the text holds several (0 = first).")]
        [Min(0)] [SerializeField] private int fastaRecordIndex = 0;
        [Range(0, 2)] [SerializeField] private int fastaReadingFrame = 0;
        [Tooltip("Read from the first AUG to its in-frame STOP.")]
        [SerializeField] private bool fastaAutoOrf = true;
        [Range(2, 12)] [SerializeField] private int fastaChannelWindow = 4;
        [SerializeField] private float fastaCodonsPerSecond = 2f;

        [Header("Mandala Visuals")]
        [SerializeField] private Material mandalaMaterial;
        [Range(4, 16)] [SerializeField] private int foldSymmetry = 12;
        [SerializeField] private float rotationSpeedDegPerSec = 12f;

        /// <summary>Creates a centered quad showing the mandala. Made without a primitive, whose collider player builds may lack.</summary>
        public static CodonMandalaController CreateCanvas(Shader shader)
        {
            var material = new Material(shader);
            var quad = new GameObject("BioChemBitCodec_MandalaCanvas");
            quad.transform.localScale = new Vector3(9.2f, 9.2f, 1f);
            quad.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            quad.AddComponent<MeshRenderer>().sharedMaterial = material;
            var controller = quad.AddComponent<CodonMandalaController>();
            controller.MandalaMaterial = material;
            quad.AddComponent<MandalaStrokeRenderer>();
            return controller;
        }

        /// <summary>Source material. During Play the controller animates a private copy, see <see cref="ActiveMaterial"/>.</summary>
        public Material MandalaMaterial
        {
            get => mandalaMaterial;
            set
            {
                ReleaseRuntimeMaterial();
                mandalaMaterial = value;
            }
        }

        /// <summary>
        /// Material that receives the animated uniforms. In Play mode this is a runtime copy, so the shared .mat asset
        /// stays unchanged on disk. Without a Renderer on this GameObject using the material, the source itself is driven.
        /// </summary>
        public Material ActiveMaterial
        {
            get
            {
                if (!Application.isPlaying || mandalaMaterial == null) return mandalaMaterial;
                if (_runtimeMaterial == null && TryGetComponent(out Renderer target) && target.sharedMaterial == mandalaMaterial)
                {
                    _runtimeMaterial = new Material(mandalaMaterial) { name = mandalaMaterial.name + " (Runtime)" };
                    target.sharedMaterial = _runtimeMaterial;
                }
                return _runtimeMaterial != null ? _runtimeMaterial : mandalaMaterial;
            }
        }

        public CircuitSimulationResult LastSimulation { get; private set; }
        public MandalaFrameSpec LastFrameSpec { get; private set; }
        public FastaMandalaTimeline LastFastaTimeline { get; private set; }
        public int CurrentFastaStepIndex { get; private set; }

        private float _elapsed;
        private bool _loadedExplicitly;
        private Material _runtimeMaterial;

        private static readonly int PropFolds = Shader.PropertyToID("_Folds");
        private static readonly int PropEnergy = Shader.PropertyToID("_Energy");
        private static readonly int PropAngleOffset = Shader.PropertyToID("_AngleOffset");
        private static readonly int PropActiveBits = Shader.PropertyToID("_ActiveBits");
        private static readonly int PropChannelCount = Shader.PropertyToID("_ChannelCount");

        private ICodonHexagramCodec ActiveCodec => useRaveMandalaCodec
            ? (ICodonHexagramCodec)RaveMandalaCodec.Instance
            : BiochemBitCodec.Instance;

        private void Start()
        {
            // Content loaded from another component's Awake() must not be replaced by the Inspector defaults
            if (_loadedExplicitly) return;

            switch (playbackMode)
            {
                case MandalaPlaybackMode.ScriptableObjectLevel when levelAsset != null:
                    LoadLevelAsset(levelAsset);
                    break;
                case MandalaPlaybackMode.ScriptableObjectFasta when fastaAsset != null:
                    LoadFastaAsset(fastaAsset);
                    break;
                case MandalaPlaybackMode.CustomCircuitJson when customCircuitJson != null:
                    LoadCircuitJson(customCircuitJson.text);
                    break;
                case MandalaPlaybackMode.FastaSequenceLoom:
                    if (fastaSequenceAsset != null) LoadFastaSequence(fastaSequenceAsset.text, fastaGeneticCode, fastaRecordIndex);
                    else LoadFastaSequence(AquaticGenePresets.All[0].Fasta);
                    break;
                default:
                    RunSelectedPuzzle();
                    break;
            }
        }

        private void Update()
        {
            StepVisual(Time.deltaTime);
        }

        private void OnDestroy() => ReleaseRuntimeMaterial();

        private void ReleaseRuntimeMaterial()
        {
            if (_runtimeMaterial == null) return;
            if (TryGetComponent(out Renderer target) && target.sharedMaterial == _runtimeMaterial)
                target.sharedMaterial = mandalaMaterial;
            Destroy(_runtimeMaterial);
            _runtimeMaterial = null;
        }

        /// <summary>Executes the configured built-in puzzle level and pushes its Mandala parameters to the shader.</summary>
        [ContextMenu("Run Selected Puzzle")]
        public void RunSelectedPuzzle()
        {
            _loadedExplicitly = true;
            playbackMode = MandalaPlaybackMode.BuiltInPuzzle;
            LastFastaTimeline = null;
            _elapsed = 0f;

            int idx = Mathf.Clamp(puzzleNumber - 1, 0, PuzzleLevels.All.Count - 1);
            PuzzleLevel level = PuzzleLevels.All[idx];
            CircuitGraph graph = level.BuildReferenceSolution();

            // Built-in puzzles are authored and verified in the biochem codec; the Rave toggle applies to FASTA playback
            LastSimulation = graph.Simulate(Mathf.Max(1, maxTicks), BiochemBitCodec.Instance);
            LastFrameSpec = MandalaFieldEmitter.Emit(LastSimulation, foldSymmetry);
            ApplyCircuitShaderUniforms();

            bool solved = level.VerifyVictory(LastSimulation);
            Debug.Log(
                $"[BioChemBitCodec] Level {level.Number} ({level.TitleZh}) " +
                $"converged={LastSimulation.Converged}, solved={solved}, " +
                $"channels={LastSimulation.FinalSnapshot.CompletedChannels.Count}, " +
                $"strokes={LastFrameSpec.Strokes.Count}");
        }

        /// <summary>Loads and executes a native Unity SigilCircuitLevelAsset ScriptableObject.</summary>
        public void LoadLevelAsset(SigilCircuitLevelAsset asset)
        {
            if (asset == null) return;
            _loadedExplicitly = true;
            levelAsset = asset;
            playbackMode = MandalaPlaybackMode.ScriptableObjectLevel;
            LastFastaTimeline = null;
            _elapsed = 0f;

            CircuitDocument doc = asset.ToDocument();
            ICodonHexagramCodec codec = doc.ResolveCodec();
            LastSimulation = doc.Simulate(codec);
            LastFrameSpec = MandalaFieldEmitter.Emit(LastSimulation, doc.FoldSymmetry > 0 ? doc.FoldSymmetry : foldSymmetry);
            ApplyCircuitShaderUniforms();

            bool solved = doc.Victory == null || doc.Victory.Evaluate(LastSimulation);
            Debug.Log(
                $"[BioChemBitCodec] Asset '{asset.title}' ({doc.Nodes.Count} nodes) " +
                $"converged={LastSimulation.Converged}, victory={solved}, " +
                $"channels={LastSimulation.FinalSnapshot.CompletedChannels.Count}");
        }

        /// <summary>Compiles and plays back a native Unity FastaSequenceAsset ScriptableObject.</summary>
        public void LoadFastaAsset(FastaSequenceAsset asset)
        {
            if (asset == null) return;
            _loadedExplicitly = true;
            fastaAsset = asset;
            playbackMode = MandalaPlaybackMode.ScriptableObjectFasta;
            LastSimulation = null;
            LastFrameSpec = null;
            _elapsed = 0f;
            CurrentFastaStepIndex = 0;

            LastFastaTimeline = asset.CompileTimeline();
            if (LastFastaTimeline.Steps.Count > 0)
                ApplyFastaStepUniforms(LastFastaTimeline.Steps[0], 0f);

            Debug.Log(
                $"[BioChemBitCodec] FASTA Asset '{asset.titleZh}' ({asset.species}) " + RecordInfo(LastFastaTimeline) +
                $"codons={LastFastaTimeline.Steps.Count}, GC={LastFastaTimeline.TotalGcRatio:P1}, " +
                $"channels={LastFastaTimeline.DistinctChannelsIgnited.Count}");
        }

        /// <summary>Loads and executes a portable CircuitDocument JSON exported from the Web Node Editor.</summary>
        public void LoadCircuitJson(string json)
        {
            _loadedExplicitly = true;
            playbackMode = MandalaPlaybackMode.CustomCircuitJson;
            LastFastaTimeline = null;
            _elapsed = 0f;

            CircuitDocument doc = CircuitJsonSerializer.FromJson(json);
            ICodonHexagramCodec codec = doc.ResolveCodec();
            LastSimulation = doc.Simulate(codec);
            LastFrameSpec = MandalaFieldEmitter.Emit(LastSimulation, doc.FoldSymmetry > 0 ? doc.FoldSymmetry : foldSymmetry);
            ApplyCircuitShaderUniforms();

            bool solved = doc.Victory == null || doc.Victory.Evaluate(LastSimulation);
            Debug.Log(
                $"[BioChemBitCodec] Custom JSON '{doc.Title}' ({doc.Nodes.Count} nodes, {doc.Wires.Count} wires) " +
                $"converged={LastSimulation.Converged}, victory={solved}, " +
                $"channels={LastSimulation.FinalSnapshot.CompletedChannels.Count}");
        }

        /// <summary>Shows an already simulated circuit, for example the board of a running puzzle.</summary>
        public void LoadSimulation(CircuitSimulationResult simulation, int folds, string outputNodeId = "out")
        {
            if (simulation == null) throw new System.ArgumentNullException(nameof(simulation));
            _loadedExplicitly = true;
            playbackMode = MandalaPlaybackMode.Simulation;
            LastFastaTimeline = null;
            LastSimulation = simulation;
            LastFrameSpec = MandalaFieldEmitter.Emit(simulation, folds);
            ApplyCircuitShaderUniforms(outputNodeId);
        }

        /// <summary>Compiles a DNA/RNA FASTA sequence into a frame-synced Mandala animation timeline.</summary>
        public void LoadFastaSequence(string fastaText) => LoadFastaSequence(fastaText, fastaGeneticCode);

        /// <summary>Compiles a sequence with an explicit NCBI translation table (Table 2 for vertebrate mitochondrial genes).</summary>
        public void LoadFastaSequence(string fastaText, GeneticCodeTable codeTable) =>
            LoadFastaSequence(fastaText, codeTable, 0);

        /// <summary>Compiles one record (zero-based) of a FASTA text holding several.</summary>
        public void LoadFastaSequence(string fastaText, GeneticCodeTable codeTable, int recordIndex)
        {
            _loadedExplicitly = true;
            playbackMode = MandalaPlaybackMode.FastaSequenceLoom;
            LastSimulation = null;
            LastFrameSpec = null;
            _elapsed = 0f;
            CurrentFastaStepIndex = 0;

            LastFastaTimeline = FastaMandalaLoom.Compile(
                fastaText,
                ActiveCodec,
                fastaReadingFrame,
                fastaAutoOrf,
                stopAtTerminator: false,
                slidingWindowSize: fastaChannelWindow,
                codonsPerSecond: fastaCodonsPerSecond,
                codeTable: codeTable,
                recordIndex: recordIndex);

            if (LastFastaTimeline.Steps.Count > 0)
                ApplyFastaStepUniforms(LastFastaTimeline.Steps[0], 0f);

            Debug.Log(
                $"[BioChemBitCodec] FASTA '{LastFastaTimeline.Header}' " + RecordInfo(LastFastaTimeline) +
                $"codons={LastFastaTimeline.Steps.Count}, GC={LastFastaTimeline.TotalGcRatio:P1}, " +
                $"uniqueHex={LastFastaTimeline.UniqueHexagramCount}, " +
                $"channels={LastFastaTimeline.DistinctChannelsIgnited.Count}");
        }

        private static string RecordInfo(FastaMandalaTimeline timeline) =>
            timeline.RecordCount > 1 ? $"record {timeline.RecordIndex + 1} of {timeline.RecordCount}, " : "";

        /// <summary>Deterministic visual step (also invoked by MandalaRecorderHook during fixed-FPS capture).</summary>
        public void StepVisual(float dt)
        {
            _elapsed += dt;

            bool isFastaMode = playbackMode == MandalaPlaybackMode.FastaSequenceLoom ||
                               playbackMode == MandalaPlaybackMode.ScriptableObjectFasta;
            if (isFastaMode && LastFastaTimeline != null && LastFastaTimeline.Steps.Count > 0)
            {
                int idx = Mathf.FloorToInt(_elapsed * LastFastaTimeline.CodonsPerSecond) % LastFastaTimeline.Steps.Count;
                CurrentFastaStepIndex = idx;
                ApplyFastaStepUniforms(LastFastaTimeline.Steps[idx], _elapsed);
                return;
            }

            if (LastFrameSpec == null || mandalaMaterial == null) return;
            float angleRad = (LastFrameSpec.RotationOffsetDeg + _elapsed * rotationSpeedDegPerSec) * Mathf.Deg2Rad;
            ActiveMaterial.SetFloat(PropAngleOffset, angleRad);
        }

        private void ApplyCircuitShaderUniforms(string outputNodeId = "out")
        {
            if (mandalaMaterial == null || LastFrameSpec == null || LastSimulation == null) return;

            byte finalBits = 0;
            if (LastSimulation.FinalSnapshot.Nodes.TryGetValue(outputNodeId, out var outState))
                finalBits = outState.Bits;

            Material material = ActiveMaterial;
            material.SetFloat(PropFolds, LastFrameSpec.FoldSymmetry);
            material.SetFloat(PropEnergy, LastFrameSpec.EnergyLevel);
            material.SetFloat(PropActiveBits, finalBits);
            material.SetFloat(PropChannelCount, LastSimulation.FinalSnapshot.CompletedChannels.Count);
        }

        private void ApplyFastaStepUniforms(CodonTimelineStep step, float elapsedSec)
        {
            if (mandalaMaterial == null) return;
            float angleRad = ((float)step.GateAngleDeg + elapsedSec * rotationSpeedDegPerSec) * Mathf.Deg2Rad;
            Material material = ActiveMaterial;
            material.SetFloat(PropFolds, step.FoldSymmetry);
            material.SetFloat(PropEnergy, step.Energy);
            material.SetFloat(PropAngleOffset, angleRad);
            material.SetFloat(PropActiveBits, step.Bits);
            material.SetFloat(PropChannelCount, step.WindowChannels.Count);
        }
    }
}
