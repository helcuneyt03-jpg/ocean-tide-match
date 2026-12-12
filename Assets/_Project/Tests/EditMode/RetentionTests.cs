using System;
using NUnit.Framework;
using Tide.Core;
using Tide.View;

namespace Tide.Tests
{
    /// <summary>Lives (lose, come back over time, refill) and star chests, on a save that never touches disk.</summary>
    public class RetentionTests
    {
        static readonly DateTime T0 = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

        [Test]
        public void NewSave_HasFullLives()
        {
            var d = new TideSaveData();
            d.RefreshLives(T0);
            Assert.AreEqual(TideSaveData.MaxLives, d.lives);
            Assert.AreEqual(TimeSpan.Zero, d.NextLifeIn(T0));
        }

        [Test]
        public void LostLife_ComesBackAfterLifeMinutes()
        {
            var d = new TideSaveData();
            Assert.IsTrue(d.LoseLife(T0));
            Assert.IsTrue(d.LoseLife(T0.AddMinutes(1)));
            Assert.AreEqual(3, d.lives);
            d.RefreshLives(T0.AddMinutes(TideSaveData.LifeMinutes - 1));
            Assert.AreEqual(3, d.lives, "not back yet");
            d.RefreshLives(T0.AddMinutes(TideSaveData.LifeMinutes));
            Assert.AreEqual(4, d.lives, "first life back after one countdown");
            d.RefreshLives(T0.AddHours(10));
            Assert.AreEqual(TideSaveData.MaxLives, d.lives, "never above the maximum");
        }

        [Test]
        public void ZeroLives_CannotLoseMore()
        {
            var d = new TideSaveData();
            for (int i = 0; i < TideSaveData.MaxLives; i++) Assert.IsTrue(d.LoseLife(T0));
            Assert.IsFalse(d.LoseLife(T0));
            Assert.AreEqual(0, d.lives);
            Assert.Greater(d.NextLifeIn(T0).TotalMinutes, 0);
        }

        [Test]
        public void ClockMovedBack_DoesNotGiveLives()
        {
            var d = new TideSaveData();
            d.LoseLife(T0);
            d.RefreshLives(T0.AddDays(-3));
            Assert.AreEqual(TideSaveData.MaxLives - 1, d.lives);
        }

        [Test]
        public void PearlRefill_FillsLives_AndCostsPearls()
        {
            var d = new TideSaveData();
            d.LoseLife(T0); d.LoseLife(T0);
            Assert.IsFalse(d.RefillLivesWithPearls(), "no pearls yet");
            d.pearls = TideSaveData.LifeRefillPearls + 1;
            Assert.IsTrue(d.RefillLivesWithPearls());
            Assert.AreEqual(TideSaveData.MaxLives, d.lives);
            Assert.AreEqual(1, d.pearls);
        }

        [Test]
        public void StarChest_OpensOncePerTwentyStars()
        {
            var d = new TideSaveData();
            for (int id = 1; id <= 6; id++) d.RecordWin(id, 3);   // 18 stars
            Assert.AreEqual(0, d.StarChestsReady);
            d.RecordWin(7, 3);                                    // 21 stars
            Assert.AreEqual(1, d.StarChestsReady);
            int coins = d.coins, pearls = d.pearls;
            Assert.IsTrue(d.OpenStarChest(out var tool));
            Assert.AreNotEqual(SeaWeapon.None, tool);
            Assert.AreEqual(coins + TideSaveData.StarChestCoins, d.coins);
            Assert.AreEqual(pearls + 1, d.pearls);
            Assert.IsFalse(d.OpenStarChest(out _), "only one chest for 21 stars");
        }
    }
}
