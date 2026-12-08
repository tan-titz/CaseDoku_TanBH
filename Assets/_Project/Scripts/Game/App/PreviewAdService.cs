using System;
using CaseDoku.Core;
using CaseDoku.UI;

namespace CaseDoku.Game
{
    // Stands in for the ad SDK in the editor and when no SDK is set up (AppRoot.CreateAds): every ad is a full-screen
    // "test ad" (AdPreviewWindow) with a short countdown, so play-tests show when and where ads would appear.
    public sealed class PreviewAdService : IAdService, IBannerAdService
    {
        private TestBanner _banner;

        // A grey "TEST BANNER" strip where the real one would be (BannerArea), above every window like a native banner.
        public void ShowBanner()
        {
            if (_banner == null) _banner = TestBanner.Create();
            _banner.gameObject.SetActive(true);
        }

        public void HideBanner()
        {
            if (_banner != null) _banner.gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        // Editor debug menu: the next ad has nothing to show (no fill), as an SDK reports it.
        public bool DebugNextFails { get; set; }

        // Editor debug menu: no rewarded ad is loaded, so ad buttons show "Ad not available" (S24).
        public bool DebugNoneLoaded { get; set; }

        public bool RewardedReady => !DebugNoneLoaded;
#else
        public bool RewardedReady => true;
#endif
        public bool InterstitialReady => true;

        public void ShowRewarded(string placement, Action<AdResult> done) => Show(true, placement, done);

        public void ShowInterstitial(string placement, Action<AdResult> done) => Show(false, placement, done);

        private void Show(bool rewarded, string placement, Action<AdResult> done)
        {
#if UNITY_EDITOR
            if (DebugNextFails)
            {
                DebugNextFails = false;
                done?.Invoke(AdResult.Failed);
                return;
            }
#endif
            var param = new AdPreviewParam { Rewarded = rewarded, Placement = placement, Done = done };
            if (UIManager.Instance.Show(UiName.AdPreview, param) == null) done?.Invoke(AdResult.Failed);
        }
    }
}
