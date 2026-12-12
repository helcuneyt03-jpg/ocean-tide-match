using NUnit.Framework;
using Tide.Core;
using Tide.View;

namespace Tide.Tests
{
    public class SeaWeaponTests
    {
        [Test]
        public void All30OceanLevels_LoadAndValidateCleanly()
        {
            for (int id = 1; id <= 30; id++)
            {
                var def = LevelLoader.Load(id);
                var errs = def.Validate();
                Assert.IsEmpty(errs, $"Level {id} invalid: {string.Join("; ", errs)}");
                var s = new GameSession(def);
                Assert.AreEqual(SessionState.Playing, s.State);
            }
        }

        [Test]
        public void FourSeaWeapons_WorkDeterministically()
        {
            var s = new GameSession(LevelLoader.Load(2));
            var eHammer = s.UseSeaWeapon(SeaWeapon.CoralHammer, new P(0, 2)); // hits coral block1
            Assert.IsNotEmpty(eHammer);

            var eTorp = s.UseSeaWeapon(SeaWeapon.OceanTorpedo, new P(3, 4));
            Assert.IsNotEmpty(eTorp);

            var eBomb = s.UseSeaWeapon(SeaWeapon.WhirlpoolBomb, new P(4, 4));
            Assert.IsNotEmpty(eBomb);

            var s1 = new GameSession(LevelLoader.Load(1));
            var eNova = s1.UseSeaWeapon(SeaWeapon.PearlNova, new P(3, 4));
            Assert.IsNotEmpty(eNova);
        }

        [Test]
        public void ExtraMoves_AddsFiveMoves_WithoutEvents()
        {
            var s = new GameSession(LevelLoader.Load(1));
            int before = s.MovesLeft;
            var ev = s.UseInstant(SeaWeapon.ExtraMoves, out bool used);
            Assert.IsTrue(used);
            Assert.IsEmpty(ev);
            Assert.AreEqual(before + GameSession.BoosterMoves, s.MovesLeft);
        }

        [Test]
        public void TideShuffle_MovesTiles_AndLeavesALegalMove()
        {
            var s = new GameSession(LevelLoader.Load(1));
            var ev = s.UseInstant(SeaWeapon.TideShuffle, out bool used);
            Assert.IsTrue(used);
            Assert.IsTrue(ev.Exists(e => e.Kind == EventKind.Shuffled));
            Assert.IsNotNull(MoveFinder.FindMove(s.Board));
        }

        [Test]
        public void FishHelper_HitsRocksFirst()
        {
            var s = new GameSession(LevelLoader.Load(2));   // level 2 has coral rocks
            int rocksBefore = 0;
            foreach (var p in s.Board.All()) if (s.Board[p].Block > 0) rocksBefore += s.Board[p].Block;
            var ev = s.UseInstant(SeaWeapon.FishHelper, out bool used);
            Assert.IsTrue(used);
            Assert.IsTrue(ev.Exists(e => e.Kind == EventKind.BlockHit));
            int rocksAfter = 0;
            foreach (var p in s.Board.All()) if (s.Board[p].Block > 0) rocksAfter += s.Board[p].Block;
            Assert.Less(rocksAfter, rocksBefore);
        }

        [Test]
        public void InstantBoosters_AreNotAimed()
        {
            var s = new GameSession(LevelLoader.Load(1));
            Assert.IsEmpty(s.UseSeaWeapon(SeaWeapon.FishHelper, new P(3, 4)));
            Assert.IsTrue(GameSession.IsInstant(SeaWeapon.TideShuffle));
            Assert.IsFalse(GameSession.IsInstant(SeaWeapon.CoralHammer));
        }
    }
}
