using System.Diagnostics;
using NUnit.Framework;
using Tide.Core;

namespace Tide.Tests
{
    /// <summary>Levels after the 1050 shipped files are built from their number at play time.</summary>
    public class EndlessLevelTests
    {
        [Test]
        public void LevelsPastTheFiles_BuildQuickly_AndAreValid()
        {
            foreach (int id in new[] { 1051, 1052, 1100, 2500, 9999 })
            {
                var sw = Stopwatch.StartNew();
                var r = LevelGenerator.Generate(id, 8);
                sw.Stop();
                TestContext.Out.WriteLine($"level {id}: {sw.ElapsedMilliseconds} ms, attempts {r?.Attempts}, bot win {r?.WinRate:P0}, goal {r?.Level.Goal}, moves {r?.Level.Moves}");
                Assert.IsNotNull(r, "level " + id);
                Assert.IsEmpty(r.Level.Validate(), "level " + id);
            }
        }

        [Test]
        public void SameNumber_GivesTheSameLevel()
        {
            var a = Tide.View.LevelLoader.Load(1234);
            var b = LevelGenerator.Generate(1234, 8).Level;
            Assert.AreEqual(1234, a.Id);
            Assert.AreEqual(b.Goal, a.Goal);
            Assert.AreEqual(b.Moves, a.Moves);
            Assert.AreEqual(b.Colors, a.Colors);
        }

        [Test]
        public void ShippedLevels_StillComeFromTheirFiles_AndTheCapIsFar()
        {
            Assert.AreEqual(1050, Tide.View.LevelLoader.Load(1050).Id);
            Assert.IsTrue(Tide.View.LevelLoader.Exists(1051));
            Assert.IsTrue(Tide.View.LevelLoader.Exists(1_000_000), "no last level");
            Assert.IsFalse(Tide.View.LevelLoader.Exists(0));
        }

        [Test]
        public void Save_GrowsPastTheShippedLevels_AndTheMapStaysAhead()
        {
            var d = new Tide.View.TideSaveData();
            for (int id = 1; id <= Tide.View.TideSaveData.ShippedLevels; id++) d.RecordWin(id, 1);
            Assert.AreEqual(Tide.View.TideSaveData.ShippedLevels + 1, d.UnlockedLevel);
            d.RecordWin(1051, 3);
            d.RecordWin(1052, 2);
            Assert.AreEqual(1053, d.UnlockedLevel);
            Assert.AreEqual(3, d.StarsFor(1051));
            Assert.AreEqual(1053 + Tide.View.TideSaveData.MapAhead, d.LevelsOnMap);
            d.Normalize();
            Assert.AreEqual(2, d.StarsFor(1052), "Normalize keeps stars past the shipped levels");
        }

        [Test]
        public void Regions_ComeRoundAgain_AfterTheSeventh()
        {
            Assert.AreEqual(7, LevelGenerator.RegionOf(1050));
            Assert.AreEqual(1, LevelGenerator.RegionOf(1051));
            Assert.AreEqual(2, LevelGenerator.RegionOf(1201));
            Assert.AreEqual(1, LevelGenerator.RegionOf(1));
        }
    }
}
