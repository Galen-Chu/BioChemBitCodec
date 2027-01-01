using System;
using System.Collections.Generic;
using BioChemBitCodec.Serialization;

namespace BioChemBitCodec.Circuits
{
    public enum PuzzleHintKind { PlaceGate, RemoveGate, SetLine, Connect, Disconnect }

    /// <summary>One step towards the level's own solution. Which properties are set depends on <see cref="Kind"/>.</summary>
    public sealed class PuzzleHint
    {
        public PuzzleHintKind Kind { get; internal set; }

        /// <summary>The gate to place.</summary>
        public GateKind Gate { get; internal set; }

        /// <summary>The gate to remove or set, or the node whose input slot is meant.</summary>
        public string NodeId { get; internal set; }

        /// <summary>Connect: the node the signal comes from.</summary>
        public string FromId { get; internal set; }
        public int Slot { get; internal set; }

        /// <summary>SetLine: the line to select.</summary>
        public int Line { get; internal set; }
    }

    /// <summary>
    /// One attempt at a puzzle level: the level's inputs and output are fixed, the player places gates from the
    /// level's palette and wires them. The circuit is re-simulated after every change. UI-independent.
    /// </summary>
    public sealed class PuzzleSession
    {
        private int _nextGateNumber;
        private readonly Stack<Snapshot> _history = new Stack<Snapshot>();

        public PuzzleLevel Level { get; }
        public int GateLimit { get; }

        /// <summary>Current board. Change it only through this session so <see cref="Result"/> stays in sync.</summary>
        public CircuitDocument Board { get; private set; }
        public CircuitSimulationResult Result { get; private set; }
        public bool IsSolved { get; private set; }
        public int GateCount { get; private set; }
        public int RemainingGates => GateLimit - GateCount;
        public bool CanUndo => _history.Count > 0;

        /// <summary>Raised after every change to the board, including moves.</summary>
        public event Action Changed;

        public PuzzleSession(PuzzleLevel level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            GateLimit = level.GateLimit;
            Clear();
        }

        /// <summary>Removes all placed gates and wires. Can be undone.</summary>
        public void Reset()
        {
            if (GateCount > 0 || Board.Wires.Count > 0) Remember();
            Clear();
        }

        /// <summary>Takes back the last change to gates and wires. Moving a node is not a change. Returns false when there is none.</summary>
        public bool Undo()
        {
            if (!CanUndo) return false;
            Snapshot last = _history.Pop();
            List<CircuitNodeDto> current = Board.Nodes.FindAll(n => !IsFixed(n.Kind));
            Board.Nodes.RemoveAll(n => !IsFixed(n.Kind));
            foreach (CircuitNodeDto gate in last.Gates)
            {
                // A gate that is still there stays where the player moved it
                CircuitNodeDto moved = current.Find(n => n.Id == gate.Id);
                if (moved != null)
                {
                    gate.X = moved.X;
                    gate.Y = moved.Y;
                }
                Board.Nodes.Add(gate);
            }
            Board.Wires.Clear();
            Board.Wires.AddRange(last.Wires);
            _nextGateNumber = last.NextGateNumber;
            Refresh();
            return true;
        }

        private void Clear()
        {
            Board = Level.ToDocument();
            Board.Nodes.RemoveAll(n => !IsFixed(n.Kind));
            Board.Wires.Clear();
            int inputs = 0, outputs = 0;
            bool singleOutput = Board.Nodes.FindAll(n => n.Kind == GateKind.Output).Count == 1;
            foreach (var node in Board.Nodes)
            {
                // Four rows fit on the board; further nodes go in a shifted column
                bool isInput = node.Kind == GateKind.Input;
                int index = isInput ? inputs++ : outputs++;
                float shift = index / 4 * 40f;
                node.X = isInput ? 30f + shift : 590f - shift;
                node.Y = !isInput && singleOutput ? 140f : 40f + index % 4 * 100f + shift * 0.5f;
            }
            _nextGateNumber = 1;
            Refresh();
        }

        /// <summary>Places a palette gate and returns its node id.</summary>
        public string PlaceGate(GateKind kind, int lineParam = 6)
        {
            if (!Contains(Level.Palette, kind))
                throw new InvalidOperationException($"Gate '{kind}' is not available in level {Level.Number}.");
            if (RemainingGates <= 0)
                throw new InvalidOperationException($"Level {Level.Number} allows at most {GateLimit} gate(s).");
            ValidateLine(lineParam);

            Remember();
            // Nodes of a custom level may be named the same way
            while (Board.Nodes.Exists(n => n.Id == "gate" + _nextGateNumber)) _nextGateNumber++;
            int slot = _nextGateNumber - 1;
            var node = new CircuitNodeDto
            {
                Id = "gate" + _nextGateNumber++,
                Kind = kind,
                LineParam = lineParam,
                X = 215f + slot % 2 * 185f + slot / 6 * 20f,
                Y = 40f + slot / 2 % 3 * 100f + slot / 6 * 20f
            };
            Board.Nodes.Add(node);
            Refresh();
            return node.Id;
        }

        /// <summary>Clears the board and builds the level's own solution with the moves a player has.</summary>
        internal void PlaceSolution()
        {
            Reset();
            CircuitDocument solution = Level.ToDocument();
            var ids = new Dictionary<string, string>();
            foreach (var node in solution.Nodes)
                ids[node.Id] = IsFixed(node.Kind) ? node.Id
                    : PlaceGate(node.Kind, node.Kind == GateKind.FlipLine && node.LineParam > 0 ? node.LineParam : 6);

            foreach (var wire in EffectiveWires(solution))
                Connect(ids[wire.From], ids[wire.To], wire.Slot);
        }

        // Designed circuits may hold wires without effect: a second one into a slot, or into a slot the gate lacks
        private static List<CircuitWireDto> EffectiveWires(CircuitDocument solution)
        {
            var wires = new List<CircuitWireDto>();
            foreach (var wire in solution.Wires)
            {
                GateKind from = solution.Nodes.Find(n => n.Id == wire.From).Kind, to = solution.Nodes.Find(n => n.Id == wire.To).Kind;
                if (from != GateKind.Output && wire.Slot < InputSlots(to) && !wires.Exists(w => w.To == wire.To && w.Slot == wire.Slot))
                    wires.Add(wire);
            }
            return wires;
        }

        /// <summary>
        /// The next step from the current board to the level's own solution, or null when solved. Following the hints
        /// always solves the level, even where the player was heading for another solution.
        /// </summary>
        public PuzzleHint GetHint() => IsSolved ? null : new HintFinder(this).Find();

        // Matches the player's gates to those of the solution, then names the first difference
        private sealed class HintFinder
        {
            private readonly CircuitDocument _board;
            private readonly List<CircuitNodeDto> _wanted, _placed;
            private readonly List<CircuitWireDto> _wires;
            private readonly Dictionary<string, string> _fixed = new Dictionary<string, string>();
            private Dictionary<string, string> _best;
            private int _bestScore = -1;
            private int _tries = 20000; // enough for every pairing of seven equal gates

            public HintFinder(PuzzleSession session)
            {
                CircuitDocument solution = session.Level.ToDocument();
                _board = session.Board;
                _wanted = solution.Nodes.FindAll(n => !IsFixed(n.Kind));
                _placed = _board.Nodes.FindAll(n => !IsFixed(n.Kind));
                _wires = EffectiveWires(solution);
                foreach (var node in solution.Nodes)
                    if (IsFixed(node.Kind)) _fixed[node.Id] = node.Id;
            }

            public PuzzleHint Find()
            {
                Match(0, new Dictionary<string, string>(_fixed), new HashSet<string>());

                foreach (var gate in _placed)
                    if (!_best.ContainsValue(gate.Id)) return new PuzzleHint { Kind = PuzzleHintKind.RemoveGate, NodeId = gate.Id };
                foreach (var gate in _wanted)
                    if (!_best.ContainsKey(gate.Id)) return new PuzzleHint { Kind = PuzzleHintKind.PlaceGate, Gate = gate.Kind };
                foreach (var gate in _wanted)
                    if (gate.Kind == GateKind.FlipLine && !SameLine(gate, _best[gate.Id]))
                        return new PuzzleHint { Kind = PuzzleHintKind.SetLine, NodeId = _best[gate.Id], Line = LineOf(gate) };

                List<CircuitWireDto> goal = Translate(_best, out _);
                foreach (var wire in goal)
                    if (!HasWire(wire))
                        return new PuzzleHint { Kind = PuzzleHintKind.Connect, FromId = wire.From, NodeId = wire.To, Slot = wire.Slot };
                foreach (var wire in _board.Wires)
                    if (!goal.Exists(w => w.To == wire.To && w.Slot == wire.Slot))
                        return new PuzzleHint { Kind = PuzzleHintKind.Disconnect, NodeId = wire.To, Slot = wire.Slot };
                return null;
            }

            private void Match(int index, Dictionary<string, string> map, HashSet<string> used)
            {
                if (index == _wanted.Count)
                {
                    Translate(map, out int score);
                    score += map.Count * 1000;
                    foreach (var gate in _wanted)
                        if (map.TryGetValue(gate.Id, out string id) && SameLine(gate, id)) score++;
                    if (score <= _bestScore) return;
                    _bestScore = score;
                    _best = new Dictionary<string, string>(map);
                    return;
                }

                CircuitNodeDto wanted = _wanted[index];
                foreach (var gate in _placed)
                {
                    if (gate.Kind != wanted.Kind || used.Contains(gate.Id) || (_best != null && _tries-- <= 0)) continue;
                    used.Add(gate.Id);
                    map[wanted.Id] = gate.Id;
                    Match(index + 1, map, used);
                    map.Remove(wanted.Id);
                    used.Remove(gate.Id);
                }
                // Leave this one out only when there are too few gates of its kind
                if (_placed.FindAll(n => n.Kind == wanted.Kind).Count < _wanted.FindAll(n => n.Kind == wanted.Kind).Count)
                    Match(index + 1, map, used);
            }

            // The solution's wires between matched nodes, in the player's ids. Both inputs of a gate are equal, so they
            // are swapped where the player wired them the other way round.
            private List<CircuitWireDto> Translate(Dictionary<string, string> map, out int present)
            {
                var result = new List<CircuitWireDto>();
                present = 0;
                foreach (string target in map.Keys)
                {
                    var straight = new List<CircuitWireDto>();
                    var swapped = new List<CircuitWireDto>();
                    foreach (var wire in _wires)
                    {
                        if (wire.To != target || !map.TryGetValue(wire.From, out string from)) continue;
                        straight.Add(new CircuitWireDto { From = from, To = map[target], Slot = wire.Slot });
                        swapped.Add(new CircuitWireDto { From = from, To = map[target], Slot = 1 - wire.Slot });
                    }
                    int a = straight.FindAll(HasWire).Count;
                    int b = InputSlots(_board.Nodes.Find(n => n.Id == map[target]).Kind) == 2 ? swapped.FindAll(HasWire).Count : 0;
                    result.AddRange(b > a ? swapped : straight);
                    present += Math.Max(a, b);
                }
                return result;
            }

            private bool HasWire(CircuitWireDto wire) =>
                _board.Wires.Exists(w => w.From == wire.From && w.To == wire.To && w.Slot == wire.Slot);

            private bool SameLine(CircuitNodeDto wanted, string id) => _placed.Find(n => n.Id == id).LineParam == LineOf(wanted);

            private static int LineOf(CircuitNodeDto gate) => gate.LineParam > 0 ? gate.LineParam : 6;
        }

        /// <summary>Removes a placed gate together with its wires. Inputs and the output cannot be removed.</summary>
        public void RemoveGate(string id)
        {
            CircuitNodeDto node = Find(id);
            if (IsFixed(node.Kind)) throw new InvalidOperationException($"Node '{id}' belongs to the level.");
            Remember();
            Board.Nodes.Remove(node);
            Board.Wires.RemoveAll(w => w.From == id || w.To == id);
            Refresh();
        }

        /// <summary>Selects which line (1..6) a FlipLine gate changes.</summary>
        public void SetLine(string id, int lineParam)
        {
            ValidateLine(lineParam);
            CircuitNodeDto node = Find(id);
            if (node.Kind != GateKind.FlipLine) throw new InvalidOperationException($"Node '{id}' has no line parameter.");
            if (node.LineParam == lineParam) return;
            Remember();
            node.LineParam = lineParam;
            Refresh();
        }

        /// <summary>Connects an output to an input slot, replacing whatever was wired to that slot.</summary>
        public void Connect(string fromId, string toId, int slot = 0)
        {
            CircuitNodeDto from = Find(fromId), to = Find(toId);
            if (from.Kind == GateKind.Output) throw new InvalidOperationException("The output node has no outgoing signal.");
            if (slot < 0 || slot >= InputSlots(to.Kind))
                throw new ArgumentOutOfRangeException(nameof(slot), $"'{to.Kind}' has {InputSlots(to.Kind)} input slot(s).");

            if (Board.Wires.Exists(w => w.From == fromId && w.To == toId && w.Slot == slot)) return;
            Remember();
            Board.Wires.RemoveAll(w => w.To == toId && w.Slot == slot);
            Board.Wires.Add(new CircuitWireDto { From = fromId, To = toId, Slot = slot });
            Refresh();
        }

        /// <summary>Removes the wire feeding an input slot. Returns false when the slot was already empty.</summary>
        public bool Disconnect(string toId, int slot = 0)
        {
            if (!Board.Wires.Exists(w => w.To == toId && w.Slot == slot)) return false;
            Remember();
            Board.Wires.RemoveAll(w => w.To == toId && w.Slot == slot);
            Refresh();
            return true;
        }

        public void MoveNode(string id, float x, float y)
        {
            CircuitNodeDto node = Find(id);
            node.X = x;
            node.Y = y;
            Changed?.Invoke();
        }

        /// <summary>Number of input slots a node of this kind accepts (0, 1 or 2).</summary>
        public static int InputSlots(GateKind kind) =>
            kind == GateKind.Input ? 0 : new CircuitNode("probe", kind).IsBinary ? 2 : 1;

        private sealed class Snapshot
        {
            public List<CircuitNodeDto> Gates;
            public List<CircuitWireDto> Wires;
            public int NextGateNumber;
        }

        private void Remember() => _history.Push(new Snapshot
        {
            Gates = Board.Nodes.FindAll(n => !IsFixed(n.Kind)).ConvertAll(n => new CircuitNodeDto
            {
                Id = n.Id, Kind = n.Kind, LineParam = n.LineParam, X = n.X, Y = n.Y
            }),
            Wires = new List<CircuitWireDto>(Board.Wires), // wires are replaced, never changed
            NextGateNumber = _nextGateNumber
        });

        private void Refresh()
        {
            GateCount = Board.Nodes.FindAll(n => !IsFixed(n.Kind)).Count;
            Result = Board.Simulate();
            IsSolved = Result.Converged && Board.Victory != null && Board.Victory.Evaluate(Result);
            Changed?.Invoke();
        }

        private CircuitNodeDto Find(string id) =>
            Board.Nodes.Find(n => n.Id == id) ?? throw new KeyNotFoundException($"Node '{id}' not found.");

        private static bool IsFixed(GateKind kind) => kind == GateKind.Input || kind == GateKind.Output;

        private static bool Contains(IReadOnlyList<GateKind> palette, GateKind kind)
        {
            foreach (var k in palette)
                if (k == kind) return true;
            return false;
        }

        private static void ValidateLine(int line)
        {
            if (line < 1 || line > 6) throw new ArgumentOutOfRangeException(nameof(line), "Line must be 1..6.");
        }
    }
}
