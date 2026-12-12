using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class GameSessionTests
    {
        [Test]
        public void NewLevel_HasNoMatches_AndAMove()
        {
            for (int seed = 1; seed < 30; seed++)
            {
                var s = new GameSession(Fixtures.TideLevel(seed));
                Assert.AreEqual(0, MatchFinder.Find(s.Board).Count);
                Assert.IsNotNull(MoveFinder.FindMove(s.Board));
            }
        }

        [Test]
        public void InvalidSwap_IsRejected_AndCostsNoMove()
        {
            var s = new GameSession(Fixtures.TideLevel());
            P a = default, b = default; bool found = false;
            foreach (var p in s.Board.All())
            {
                var q = p + new P(1, 0);
                if (!MoveFinder.CanSwap(s.Board, p, q)) continue;
                MoveFinder.Swap(s.Board, p, q);
                bool m = MatchFinder.InLine(s.Board, p) || MatchFinder.InLine(s.Board, q);
                MoveFinder.Swap(s.Board, p, q);
                if (!m) { a = p; b = q; found = true; break; }
            }
            Assert.IsTrue(found);
            var before = Fixtures.Dump(s.Board);
            var ev = s.TrySwap(a, b);
            Assert.AreEqual(EventKind.SwapRejected, ev.Single().Kind);
            Assert.AreEqual(20, s.MovesLeft);
            CollectionAssert.AreEqual(before, Fixtures.Dump(s.Board));
        }

        [Test]
        public void SameSeedSameSwaps_SameEvents()
        {
            var a = Fixtures.AutoPlay(new GameSession(Fixtures.TideLevel(11)), 15);
            var b = Fixtures.AutoPlay(new GameSession(Fixtures.TideLevel(11)), 15);
            CollectionAssert.AreEqual(a, b);
            Assert.Greater(a.Count, 15);
        }

        [Test]
        public void AfterEveryMove_BoardIsFull_Stable_AndPlayable()
        {
            var s = new GameSession(Fixtures.TideLevel(3, 60));
            for (int i = 0; i < 60 && s.State == SessionState.Playing; i++)
            {
                var m = MoveFinder.FindMove(s.Board).Value;
                s.TrySwap(m.Item1, m.Item2);
                foreach (var p in s.Board.All())
                    if (s.Board[p].Holds) Assert.IsNotNull(s.Board[p].Tile, "empty cell " + p);
                Assert.AreEqual(0, MatchFinder.Find(s.Board).Count);
                if (s.State == SessionState.Playing) Assert.IsNotNull(MoveFinder.FindMove(s.Board));
            }
        }

        [Test]
        public void OpeningAClam_RaisesTheTide_AndFlipsGravityUnderIt()
        {
            var l = Fixtures.TideLevel();
            l.W = 3; l.H = 4; l.Colors = 3;
            l.Cells.Clear();
            l.Cells.Add(new LevelDef.CellDef { X = 1, Y = 2, Layers = new[] { "source" } });
            l.Liquid = new LevelDef.LiquidDef { Start = 0, RisePerSource = 2, Target = 2 };
            var s = new GameSession(l);
            // Put a line next to the clam: row y=1 becomes 0 0 _ ; swap one 0 in from y=0.
            s.Board.At(0, 1).Tile.Color = 0; s.Board.At(1, 1).Tile.Color = 0; s.Board.At(2, 1).Tile.Color = 1;
            s.Board.At(2, 0).Tile.Color = 0; s.Board.At(0, 0).Tile.Color = 2; s.Board.At(1, 0).Tile.Color = 1;
            s.Board.At(0, 2).Tile.Color = 1; s.Board.At(2, 2).Tile.Color = 2;
            s.Board.At(0, 3).Tile.Color = 2; s.Board.At(1, 3).Tile.Color = 1; s.Board.At(2, 3).Tile.Color = 1;
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            Assert.IsTrue(ev.Any(e => e.Kind == EventKind.ClamOpened && e.A == new P(1, 2)));
            var moved = ev.First(e => e.Kind == EventKind.SurfaceMoved);
            Assert.AreEqual((0, 2), (moved.Value, moved.Value2));
            Assert.AreEqual(Dir.Up, s.Field[new P(0, 0)]);
            Assert.AreEqual(Dir.Down, s.Field[new P(0, 2)]);
            Assert.AreEqual(SessionState.Won, s.State);
            Assert.AreEqual(EventKind.Won, ev.Last().Kind);
        }

        [Test]
        public void Win_TurnsLeftoverMovesIntoBonus()
        {
            var s = new GameSession(new LevelDef
            {
                Id = 2, W = 6, H = 6, Moves = 10, Colors = 4, Seed = 9, Goal = "score",
                Stars = new[] { 1, 2, 3 },
            });
            var m = MoveFinder.FindMove(s.Board).Value;
            var ev = s.TrySwap(m.Item1, m.Item2);
            Assert.AreEqual(SessionState.Won, s.State);
            Assert.AreEqual(9, ev.Count(e => e.Kind == EventKind.BonusMove));
            Assert.AreEqual(0, s.MovesLeft);
        }

        [Test]
        public void OutOfMoves_Loses_AndExtraMovesResume()
        {
            var l = Fixtures.TideLevel(5, 1);
            var s = new GameSession(l);
            var m = MoveFinder.FindMove(s.Board).Value;
            s.TrySwap(m.Item1, m.Item2);
            if (s.State == SessionState.Won) Assert.Inconclusive("won on the first move");
            Assert.AreEqual(SessionState.Lost, s.State);
            s.AddMoves(5);
            Assert.AreEqual(SessionState.Playing, s.State);
            Assert.AreEqual(5, s.MovesLeft);
        }

        [Test]
        public void Validator_RejectsBrokenLevels()
        {
            var l = Fixtures.TideLevel();
            l.Liquid.Target = 99;
            Assert.IsNotEmpty(l.Validate());
            l = Fixtures.TideLevel();
            l.Cells.Clear();
            Assert.That(l.Validate(), Has.Some.Contains("not enough sources"));
            l = Fixtures.TideLevel();
            l.Mask = new[] { "###" };
            Assert.IsNotEmpty(l.Validate());
        }

        [Test]
        public void TideLevel_CanBeWonByTheGreedyBot()
        {
            int wins = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var s = new GameSession(Fixtures.TideLevel(seed, 40));
                Fixtures.AutoPlay(s, 40);
                if (s.State == SessionState.Won) wins++;
            }
            Assert.Greater(wins, 0, "the greedy bot never opened both clams in 40 moves");
        }
    }
}
