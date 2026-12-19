using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace Tide.View
{
    /// <summary>Live Google Mobile Ads (AdMob) runtime bridge for Ocean Tide Match.</summary>
    public static class AdMobBridge
    {
        private static bool _initialized;
        private static BannerView _banner;
        private static InterstitialAd _interstitial;
        private static RewardedAd _rewarded;
        private static bool _hideBanner;

        private static string BannerId =>
#if UNITY_IOS
            "ca-app-pub-2475856900887449/6140204104";
#else
            "ca-app-pub-2475856900887449/4607630589";
#endif

        private static string InterstitialId =>
#if UNITY_IOS
            "ca-app-pub-2475856900887449/4827122432";
#else
            "ca-app-pub-2475856900887449/3127027955";
#endif

        private static string RewardedId =>
#if UNITY_IOS
            "ca-app-pub-2475856900887449/9835906533";
#else
            "ca-app-pub-2475856900887449/4767412686";
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInit() => Initialize(TideSave.Data.removeAds);

        public static void Initialize(bool removeAdsOwned)
        {
            _hideBanner = removeAdsOwned;
            if (_initialized) return;
            _initialized = true;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ =>
            {
                Debug.Log("[AdMob/OceanTideMatch] Initialized.");
                if (!_hideBanner) LoadBanner();
                LoadInterstitial();
                LoadRewarded();
            });
#endif
        }

        public static void SetRemoveAds(bool owned)
        {
            _hideBanner = owned;
            if (owned && _banner != null) { _banner.Destroy(); _banner = null; }
        }

        private static void LoadBanner()
        {
            if (_hideBanner) return;
            _banner?.Destroy();
            _banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
            _banner.LoadAd(new AdRequest());
        }

        private static void LoadInterstitial()
        {
            if (_hideBanner) return;
            _interstitial?.Destroy();
            _interstitial = null;
            InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, err) =>
            {
                if (err != null || ad == null) { Debug.LogWarning($"[AdMob] Interstitial load failed: {err}"); return; }
                _interstitial = ad;
                _interstitial.OnAdFullScreenContentClosed += LoadInterstitial;
            });
        }

        private static void LoadRewarded()
        {
            _rewarded?.Destroy();
            _rewarded = null;
            RewardedAd.Load(RewardedId, new AdRequest(), (ad, err) =>
            {
                if (err != null || ad == null) { Debug.LogWarning($"[AdMob] Rewarded load failed: {err}"); return; }
                _rewarded = ad;
                _rewarded.OnAdFullScreenContentClosed += LoadRewarded;
            });
        }

        public static void ShowInterstitial()
        {
            if (_hideBanner) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (_interstitial != null && _interstitial.CanShowAd()) _interstitial.Show();
            else LoadInterstitial();
#endif
        }

        public static void ShowRewarded(Action onRewarded)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (_rewarded != null && _rewarded.CanShowAd())
                _rewarded.Show(_ => onRewarded?.Invoke());
            else
                LoadRewarded();
#else
            onRewarded?.Invoke();
#endif
        }
    }
}
