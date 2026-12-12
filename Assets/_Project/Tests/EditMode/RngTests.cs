using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class RngTests
    {
        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new Rng(42); var b = new Rng(42);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.Next(1000), b.Next(1000));
        }

        [Test]
        public void Next_StaysInRange()
        {
            var r = new Rng(0);
            for (int i = 0; i < 1000; i++) { int v = r.Next(6); Assert.That(v, Is.InRange(0, 5)); }
        }
    }
}
