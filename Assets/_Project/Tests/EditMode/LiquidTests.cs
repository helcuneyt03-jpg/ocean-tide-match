using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class LiquidTests
    {
        [Test]
        public void Rise_IsQueued_UntilApplied()
        {
            var l = new LiquidLevel(1, 2, 8);
            l.QueueRise(); l.QueueRise();
            Assert.AreEqual(1, l.Surface);
            Assert.IsTrue(l.Apply(out int from, out int to));
            Assert.AreEqual((1, 5), (from, to));
            Assert.AreEqual(0, l.Pending);
        }

        [Test]
        public void Rise_StopsAtTopOfBoard()
        {
            var l = new LiquidLevel(6, 3, 8);
            l.QueueRise();
            l.Apply(out _, out int to);
            Assert.AreEqual(8, to);
            Assert.IsFalse(l.Apply(out _, out _));
        }

        [Test]
        public void Field_UpUnderSurface_DownAbove()
        {
            var f = GravityField.ForTide(3, 5, 2);
            Assert.AreEqual(Dir.Up, f[new P(0, 0)]);
            Assert.AreEqual(Dir.Up, f[new P(2, 1)]);
            Assert.AreEqual(Dir.Down, f[new P(1, 2)]);
            Assert.AreEqual(Dir.Down, f[new P(0, 4)]);
        }
    }
}
