using System;
using System.Collections.Generic;
using System.Linq;
using BioChemBitCodec.Circuits;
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
