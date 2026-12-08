using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Ads and purchases go through these interfaces so the game runs with no SDK wired.
    // The offline versions below succeed at once; the real SDKs plug in later, in AppRoot only.

    public enum AdResult
    {
        Rewarded,   // watched to the end: the reward is earned
        Closed,     // closed early, or an interstitial was seen: no reward
        Failed,     // nothing to show (no fill, no network, SDK error): S24
    }

    // The ad SDK (AdMob, LevelPlay, MAX...). The real adapter loads ads ahead, reports the reward only from the SDK's
    // reward callback (closing never rewards), and calls `done` once, after the ad has closed. AdsService holds the rules.
    public interface IAdService
    {
        bool RewardedReady { get; }
        bool InterstitialReady { get; }
        void ShowRewarded(string placement, Action<AdResult> done);
        void ShowInterstitial(string placement, Action<AdResult> done);
    }

    // A provider that also has a banner (LevelPlay, the editor's test ads). Optional: AdsService asks `is`. The banner
    // is loaded ahead by the provider; Show/Hide may be called any time, also before it has loaded.
    public interface IBannerAdService
    {
        void ShowBanner();
        void HideBanner();
    }

    // What the real ad provider gets from the game when it is created.
    public sealed class AdSettings
    {
        public Func<bool> AdsRemoved = () => false; // Remove ads bought (its own interstitial gate)
        public Func<int> Level = () => 0;           // cases solved, for the provider's level gates
    }

    // The real ad provider (LevelPlay in CaseDoku.LevelPlay, or AdsKit in CaseDoku.AdsKit) registers a factory here
    // when it is in the build; AppRoot asks for it and falls back to the test ads. Same pattern as StoreRegistry.
    // Only one provider may be installed: the last one to register wins. useInEditor: AppRoot also asks for it in
    // the editor (by default the editor shows the test ads).
    public static class AdRegistry
    {
        private static Func<AdSettings, IAdService> _factory;

        public static bool UseInEditor { get; private set; }

        public static void Register(Func<AdSettings, IAdService> factory, bool useInEditor = false)
        {
            _factory = factory;
            UseInEditor = useInEditor;
        }

        public static IAdService Create(AdSettings settings) => _factory?.Invoke(settings);
    }

    // One paid transaction as the store reports it. Receipt is the store's proof, for a validator (local or server).
    public sealed class StoreTransaction
    {
        public readonly string ProductId;
        public readonly string TransactionId;
        public readonly string Receipt;

        public StoreTransaction(string productId, string transactionId, string receipt = "")
        {
            ProductId = productId;
            TransactionId = transactionId ?? "";
            Receipt = receipt ?? "";
        }
    }

    // Why the store did not complete a purchase.
    public enum PurchaseFailure
    {
        Cancelled,        // the player closed the store sheet: no message
        Deferred,         // waiting for approval (Ask to Buy, slow card): it arrives later through OnPurchased
        NotReady,         // store not connected, billing unavailable, not signed in
        Unavailable,      // the product is not on sale in this store
        AlreadyOwned,     // the store says the account owns it: ShopService restores
        Declined,         // payment declined
        PendingElsewhere, // another purchase of it is still waiting
        Invalid,          // the receipt failed validation: nothing granted, nothing confirmed
        Failed,           // anything else
    }

    // What the store calls back. ShopService is the only listener.
    public interface IStoreListener
    {
        // A paid transaction: a purchase just made, one left unfinished last session, a deferred one approved, or a
        // restored non-consumable. Return true once its goods are granted and saved; only then does the store finish
        // (consume) it. False keeps it pending, so it comes back at the next start and nothing paid is ever lost.
        bool OnPurchased(StoreTransaction transaction);
        void OnPurchaseFailed(string productId, PurchaseFailure reason);

        // Every non-consumable the account owns, from the store after it connects and after Restore. The whole list:
        // one missing from it was refunded or revoked. Only called when the store answered, never after a failed fetch.
        void OnOwnedFetched(IReadOnlyList<string> productIds);
    }

    // The app store (Google Play, App Store). The real one is UnityIapStore (assembly CaseDoku.UnityIap, built only
    // when com.unity.purchasing 5 is installed): connect, fetch products, then the owned purchases; each pending order
    // has its receipt validated, goes to OnPurchased, and is confirmed only when that returns true.
    public interface IStoreService
    {
        bool Ready { get; }
        void Initialize(IReadOnlyList<ProductDef> products, IStoreListener listener);
        string LocalizedPrice(string productId);    // null until the store has loaded it
        void Purchase(string productId);            // the result comes back through the listener
        void Restore(Action<bool> done);            // asks the store to resend non-consumables (required on iOS)
    }

    public sealed class StoreSettings
    {
        public string GooglePlayPublicKey = ""; // Play Console licensing key; empty = receipts are not validated
    }

    // The real store registers a factory here when its assembly is in the build; AppRoot asks for it and falls back
    // to the offline store (Core cannot reference the Unity IAP assembly, which may not exist).
    public static class StoreRegistry
    {
        private static Func<StoreSettings, IStoreService> _factory;

        public static void Register(Func<StoreSettings, IStoreService> factory) => _factory = factory;

        public static IStoreService Create(StoreSettings settings) => _factory?.Invoke(settings);
    }

    // Every ad is watched at once (tests). The game uses the real SDK on devices and PreviewAdService otherwise.
    public sealed class OfflineAdService : IAdService, IBannerAdService
    {
        public AdResult NextResult = AdResult.Rewarded;
        public bool Loaded = true; // false: the SDK has no rewarded ad yet
        public int Shown;
        public bool BannerShown;

        public void ShowBanner() => BannerShown = true;
        public void HideBanner() => BannerShown = false;

        public bool RewardedReady => Loaded;
        public bool InterstitialReady => true;

        public void ShowRewarded(string placement, Action<AdResult> done)
        {
            Shown++;
            done?.Invoke(NextResult);
        }

        public void ShowInterstitial(string placement, Action<AdResult> done)
        {
            Shown++;
            done?.Invoke(NextResult == AdResult.Rewarded ? AdResult.Closed : NextResult);
        }
    }

    // Every purchase succeeds at once with the catalog's own price (the editor, and devices without Unity IAP).
    // In the editor the debug menu can make the next one fail.
    public sealed class OfflineStoreService : IStoreService
    {
        private readonly Dictionary<string, ProductDef> _products = new Dictionary<string, ProductDef>();
        private IStoreListener _listener;

#if UNITY_EDITOR
        public PurchaseFailure? DebugNextFailure { get; set; }
#endif

        public bool Ready => _listener != null;

        public void Initialize(IReadOnlyList<ProductDef> products, IStoreListener listener)
        {
            foreach (ProductDef p in products) _products[p.Id] = p;
            _listener = listener;
        }

        public string LocalizedPrice(string productId) => _products.TryGetValue(productId, out ProductDef p) ? p.Price : null;

        public void Purchase(string productId)
        {
#if UNITY_EDITOR
            if (DebugNextFailure is PurchaseFailure failure)
            {
                DebugNextFailure = null;
                _listener.OnPurchaseFailed(productId, failure);
                return;
            }
#endif
            _listener.OnPurchased(new StoreTransaction(productId, "offline-" + Guid.NewGuid().ToString("N")));
        }

        public void Restore(Action<bool> done) => done?.Invoke(true);

#if UNITY_EDITOR
        // Editor debug menu: the store reports what the account owns (an empty list = everything refunded).
        public void DebugOwnedFetched(IReadOnlyList<string> productIds) => _listener.OnOwnedFetched(productIds);
#endif
    }
}
