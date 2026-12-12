using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class SpecialsTests
    {
        static List<BoardEvent> Step1(List<BoardEvent> ev, EventKind k) => ev.Where(e => e.Step == 1 && e.Kind == k).ToList();

        [Test]
        public void Three_MakesNothing()
        {
            var g = Specials.Groups(Fixtures.Make("0123", "4440")).Single();
            Assert.AreEqual(Special.None, g.Make);
        }

        [Test]
        public void FourInARow_MakesALine_AlongTheRow()
        {
            var g = Specials.Groups(Fixtures.Make("01230", "44441")).Single();
            Assert.AreEqual(Special.LineH, g.Make);
            var v = Specials.Groups(Fixtures.Make("40", "41", "42", "43")).Single();
            Assert.AreEqual(Special.LineV, v.Make);
        }

        [Test]
        public void LShape_MakesABomb_AtTheCorner()
        {
            var g = Specials.Groups(Fixtures.Make(
                "4012",
                "4123",
                "4440")).Single();
            Assert.AreEqual(Special.Bomb, g.Make);
            Assert.AreEqual(new P(0, 0), g.At);
            Assert.AreEqual(5, g.Cells.Count);
        }

        [Test]
        public void FiveInARow_MakesAColourBomb()
        {
            var g = Specials.Groups(Fixtures.Make("012301", "444441")).Single();
            Assert.AreEqual(Special.ColorBomb, g.Make);
        }

        [Test]
        public void SwapIntoFour_LeavesTheLineOnTheSwappedCell()
        {
            // bottom row 4 4 5 4, a 4 above the 5: swap it down.
            var s = Fixtures.Session(
                "......",
                "......",
                "......",
                "......",
                "..4...",
                "445400");
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            var made = Step1(ev, EventKind.SpecialMade).Single();
            Assert.AreEqual(new P(2, 0), made.A);
            Assert.AreEqual((int)Special.LineH, made.Value);
            Assert.AreEqual(3, Step1(ev, EventKind.Cleared).Count);
        }

        [Test]
        public void LineInAMatch_ClearsItsWholeRow()
        {
            var s = Fixtures.Session(
                "......",
                "......",
                "......",
                "......",
                "..4...",
                "445...");
            Fixtures.SetSpecial(s, 0, 0, Special.LineH);
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            Assert.AreEqual(1, Step1(ev, EventKind.SpecialFired).Count);
            var row = Step1(ev, EventKind.Cleared).Select(e => e.A).Where(p => p.Y == 0).ToList();
            Assert.AreEqual(6, row.Count);
        }

        [Test]
        public void Orb_SwappedWithATile_ClearsThatColour()
        {
            var s = Fixtures.Session(
                "5.....",
                "......",
                "...5..",
                "......",
                ".5....",
                "45....");
            Fixtures.SetSpecial(s, 0, 0, Special.ColorBomb);
            int fives = s.Board.All().Count(p => s.Board.TileAt(p).Color == 5);
            var ev = s.TrySwap(new P(0, 0), new P(1, 0));
            Assert.AreEqual(EventKind.Swapped, ev[0].Kind);
            Assert.AreEqual(fives + 1, Step1(ev, EventKind.Cleared).Count);
            Assert.AreEqual(29, s.MovesLeft);
        }

        [Test]
        public void TwoLines_ClearARowAndAColumn()
        {
            var s = Fixtures.Session(
                "......",
                "......",
                "......",
                "......",
                "......",
                "......");
            Fixtures.SetSpecial(s, 2, 2, Special.LineH);
            Fixtures.SetSpecial(s, 3, 2, Special.LineV);
            var ev = s.TrySwap(new P(2, 2), new P(3, 2));
            Assert.AreEqual(1, Step1(ev, EventKind.ComboFired).Count);
            var cleared = Step1(ev, EventKind.Cleared).Select(e => e.A).ToList();
            Assert.AreEqual(6 + 6 - 1, cleared.Count);
            Assert.IsTrue(cleared.All(p => p.Y == 2 || p.X == 3));
        }

        [Test]
        public void TwoBombs_ClearAFiveByFive()
        {
            var s = Fixtures.Session(
                "......",
                "......",
                "......",
                "......",
                "......",
                "......");
            Fixtures.SetSpecial(s, 2, 2, Special.Bomb);
            Fixtures.SetSpecial(s, 2, 3, Special.Bomb);
            var ev = s.TrySwap(new P(2, 2), new P(2, 3));
            Assert.AreEqual(25, Step1(ev, EventKind.Cleared).Count);
        }

        [Test]
        public void Blasts_Chain_IntoOtherSpecials()
        {
            var s = Fixtures.Session(
                "......",
                "......",
                "......",
                "......",
                "..4...",
                "445...");
            Fixtures.SetSpecial(s, 0, 0, Special.LineH);
            Fixtures.SetSpecial(s, 5, 0, Special.LineV);
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            Assert.AreEqual(2, Step1(ev, EventKind.SpecialFired).Count);
            Assert.AreEqual(6 + 6 - 1, Step1(ev, EventKind.Cleared).Count);
        }

        [Test]
        public void Blast_OpensAClamInItsPath()
        {
            var s = Fixtures.Session(
                "......",
                "......",
                "......",
                "......",
                "..4...",
                "445...");
            s.Board.At(5, 0).Tile = null;
            s.Board.At(5, 0).Fixture = Fixture.Clam;
            Fixtures.SetSpecial(s, 0, 0, Special.LineH);
            var ev = s.TrySwap(new P(2, 1), new P(2, 0));
            Assert.AreEqual(new P(5, 0), Step1(ev, EventKind.ClamOpened).Single().A);
        }

        [Test]
        public void TwoSpecials_NextToEachOther_CountAsAMove()
        {
            var s = Fixtures.Session(
                "....",
                "....",
                "....");
            Assert.IsNull(MoveFinder.FindMove(s.Board));
            Fixtures.SetSpecial(s, 0, 0, Special.Bomb);
            Fixtures.SetSpecial(s, 1, 0, Special.LineV);
            Assert.IsNotNull(MoveFinder.FindMove(s.Board));
        }
    }
}
