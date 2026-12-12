using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class MatchFinderTests
    {
        [Test]
        public void FindsRowsAndColumns_NotPairs()
        {
            var b = Fixtures.Make(
                "1112",
                "3442",
                "3552",
                "3001");
            var hit = MatchFinder.Find(b);
            Assert.AreEqual(9, hit.Count);
            Assert.IsFalse(hit.Contains(new P(1, 1)));
        }

        [Test]
        public void ClamsAndHoles_BreakALine()
        {
            Assert.AreEqual(0, MatchFinder.Find(Fixtures.Make("11C1")).Count);
            Assert.AreEqual(0, MatchFinder.Find(Fixtures.Make("1.11")).Count);
        }

        [Test]
        public void FindMove_SeesASwapThatMatches()
        {
            var b = Fixtures.Make("1213", "4155");
            Assert.IsNotNull(MoveFinder.FindMove(b));
            Assert.IsNull(MoveFinder.FindMove(Fixtures.Make("1234", "4512")));
        }

        [Test]
        public void Shuffle_LeavesAMoveAndNoMatch()
        {
            var b = Fixtures.Make("1234", "2341", "3412", "4123");
            Assert.IsNull(MoveFinder.FindMove(b));
            Assert.IsTrue(Shuffler.Shuffle(b, new Rng(5), new List<BoardEvent>(), 1));
            Assert.IsNotNull(MoveFinder.FindMove(b));
            Assert.AreEqual(0, MatchFinder.Find(b).Count);
        }
    }
}
