using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class GravityTests
    {
        static string[] Run(int surface, params string[] rows)
        {
            var b = Fixtures.Make(rows);
            Gravity.Apply(b, GravityField.ForTide(b.W, b.H, surface), new List<BoardEvent>(), 1);
            return Fixtures.Dump(b);
        }

        [Test]
        public void NoTide_TilesFallDown()
        {
            CollectionAssert.AreEqual(new[] { "_", "_", "1", "2" }, Run(0, "1", "_", "2", "_"));
        }

        [Test]
        public void UnderTide_TilesFloatUp_ToTheSurface()
        {
            // surface 3: rows y0..y2 are water. Tile at y0 floats to y2.
            CollectionAssert.AreEqual(new[] { "_", "4", "_", "_" }, Run(3, "_", "_", "_", "4"));
        }

        [Test]
        public void BothRegions_MeetAtTheSurfaceLine()
        {
            // surface 2 on a 6-high column: y0,y1 water. Top tile falls to y2, bottom tile floats to y1.
            CollectionAssert.AreEqual(new[] { "_", "_", "_", "1", "2", "_" }, Run(2, "1", "_", "_", "_", "_", "2"));
        }

        [Test]
        public void Hole_SplitsTheColumn()
        {
            CollectionAssert.AreEqual(new[] { "_", "3", ".", "_", "5" }, Run(0, "3", "_", ".", "5", "_"));
        }

        [Test]
        public void Clam_IsAFloor_TilesRestOnIt()
        {
            CollectionAssert.AreEqual(new[] { "_", "2", "C", "_" }, Run(0, "2", "_", "C", "_"));
        }

        [Test]
        public void Moved_Events_FromStartToEnd()
        {
            var b = Fixtures.Make("1", "_", "_");
            var ev = new List<BoardEvent>();
            Gravity.Apply(b, GravityField.ForTide(1, 3, 0), ev, 1);
            Assert.AreEqual(1, ev.Count);
            Assert.AreEqual(new P(0, 2), ev[0].A);
            Assert.AreEqual(new P(0, 0), ev[0].B);
        }
    }
}
