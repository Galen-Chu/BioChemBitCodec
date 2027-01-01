using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Core;
using BioChemBitCodec.Serialization;

namespace BioChemBitCodec.Unity
{
    /// <summary>
    /// Playable version of the eight built-in puzzles and of custom levels: place gates, wire them, and light up the mandala.
    /// Add it to an empty GameObject and press Play; camera, mandala and UI are created when missing.
    /// UI Toolkit is used so input works with both the Input Manager and the Input System package.
    /// </summary>
    public sealed class PuzzleGameController : MonoBehaviour
    {
        private const string ProgressKey = "BioChemBitCodec.Puzzle.Unlocked";
        private const float NodeWidth = 142f, NodeHeight = 70f, PortSize = 20f;
        private const float UiShare = 0.62f; // part of the screen used by the board, the mandala gets the rest

        private static readonly Color Ink = new Color(0.93f, 0.89f, 0.80f);
        private static readonly Color Muted = new Color(0.66f, 0.62f, 0.55f);
        private static readonly Color Gold = new Color(0.85f, 0.66f, 0.34f);
        private static readonly Color Panel = new Color(0.085f, 0.08f, 0.07f);
        private static readonly Color Card = new Color(0.14f, 0.13f, 0.115f);
        private static readonly Color Line = new Color(0.30f, 0.28f, 0.24f);
        private static readonly Color Success = new Color(0.48f, 0.80f, 0.55f);

        [SerializeField] private CodonMandalaController mandala;
        [Tooltip("Optional. WebGL has no system fonts: without a font with CJK glyphs here, the UI there is English only.")]
        [SerializeField] private Font uiFont;
        [SerializeField] private bool useEnglish;
        [Tooltip("Level assets, for example imported from the web node editor. They follow the built-in levels and are always open.")]
        [SerializeField] private List<SigilCircuitLevelAsset> customLevels = new List<SigilCircuitLevelAsset>();
        [Tooltip("Turn off to play only the custom levels.")]
        [SerializeField] private bool showBuiltInLevels = true;
        [Tooltip("Lets every level be opened without solving the previous ones.")]
        [SerializeField] private bool unlockAllLevels;

        private readonly Dictionary<string, VisualElement> _nodeViews = new Dictionary<string, VisualElement>();
        private PanelSettings _panelSettings;
        private VisualElement _ui, _board, _wires, _palette, _levels;
        private Label _title, _prompt, _status;
        private Button _next, _language;
        private string _wireSource;
        private string _dragId;
        private Vector2 _dragOffset;
        private bool _solvedShown;
        private List<PuzzleLevel> _levelList;

        public PuzzleSession Session { get; private set; }
        public VisualElement Root => _ui;
        public PanelSettings PanelSettings => _panelSettings;
        public CodonMandalaController Mandala => mandala;

        /// <summary>Built-in levels followed by the custom ones. A level's number is its position, starting at 1.</summary>
        public IReadOnlyList<PuzzleLevel> Levels => _levelList ?? (_levelList = CollectLevels());

        /// <summary>Highest built-in level the player may open. Custom levels are always open.</summary>
        public int UnlockedLevel => unlockAllLevels
            ? PuzzleLevels.All.Count
            : Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, 1), 1, PuzzleLevels.All.Count);

        public bool UseEnglish
        {
            get => useEnglish;
            set
            {
                useEnglish = value;
                if (Session != null) RefreshAll();
            }
        }

        public static void ClearProgress() => PlayerPrefs.DeleteKey(ProgressKey);

        private void Start()
        {
            SetupView();
            BuildUi();
            StartLevel(Levels[0].IsCustom ? 1 : UnlockedLevel);
        }

        private List<PuzzleLevel> CollectLevels()
        {
            var levels = new List<PuzzleLevel>();
            if (showBuiltInLevels) levels.AddRange(PuzzleLevels.All);
            foreach (SigilCircuitLevelAsset asset in customLevels)
            {
                if (asset == null) continue;
                try
                {
                    levels.Add(PuzzleLevel.FromDocument(asset.ToDocument(), levels.Count + 1));
                }
                catch (FormatException e)
                {
                    Debug.LogError($"[BioChemBitCodec] Level '{asset.name}' cannot be played: {e.Message}", asset);
                }
            }
            if (levels.Count == 0)
            {
                Debug.LogWarning("[BioChemBitCodec] No playable custom level, showing the built-in ones.", this);
                levels.AddRange(PuzzleLevels.All);
            }
            return levels;
        }

        /// <summary>
        /// Adds a level at runtime, for example from <see cref="CircuitJsonSerializer.FromJson"/>, and returns its number
        /// for <see cref="StartLevel"/>. Throws <see cref="FormatException"/> when it cannot be solved.
        /// </summary>
        public int AddLevel(CircuitDocument document)
        {
            int number = Levels.Count + 1;
            _levelList.Add(PuzzleLevel.FromDocument(document, number));
            if (Session != null) RefreshAll();
            return number;
        }

        private bool IsOpen(int number) =>
            number >= 1 && number <= Levels.Count && (Levels[number - 1].IsCustom || number <= UnlockedLevel);

        private void OnDestroy()
        {
            if (Session != null) Session.Changed -= OnBoardChanged;
            if (_panelSettings != null) Destroy(_panelSettings);
        }

        public void StartLevel(int number)
        {
            if (!IsOpen(number)) return;
            if (Session != null) Session.Changed -= OnBoardChanged;
            Session = new PuzzleSession(Levels[number - 1]);
            Session.Changed += OnBoardChanged;
            _wireSource = null;
            _solvedShown = false;
            RefreshAll();
        }

        private void OnBoardChanged()
        {
            if (Session.IsSolved && !_solvedShown && !Session.Level.IsCustom && Session.Level.Number >= PlayerPrefs.GetInt(ProgressKey, 1))
            {
                PlayerPrefs.SetInt(ProgressKey, Mathf.Min(Session.Level.Number + 1, PuzzleLevels.All.Count));
                PlayerPrefs.Save();
            }
            _solvedShown = Session.IsSolved;
            RefreshAll();
        }

        // ---------------------------------------------------------------- scene

        private void SetupView()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                cam.transform.position = new Vector3(0f, 0f, -10f);
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.045f, 0.055f, 1f);
            cam.rect = new Rect(UiShare, 0f, 1f - UiShare, 1f);
            _camera = cam;

            if (mandala == null)
            {
                Shader shader = Shader.Find("BioChemBitCodec/KaleidoscopeMandala");
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "BioChemBitCodec_MandalaCanvas";
                Destroy(quad.GetComponent<Collider>());
                quad.transform.localScale = new Vector3(9.2f, 9.2f, 1f);
                var material = new Material(shader);
                quad.GetComponent<MeshRenderer>().sharedMaterial = material;
                mandala = quad.AddComponent<CodonMandalaController>();
                mandala.MandalaMaterial = material;
                quad.AddComponent<MandalaStrokeRenderer>();
            }
        }

        private Camera _camera;

        private void Update()
        {
            // Keep the whole mandala visible at any window shape
            if (_camera != null) _camera.orthographicSize = 4.8f / Mathf.Min(1f, _camera.aspect);
        }

        // ---------------------------------------------------------------- UI

        private string Tr(string en, string zh) => useEnglish ? en : zh;

        private void BuildUi()
        {
            // Copied from an asset: settings created from code lack the shader and text data references that player builds need
            _panelSettings = Instantiate(Resources.Load<PanelSettings>("BioChemBitCodec/PuzzlePanel"));
            _panelSettings.name = "BioChemBitCodec Puzzle Panel";
            _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _panelSettings.referenceResolution = new Vector2Int(1280, 720);
            // Never smaller than the reference size, otherwise the output node is cut off in windows that are not 16:9
            _panelSettings.screenMatchMode = PanelScreenMatchMode.Expand;

            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            VisualElement root = document.rootVisualElement;
            root.style.flexGrow = 1f;
            root.pickingMode = PickingMode.Ignore;

            // WebGL cannot read system fonts, Chinese text would stay invisible there
            bool englishOnly = uiFont == null && Application.platform == RuntimePlatform.WebGLPlayer;
            if (englishOnly) useEnglish = true;
            else if (uiFont == null)
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC", "Noto Sans TC", "Arial Unicode MS", "Arial" }, 16);

            _ui = new VisualElement { name = "puzzle" };
            _ui.style.width = Length.Percent(UiShare * 100f);
            _ui.style.height = Length.Percent(100f);
            _ui.style.backgroundColor = Panel;
            _ui.style.color = Ink;
            _ui.style.fontSize = 14f;
            Pad(_ui, 14f);
            if (uiFont != null) _ui.style.unityFontDefinition = FontDefinition.FromFont(uiFont);
            root.Add(_ui);

            VisualElement header = Row();
            _title = new Label { name = "title" };
            _title.style.fontSize = 20f;
            _title.style.flexGrow = 1f;
            _language = MakeButton("language", "", () => UseEnglish = !useEnglish);
            header.Add(_title);
            if (englishOnly) _language.style.display = DisplayStyle.None;
            header.Add(_language);
            _ui.Add(header);

            _levels = Row();
            _levels.name = "levels";
            _levels.style.flexWrap = Wrap.Wrap;
            _ui.Add(_levels);

            _prompt = new Label { name = "prompt" };
            _prompt.style.whiteSpace = WhiteSpace.Normal;
            _prompt.style.marginTop = 6f;
            _prompt.style.marginBottom = 6f;
            _ui.Add(_prompt);

            _palette = Row();
            _palette.name = "palette";
            _palette.style.flexWrap = Wrap.Wrap;
            _ui.Add(_palette);

            _board = new VisualElement { name = "board" };
            _board.style.flexGrow = 1f;
            _board.style.marginTop = 8f;
            _board.style.marginBottom = 8f;
            _board.style.backgroundColor = new Color(0.055f, 0.055f, 0.055f);
            _board.style.overflow = Overflow.Hidden;
            Border(_board, Line, 1f, 6f);
            _board.RegisterCallback<PointerMoveEvent>(OnBoardPointerMove);
            _board.RegisterCallback<PointerUpEvent>(e => EndDrag(e.pointerId));
            _wires = new VisualElement { name = "wires", pickingMode = PickingMode.Ignore };
            _wires.style.position = Position.Absolute;
            _wires.style.left = _wires.style.top = _wires.style.right = _wires.style.bottom = 0f;
            _wires.generateVisualContent += DrawWires;
            _board.Add(_wires);
            _ui.Add(_board);

            VisualElement footer = Row();
            _status = new Label { name = "status" };
            _status.style.flexGrow = 1f;
            _status.style.flexShrink = 1f;
            _status.style.whiteSpace = WhiteSpace.Normal;
            footer.Add(_status);
            footer.Add(MakeButton("reset", "", () => { _wireSource = null; Session.Reset(); }));
            _next = MakeButton("next", "", () => StartLevel(Session.Level.Number + 1));
            footer.Add(_next);
            _ui.Add(footer);
        }

        private void RefreshAll()
        {
            if (_ui == null) return;
            PuzzleLevel level = Session.Level;
            _title.text = $"{level.Number}. {level.GetTitle(useEnglish)}";
            string prompt = level.GetPrompt(useEnglish);
            _prompt.text = string.IsNullOrWhiteSpace(prompt) ? GoalText(Session.Board.Victory) : prompt;
            _language.text = Tr("繁中", "EN");
            _ui.Q<Button>("reset").text = Tr("Reset", "重設");

            _levels.Clear();
            foreach (PuzzleLevel item in Levels)
            {
                int number = item.Number;
                Button b = MakeButton("level" + number, number.ToString(), () => StartLevel(number));
                b.SetEnabled(IsOpen(number));
                if (number == level.Number) Highlight(b);
                _levels.Add(b);
            }

            _palette.Clear();
            foreach (GateKind kind in level.Palette)
            {
                GateKind captured = kind;
                Button b = MakeButton("add-" + kind, "+ " + GateName(kind), () => Session.PlaceGate(captured));
                b.SetEnabled(Session.RemainingGates > 0);
                _palette.Add(b);
            }
            var left = new Label(Tr($"Gates left: {Session.RemainingGates}", $"剩餘閘數：{Session.RemainingGates}")) { name = "remaining" };
            left.style.color = Muted;
            left.style.alignSelf = Align.Center;
            _palette.Add(left);

            RefreshNodes();
            RefreshStatus();
            if (mandala != null) mandala.LoadSimulation(Session.Result, Session.Board.FoldSymmetry, OutputNodeId(Session.Board));
        }

        private static string OutputNodeId(CircuitDocument board)
        {
            bool IsOutput(CircuitNodeDto node) => node.Kind == GateKind.Output;
            CircuitNodeDto output = board.Nodes.Find(n => IsOutput(n) && n.Id == board.Victory.TargetOutputNode) ?? board.Nodes.Find(IsOutput);
            return output?.Id ?? "out";
        }

        // Shown for levels without a description
        private string GoalText(CircuitVictoryRule rule)
        {
            var goals = new List<string>();
            if (rule.TargetHexagram.HasValue)
                goals.Add($"#{rule.TargetHexagram} {HexagramTable.FromNumber(rule.TargetHexagram.Value).GetName(useEnglish)}");
            if (!string.IsNullOrWhiteSpace(rule.TargetCodon)) goals.Add(Tr("codon ", "密碼子 ") + rule.TargetCodon);
            if (!string.IsNullOrWhiteSpace(rule.TargetAminoAcid)) goals.Add(Tr("amino acid ", "胺基酸 ") + rule.TargetAminoAcid);
            if (!string.IsNullOrWhiteSpace(rule.RequiredChannel)) goals.Add(Tr("channel ", "通道 ") + rule.RequiredChannel);
            return Tr("Goal: ", "目標：") + string.Join(Tr(", ", "、"), goals);
        }

        private void RefreshStatus()
        {
            bool last = Session.Level.Number == Levels.Count;
            _next.text = Tr("Next level", "下一關");
            _next.SetEnabled(IsOpen(Session.Level.Number + 1));

            if (Session.IsSolved)
            {
                _status.style.color = Success;
                _status.text = last
                    ? Tr("Solved. This was the last level.", "過關！這是最後一關。")
                    : Tr("Solved. The next level is open.", "過關！已開啟下一關。");
                return;
            }

            _status.style.color = _wireSource != null ? Gold : Muted;
            if (_wireSource != null)
                _status.text = Tr("Now click an input port on the left side of a node.", "接著點選節點左側的輸入埠。");
            else if (!Session.Result.Converged)
                _status.text = Tr("The circuit keeps oscillating. Remove a feedback wire.", "電路持續振盪，請移除回授的連線。");
            else
                _status.text = Tr(
                    "Add a gate, then click a right port and a left port to connect them. Click a connected left port to unplug it.",
                    "先加入符陣閘，再依序點選右側與左側的埠來接線。點選已接線的左側埠可拔除。");
        }

        private void RefreshNodes()
        {
            if (_dragId != null && _nodeViews.ContainsKey(_dragId))
            {
                PositionNodes(); // keep the dragged element alive, it holds the pointer
                return;
            }

            foreach (VisualElement view in _nodeViews.Values) view.RemoveFromHierarchy();
            _nodeViews.Clear();
            foreach (CircuitNodeDto node in Session.Board.Nodes)
            {
                VisualElement view = MakeNode(node);
                _nodeViews[node.Id] = view;
                _board.Add(view);
            }
            PositionNodes();
        }

        private void PositionNodes()
        {
            foreach (CircuitNodeDto node in Session.Board.Nodes)
            {
                VisualElement view = _nodeViews[node.Id];
                view.style.left = node.X;
                view.style.top = node.Y;
            }
            _wires.MarkDirtyRepaint();
        }

        private VisualElement MakeNode(CircuitNodeDto node)
        {
            string id = node.Id;
            bool isFixed = node.Kind == GateKind.Input || node.Kind == GateKind.Output;
            var view = new VisualElement { name = "node-" + id };
            view.style.position = Position.Absolute;
            view.style.width = NodeWidth;
            view.style.height = NodeHeight;
            view.style.backgroundColor = Card;
            view.style.paddingLeft = view.style.paddingRight = 14f;
            view.style.paddingTop = 4f;
            Border(view, node.Kind == GateKind.Output && Session.IsSolved ? Success : isFixed ? Gold : Line, 1f, 6f);

            string caption = GateName(node.Kind) + (node.Kind == GateKind.FlipLine ? " " + node.LineParam : "");
            var name = new Label(caption) { pickingMode = PickingMode.Ignore };
            Pad(name, 0f);
            view.Add(name);

            bool live = Session.Result.FinalSnapshot.Nodes.TryGetValue(id, out NodeTickState state);
            var value = new Label(live
                ? $"#{state.Hexagram.Number} {state.Codon.Rna} {state.AminoAcid.Code3}\n{state.Hexagram.GetName(useEnglish)}"
                : Tr("no signal", "無訊號")) { name = "value", pickingMode = PickingMode.Ignore };
            value.style.fontSize = 11f;
            value.style.color = live ? Gold : Muted;
            value.style.marginTop = 2f;
            value.style.whiteSpace = WhiteSpace.NoWrap;
            value.style.overflow = Overflow.Hidden;
            Pad(value, 0f);
            view.Add(value);

            view.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                _dragId = id;
                _dragOffset = (Vector2)_board.WorldToLocal(e.position) - new Vector2(node.X, node.Y);
                _board.CapturePointer(e.pointerId);
                e.StopPropagation();
            });

            if (!isFixed)
            {
                Button remove = CornerButton("remove-" + id, "×", 2f, () =>
                {
                    if (_wireSource == id) _wireSource = null;
                    Session.RemoveGate(id);
                });
                view.Add(remove);
            }
            if (node.Kind == GateKind.FlipLine)
                view.Add(CornerButton("line-" + id, "↻", 24f, () => Session.SetLine(id, node.LineParam % 6 + 1)));

            int slots = PuzzleSession.InputSlots(node.Kind);
            for (int i = 0; i < slots; i++)
            {
                int slot = i;
                bool wired = Session.Board.Wires.Exists(w => w.To == id && w.Slot == slot);
                view.Add(MakePort($"in-{id}-{slot}", new Vector2(0f, InputY(slots, slot)), wired, () => ClickInput(id, slot)));
            }
            if (node.Kind != GateKind.Output)
                view.Add(MakePort($"out-{id}", new Vector2(NodeWidth, NodeHeight * 0.5f), _wireSource == id, () =>
                {
                    _wireSource = _wireSource == id ? null : id;
                    RefreshNodes();
                    RefreshStatus();
                }));
            return view;
        }

        private void ClickInput(string id, int slot)
        {
            if (_wireSource == null)
            {
                Session.Disconnect(id, slot);
                return;
            }
            string from = _wireSource;
            _wireSource = null;
            Session.Connect(from, id, slot);
        }

        private void OnBoardPointerMove(PointerMoveEvent e)
        {
            if (_dragId == null || !_board.HasPointerCapture(e.pointerId)) return;
            Vector2 p = (Vector2)_board.WorldToLocal(e.position) - _dragOffset;
            CircuitNodeDto node = Session.Board.Nodes.Find(n => n.Id == _dragId);
            if (node == null) return;
            // Moving does not change the signal, so only positions are refreshed
            node.X = Mathf.Clamp(p.x, PortSize, Mathf.Max(PortSize, _board.layout.width - NodeWidth - PortSize));
            node.Y = Mathf.Clamp(p.y, 4f, Mathf.Max(4f, _board.layout.height - NodeHeight - 4f));
            PositionNodes();
        }

        private void EndDrag(int pointerId)
        {
            if (_board.HasPointerCapture(pointerId)) _board.ReleasePointer(pointerId);
            _dragId = null;
        }

        private void DrawWires(MeshGenerationContext context)
        {
            if (Session == null) return;
            foreach (CircuitWireDto wire in Session.Board.Wires)
            {
                CircuitNodeDto from = Session.Board.Nodes.Find(n => n.Id == wire.From);
                CircuitNodeDto to = Session.Board.Nodes.Find(n => n.Id == wire.To);
                var a = new Vector2(from.X + NodeWidth, from.Y + NodeHeight * 0.5f);
                var b = new Vector2(to.X, to.Y + InputY(PuzzleSession.InputSlots(to.Kind), wire.Slot));
                DrawCurve(context, a, b, Gold, 2.5f);
            }
        }

        // Builds the curve as a flat ribbon mesh
        private static void DrawCurve(MeshGenerationContext context, Vector2 a, Vector2 b, Color color, float width)
        {
            const int segments = 20;
            float bend = Mathf.Max(40f, Mathf.Abs(b.x - a.x) * 0.5f);
            Vector2 c1 = a + Vector2.right * bend, c2 = b + Vector2.left * bend;
            MeshWriteData mesh = context.Allocate((segments + 1) * 2, segments * 6);
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments, u = 1f - t;
                Vector2 p = u * u * u * a + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * b;
                Vector2 d = 3f * u * u * (c1 - a) + 6f * u * t * (c2 - c1) + 3f * t * t * (b - c2);
                Vector2 n = new Vector2(-d.y, d.x).normalized * (width * 0.5f);
                mesh.SetNextVertex(new Vertex { position = new Vector3(p.x - n.x, p.y - n.y, Vertex.nearZ), tint = color });
                mesh.SetNextVertex(new Vertex { position = new Vector3(p.x + n.x, p.y + n.y, Vertex.nearZ), tint = color });
            }
            for (int i = 0; i < segments; i++)
            {
                ushort k = (ushort)(i * 2);
                mesh.SetNextIndex(k);
                mesh.SetNextIndex((ushort)(k + 2));
                mesh.SetNextIndex((ushort)(k + 1));
                mesh.SetNextIndex((ushort)(k + 1));
                mesh.SetNextIndex((ushort)(k + 2));
                mesh.SetNextIndex((ushort)(k + 3));
            }
        }

        private static float InputY(int slots, int slot) => slots < 2 ? NodeHeight * 0.5f : NodeHeight * (slot == 0 ? 0.28f : 0.72f);

        private string GateName(GateKind kind)
        {
            switch (kind)
            {
                case GateKind.Input: return Tr("INPUT", "輸入");
                case GateKind.Output: return Tr("OUTPUT", "輸出");
                case GateKind.CuoNot: return Tr("Cuo NOT", "錯卦 NOT");
                case GateKind.ZongReverse: return Tr("Zong REV", "綜卦 REV");
                case GateKind.HuNuclear: return Tr("Hu CORE", "互卦 HU");
                case GateKind.FlipLine: return Tr("Flip line", "動爻");
                case GateKind.ConjunctionAnd: return Tr("0° AND", "合相 AND");
                case GateKind.OppositionXor: return Tr("180° XOR", "對相 XOR");
                case GateKind.TrineOr: return Tr("120° OR", "三分相 OR");
                case GateKind.SquareNand: return Tr("90° NAND", "四分相 NAND");
                case GateKind.SextileXnor: return Tr("60° XNOR", "六分相 XNOR");
                default: return kind.ToString();
            }
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexShrink = 0f;
            return row;
        }

        private static Button MakeButton(string name, string text, Action onClick)
        {
            var b = new Button(onClick) { name = name, text = text };
            b.style.backgroundColor = Card;
            b.style.color = Ink;
            b.style.height = 30f;
            b.style.minWidth = 34f;
            b.style.marginLeft = 0f;
            b.style.marginRight = 6f;
            Border(b, Line, 1f, 5f);
            return b;
        }

        private static Button CornerButton(string name, string text, float right, Action onClick)
        {
            Button b = MakeButton(name, text, onClick);
            StopDrag(b);
            b.style.position = Position.Absolute;
            b.style.top = 2f;
            b.style.right = right;
            b.style.width = b.style.minWidth = 20f;
            b.style.height = 20f;
            b.style.marginRight = b.style.marginTop = 0f;
            Pad(b, 0f);
            return b;
        }

        private static Button MakePort(string name, Vector2 center, bool on, Action onClick)
        {
            Button b = MakeButton(name, "", onClick);
            StopDrag(b);
            b.style.position = Position.Absolute;
            b.style.left = center.x - PortSize * 0.5f;
            b.style.top = center.y - PortSize * 0.5f;
            b.style.width = b.style.height = b.style.minWidth = PortSize;
            b.style.marginRight = b.style.marginTop = b.style.marginBottom = 0f;
            Pad(b, 0f);
            b.style.backgroundColor = on ? Gold : Panel;
            Border(b, Gold, 2f, PortSize * 0.5f);
            return b;
        }

        // Buttons sit on draggable nodes: a press on them must not start a drag
        private static void StopDrag(VisualElement e) => e.RegisterCallback<PointerDownEvent>(ev => ev.StopPropagation());

        private static void Highlight(Button b)
        {
            b.style.backgroundColor = Gold;
            b.style.color = Panel;
        }

        private static void Pad(VisualElement e, float v) =>
            e.style.paddingLeft = e.style.paddingRight = e.style.paddingTop = e.style.paddingBottom = v;

        private static void Border(VisualElement e, Color color, float width, float radius)
        {
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = color;
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = width;
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }
    }
}
