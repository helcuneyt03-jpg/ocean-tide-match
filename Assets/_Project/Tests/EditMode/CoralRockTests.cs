using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class CoralRockTests
    {
        // Bottom row 4 4 5 [rock]: swapping the 4 above the 5 down clears (0..2, 0), next to the rock at (3, 0).
        static readonly string[] Rows =
        {
            "......",
            "......",
            "......",
            "......",
            "..4...",
            "445...",
        };

        [Test]
        public void AdjacentMatch_BreaksOneLayer()
        {
            var s = Fixtures.Session(l => Fixtures.Rock(l, 3, 0, 2), Rows);
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            var hit = ev.Where(e => e.Kind == EventKind.BlockHit && e.Step == 1).Single();
            Assert.AreEqual(new P(3, 0), hit.A);
            Assert.AreEqual(1, hit.Value);
            Assert.AreEqual(1, s.Board.At(3, 0).Block);
            Assert.IsNull(s.Board.At(3, 0).Tile);
        }

        [Test]
        public void LastLayer_FreesTheCell_ForATile()
        {
            var s = Fixtures.Session(l => Fixtures.Rock(l, 3, 0, 1), Rows);
            s.TrySwap(new P(2, 1), new P(2, 0));
            Assert.AreEqual(0, s.Board.At(3, 0).Block);
            Assert.IsNotNull(s.Board.At(3, 0).Tile);
        }

        [Test]
        public void RockOutOfReach_IsUntouched()
        {
            var s = Fixtures.Session(l => Fixtures.Rock(l, 5, 5, 1), Rows);
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            Assert.IsTrue(ev.Where(e => e.Step == 1).All(e => e.Kind != EventKind.BlockHit));
        }

        [Test]
        public void LineBlast_BreaksRockInItsPath()
        {
            var s = Fixtures.Session(l => Fixtures.Rock(l, 5, 0, 3), Rows);
            Fixtures.SetSpecial(s, 0, 0, Special.LineH);
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            var hit = ev.Where(e => e.Kind == EventKind.BlockHit && e.Step == 1).Single();
            Assert.AreEqual(new P(5, 0), hit.A);
            Assert.AreEqual(2, hit.Value);
        }

        [Test]
        public void Rock_StopsTilesFallingThrough()
        {
            var s = Fixtures.Session(l => Fixtures.Rock(l, 0, 1, 3), Rows);
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            Assert.IsNull(s.Board.At(0, 1).Tile);
            Assert.IsFalse(ev.Any(e => e.Kind == EventKind.Moved && (e.A == new P(0, 1) || e.B == new P(0, 1))));
        }
    }
}
