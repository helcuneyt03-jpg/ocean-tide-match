using System;
using System.IO;
using Tide.Core;
using UnityEngine;

namespace Tide.View
{
    [Serializable]
    public sealed class TideSaveData
    {
        // Levels never end: 1050 are shipped files, every one after is generated from its number.
        // The stars list only grows as the player gets there, so the save stays small.
        public const int ShippedLevels = 1050;
        public const int MapAhead = 40;   // locked levels shown on the map past the current one
        public int coins = 250;
        public int[] stars = new int[ShippedLevels];
        public int hammerCount = 3;
        public int torpedoCount = 3;
        public int bombCount = 3;
        public int novaCount = 3;
        // new boosters: older saves have no such fields, so they start with these defaults
        public int shuffleCount = 2;
        public int movesBoostCount = 2;
        public int fishCount = 2;
        public int pearls = 0;              // premium currency: 3-star wins and purchases
        public bool starterBought = false;  // starter pack is one per player

        // Lives: one is lost when a failed level is retried or left; one comes back every LifeMinutes
        public const int MaxLives = 5;
        public const int LifeMinutes = 30;
        public const int LifeRefillPearls = 5;
        public int lives = MaxLives;
        public long lifeClockTicks = 0;     // UTC ticks when the running life countdown started; 0 = lives are full

        // Star chests: one for every StarsPerChest stars collected
        public const int StarsPerChest = 20;
        public const int StarChestCoins = 200;
        public int starChestsOpened = 0;
        public bool removeAds = false;

        // Permanent store upgrades (buyable with Coins OR included in VIP Bundle!)
        public bool doubleFever = false;
        public bool extraMovesStart = false;
        public bool vipCrown = false;

        // Daily Chest & Lucky Spin Wheel
        public int dailyStreak = 0;
        public string lastDailyDate = "";
        public string lastWheelDate = "";

        // Daily Missions (reset automatically each UTC day)
        public string missionDate = "";
        public int[] missionProgress = new int[3];
        public bool[] missionClaimed = new bool[3];

        public static readonly int[] MissionTargets = { 45, 2, 2 };
        public static readonly int[] MissionCoinRewards = { 120, 150, 100 };
        public static readonly SeaWeapon[] MissionWeaponRewards = { SeaWeapon.None, SeaWeapon.OceanTorpedo, SeaWeapon.PearlNova };

        public const int CostDoubleFever = 350;
        public const int CostExtraMoves = 500;
        public const int CostVipCrown = 400;

        public bool CanFreeSpin(DateTime utcNow) => !string.Equals(lastWheelDate, utcNow.ToString("yyyy-MM-dd"), StringComparison.Ordinal);
        public void MarkFreeSpinUsed(DateTime utcNow) => lastWheelDate = utcNow.ToString("yyyy-MM-dd");
        public int RankIndex => TotalStars >= 45 ? 4 : TotalStars >= 24 ? 3 : TotalStars >= 9 ? 2 : 1;

        public void EnsureMissionsFresh(DateTime utcNow)
        {
            string today = utcNow.ToString("yyyy-MM-dd");
            if (missionProgress == null || missionProgress.Length != 3) missionProgress = new int[3];
            if (missionClaimed == null || missionClaimed.Length != 3) missionClaimed = new bool[3];
            if (!string.Equals(missionDate, today, StringComparison.Ordinal))
            {
                missionDate = today;
                Array.Clear(missionProgress, 0, 3);
                Array.Clear(missionClaimed, 0, 3);
            }
        }

        public void AddMissionProgress(int clearedDelta, int winsDelta, int weaponsDelta)
        {
            EnsureMissionsFresh(DateTime.UtcNow);
            if (clearedDelta > 0) missionProgress[0] = Math.Min(MissionTargets[0], missionProgress[0] + clearedDelta);
            if (winsDelta > 0) missionProgress[1] = Math.Min(MissionTargets[1], missionProgress[1] + winsDelta);
            if (weaponsDelta > 0) missionProgress[2] = Math.Min(MissionTargets[2], missionProgress[2] + weaponsDelta);
        }

        public bool CanClaimMission(int idx)
        {
            EnsureMissionsFresh(DateTime.UtcNow);
            return idx >= 0 && idx < 3 && !missionClaimed[idx] && missionProgress[idx] >= MissionTargets[idx];
        }

        public bool HasUnclaimedMission
        {
            get
            {
                EnsureMissionsFresh(DateTime.UtcNow);
                for (int i = 0; i < 3; i++)
                    if (!missionClaimed[i] && missionProgress[i] >= MissionTargets[i]) return true;
                return false;
            }
        }

        public bool ClaimMission(int idx)
        {
            if (!CanClaimMission(idx)) return false;
            missionClaimed[idx] = true;
            coins += MissionCoinRewards[idx];
            if (MissionWeaponRewards[idx] != SeaWeapon.None)
                AddWeapon(MissionWeaponRewards[idx], 1);
            return true;
        }

        public int UnlockedLevel
        {
            get
            {
                for (int i = 0; i < stars.Length; i++)
                    if (stars[i] <= 0) return i + 1;
                return stars.Length + 1;
            }
        }

        /// <summary>How many level nodes the map shows: everything reached plus MapAhead locked ones.</summary>
        public int LevelsOnMap => Math.Max(ShippedLevels, UnlockedLevel + MapAhead);

        public int StarsFor(int id) => id >= 1 && id <= stars.Length ? stars[id - 1] : 0;

        public int TotalStars
        {
            get
            {
                int t = 0;
                for (int i = 0; i < stars.Length; i++) t += stars[i];
                return t;
            }
        }

        /// <summary>Adds the lives that came back since the countdown started. A clock moved backwards restarts the countdown.</summary>
        public void RefreshLives(DateTime utcNow)
        {
            if (lives >= MaxLives) { lives = MaxLives; lifeClockTicks = 0; return; }
            if (lives < 0) lives = 0;
            if (lifeClockTicks <= 0 || lifeClockTicks > utcNow.Ticks) { lifeClockTicks = utcNow.Ticks; return; }
            long step = TimeSpan.FromMinutes(LifeMinutes).Ticks;
            long back = (utcNow.Ticks - lifeClockTicks) / step;
            if (back <= 0) return;
            lives = (int)Math.Min(MaxLives, lives + back);
            lifeClockTicks = lives >= MaxLives ? 0 : lifeClockTicks + back * step;
        }

        /// <summary>Time until the next life comes back (zero when lives are full).</summary>
        public TimeSpan NextLifeIn(DateTime utcNow)
        {
            RefreshLives(utcNow);
            if (lives >= MaxLives) return TimeSpan.Zero;
            var left = TimeSpan.FromTicks(lifeClockTicks + TimeSpan.FromMinutes(LifeMinutes).Ticks - utcNow.Ticks);
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }

        public bool LoseLife(DateTime utcNow)
        {
            RefreshLives(utcNow);
            if (lives <= 0) return false;
            if (lives >= MaxLives) lifeClockTicks = utcNow.Ticks;
            lives--;
            return true;
        }

        public void AddLives(int n)
        {
            lives = Math.Min(MaxLives, lives + Math.Max(0, n));
            if (lives >= MaxLives) lifeClockTicks = 0;
        }

        public bool RefillLivesWithPearls()
        {
            if (lives >= MaxLives || pearls < LifeRefillPearls) return false;
            pearls -= LifeRefillPearls;
            AddLives(MaxLives);
            return true;
        }

        public int StarChestsReady => Math.Max(0, TotalStars / StarsPerChest - starChestsOpened);

        /// <summary>Opens one star chest: coins, a pearl and one tool (the tools take turns).</summary>
        public bool OpenStarChest(out SeaWeapon tool)
        {
            tool = SeaWeapon.None;
            if (StarChestsReady <= 0) return false;
            starChestsOpened++;
            coins += StarChestCoins;
            pearls += 1;
            tool = (SeaWeapon)(1 + (starChestsOpened - 1) % 7);
            AddWeapon(tool, 1);
            return true;
        }

        public int RecordWin(int id, int earnedStars)
        {
            if (id < 1) return 0;
            if (id > stars.Length) Array.Resize(ref stars, id + MapAhead);
            int prev = stars[id - 1];
            stars[id - 1] = Math.Max(prev, Math.Clamp(earnedStars, 1, 3));
            int gained = 30 + Math.Max(0, stars[id - 1] - prev) * 15;
            coins += gained;
            if (prev < 3 && stars[id - 1] == 3) pearls += 1;   // first 3-star clear of a level gives a pearl
            AddMissionProgress(0, 1, 0);
            return gained;
        }

        public int GetWeapon(SeaWeapon w) => w switch
        {
            SeaWeapon.CoralHammer => hammerCount,
            SeaWeapon.OceanTorpedo => torpedoCount,
            SeaWeapon.WhirlpoolBomb => bombCount,
            SeaWeapon.PearlNova => novaCount,
            SeaWeapon.TideShuffle => shuffleCount,
            SeaWeapon.ExtraMoves => movesBoostCount,
            SeaWeapon.FishHelper => fishCount,
            _ => 0,
        };

        public static int WeaponCost(SeaWeapon w) => w switch
        {
            SeaWeapon.CoralHammer => 60,
            SeaWeapon.OceanTorpedo => 90,
            SeaWeapon.WhirlpoolBomb => 85,
            SeaWeapon.PearlNova => 110,
            SeaWeapon.TideShuffle => 50,
            SeaWeapon.ExtraMoves => 120,
            SeaWeapon.FishHelper => 100,
            _ => 0,
        };

        public void AddWeapon(SeaWeapon w, int delta)
        {
            switch (w)
            {
                case SeaWeapon.CoralHammer: hammerCount = Math.Max(0, hammerCount + delta); break;
                case SeaWeapon.OceanTorpedo: torpedoCount = Math.Max(0, torpedoCount + delta); break;
                case SeaWeapon.WhirlpoolBomb: bombCount = Math.Max(0, bombCount + delta); break;
                case SeaWeapon.PearlNova: novaCount = Math.Max(0, novaCount + delta); break;
                case SeaWeapon.TideShuffle: shuffleCount = Math.Max(0, shuffleCount + delta); break;
                case SeaWeapon.ExtraMoves: movesBoostCount = Math.Max(0, movesBoostCount + delta); break;
                case SeaWeapon.FishHelper: fishCount = Math.Max(0, fishCount + delta); break;
            }
        }

        public bool TryUseWeapon(SeaWeapon w)
        {
            if (GetWeapon(w) <= 0) return false;
            AddWeapon(w, -1);
            AddMissionProgress(0, 0, 1);
            return true;
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || coins < amount) return false;
            coins -= amount;
            return true;
        }

        public bool CanClaimDaily(DateTime utcNow) => !string.Equals(lastDailyDate, utcNow.ToString("yyyy-MM-dd"), StringComparison.Ordinal);

        public bool ClaimDaily(DateTime utcNow, out int rewardCoins, out SeaWeapon rewardWeapon)
        {
            rewardCoins = 0; rewardWeapon = SeaWeapon.None;
            if (!CanClaimDaily(utcNow)) return false;
            lastDailyDate = utcNow.ToString("yyyy-MM-dd");
            dailyStreak = (dailyStreak % 7) + 1;
            rewardCoins = 60 + dailyStreak * 25;
            coins += rewardCoins;
            rewardWeapon = (SeaWeapon)(((dailyStreak - 1) % 4) + 1);
            AddWeapon(rewardWeapon, 1);
            return true;
        }

        public void Normalize()
        {
            if (stars == null) stars = new int[ShippedLevels];
            else if (stars.Length < ShippedLevels) Array.Resize(ref stars, ShippedLevels);   // old 30-level saves
            if (coins < 0) coins = 0;
            EnsureMissionsFresh(DateTime.UtcNow);
        }
    }

    public static class TideSave
    {
        static TideSaveData _data;
        static string _folderOverride;

        /// <summary>Tests point the save at a temporary folder; setting it forgets the loaded save.</summary>
        public static string FolderOverride { get => _folderOverride; set { _folderOverride = value; _data = null; } }

        static string Folder => _folderOverride ?? Application.persistentDataPath;
        static string SavePath => Path.Combine(Folder, "tide_save.json");

        public static TideSaveData Data
        {
            get
            {
                if (_data != null) return _data;
                try
                {
                    if (File.Exists(SavePath))
                        _data = JsonUtility.FromJson<TideSaveData>(File.ReadAllText(SavePath));
                }
                catch { _data = null; }
                _data ??= new TideSaveData();
                _data.Normalize();
                return _data;
            }
        }

        public static void Save()
        {
            if (_data == null) return;
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(_data, true)); }
            catch (Exception e) { Debug.LogWarning("[TideSave] " + e.Message); }
        }
    }

    public static class TideMonetization
    {
        public const string AndroidAppId = "ca-app-pub-2475856900887449~8695708540";
        public const string IosAppId = "ca-app-pub-2475856900887449~3350389231";
        public const string SkuCoins600 = "ocean_coins_600";
        public const string SkuCoins2200 = "ocean_coins_2200";
        public const string SkuRemoveAds = "remove_ads";
        public const string SkuOceanHero = "ocean_hero_pack";
        public const string SkuStarter = "ocean_starter_pack";
        public const string SkuPearls50 = "ocean_pearls_50";
        public const int PearlChestCost = 15;

        /// <summary>
        /// Real-money purchases. Release builds sell nothing until the TIDE_IAP define is on and the store bridge
        /// (Unity IAP + the Play Console product IDs) is added. The editor and development builds grant at once, for testing.
        /// </summary>
        public static bool IapAvailable =>
#if TIDE_IAP
            TideIapBridge.Ready;
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            true;
#else
            false;
#endif
        static int _winsSinceAd;

        public static void ShowRewarded(string placement, Action onRewarded)
        {
            Debug.Log($"[Monetization/Tide] Rewarded ad: {placement}");
            AdMobBridge.ShowRewarded(onRewarded);
        }

        public static void OnLevelCompleted(int levelId)
        {
            if (TideSave.Data.removeAds || levelId <= 3) return;
            _winsSinceAd++;
            if (_winsSinceAd >= 3)
            {
                _winsSinceAd = 0;
                AdMobBridge.ShowInterstitial();
            }
        }

        public static void PurchaseIap(string sku, Action onSuccess)
        {
            if (!IapAvailable) { Debug.Log($"[Monetization/Tide] store not available yet: {sku}"); return; }
#if TIDE_IAP
            TideIapBridge.Buy(sku, () => Grant(sku, onSuccess));
#else
            Grant(sku, onSuccess);
#endif
        }

        /// <summary>Restores one-time purchases (no ads, starter, VIP). Only the real store knows them.</summary>
        public static void Restore(Action onDone)
        {
#if TIDE_IAP
            TideIapBridge.Restore(sku => Grant(sku, null), onDone);
#else
            Debug.Log("[Monetization/Tide] restore: no store bridge in this build");
            onDone?.Invoke();
#endif
        }

        /// <summary>Gives what a product contains. Called after the store confirms the payment.</summary>
        public static void Grant(string sku, Action onSuccess)
        {
            var d = TideSave.Data;
            if (sku == SkuStarter)
            {
                if (d.starterBought) { onSuccess?.Invoke(); return; }
                d.starterBought = true;
                d.coins += 1000;
                d.pearls += 10;
                for (int w = 1; w <= 7; w++) d.AddWeapon((SeaWeapon)w, 2);
            }
            else if (sku == SkuPearls50)
            {
                d.pearls += 50;
            }
            else if (sku == SkuCoins600)
            {
                d.coins += 600;
            }
            else if (sku == SkuCoins2200)
            {
                d.coins += 2200;
                d.AddWeapon(SeaWeapon.CoralHammer, 2);
                d.AddWeapon(SeaWeapon.OceanTorpedo, 2);
                d.AddWeapon(SeaWeapon.WhirlpoolBomb, 2);
                d.AddWeapon(SeaWeapon.PearlNova, 2);
            }
            else if (sku == SkuRemoveAds)
            {
                d.removeAds = true;
            }
            else if (sku == SkuOceanHero)
            {
                d.coins += 5000;
                d.removeAds = true;
                d.doubleFever = true;
                d.extraMovesStart = true;
                d.vipCrown = true;
                d.AddWeapon(SeaWeapon.CoralHammer, 5);
                d.AddWeapon(SeaWeapon.OceanTorpedo, 5);
                d.AddWeapon(SeaWeapon.WhirlpoolBomb, 5);
                d.AddWeapon(SeaWeapon.PearlNova, 5);
            }
            TideSave.Save();
            onSuccess?.Invoke();
        }
    }
}
