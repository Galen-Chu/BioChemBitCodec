using System;
using System.Collections.Generic;
using System.Linq;
using BioChemBitCodec.Circuits;
using BioChemBitCodec.Serialization;
using Xunit;

namespace BioChemBitCodec.Tests
{
    public class PuzzleSessionTests
    {
        private static PuzzleSession Start(int number) => new PuzzleSession(PuzzleLevels.All[number - 1]);

        [Fact]
        public void EveryLevel_StartsUnsolved_AndIsSolvableWithinItsPaletteAndLimit()
        {
            foreach (var level in PuzzleLevels.All)
            {
                var s = new PuzzleSession(level);
                Assert.False(s.IsSolved);
                Assert.Equal(0, s.GateCount);
                Assert.Empty(s.Board.Wires);

                var solution = level.ToDocument();
                var ids = new Dictionary<string, string>();
                foreach (var n in solution.Nodes)
                    ids[n.Id] = n.Kind == GateKind.Input || n.Kind == GateKind.Output ? n.Id : s.PlaceGate(n.Kind, n.LineParam);
                foreach (var w in solution.Wires)
                {
                    Assert.False(s.IsSolved, $"Level {level.Number} solved before the circuit is complete.");
                    s.Connect(ids[w.From], ids[w.To], w.Slot);
                }

                Assert.True(s.IsSolved, $"Level {level.Number}");
                Assert.Equal(0, s.RemainingGates);
                s.Reset();
                Assert.False(s.IsSolved);
                Assert.Equal(level.GateLimit, s.RemainingGates);
            }
        }

        [Theory]
        [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
        public void SingleGateLevels_HaveExactlyOneWinningGate(int number)
        {
            var level = PuzzleLevels.All[number - 1];
            var winners = new List<string>();
            foreach (var kind in level.Palette)
            {
                foreach (int line in kind == GateKind.FlipLine ? Enumerable.Range(1, 6) : new[] { 6 })
                {
                    var s = Start(number);
                    string g = s.PlaceGate(kind, line);
                    var inputs = s.Board.Nodes.Where(n => n.Kind == GateKind.Input).Select(n => n.Id).ToList();
                    for (int i = 0; i < PuzzleSession.InputSlots(kind); i++) s.Connect(inputs[i], g, i);
                    s.Connect(g, "out");
                    if (s.IsSolved) winners.Add(kind + ":" + line);
                }
            }
            Assert.Single(winners);
        }

        [Fact]
        public void EveryBuiltInLevel_IsStillPlayable_AfterTravellingAsJson()
        {
            foreach (var builtIn in PuzzleLevels.All)
            {
                var doc = CircuitJsonSerializer.FromJson(CircuitJsonSerializer.ToJson(builtIn.ToDocument()));
                var level = PuzzleLevel.FromDocument(doc, 9);
                Assert.True(level.IsCustom);
                Assert.Equal(9, level.Number);
                Assert.Equal(builtIn.GateLimit, level.GateLimit);
                Assert.Equal(builtIn.Palette.OrderBy(k => k), level.Palette);
                Assert.Equal(builtIn.TitleZh, level.GetTitle(true));

                var session = new PuzzleSession(level);
                Assert.False(session.IsSolved);
                Assert.Empty(session.Board.Wires);
                Assert.DoesNotContain(session.Board.Nodes, n => n.Kind != GateKind.Input && n.Kind != GateKind.Output);
            }
        }

        [Fact]
        public void CustomLevel_KeepsItsCodec_AndOffersUsedAndListedGates()
        {
            var doc = Design("Input:gate1:AUG", "CuoNot:g", "Output:out");
            doc.Codec = "rave";
            doc.Palette.Add(GateKind.HuNuclear);
            doc.Victory = new CircuitVictoryRule { TargetCodon = doc.Simulate().FinalSnapshot.Nodes["out"].Codon.Rna };
            var level = PuzzleLevel.FromDocument(doc);
            Assert.Equal(new[] { GateKind.CuoNot, GateKind.HuNuclear }, level.Palette);

            var session = new PuzzleSession(level);
            string gate = session.PlaceGate(GateKind.CuoNot);
            session.Connect("gate1", gate);
            session.Connect(gate, "out");
            Assert.True(session.IsSolved);
        }

        [Fact]
        public void CustomLevel_ThatCannotBePlayed_IsRejectedWithReason()
        {
            void Rejected(string reason, CircuitDocument doc) =>
                Assert.Contains(reason, Assert.Throws<FormatException>(() => PuzzleLevel.FromDocument(doc)).Message);

            Rejected("no victory rule", Design("Input:a:AUG", "CuoNot:g", "Output:out"));

            var doc = Design("Input:a:AUG", "CuoNot:g", "Output:out");
            doc.Victory = new CircuitVictoryRule { TargetCodon = "AAA" };
            Rejected("does not meet", doc);

            doc.Victory = new CircuitVictoryRule { TargetCodon = "UAC", TargetOutputNode = "g" };
            Rejected("not an output node", doc);

            doc = Design("Input:a:GGG", "Input:b:CCC");
            doc.Nodes[0].Codon = BioChemBitCodec.Core.BiochemBitCodec.Instance.ToCodon(20).Rna;
            doc.Nodes[1].Codon = BioChemBitCodec.Core.BiochemBitCodec.Instance.ToCodon(57).Rna;
            doc.Wires.Clear();
            doc.Victory = new CircuitVictoryRule { RequiredChannel = "20-57" };
            Rejected("already solved", doc);

            doc = Design("Input:a:AUG", "CuoNot:g", "Output:out"); // works only because the gate starts active
            doc.Wires.RemoveAt(0);
            doc.Nodes[1].StartActive = true;
            doc.Nodes[1].Bits = BioChemBitCodec.Core.Codon.Parse("UAC").ToBits();
            doc.Victory = new CircuitVictoryRule { TargetCodon = "UAC" };
            Assert.True(doc.Victory.Evaluate(doc.Simulate()));
            Rejected("start active", doc);
        }

        [Fact]
        public void Undo_TakesBackEveryChange_AndKeepsMovedGatesInPlace()
        {
            string State(PuzzleSession x) => CircuitJsonSerializer.ToJson(x.Board);
            var s = Start(8);
            Assert.False(s.CanUndo);
            Assert.False(s.Undo());

            var states = new List<string>();
            void Do(Action change) { states.Add(State(s)); change(); }
            string flip = null, hu = null;
            Do(() => flip = s.PlaceGate(GateKind.FlipLine));
            Do(() => hu = s.PlaceGate(GateKind.HuNuclear));
            Do(() => s.SetLine(flip, 3));
            Do(() => s.Connect("start", hu));
            Do(() => s.Connect(hu, flip));
            Do(() => s.Connect("start", flip)); // replaces a wire
            Do(() => s.Disconnect(flip));
            Do(() => s.RemoveGate(hu));
            Do(s.Reset);

            // Nothing changes, so nothing to take back
            s.Reset();
            Assert.False(s.Disconnect("out"));
            for (int i = states.Count - 1; i >= 0; i--)
            {
                Assert.True(s.Undo());
                Assert.Equal(states[i], State(s));
            }
            Assert.False(s.CanUndo);

            flip = s.PlaceGate(GateKind.FlipLine);
            s.SetLine(flip, 2);
            s.MoveNode(flip, 300f, 200f);
            s.Undo();
            Assert.Equal(300f, s.Board.Nodes.Find(n => n.Id == flip).X);
            s.SetLine(flip, 6);
            Assert.Equal(GateKind.FlipLine, s.Board.Nodes.Find(n => n.Id == flip).Kind);
        }

        [Theory, MemberData(nameof(LevelNumbers))]
        public void Hints_SolveTheLevel_FromAnyBoard(int number)
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var random = new Random(seed);
                var s = Start(number);
                for (int i = 0; i < seed; i++) RandomMove(s, random);

                int steps = 0;
                for (PuzzleHint hint = s.GetHint(); hint != null; hint = s.GetHint())
                {
                    Assert.True(++steps < 60, $"Hints do not end (level {number}, seed {seed}).");
                    Follow(s, hint);
                }
                Assert.True(s.IsSolved);
            }
        }

        [Fact]
        public void Hint_AcceptsGatesInAnyOrder_AndSwappedInputs()
        {
            var s = Start(8);
            string flip = s.PlaceGate(GateKind.FlipLine, 3), or = s.PlaceGate(GateKind.TrineOr);
            string hu = s.PlaceGate(GateKind.HuNuclear), cuo = s.PlaceGate(GateKind.CuoNot);
            s.Connect("start", cuo);
            s.Connect("start", hu);
            s.Connect(hu, or, 0); // the solution uses slot 1
            s.Connect(hu, flip);
            s.Connect(or, "out");
            PuzzleHint hint = s.GetHint();
            Assert.Equal(PuzzleHintKind.Connect, hint.Kind);
            Assert.Equal((cuo, or, 1), (hint.FromId, hint.NodeId, hint.Slot));
            Follow(s, hint);
            Assert.True(s.IsSolved);
            Assert.Null(s.GetHint());
        }

        public static IEnumerable<object[]> LevelNumbers()
        {
            foreach (var level in PuzzleLevels.All) yield return new object[] { level.Number };
        }

        private static void Follow(PuzzleSession s, PuzzleHint hint)
        {
            switch (hint.Kind)
            {
                case PuzzleHintKind.PlaceGate: s.PlaceGate(hint.Gate); break;
                case PuzzleHintKind.RemoveGate: s.RemoveGate(hint.NodeId); break;
                case PuzzleHintKind.SetLine: s.SetLine(hint.NodeId, hint.Line); break;
                case PuzzleHintKind.Connect: s.Connect(hint.FromId, hint.NodeId, hint.Slot); break;
                case PuzzleHintKind.Disconnect: Assert.True(s.Disconnect(hint.NodeId, hint.Slot)); break;
            }
        }

        private static void RandomMove(PuzzleSession s, Random random)
        {
            T Pick<T>(IReadOnlyList<T> items) => items[random.Next(items.Count)];
            var gates = s.Board.Nodes.FindAll(n => n.Kind != GateKind.Input && n.Kind != GateKind.Output);
            int move = random.Next(8);
            if (move < 3 && s.RemainingGates > 0) s.PlaceGate(Pick(s.Level.Palette), random.Next(1, 7));
            else if (move == 3 && gates.Count > 0) s.RemoveGate(Pick(gates).Id);
            else
            {
                var from = Pick(s.Board.Nodes.FindAll(n => n.Kind != GateKind.Output));
                var to = Pick(s.Board.Nodes.FindAll(n => n.Kind != GateKind.Input));
                s.Connect(from.Id, to.Id, random.Next(PuzzleSession.InputSlots(to.Kind)));
            }
        }

        // Nodes given as "kind:id[:codon]", wired one after the other
        private static CircuitDocument Design(params string[] nodes)
        {
            var doc = new CircuitDocument();
            foreach (string text in nodes)
            {
                string[] p = text.Split(':');
                doc.Nodes.Add(new CircuitNodeDto { Kind = Enum.Parse<GateKind>(p[0]), Id = p[1], Codon = p.Length > 2 ? p[2] : null });
                if (doc.Nodes.Count > 1) doc.Wires.Add(new CircuitWireDto { From = doc.Nodes[doc.Nodes.Count - 2].Id, To = p[1] });
            }
            return doc;
        }

        [Fact]
        public void Session_EnforcesRules()
        {
            var s = Start(1);
            Assert.Throws<InvalidOperationException>(() => s.PlaceGate(GateKind.TrineOr));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.PlaceGate(GateKind.FlipLine, 7));
            string g = s.PlaceGate(GateKind.FlipLine, 1);
            Assert.Throws<InvalidOperationException>(() => s.PlaceGate(GateKind.CuoNot));
            Assert.Throws<InvalidOperationException>(() => s.RemoveGate("in"));
            Assert.Throws<InvalidOperationException>(() => s.SetLine("in", 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Connect("in", g, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Connect(g, "in"));
            Assert.Throws<InvalidOperationException>(() => s.Connect("out", g));
            Assert.Throws<KeyNotFoundException>(() => s.Connect("nope", g));
        }

        [Fact]
        public void Session_RewiresDisconnectsAndRemoves()
        {
            var s = Start(3);
            int changes = 0;
            s.Changed += () => changes++;
            string g = s.PlaceGate(GateKind.FlipLine, 1);
            s.Connect("in", g);
            s.Connect("in", "out");
            s.Connect(g, "out"); // replaces the previous wire
            Assert.Equal(2, s.Board.Wires.Count);
            Assert.False(s.IsSolved);
            s.SetLine(g, 6);
            Assert.True(s.IsSolved);
            Assert.True(s.Disconnect("out"));
            Assert.False(s.Disconnect("out"));
            Assert.False(s.IsSolved);
            s.Connect(g, "out");
            s.RemoveGate(g);
            Assert.Empty(s.Board.Wires);
            Assert.Equal(1, s.RemainingGates);
            s.MoveNode("in", 5, 6);
            Assert.Equal(9, changes);
        }
    }
}
