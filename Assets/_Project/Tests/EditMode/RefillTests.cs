using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class RefillTests
    {
        [Test]
        public void FillsEveryEmptyCell_FromTheSourceEnd()
        {
            var b = Fixtures.Make("_", "_", "1", "2", "_");   // surface 2: bottom cell is water, empty -> spawns from below
            var ev = new List<BoardEvent>();
            var f = GravityField.ForTide(1, 5, 2);
            Refill.Apply(b, f, new Rng(3), ev, 1);
            Assert.IsTrue(Fixtures.Dump(b).All(r => r != "_"));
            var bottom = ev.Single(e => e.B == new P(0, 0));
            Assert.AreEqual(Dir.Up, bottom.Dir);
            Assert.AreEqual(1, bottom.Steps);
            var top = ev.Where(e => e.B.Y >= 3).ToList();
            Assert.AreEqual(2, top.Count);
            Assert.IsTrue(top.All(e => e.Dir == Dir.Down && e.Steps == 2));
        }

        [Test]
        public void NeverSpawnsAReadyLine()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var b = new Board(8, 8, 3);
                Refill.Apply(b, GravityField.ForTide(8, 8, 3), new Rng(seed), new List<BoardEvent>(), 1);
                Assert.AreEqual(0, MatchFinder.Find(b).Count, "seed " + seed);
            }
        }
    }
}
