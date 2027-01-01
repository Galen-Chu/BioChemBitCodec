using UnityEngine;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Unity;

namespace BioChemBitCodec.Samples
{
    /// <summary>
    /// Zero-config runtime bootstrap for any blank Unity 2D URP or Built-in scene.
    /// Drop onto an empty GameObject and press Play to spawn the Copperplate Kaleidoscope Mandala
    /// and switch live between Built-in Level 8, Custom JSON, and Aquatic DNA/FASTA timelines (EN / 繁中).
    /// </summary>
    public sealed class MandalaSampleBootstrap : MonoBehaviour
    {
        [Header("Language & Sample Files")]
        [SerializeField] private bool useEnglish = false;
        [SerializeField] private TextAsset sampleLevelJson;
        [SerializeField] private TextAsset sampleFastaFile;
        [Tooltip("Optional override. When empty, the package shader is used.")]
        [SerializeField] private Shader mandalaShader;

        private const string ShaderName = "BioChemBitCodec/KaleidoscopeMandala";

        private CodonMandalaController _controller;
        private int _activePresetIndex = 0;

        private void Awake()
        {
            if (mandalaShader == null) mandalaShader = Shader.Find(ShaderName);
            if (mandalaShader == null)
            {
                Debug.LogError($"[BioChemBitCodec] Shader '{ShaderName}' is missing from this build. Assign it to 'Mandala Shader' on {name}.", this);
                enabled = false;
                return;
            }

            SetupCamera();
            _controller = SetupMandalaQuad(mandalaShader);
            SelectPreset(0);
        }

        private void SelectPreset(int idx)
        {
            _activePresetIndex = idx;
            switch (idx)
            {
                case 0:
                    if (sampleLevelJson != null) _controller.LoadCircuitJson(sampleLevelJson.text);
                    else _controller.RunSelectedPuzzle();
                    break;
                case 1:
                    _controller.LoadFastaSequence(sampleFastaFile != null ? sampleFastaFile.text : AquaticGenePresets.All[0].Fasta);
                    break;
                case 2:
                    _controller.LoadFastaSequence(AquaticGenePresets.All[1].Fasta, AquaticGenePresets.All[1].CodeTable);
                    break;
                case 3:
                    _controller.LoadFastaSequence(AquaticGenePresets.All[3].Fasta);
                    break;
            }
        }

        private string ActiveModeLabel()
        {
            switch (_activePresetIndex)
            {
                case 0: return useEnglish ? "Level 8 · Brainwave 20-57" : "關卡 #8 · 腦波通道 20-57";
                case 1: return useEnglish ? "Aequorea victoria GFP (FASTA)" : "維多利亞水母 GFP (FASTA)";
                case 2: return useEnglish ? "Danio rerio COI (FASTA)" : "斑馬魚 COI 條碼 (FASTA)";
                default: return useEnglish ? "Harmonic Channel Motif (FASTA)" : "人類圖多通道共振基因 (FASTA)";
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, 320, 240), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label(useEnglish ? "<b>BioChemBitCodec · 2D Sample</b>" : "<b>BioChemBitCodec · 2D 範例</b>");
            if (GUILayout.Button(useEnglish ? "繁中" : "EN", GUILayout.Width(52)))
                useEnglish = !useEnglish;
            GUILayout.EndHorizontal();

            GUILayout.Label((useEnglish ? "Mode: " : "模式：") + ActiveModeLabel());

            if (GUILayout.Button(useEnglish ? "1. Level 8 · Brainwave 20-57" : "1. 關卡 #8 · 腦波通道 20-57"))
                SelectPreset(0);
            if (GUILayout.Button(useEnglish ? "2. Jellyfish GFP Chromophore (FASTA)" : "2. 水母 GFP 發光團 (FASTA)"))
                SelectPreset(1);
            if (GUILayout.Button(useEnglish ? "3. Zebrafish COI Barcode (FASTA)" : "3. 斑馬魚 COI 條碼 (FASTA)"))
                SelectPreset(2);
            if (GUILayout.Button(useEnglish ? "4. Harmonic Channel Motif (FASTA)" : "4. 多通道共振基因 (FASTA)"))
                SelectPreset(3);

            GUILayout.EndArea();
        }

        private static void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                cam = go.AddComponent<Camera>();
                go.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.045f, 0.055f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static CodonMandalaController SetupMandalaQuad(Shader shader)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BioChemBitCodec_MandalaCanvas";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(9.2f, 9.2f, 1f);

            Material mat = new Material(shader);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var controller = quad.AddComponent<CodonMandalaController>();
            controller.MandalaMaterial = mat;
            quad.AddComponent<MandalaRecorderHook>();
            quad.AddComponent<MandalaStrokeRenderer>();
            return controller;
        }
    }
}
