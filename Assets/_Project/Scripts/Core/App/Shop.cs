using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    public enum ProductType { Consumable, NonConsumable }

    public enum ProductBadge { None, Popular, BestValue }

    // One thing the store sells (sheet tab Kiếm tiền). Id is the store product id; Price is the sheet's USD price,
    // shown until the store reports the local one. A product gives one of the goods below, except the Starter pack
    // (P40), which gives hints and unlimited hearts together.
    public sealed class ProductDef
    {
        public string Id;
        public string Code;           // sheet row (P01...)
        public ProductType Type;
        public string Price;
        public ProductBadge Badge;
        public int Hints;
        public bool RefillHearts;     // up to the max (P10)
        public TimeSpan Unlimited;    // unlimited hearts (P11, P12)
        public string StoryId;        // opens this story (P20 skip ahead, P21 exclusive)
        public bool RemoveAds;        // P30: no interstitials; rewarded ads stay
    }

    // Everything for sale. Packs are fixed; each story with a ProductId in Stories.json adds its own unlock.
    public sealed class ShopCatalog
    {
        public const string RemoveAdsId = "remove_ads";
        public const string StarterId = "starter_pack";

        public readonly IReadOnlyList<ProductDef> HintPacks = new[]
        {
            Hints("hints_8", "P01", 8, "$0.99"),
            Hints("hints_20", "P02", 20, "$1.99"),
            Hints("hints_50", "P03", 50, "$3.99", ProductBadge.Popular),
            Hints("hints_100", "P04", 100, "$6.99"),
            Hints("hints_200", "P05", 200, "$12.99"),
            Hints("hints_500", "P06", 500, "$24.99", ProductBadge.BestValue),
        };

        public readonly IReadOnlyList<ProductDef> HeartPacks = new[]
        {
            new ProductDef { Id = "hearts_refill", Code = "P10", Type = ProductType.Consumable, Price = "$0.99", RefillHearts = true },
            new ProductDef { Id = "hearts_1h", Code = "P11", Type = ProductType.Consumable, Price = "$1.99", Unlimited = TimeSpan.FromHours(1) },
            new ProductDef { Id = "hearts_24h", Code = "P12", Type = ProductType.Consumable, Price = "$4.99", Unlimited = TimeSpan.FromHours(24) },
        };

        public readonly ProductDef RemoveAds =
            new ProductDef { Id = RemoveAdsId, Code = "P30", Type = ProductType.NonConsumable, Price = "$9.99", RemoveAds = true };

        // P40 (Q22, 2026-12-02): once per player, at the top of the Shop until bought.
        public readonly ProductDef Starter = new ProductDef
            { Id = StarterId, Code = "P40", Type = ProductType.NonConsumable, Price = "$1.99", Hints = 25, Unlimited = TimeSpan.FromHours(1) };

        public readonly IReadOnlyList<ProductDef> StoryUnlocks;
        public readonly IReadOnlyList<ProductDef> All;

        private readonly Dictionary<string, ProductDef> _byId = new Dictionary<string, ProductDef>();

        public ShopCatalog(IEnumerable<StoryData> stories)
        {
            var unlocks = new List<ProductDef>();
            foreach (StoryData s in stories)
            {
                if (string.IsNullOrEmpty(s.ProductId) || s.ComingSoon) continue;
                unlocks.Add(new ProductDef
                {
                    Id = s.ProductId, Code = s.IsExclusive ? "P21" : "P20", Type = ProductType.NonConsumable,
                    Price = s.IsExclusive ? "$4.99" : "$2.99", StoryId = s.StoryId,
                });
            }
            StoryUnlocks = unlocks;

            var all = new List<ProductDef>(HintPacks);
            all.AddRange(HeartPacks);
            all.Add(RemoveAds);
            all.Add(Starter);
            all.AddRange(unlocks);
            All = all;
            foreach (ProductDef p in all) _byId[p.Id] = p;
        }

        public ProductDef Find(string id) => id != null && _byId.TryGetValue(id, out ProductDef p) ? p : null;

        private static ProductDef Hints(string id, string code, int count, string price, ProductBadge badge = ProductBadge.None) =>
            new ProductDef { Id = id, Code = code, Type = ProductType.Consumable, Price = price, Badge = badge, Hints = count };
    }

    // Non-consumables the player owns (Remove ads, story unlocks), kept in the save and restorable from the store.
    public sealed class OwnedProducts
    {
        private readonly ProgressStore _store;

        public OwnedProducts(ProgressStore store) { _store = store; }

        public bool Owns(string productId) => !string.IsNullOrEmpty(productId) && _store.Data.Owned.Contains(productId);

        // Without saving; the caller saves with the rest of its change.
        internal void Set(string productId, bool owned)
        {
            if (owned == Owns(productId)) return;
            if (owned) _store.Data.Owned.Add(productId);
            else _store.Data.Owned.Remove(productId);
        }
    }

    public enum PurchaseOutcome
    {
        Granted,
        Cancelled,
        Deferred,      // paid later; the goods arrive through the store then
        AlreadyOwned,  // a non-consumable the account owns: restored, nothing charged
        NotReady,      // the store is not connected
        Busy,          // another purchase is still open
        Unavailable,   // nothing to buy right now (hearts full, story open, not on sale)
        Failed,        // see Reason
    }

    public sealed class PurchaseResult
    {
        public PurchaseOutcome Outcome;
        public PurchaseFailure? Reason; // the store's reason when it refused
        public ProductDef Product;
        public int HeartsAdded;          // for the refill, how many hearts to fly
    }

    // S24: the message a purchase result needs, as string keys (title, body), or null for none. Granted shows its goods
    // instead, and Cancelled closes quietly: the player chose that.
    public static class PurchaseNotice
    {
        public static (string title, string body)? For(PurchaseResult r)
        {
            switch (r.Outcome)
            {
                case PurchaseOutcome.Granted:
                case PurchaseOutcome.Cancelled: return null;
                case PurchaseOutcome.Deferred: return ("buy.pending_title", "buy.pending_body");
                case PurchaseOutcome.AlreadyOwned: return ("buy.owned_title", "buy.owned_body");
                case PurchaseOutcome.NotReady: return ("buy.store_title", "buy.store_body");
                case PurchaseOutcome.Busy: return ("buy.busy_title", "buy.busy_body");
                case PurchaseOutcome.Unavailable: return ("buy.unavailable_title", "buy.unavailable_body");
            }
            switch (r.Reason)
            {
                case PurchaseFailure.Declined: return ("buy.failed_title", "buy.declined_body");
                case PurchaseFailure.PendingElsewhere: return ("buy.pending_title", "buy.pending_body");
                case PurchaseFailure.Invalid: return ("buy.failed_title", "buy.invalid_body");
                default: return ("buy.failed_title", "buy.failed_body");
            }
        }
    }

    // Buys through the store and hands out what was paid for. Every grant goes through OnPurchased, whether the player
    // just bought it or the store delivers it later (unfinished last time, approved after a wait, restored), and each
    // transaction id is granted once only: its id is saved in the same write as its goods. Ownership of non-consumables
    // follows the store's list at each start (OnOwnedFetched): a reinstall gets them back, a refund takes them away.
    public sealed class ShopService : IStoreListener
    {
        private const int RememberedTransactions = 100;

        private readonly ProgressStore _store;
        private readonly IStoreService _storeService;
        private readonly WalletService _wallet;
        private readonly HeartService _hearts;
        private readonly StoryService _stories;
        private string _buying;
        private Action<PurchaseResult> _done;

        public ShopCatalog Catalog { get; }
        public OwnedProducts Owned { get; }

        // Anything a purchase may have changed (owned products, hearts, hints); views refresh on it.
        public event Action Changed;

        public ShopService(ProgressStore store, IStoreService storeService, ShopCatalog catalog, OwnedProducts owned,
            WalletService wallet, HeartService hearts, StoryService stories)
        {
            _store = store;
            _storeService = storeService;
            Catalog = catalog;
            Owned = owned;
            _wallet = wallet;
            _hearts = hearts;
            _stories = stories;
            storeService.Initialize(catalog.All, this);
        }

        private PlayerProgress Data => _store.Data;

        public bool NoAds => Owned.Owns(ShopCatalog.RemoveAdsId);

        public bool Busy => _buying != null;

        public string Price(ProductDef p) => _storeService.LocalizedPrice(p.Id) ?? p.Price;

        // Whether buying it now would give the player anything.
        public bool CanBuy(ProductDef p)
        {
            if (p == null || !_storeService.Ready) return false;
            if (p.Type == ProductType.NonConsumable && Owned.Owns(p.Id)) return false;
            if (p.StoryId != null)
            {
                StoryData story = _stories.Library.Story(p.StoryId);
                return story != null && !_stories.IsStoryOpen(story);
            }
            if (p.RefillHearts) return !_hearts.IsUnlimited && _hearts.Current < _hearts.Max;
            return true;
        }

        // One purchase at a time; `done` gets the outcome of this one (a grant arrives after the goods are saved).
        public void Buy(ProductDef p, Action<PurchaseResult> done)
        {
            PurchaseOutcome? refused =
                p == null ? PurchaseOutcome.Unavailable
                : Busy ? PurchaseOutcome.Busy
                : !_storeService.Ready ? PurchaseOutcome.NotReady
                : p.Type == ProductType.NonConsumable && Owned.Owns(p.Id) ? PurchaseOutcome.AlreadyOwned
                : !CanBuy(p) ? PurchaseOutcome.Unavailable
                : (PurchaseOutcome?)null;
            if (refused != null)
            {
                done?.Invoke(new PurchaseResult { Outcome = refused.Value, Product = p });
                return;
            }
            _buying = p.Id;
            _done = done;
            _storeService.Purchase(p.Id);
        }

        public void Restore(Action<bool> done) => _storeService.Restore(done);

        bool IStoreListener.OnPurchased(StoreTransaction t)
        {
            ProductDef p = Catalog.Find(t.ProductId);
            if (p == null) return false; // a product this build does not know: keep it for a build that does

            int hearts = 0;
            if (!Data.Transactions.Contains(t.TransactionId))
            {
                // Remember the id first: the grant below saves, and that one write carries both.
                if (t.TransactionId.Length > 0)
                {
                    Data.Transactions.Add(t.TransactionId);
                    if (Data.Transactions.Count > RememberedTransactions) Data.Transactions.RemoveAt(0);
                }
                if (p.Type == ProductType.NonConsumable) Owned.Set(p.Id, true);
                hearts = Grant(p);
                _store.Save();
                GameEvents.Purchase(p.Id);
                Changed?.Invoke();
            }
            Finish(p.Id, new PurchaseResult { Outcome = PurchaseOutcome.Granted, Product = p, HeartsAdded = hearts });
            return true;
        }

        void IStoreListener.OnPurchaseFailed(string productId, PurchaseFailure reason)
        {
            PurchaseOutcome outcome =
                reason == PurchaseFailure.Cancelled ? PurchaseOutcome.Cancelled
                : reason == PurchaseFailure.Deferred ? PurchaseOutcome.Deferred
                : reason == PurchaseFailure.AlreadyOwned ? PurchaseOutcome.AlreadyOwned
                : reason == PurchaseFailure.NotReady ? PurchaseOutcome.NotReady
                : reason == PurchaseFailure.Unavailable ? PurchaseOutcome.Unavailable
                : PurchaseOutcome.Failed;
            if (reason == PurchaseFailure.AlreadyOwned) Restore(null); // the store says we own it: pull it in
            Finish(productId, new PurchaseResult { Outcome = outcome, Reason = reason, Product = Catalog.Find(productId) });
        }

        void IStoreListener.OnOwnedFetched(IReadOnlyList<string> productIds)
        {
            var owned = new HashSet<string>(productIds);
            bool changed = false;
            foreach (ProductDef p in Catalog.All)
            {
                if (p.Type != ProductType.NonConsumable || owned.Contains(p.Id) == Owned.Owns(p.Id)) continue;
                Owned.Set(p.Id, owned.Contains(p.Id));
                changed = true;
            }
            if (!changed) return;
            _store.Save();
            Changed?.Invoke();
        }

        // Returns the hearts a refill added (for the fly).
        private int Grant(ProductDef p)
        {
            if (p.Hints > 0) _wallet.AddHints(p.Hints);
            if (p.Unlimited > TimeSpan.Zero) _hearts.AddUnlimited(p.Unlimited);
            if (p.RefillHearts)
            {
                int missing = Math.Max(0, _hearts.Max - _hearts.Current);
                if (missing > 0) _hearts.Add(missing);
                return missing;
            }
            return 0; // story unlocks and Remove ads are just owned
        }

        private void Finish(string productId, PurchaseResult result)
        {
            if (_buying != productId) return; // delivered outside a purchase the player is waiting on
            Action<PurchaseResult> done = _done;
            _buying = null;
            _done = null;
            done?.Invoke(result);
        }
    }
}
