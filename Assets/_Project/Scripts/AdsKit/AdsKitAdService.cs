using System;
using CaseDoku.Core;
using NineDTech.AdsKit.Ads;
using NineDTech.AdsKit.Analytics;
using UnityEngine;
// AdsKit has its own AdsService and AdPlacement; ours are the CaseDoku.Core ones. Its facade class is also "Ads".
using AdsKitFacade = NineDTech.AdsKit.Ads.Ads;
using AdResult = CaseDoku.Core.AdResult;

namespace CaseDoku.AdsKit
{
    // Registers AdsKit as the ad provider when this assembly is built (only with com.ninedtech.adskit installed).
    internal static class AdsKitBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register() => AdRegistry.Register(AdsKitAdService.Create);
    }

    // IAdService on top of AdsKit (AppLovin MAX / AdMob mediation, UMP consent, predictive loading,
    // retries, watchdogs, revenue analytics). CaseDoku's AdsService keeps the game rules (daily limits, rewards,
    // the Submit count); AdsKit's own gates in ads_config should stay open (see Architecture doc, step 11b).
    // Placement ids are CaseDoku's AdPlacement names: each needs its AdsKit placement (rewarded assets, the
    // after_submit interstitial in ads_config).
    internal sealed class AdsKitAdService : IAdService
    {
        // Resources/AdsKit/AdsSettings (required) and Resources/AdsKit/AnalyticsSettings (optional).
        private const string SettingsPath = "AdsKit/AdsSettings";
        private const string AnalyticsPath = "AdsKit/AnalyticsSettings";

        public static IAdService Create(AdSettings settings)
        {
            var ads = Resources.Load<AdsSettings>(SettingsPath);
            if (ads == null)
            {
                Debug.LogWarning("[CaseDoku] AdsKit is installed but Resources/" + SettingsPath + " is missing: using test ads.");
                return null;
            }
            var analytics = Resources.Load<AnalyticsSettings>(AnalyticsPath);
            if (analytics != null) AnalyticsBootstrap.Initialize(analytics);
            AdsKitFacade.Initialize(ads, new Hooks(settings));
            AdsKitFacade.SetContext(AdsIds.ContextHome);
            return new AdsKitAdService();
        }

        // AdsKit loads a missing rewarded ad behind a short wait, so "ready" only means it was started.
        public bool RewardedReady => AdsKitFacade.Service != null;
        public bool InterstitialReady => AdsKitFacade.Service != null;

        // AdsKit calls onReward (only if earned) before onDone, and onDone exactly once.
        public void ShowRewarded(string placement, Action<AdResult> done)
        {
            bool earned = false;
            AdsKitFacade.ShowRewarded(placement, () => earned = true,
                r => done?.Invoke(!r.Shown ? AdResult.Failed : earned ? AdResult.Rewarded : AdResult.Closed));
        }

        public void ShowInterstitial(string placement, Action<AdResult> done) =>
            AdsKitFacade.ShowInterstitial(placement, r => done?.Invoke(r.Shown ? AdResult.Closed : AdResult.Failed));

        // The base pauses Time.timeScale and the AudioListener while a full-screen ad is up.
        // "Ad not available" and the no-ad message are the game's (AdsService.Offer, Notices: S24).
        private sealed class Hooks : AdsGameHooksBase
        {
            private readonly AdSettings _settings;

            public Hooks(AdSettings settings) { _settings = settings; }

            public override int CurrentLevel => _settings.Level();
            public override bool AdsRemoved => _settings.AdsRemoved();
        }
    }
}
