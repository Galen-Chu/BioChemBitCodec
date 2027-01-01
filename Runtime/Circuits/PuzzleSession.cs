using System;
using System.Collections.Generic;
using BioChemBitCodec.Serialization;

namespace BioChemBitCodec.Circuits
{
    /// <summary>
    /// One attempt at a puzzle level: the level's inputs and output are fixed, the player places gates from the
    /// level's palette and wires them. The circuit is re-simulated after every change. UI-independent.
    /// </summary>
    public sealed class PuzzleSession
    {
        private int _nextGateNumber;

        public PuzzleLevel Level { get; }
        public int GateLimit { get; }

        /// <summary>Current board. Change it only through this session so <see cref="Result"/> stays in sync.</summary>
        public CircuitDocument Board { get; private set; }
        public CircuitSimulationResult Result { get; private set; }
        public bool IsSolved { get; private set; }
        public int GateCount { get; private set; }
        public int RemainingGates => GateLimit - GateCount;

        /// <summary>Raised after every change to the board, including moves.</summary>
        public event Action Changed;

        public PuzzleSession(PuzzleLevel level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            GateLimit = level.GateLimit;
            Reset();
        }

        /// <summary>Removes all placed gates and wires.</summary>
        public void Reset()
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

            foreach (var wire in solution.Wires)
            {
                // Designed circuits may hold wires without effect: a second one into a slot, or into a slot the gate lacks
                string to = ids[wire.To];
                if (Find(ids[wire.From]).Kind == GateKind.Output || wire.Slot >= InputSlots(Find(to).Kind) ||
                    Board.Wires.Exists(w => w.To == to && w.Slot == wire.Slot)) continue;
                Connect(ids[wire.From], to, wire.Slot);
            }
        }

        /// <summary>Removes a placed gate together with its wires. Inputs and the output cannot be removed.</summary>
        public void RemoveGate(string id)
        {
            CircuitNodeDto node = Find(id);
            if (IsFixed(node.Kind)) throw new InvalidOperationException($"Node '{id}' belongs to the level.");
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

            Board.Wires.RemoveAll(w => w.To == toId && w.Slot == slot);
            Board.Wires.Add(new CircuitWireDto { From = fromId, To = toId, Slot = slot });
            Refresh();
        }

        /// <summary>Removes the wire feeding an input slot. Returns false when the slot was already empty.</summary>
        public bool Disconnect(string toId, int slot = 0)
        {
            if (Board.Wires.RemoveAll(w => w.To == toId && w.Slot == slot) == 0) return false;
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
