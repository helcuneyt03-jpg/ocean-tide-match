using System.Linq;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    public class TreasureTests
    {
        static readonly string[] Rows =
        {
            "......",
            "......",
            "......",
            "......",
            "..4...",
            "445...",
        };

        static void Buried(LevelDef l, string kind, int x, int y, int w, int h)
        {
            l.Goal = "treasure";
            l.Treasures.Add(new LevelDef.TreasureDef { Kind = kind, X = x, Y = y, W = w, H = h });
            for (int i = x; i < x + w; i++)
                for (int j = y; j < y + h; j++)
                    Fixtures.Rock(l, i, j, 1);
        }

        [Test]
        public void PotUnderBrokenRock_IsFound_AndWinsTheLevel()
        {
            var s = Fixtures.Session(l => Buried(l, "pot", 3, 0, 1, 1), Rows);
            Assert.AreEqual(0, s.GoalValue);
            Assert.AreEqual(1, s.GoalTarget);

            var ev = s.TrySwap(new P(2, 1), new P(2, 0));

            var found = ev.Single(e => e.Kind == EventKind.Revealed);
            Assert.AreEqual(1, found.Value);
            Assert.AreEqual(new P(3, 0), found.A);
            Assert.AreEqual(SessionState.Won, s.State);
        }

        [Test]
        public void Chest_StaysHidden_UntilEveryCellIsFree()
        {
            var s = Fixtures.Session(l => Buried(l, "chest", 3, 0, 2, 1), Rows);

            var ev = s.TrySwap(new P(2, 1), new P(2, 0));

            Assert.AreEqual(0, s.Board.At(3, 0).Block);
            Assert.AreEqual(1, s.Board.At(4, 0).Block);
            Assert.IsFalse(ev.Where(e => e.Step == 1).Any(e => e.Kind == EventKind.Revealed));
        }

        [Test]
        public void TreasureWithoutRock_FailsValidation()
        {
            var l = new LevelDef { Id = 1, W = 5, H = 5, Moves = 10, Goal = "treasure" };
            l.Treasures.Add(new LevelDef.TreasureDef { Kind = "pot", X = 1, Y = 1 });

            var errors = l.Validate();

            Assert.IsTrue(errors.Any(e => e.Contains("needs coral rock")));
        }

        [Test]
        public void OverlappingTreasures_FailValidation()
        {
            var l = new LevelDef { Id = 1, W = 5, H = 5, Moves = 10, Goal = "treasure" };
            Buried(l, "chest", 1, 1, 2, 1);
            Buried(l, "pot", 2, 1, 1, 1);

            var errors = l.Validate();

            Assert.IsTrue(errors.Any(e => e.Contains("overlap")));
        }
    }
}
