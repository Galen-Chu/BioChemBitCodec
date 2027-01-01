using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using BioChemBitCodec.Bio;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Mandala;

namespace BioChemBitCodec.Unity
{
    /// <summary>
    /// Draws the strokes of the current circuit or FASTA step on top of the mandala quad: one arc per node or codon
    /// at its real gate angle on the wheel (gate wheel starts at the top, clockwise), and one beam per completed channel.
    /// Expects the built-in Quad (local size 1 x 1), where mandala radius 1 is the edge of the quad.
    /// </summary>
    [RequireComponent(typeof(CodonMandalaController))]
    public sealed class MandalaStrokeRenderer : MonoBehaviour
    {
        private const int BeamSegments = 24;
        private const float BeamWidth = 0.014f;

        [Range(0f, 1f)] [SerializeField] private float opacity = 0.85f;
        [Tooltip("How many previous codons stay visible while a FASTA sequence plays.")]
        [Range(1, 32)] [SerializeField] private int fastaTrail = 8;
        [SerializeField] private Color hydrophobic = new Color(0.28f, 0.78f, 0.82f);
        [SerializeField] private Color polar = new Color(0.55f, 0.80f, 0.50f);
        [SerializeField] private Color positive = new Color(0.45f, 0.58f, 0.95f);
        [SerializeField] private Color negative = new Color(0.92f, 0.42f, 0.40f);
        [SerializeField] private Color special = new Color(0.96f, 0.72f, 0.24f);
        [SerializeField] private Color stop = new Color(0.80f, 0.80f, 0.80f);

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _indices = new List<int>();
        private CodonMandalaController _controller;
        private GameObject _view;
        private Mesh _mesh;
        private Material _material;
        private object _shownContent;
        private int _shownStep;

        /// <summary>Number of arcs and beams in the current mesh.</summary>
        public int DrawnStrokeCount { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CodonMandalaController>();
            Shader shader = Shader.Find("BioChemBitCodec/MandalaStrokes");
            if (shader == null)
            {
                Debug.LogError("[BioChemBitCodec] Shader 'BioChemBitCodec/MandalaStrokes' not found; strokes are not drawn.", this);
                enabled = false;
                return;
            }

            _mesh = new Mesh { name = "Mandala Strokes", indexFormat = IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            _material = new Material(shader) { name = "Mandala Strokes (Runtime)" };
            _view = new GameObject("Mandala Strokes");
            _view.transform.SetParent(transform, false);
            _view.transform.localPosition = new Vector3(0f, 0f, -0.01f); // the quad faces -Z
            _view.layer = gameObject.layer;
            _view.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _view.AddComponent<MeshRenderer>().sharedMaterial = _material;
        }

        private void OnEnable() { if (_view != null) _view.SetActive(true); }
        private void OnDisable() { if (_view != null) _view.SetActive(false); }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }

        private void LateUpdate()
        {
            FastaMandalaTimeline timeline = _controller.LastFastaTimeline;
            object content = timeline != null ? timeline : (object)_controller.LastFrameSpec;
            int step = timeline != null ? _controller.CurrentFastaStepIndex : 0;
            if (ReferenceEquals(content, _shownContent) && step == _shownStep) return;
            _shownContent = content;
            _shownStep = step;

            _vertices.Clear();
            _colors.Clear();
            _indices.Clear();
            DrawnStrokeCount = 0;

            if (timeline != null) AddTimeline(timeline, step);
            else if (_controller.LastFrameSpec != null)
                foreach (MandalaArcStroke stroke in _controller.LastFrameSpec.Strokes) Add(stroke, 1f);

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_indices, 0);
        }

        private void AddTimeline(FastaMandalaTimeline timeline, int step)
        {
            if (timeline.Steps.Count == 0) return;
            for (int i = Mathf.Max(0, step - fastaTrail + 1); i <= step; i++)
                Add(timeline.Steps[i].Stroke, 1f - (float)(step - i) / fastaTrail);

            foreach (HdChannel channel in timeline.Steps[step].WindowChannels)
                AddBeam(RaveMandala.GateCenterAngleDegrees(channel.GateA), RaveMandala.GateCenterAngleDegrees(channel.GateB), 0.9f, special, opacity);
        }

        private void Add(MandalaArcStroke stroke, float fade)
        {
            float alpha = stroke.Intensity * opacity * fade;
            if (stroke.IsChannelBeam) AddBeam(stroke.AngleStartDeg, stroke.AngleEndDeg, stroke.OuterRadius, special, alpha);
            else AddArc(stroke, ColorOf(stroke.Polarity), alpha);
        }

        private void AddArc(MandalaArcStroke stroke, Color color, float alpha)
        {
            int segments = Mathf.Max(2, Mathf.CeilToInt((float)(stroke.AngleEndDeg - stroke.AngleStartDeg) / 3f));
            int first = _vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                Vector2 direction = Direction(Mathf.Lerp((float)stroke.AngleStartDeg, (float)stroke.AngleEndDeg, (float)i / segments));
                AddPair(direction * stroke.InnerRadius, direction * stroke.OuterRadius, color, alpha * 0.1f, alpha);
            }
            AddStrip(first, segments);
        }

        private void AddBeam(double fromDeg, double toDeg, float radius, Color color, float alpha)
        {
            // Quadratic curve through the centre, same shape as the web preview
            Vector2 a = Direction((float)fromDeg) * radius, b = Direction((float)toDeg) * radius;
            int first = _vertices.Count;
            for (int i = 0; i <= BeamSegments; i++)
            {
                float t = (float)i / BeamSegments, u = 1f - t;
                Vector2 point = u * u * a + t * t * b;
                Vector2 tangent = t * b - u * a;
                // Opposite gates give a straight line whose tangent never vanishes; equal gates are not a channel
                Vector2 normal = new Vector2(-tangent.y, tangent.x).normalized * (BeamWidth * 0.5f);
                AddPair(point - normal, point + normal, color, alpha, alpha);
            }
            AddStrip(first, BeamSegments);
        }

        private void AddPair(Vector2 inner, Vector2 outer, Color color, float innerAlpha, float outerAlpha)
        {
            _vertices.Add(inner * 0.5f); // radius 1 is half the quad
            _vertices.Add(outer * 0.5f);
            _colors.Add(new Color(color.r, color.g, color.b, innerAlpha));
            _colors.Add(new Color(color.r, color.g, color.b, outerAlpha));
        }

        private void AddStrip(int first, int segments)
        {
            for (int i = 0; i < segments; i++)
            {
                int k = first + i * 2;
                _indices.Add(k); _indices.Add(k + 1); _indices.Add(k + 2);
                _indices.Add(k + 2); _indices.Add(k + 1); _indices.Add(k + 3);
            }
            DrawnStrokeCount++;
        }

        private static Vector2 Direction(float wheelDegrees)
        {
            float rad = wheelDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
        }

        private Color ColorOf(AminoPolarity polarity)
        {
            switch (polarity)
            {
                case AminoPolarity.Hydrophobic: return hydrophobic;
                case AminoPolarity.Polar: return polar;
                case AminoPolarity.PositiveCharged: return positive;
                case AminoPolarity.NegativeCharged: return negative;
                case AminoPolarity.Stop: return stop;
                default: return special;
            }
        }
    }
}
