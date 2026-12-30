using System;
using System.Collections.Generic;
using BioChemBitCodec.Core;

namespace BioChemBitCodec.Circuits
{
    public sealed class CircuitNode
    {
        public string Id { get; }
        public GateKind Kind { get; }
        public byte InitialBits { get; }
        public int LineParam { get; }
        public bool StartActive { get; }

        public CircuitNode(string id, GateKind kind, byte initialBits = 0, int lineParam = 6, bool startActive = false)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Node Id cannot be empty.", nameof(id));
            Id = id;
            Kind = kind;
            InitialBits = (byte)(initialBits & BitOperators.Mask6);
            LineParam = lineParam;
            StartActive = startActive || kind == GateKind.Input;
        }

        public bool IsBinary =>
            Kind == GateKind.ConjunctionAnd ||
            Kind == GateKind.OppositionXor ||
            Kind == GateKind.TrineOr ||
            Kind == GateKind.SquareNand ||
            Kind == GateKind.SextileXnor;
    }

    public readonly struct CircuitWire
    {
        public string FromNodeId { get; }
        public string ToNodeId { get; }
        public int InputSlot { get; } // 0 = primary input A, 1 = secondary input B

        public CircuitWire(string fromNodeId, string toNodeId, int inputSlot = 0)
        {
            FromNodeId = fromNodeId;
            ToNodeId = toNodeId;
            InputSlot = inputSlot;
        }
    }

    public sealed class NodeTickState
    {
        public string NodeId { get; }
        public GateKind Kind { get; }
        public byte Bits { get; }
        public Codon Codon { get; }
        public HexagramInfo Hexagram { get; }
        public AminoAcidInfo AminoAcid { get; }
        public MutationKind MutationFromInputA { get; }

        public NodeTickState(
            string nodeId, GateKind kind, byte bits,
            Codon codon, HexagramInfo hexagram, AminoAcidInfo aminoAcid,
            MutationKind mutationFromInputA)
        {
            NodeId = nodeId;
            Kind = kind;
            Bits = bits;
            Codon = codon;
            Hexagram = hexagram;
            AminoAcid = aminoAcid;
            MutationFromInputA = mutationFromInputA;
        }
    }

    public sealed class CircuitTickSnapshot
    {
        public int Tick { get; }
        public IReadOnlyDictionary<string, NodeTickState> Nodes { get; }
        public IReadOnlyList<HdChannel> CompletedChannels { get; }
        public IReadOnlyCollection<BodyCenter> DefinedCenters { get; }

        public CircuitTickSnapshot(
            int tick,
            IReadOnlyDictionary<string, NodeTickState> nodes,
            IReadOnlyList<HdChannel> completedChannels,
            IReadOnlyCollection<BodyCenter> definedCenters)
        {
            Tick = tick;
            Nodes = nodes;
            CompletedChannels = completedChannels;
            DefinedCenters = definedCenters;
        }
    }

    public sealed class CircuitSimulationResult
    {
        public IReadOnlyList<CircuitTickSnapshot> History { get; }
        public bool Converged { get; }
        public CircuitTickSnapshot FinalSnapshot => History[History.Count - 1];

        public CircuitSimulationResult(IReadOnlyList<CircuitTickSnapshot> history, bool converged)
        {
            History = history;
            Converged = converged;
        }
    }

    /// <summary>
    /// Deterministic tick-based 6-bit Sigil Circuit simulator.
    /// Supports both DAGs (converges cleanly) and feedback oscillators (runs up to maxTicks for Mandala weaving).
    /// </summary>
    public sealed class CircuitGraph
    {
        private readonly Dictionary<string, CircuitNode> _nodes = new Dictionary<string, CircuitNode>();
        private readonly List<CircuitWire> _wires = new List<CircuitWire>();

        public IReadOnlyDictionary<string, CircuitNode> Nodes => _nodes;
        public IReadOnlyList<CircuitWire> Wires => _wires;

        public CircuitGraph AddNode(CircuitNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (_nodes.ContainsKey(node.Id))
                throw new InvalidOperationException($"Duplicate node id '{node.Id}'.");
            _nodes[node.Id] = node;
            return this;
        }

        public CircuitGraph AddInput(string id, string codonText, ICodonHexagramCodec codec = null)
        {
            codec = codec ?? BiochemBitCodec.Instance;
            return AddNode(new CircuitNode(id, GateKind.Input, codec.Encode(Codon.Parse(codonText))));
        }

        public CircuitGraph AddGate(
            string id,
            GateKind kind,
            int lineParam = 6,
            byte initialBits = 0,
            bool startActive = false) =>
            AddNode(new CircuitNode(id, kind, initialBits, lineParam, startActive));

        public CircuitGraph AddOutput(string id) => AddNode(new CircuitNode(id, GateKind.Output));

        public CircuitGraph Connect(string fromNodeId, string toNodeId, int inputSlot = 0)
        {
            if (!_nodes.ContainsKey(fromNodeId))
                throw new KeyNotFoundException($"Source node '{fromNodeId}' not found.");
            if (!_nodes.ContainsKey(toNodeId))
                throw new KeyNotFoundException($"Target node '{toNodeId}' not found.");
            if (inputSlot < 0 || inputSlot > 1)
                throw new ArgumentOutOfRangeException(nameof(inputSlot), "InputSlot must be 0 or 1.");
            _wires.Add(new CircuitWire(fromNodeId, toNodeId, inputSlot));
            return this;
        }

        public CircuitSimulationResult Simulate(int maxTicks = 16, ICodonHexagramCodec codec = null)
        {
            if (maxTicks < 1) throw new ArgumentOutOfRangeException(nameof(maxTicks));
            codec = codec ?? BiochemBitCodec.Instance;

            var incoming = new Dictionary<string, List<CircuitWire>>(_nodes.Count);
            foreach (var id in _nodes.Keys) incoming[id] = new List<CircuitWire>();
            foreach (var w in _wires) incoming[w.ToNodeId].Add(w);

            var currentBits = new Dictionary<string, byte>(_nodes.Count);
            var active = new HashSet<string>();
            foreach (var kv in _nodes)
            {
                currentBits[kv.Key] = kv.Value.InitialBits;
                if (kv.Value.StartActive) active.Add(kv.Key);
            }

            var history = new List<CircuitTickSnapshot>(maxTicks + 1);
            history.Add(BuildSnapshot(0, currentBits, active, incoming, codec));

            bool converged = false;
            for (int tick = 1; tick <= maxTicks; tick++)
            {
                var nextBits = new Dictionary<string, byte>(currentBits);
                var nextActive = new HashSet<string>(active);
                bool changed = false;

                foreach (var kv in _nodes)
                {
                    CircuitNode node = kv.Value;
                    if (node.Kind == GateKind.Input) continue;

                    var wires = incoming[node.Id];
                    bool hasA = false, hasB = false;
                    byte valA = 0, valB = 0;

                    foreach (var w in wires)
                    {
                        if (!active.Contains(w.FromNodeId)) continue;
                        if (w.InputSlot == 0 && !hasA)
                        {
                            valA = currentBits[w.FromNodeId];
                            hasA = true;
                        }
                        else if (w.InputSlot == 1 && !hasB)
                        {
                            valB = currentBits[w.FromNodeId];
                            hasB = true;
                        }
                    }

                    bool ready = node.IsBinary ? (hasA && hasB) : hasA;
                    if (!ready) continue;

                    byte evaluated = BitOperators.Evaluate(node.Kind, valA, valB, node.LineParam);
                    if (!active.Contains(node.Id) || nextBits[node.Id] != evaluated)
                        changed = true;

                    nextBits[node.Id] = evaluated;
                    nextActive.Add(node.Id);
                }

                currentBits = nextBits;
                active = nextActive;
                history.Add(BuildSnapshot(tick, currentBits, active, incoming, codec));

                if (!changed)
                {
                    converged = true;
                    break;
                }
            }

            return new CircuitSimulationResult(history, converged);
        }

        private CircuitTickSnapshot BuildSnapshot(
            int tick,
            Dictionary<string, byte> bitsMap,
            HashSet<string> active,
            Dictionary<string, List<CircuitWire>> incoming,
            ICodonHexagramCodec codec)
        {
            var states = new Dictionary<string, NodeTickState>();
            var activeGates = new List<int>();

            foreach (var id in active)
            {
                CircuitNode node = _nodes[id];
                byte bits = bitsMap[id];
                Codon codon = codec.Decode(bits);
                HexagramInfo hex = HexagramTable.FromBits(bits);
                AminoAcidInfo aa = GeneticCode.Translate(codon);

                MutationKind mut = MutationKind.Identical;
                foreach (var w in incoming[id])
                {
                    if (w.InputSlot == 0 && active.Contains(w.FromNodeId))
                    {
                        mut = BitOperators.ClassifyMutation(bitsMap[w.FromNodeId], bits, codec);
                        break;
                    }
                }

                states[id] = new NodeTickState(id, node.Kind, bits, codon, hex, aa, mut);
                activeGates.Add(hex.Number);
            }

            var channels = RaveMandala.ActiveChannels(activeGates);
            var centers = RaveMandala.DefinedCenters(channels);
            return new CircuitTickSnapshot(tick, states, channels, centers);
        }
    }
}
