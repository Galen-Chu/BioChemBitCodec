using UnityEngine;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Unity;

namespace BioChemBitCodec.Samples
{
    /// <summary>
    /// Zero-config runtime bootstrap for any blank Unity 2D URP or Built-in scene.
    /// Drop onto an empty GameObject and press Play to spawn the Copperplate Kaleidoscope Mandala
    /// and switch live between Built-in Level 8, Custom JSON, and Aquatic DNA/FASTA timelines.
    /// </summary>
    public sealed class MandalaSampleBootstrap : MonoBehaviour
    {
        [Header("Optional Sample Files")]
        [SerializeField] private TextAsset sampleLevelJson;
        [SerializeField] private TextAsset sampleFastaFile;

        private CodonMandalaController _controller;
        private string _activeLabel = "Level 8 · 腦波 20-57";

        private void Awake()
        {
            SetupCamera();
            _controller = SetupMandalaQuad();
            if (sampleLevelJson != null)
            {
                _controller.LoadCircuitJson(sampleLevelJson.text);
                _activeLabel = "Custom JSON · 腦波 20-57";
            }
            else
            {
                _controller.RunSelectedPuzzle();
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, 300, 210), GUI.skin.box);
            GUILayout.Label("<b>BioChemBitCodec · 2D Sample</b>");
            GUILayout.Label($"Mode: {_activeLabel}");

            if (GUILayout.Button("1. Level 8 · 腦波通道 20-57"))
            {
                if (sampleLevelJson != null) _controller.LoadCircuitJson(sampleLevelJson.text);
                else _controller.RunSelectedPuzzle();
                _activeLabel = "Level 8 · 腦波 20-57";
            }

            if (GUILayout.Button("2. 水母 GFP 發光團 (FASTA)"))
            {
                string fasta = sampleFastaFile != null ? sampleFastaFile.text : AquaticGenePresets.All[0].Fasta;
                _controller.LoadFastaSequence(fasta);
                _activeLabel = "Aequorea victoria GFP (FASTA)";
            }

            if (GUILayout.Button("3. 斑馬魚 COI 條碼 (FASTA)"))
            {
                _controller.LoadFastaSequence(AquaticGenePresets.All[1].Fasta);
                _activeLabel = "Danio rerio COI (FASTA)";
            }

            if (GUILayout.Button("4. 多通道共振基因 (FASTA)"))
            {
                _controller.LoadFastaSequence(AquaticGenePresets.All[3].Fasta);
                _activeLabel = "Harmonic Channel Motif (FASTA)";
            }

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

        private static CodonMandalaController SetupMandalaQuad()
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BioChemBitCodec_MandalaCanvas";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(9.2f, 9.2f, 1f);

            Shader shader = Shader.Find("BioChemBitCodec/KaleidoscopeMandala");
            Material mat = new Material(shader);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var controller = quad.AddComponent<CodonMandalaController>();
            controller.MandalaMaterial = mat;
            quad.AddComponent<MandalaRecorderHook>();
            return controller;
        }
    }
}
