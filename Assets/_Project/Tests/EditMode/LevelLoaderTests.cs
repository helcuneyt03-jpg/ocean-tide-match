using NUnit.Framework;
using Tide.Core;
using Tide.View;

namespace Tide.Tests
{
    public class LevelLoaderTests
    {
        [Test]
        public void Level1_LoadsAndValidates()
        {
            // Arrange + Act
            var level = LevelLoader.Load(1);

            // Assert
            CollectionAssert.IsEmpty(level.Validate());
            Assert.AreEqual(3, level.Cells.Count);
            Assert.IsFalse(level.Playable(0, level.H - 1), "top-left corner is a hole (mask row 0 is the top)");
            Assert.IsTrue(level.Playable(0, 0));
        }

        [Test]
        public void Level1_IsWinnableByTheGreedyBot()
        {
            // Arrange
            int wins = 0;

            // Act: same layout, 20 different seeds, the bot plays the first move it finds.
            for (int seed = 1; seed <= 20; seed++)
            {
                var level = LevelLoader.Load(1);
                level.Seed = seed;
                var s = new GameSession(level);
                Fixtures.AutoPlay(s, level.Moves);
                if (s.State == SessionState.Won) wins++;
            }

            // Assert: a real player beats a first-move bot, so the bot winning sometimes means the level is fair.
            Assert.Greater(wins, 0);
        }

        [Test]
        public void Level2_LoadsTreasuresUnderRock()
        {
            var level = LevelLoader.Load(2);

            CollectionAssert.IsEmpty(level.Validate());
            Assert.AreEqual(3, level.Treasures.Count);
            Assert.AreEqual(2, level.Treasures[2].W);
            Assert.AreEqual(3, level.BlockAt(0, 6));
        }

        [Test]
        public void Level2_IsWinnableByTheGreedyBot()
        {
            int wins = 0;

            for (int seed = 1; seed <= 20; seed++)
            {
                var level = LevelLoader.Load(2);
                level.Seed = seed;
                var s = new GameSession(level);
                Fixtures.AutoPlay(s, level.Moves);
                if (s.State == SessionState.Won) wins++;
            }

            TestContext.WriteLine("level 2 greedy wins: " + wins + "/20");
            Assert.GreaterOrEqual(wins, 4, "a first-move bot should still win level 2 sometimes");
        }

        [Test]
        public void MissingLiquidBlock_ParsesAsNoTide()
        {
            var l = LevelLoader.Parse("{\"id\":9,\"w\":5,\"h\":5,\"moves\":5,\"goal\":\"score\",\"stars\":[1,2,3]}");
            Assert.IsNull(l.Liquid);
            Assert.IsNull(l.Mask);
            CollectionAssert.IsEmpty(l.Validate());
        }
    }
}
