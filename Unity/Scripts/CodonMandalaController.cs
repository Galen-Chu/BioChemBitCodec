using UnityEngine;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Mandala;

namespace BioChemBitCodec.Unity
{
    /// <summary>
    /// Unity MonoBehaviour bridge connecting the pure C# BioChemBitCodec simulation
    /// to a material running KaleidoscopeMandala.shader.
    /// </summary>
    public sealed class CodonMandalaController : MonoBehaviour
    {
        [Header("Codec & Level")]
        [SerializeField] private bool useRaveMandalaCodec = false;
        [Range(1, 8)] [SerializeField] private int puzzleNumber = 8;
        [SerializeField] private int maxTicks = 12;

        [Header("Mandala Visuals")]
        [SerializeField] private Material mandalaMaterial;
        [Range(4, 16)] [SerializeField] private int foldSymmetry = 12;
        [SerializeField] private float rotationSpeedDegPerSec = 12f;

        public CircuitSimulationResult LastSimulation { get; private set; }
        public MandalaFrameSpec LastFrameSpec { get; private set; }

        private float _elapsed;

        private static readonly int PropFolds = Shader.PropertyToID("_Folds");
        private static readonly int PropEnergy = Shader.PropertyToID("_Energy");
        private static readonly int PropAngleOffset = Shader.PropertyToID("_AngleOffset");
        private static readonly int PropActiveBits = Shader.PropertyToID("_ActiveBits");
        private static readonly int PropChannelCount = Shader.PropertyToID("_ChannelCount");

        private void Start()
        {
            RunSelectedPuzzle();
        }

        private void Update()
        {
            StepVisual(Time.deltaTime);
        }

        /// <summary>Executes the configured puzzle level and pushes its Mandala parameters to the shader.</summary>
        [ContextMenu("Run Selected Puzzle")]
        public void RunSelectedPuzzle()
        {
            ICodonHexagramCodec codec = useRaveMandalaCodec
                ? (ICodonHexagramCodec)RaveMandalaCodec.Instance
                : BiochemBitCodec.Instance;

            int idx = Mathf.Clamp(puzzleNumber - 1, 0, PuzzleLevels.All.Count - 1);
            PuzzleLevel level = PuzzleLevels.All[idx];
            CircuitGraph graph = level.BuildReferenceSolution();

            LastSimulation = graph.Simulate(maxTicks, codec);
            LastFrameSpec = MandalaFieldEmitter.Emit(LastSimulation, foldSymmetry);
            ApplyShaderUniforms();

            bool solved = level.VerifyVictory(LastSimulation);
            Debug.Log(
                $"[BioChemBitCodec] Level {level.Number} ({level.TitleZh}) " +
                $"converged={LastSimulation.Converged}, solved={solved}, " +
                $"channels={LastSimulation.FinalSnapshot.CompletedChannels.Count}, " +
                $"strokes={LastFrameSpec.Strokes.Count}");
        }

        /// <summary>Deterministic visual step (also invoked by MandalaRecorderHook during fixed-FPS capture).</summary>
        public void StepVisual(float dt)
        {
            _elapsed += dt;
            if (mandalaMaterial == null || LastFrameSpec == null) return;
            float angleRad = (LastFrameSpec.RotationOffsetDeg + _elapsed * rotationSpeedDegPerSec) * Mathf.Deg2Rad;
            mandalaMaterial.SetFloat(PropAngleOffset, angleRad);
        }

        private void ApplyShaderUniforms()
        {
            if (mandalaMaterial == null || LastFrameSpec == null || LastSimulation == null) return;

            byte finalBits = 0;
            if (LastSimulation.FinalSnapshot.Nodes.TryGetValue("out", out var outState))
                finalBits = outState.Bits;

            mandalaMaterial.SetFloat(PropFolds, LastFrameSpec.FoldSymmetry);
            mandalaMaterial.SetFloat(PropEnergy, LastFrameSpec.EnergyLevel);
            mandalaMaterial.SetFloat(PropActiveBits, finalBits);
            mandalaMaterial.SetFloat(PropChannelCount, LastSimulation.FinalSnapshot.CompletedChannels.Count);
        }
    }
}
