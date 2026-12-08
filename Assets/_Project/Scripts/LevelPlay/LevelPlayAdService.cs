using System;
using System.Collections;
using CaseDoku.Core;
using Unity.Services.LevelPlay;
using UnityEngine;
using AdResult = CaseDoku.Core.AdResult;
using LevelPlaySdk = Unity.Services.LevelPlay.LevelPlay;

namespace CaseDoku.LevelPlayAds
{
    // Registers LevelPlay as the ad provider when this assembly is built (only with com.unity.services.levelplay
    // installed). Only one ad provider may be installed: AdsKit would register too.
    internal static class LevelPlayBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register() => AdRegistry.Register(LevelPlayAdService.Create, LevelPlayKeys.UseInEditor);
    }

    // IAdService and the banner on top of Unity LevelPlay (mediation; Unity Ads and other networks are set up on the
    // dashboard). It only loads and shows ads: CaseDoku's AdsService keeps the game rules (daily limits, rewards, the
    // interstitial's Submit count and 60 s cooldown, Remove ads), so nothing here needs capping on the dashboard.
    // Each ad unit is loaded at start, again after every show, and again after a failed load, waiting longer each
    // time. LevelPlay calls back on the main thread.
    internal sealed class LevelPlayAdService : MonoBehaviour, IAdService, IBannerAdService
    {
        private const float LateRewardWait = 1f; // Android may report the reward just after the close
        private const float MaxRetrySeconds = 64f;

        private sealed class Retry { public int Count; }

        private readonly Retry _initRetry = new Retry();
        private readonly Retry _rewardedRetry = new Retry();
        private readonly Retry _interstitialRetry = new Retry();
        private readonly Retry _bannerRetry = new Retry();

        private LevelPlayRewardedAd _rewarded;
        private LevelPlayInterstitialAd _interstitial;
        private LevelPlayBannerAd _banner;

        private Action<AdResult> _rewardedDone;
        private Action<AdResult> _interstitialDone;
        private bool _earned;
        private Coroutine _lateReward;
        private bool _bannerLoaded;
        private bool _bannerWanted;

        public static IAdService Create(AdSettings settings)
        {
            if (string.IsNullOrEmpty(LevelPlayKeys.AppKey))
            {
                Debug.LogWarning("[CaseDoku] LevelPlay is installed but LevelPlayKeys.AppKey is empty: using test ads.");
                return null;
            }
            var host = new GameObject("LevelPlayAds");
            DontDestroyOnLoad(host);
            return host.AddComponent<LevelPlayAdService>();
        }

        // ── Start-up ──

        // Init waits for Start: in the editor an Init made earlier loses its callbacks.
        private void Start()
        {
            LevelPlaySdk.OnInitSuccess += OnInitSuccess;
            LevelPlaySdk.OnInitFailed += OnInitFailed;
            if (LevelPlayKeys.ValidateIntegration) LevelPlaySdk.ValidateIntegration();
            LevelPlaySdk.Init(LevelPlayKeys.AppKey);
        }

        private void OnDestroy()
        {
            LevelPlaySdk.OnInitSuccess -= OnInitSuccess;
            LevelPlaySdk.OnInitFailed -= OnInitFailed;
            _rewarded?.DestroyAd();
            _interstitial?.DestroyAd();
            _banner?.DestroyAd();
        }

        private void OnInitFailed(LevelPlayInitError error)
        {
            float wait = NextWait(_initRetry);
            Debug.LogWarning($"[CaseDoku] LevelPlay init failed ({error}); trying again in {wait} s");
            StartCoroutine(After(wait, () => LevelPlaySdk.Init(LevelPlayKeys.AppKey)));
        }

        private void OnInitSuccess(LevelPlayConfiguration config)
        {
            if (_rewarded != null || _interstitial != null || _banner != null) return; // a second success: already set up
            Debug.Log("[CaseDoku] LevelPlay ready");
            if (Has(LevelPlayKeys.RewardedId, "rewarded")) SetUpRewarded();
            if (Has(LevelPlayKeys.InterstitialId, "interstitial")) SetUpInterstitial();
            if (Has(LevelPlayKeys.BannerId, "banner")) SetUpBanner();
        }

        private static bool Has(string id, string what)
        {
            if (!string.IsNullOrEmpty(id)) return true;
            Debug.LogWarning($"[CaseDoku] LevelPlayKeys has no {what} ad unit id: no {what} ads.");
            return false;
        }

        // ── Rewarded ──

        private void SetUpRewarded()
        {
            _rewarded = new LevelPlayRewardedAd(LevelPlayKeys.RewardedId);
            _rewarded.OnAdLoaded += _ => _rewardedRetry.Count = 0;
            _rewarded.OnAdLoadFailed += e => LoadLater(_rewardedRetry, "rewarded", e, () => _rewarded.LoadAd());
            _rewarded.OnAdRewarded += (_, __) => OnRewardEarned();
            _rewarded.OnAdClosed += _ => OnRewardedClosed();
            _rewarded.OnAdDisplayFailed += (_, e) =>
            {
                Debug.LogWarning("[CaseDoku] LevelPlay rewarded could not show: " + e);
                FinishRewarded(AdResult.Failed);
                _rewarded.LoadAd();
            };
            _rewarded.OnAdImpressionDataReady += LogImpression;
            _rewarded.LoadAd();
        }

        public bool RewardedReady => _rewarded != null && _rewarded.IsAdReady();

        public void ShowRewarded(string placement, Action<AdResult> done)
        {
            if (!RewardedReady || _rewardedDone != null)
            {
                done?.Invoke(AdResult.Failed);
                return;
            }
            _rewardedDone = done;
            _earned = false;
            Pause(true);
            _rewarded.ShowAd();
        }

        private void OnRewardEarned()
        {
            _earned = true;
            if (_lateReward != null) FinishRewarded(AdResult.Rewarded); // the reward came after the close
        }

        private void OnRewardedClosed()
        {
            _rewarded.LoadAd();
            if (_earned) FinishRewarded(AdResult.Rewarded);
            else _lateReward = StartCoroutine(After(LateRewardWait, () => FinishRewarded(AdResult.Closed)));
        }

        private void FinishRewarded(AdResult result)
        {
            if (_lateReward != null)
            {
                StopCoroutine(_lateReward);
                _lateReward = null;
            }
            Action<AdResult> done = _rewardedDone;
            _rewardedDone = null;
            if (done == null) return;
            Pause(false);
            done(result);
        }

        // ── Interstitial ──

        private void SetUpInterstitial()
        {
            _interstitial = new LevelPlayInterstitialAd(LevelPlayKeys.InterstitialId);
            _interstitial.OnAdLoaded += _ => _interstitialRetry.Count = 0;
            _interstitial.OnAdLoadFailed += e => LoadLater(_interstitialRetry, "interstitial", e, () => _interstitial.LoadAd());
            _interstitial.OnAdClosed += _ =>
            {
                _interstitial.LoadAd();
                FinishInterstitial(AdResult.Closed);
            };
            _interstitial.OnAdDisplayFailed += (_, e) =>
            {
                Debug.LogWarning("[CaseDoku] LevelPlay interstitial could not show: " + e);
                _interstitial.LoadAd();
                FinishInterstitial(AdResult.Failed);
            };
            _interstitial.OnAdImpressionDataReady += LogImpression;
            _interstitial.LoadAd();
        }

        public bool InterstitialReady => _interstitial != null && _interstitial.IsAdReady();

        public void ShowInterstitial(string placement, Action<AdResult> done)
        {
            if (!InterstitialReady || _interstitialDone != null)
            {
                done?.Invoke(AdResult.Failed);
                return;
            }
            _interstitialDone = done;
            Pause(true);
            _interstitial.ShowAd();
        }

        private void FinishInterstitial(AdResult result)
        {
            Action<AdResult> done = _interstitialDone;
            _interstitialDone = null;
            if (done == null) return;
            Pause(false);
            done(result);
        }

        // ── Banner ──

        // 320x50 at the bottom, above the gesture bar: the strip the game screen keeps free (Game/App/BannerArea.cs).
        // Loaded once, hidden until the game screen asks; LevelPlay refreshes it by itself after the first load.
        private void SetUpBanner()
        {
            LevelPlayBannerAd.Config config = new LevelPlayBannerAd.Config.Builder()
                .SetSize(LevelPlayAdSize.BANNER)
                .SetPosition(LevelPlayBannerPosition.BottomCenter)
                .SetDisplayOnLoad(false)
                .SetRespectSafeArea(true)
                .Build();
            _banner = new LevelPlayBannerAd(LevelPlayKeys.BannerId, config);
            _banner.OnAdLoaded += _ =>
            {
                _bannerRetry.Count = 0;
                _bannerLoaded = true;
                ApplyBanner();
            };
            _banner.OnAdLoadFailed += e =>
            {
                if (!_bannerLoaded) LoadLater(_bannerRetry, "banner", e, () => _banner.LoadAd());
            };
            _banner.OnAdImpressionDataReady += LogImpression;
            _banner.LoadAd();
        }

        public void ShowBanner()
        {
            _bannerWanted = true;
            ApplyBanner();
        }

        public void HideBanner()
        {
            _bannerWanted = false;
            ApplyBanner();
        }

        private void ApplyBanner()
        {
            if (_banner == null || !_bannerLoaded) return;
            if (_bannerWanted) _banner.ShowAd();
            else _banner.HideAd();
        }

        // ── Shared ──

        // Ad revenue for Firebase (ad_impression); LevelPlay reports it in USD.
        private static void LogImpression(LevelPlayImpressionData data)
        {
            if (data?.Revenue == null) return;
            GameEvents.Impression("ironSource", data.AdNetwork, data.AdFormat,
                data.MediationAdUnitName ?? data.InstanceName, data.Revenue.Value);
        }

        // A full-screen ad is up: the game's sounds stop until it closes.
        private static void Pause(bool paused) => AudioListener.pause = paused;

        private void LoadLater(Retry retry, string what, LevelPlayAdError error, Action load)
        {
            float wait = NextWait(retry);
            Debug.LogWarning($"[CaseDoku] LevelPlay {what} did not load ({error}); trying again in {wait} s");
            StartCoroutine(After(wait, load));
        }

        // 2, 4, 8 ... 64 seconds.
        private static float NextWait(Retry retry) => Mathf.Min(MaxRetrySeconds, Mathf.Pow(2f, ++retry.Count));

        private static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    }
}
