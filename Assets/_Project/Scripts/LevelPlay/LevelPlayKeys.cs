namespace CaseDoku.LevelPlayAds
{
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  FILL IN YOUR KEYS HERE (LevelPlay dashboard, https://platform.ironsrc.com)
    //    App key:     Apps -> your app -> App Key (also the code in the address bar)
    //    Ad unit ids: Setup -> Ad units -> the Banner / Interstitial / Rewarded unit -> Ad unit ID
    //  While the app key is empty the game keeps CaseDoku's test ads, on the phone too.
    //  Unity Ads itself is set up on the dashboard (Setup -> Networks / Instances), not here.
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════════════
    public static class LevelPlayKeys
    {
        public static readonly string AndroidAppKey = "";
        public static readonly string AndroidBannerId = "";
        public static readonly string AndroidInterstitialId = "";
        public static readonly string AndroidRewardedId = "";

        // Only needed for an iOS build (a separate app on the dashboard).
        public static readonly string IosAppKey = "";
        public static readonly string IosBannerId = "";
        public static readonly string IosInterstitialId = "";
        public static readonly string IosRewardedId = "";

        // true: the editor uses LevelPlay too (its own fake ads, Build Target must be Android or iOS) instead of
        // CaseDoku's test ads. Keep false for everyday play-tests.
        public static readonly bool UseInEditor = false;

        // true: LevelPlay checks its adapters and Android setup at start and prints the result to the device log
        // (adb logcat). For setting up; turn off for release.
        public static readonly bool ValidateIntegration = false;

#if UNITY_IOS
        public static string AppKey => IosAppKey;
        public static string BannerId => IosBannerId;
        public static string InterstitialId => IosInterstitialId;
        public static string RewardedId => IosRewardedId;
#else
        public static string AppKey => AndroidAppKey;
        public static string BannerId => AndroidBannerId;
        public static string InterstitialId => AndroidInterstitialId;
        public static string RewardedId => AndroidRewardedId;
#endif
    }
}
