using NUnit.Framework;
using Tide.Core;
using Tide.View;
using UnityEngine;

namespace Tide.Tests
{
    public class SwipeMathTests
    {
        [Test]
        public void ShortDrag_IsNotASwipe() => Assert.IsNull(SwipeMath.Direction(new Vector2(0.2f, -0.3f)));

        [TestCase(0.5f, 0.1f, 1, 0)]
        [TestCase(-0.5f, 0.2f, -1, 0)]
        [TestCase(0.1f, 0.6f, 0, 1)]
        [TestCase(-0.2f, -0.9f, 0, -1)]
        public void LongerAxisWins(float dx, float dy, int x, int y) =>
            Assert.AreEqual(new P(x, y), SwipeMath.Direction(new Vector2(dx, dy)).Value);

        [Test]
        public void CellAt_MapsBoardCornersAndCentre()
        {
            Assert.AreEqual(new P(0, 0), SwipeMath.CellAt(new Vector2(-3.5f, -4f), 8, 9));
            Assert.AreEqual(new P(7, 8), SwipeMath.CellAt(new Vector2(3.5f, 4f), 8, 9));
            Assert.AreEqual(new P(4, 4), SwipeMath.CellAt(new Vector2(0.4f, 0.1f), 8, 9));
        }
    }
}
