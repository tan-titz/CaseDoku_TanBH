using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class ShopTests
    {
        // A store that hands transactions to the listener only when the test says so, like a real one.
        private sealed class ManualStore : IStoreService
        {
            public IStoreListener Listener;
            public string Requested;
            public bool Ready => Listener != null;
            public void Initialize(System.Collections.Generic.IReadOnlyList<ProductDef> products, IStoreListener listener) => Listener = listener;
            public string LocalizedPrice(string productId) => productId == "hints_8" ? "25.000 ₫" : null;
            public void Purchase(string productId) => Requested = productId;
            public int Restores;
            public void Restore(Action<bool> done) { Restores++; done?.Invoke(true); }
        }

        // Story "a" is open from the start; "b" needs 20 solved cases or its unlock product.
        private static (AppServices app, ManualStore store, MemorySaveStore save) Build(MemorySaveStore save = null)
        {
            save = save ?? new MemorySaveStore();
            var store = new ManualStore();
            var stories = new[]
            {
                new StoryData { StoryId = "a", Order = 1, UnlockCasesRequired = 0 },
                new StoryData { StoryId = "b", Order = 2, UnlockCasesRequired = 20, ProductId = "story_b" },
            };
            var app = new AppServices(save, FakeClock.LocalNoon(2026, 1, 5), new OfflineAdService(), store,
                new CaseLibrary(stories, Array.Empty<CaseData>()));
            return (app, store, save);
        }

        [Fact]
        public void CatalogFollowsTheSheet()
        {
            var catalog = new ShopCatalog(new[] { new StoryData { StoryId = "b", ProductId = "story_b" } });
            Assert.Equal(new[] { 8, 20, 50, 100, 200, 500 }, System.Linq.Enumerable.Select(catalog.HintPacks, p => p.Hints));
            Assert.Equal("$9.99", catalog.RemoveAds.Price);
            Assert.Equal("$2.99", catalog.Find("story_b").Price);
            Assert.Equal(ProductType.NonConsumable, catalog.Find("story_b").Type);
            Assert.Equal("$1.99", catalog.Starter.Price);
            Assert.Equal(12, catalog.All.Count);
        }

        [Fact]
        public void BuyingHintsGrantsThemOnceTheStoreReportsThePurchase()
        {
            var (app, store, _) = Build();
            ProductDef pack = app.Shop.Catalog.Find("hints_20");
            PurchaseResult result = null;
            app.Shop.Buy(pack, r => result = r);
            Assert.Equal("hints_20", store.Requested);
            Assert.True(app.Shop.Busy);
            Assert.Equal(3, app.Wallet.Hints);

            Assert.True(store.Listener.OnPurchased(new StoreTransaction("hints_20", "t1")));
            Assert.Equal(23, app.Wallet.Hints);
            Assert.Equal(PurchaseOutcome.Granted, result.Outcome);
            Assert.False(app.Shop.Busy);
        }

        [Fact]
        public void TheSameTransactionIsGrantedOnlyOnce()
        {
            var (app, store, save) = Build();
            store.Listener.OnPurchased(new StoreTransaction("hints_8", "t1"));
            Assert.True(store.Listener.OnPurchased(new StoreTransaction("hints_8", "t1"))); // finished again, nothing added
            Assert.Equal(11, app.Wallet.Hints);

            // After a restart the store may deliver it once more (the app died before finishing it).
            var (again, store2, _) = Build(save);
            store2.Listener.OnPurchased(new StoreTransaction("hints_8", "t1"));
            Assert.Equal(11, again.Wallet.Hints);
        }

        [Fact]
        public void APurchaseDeliveredLaterIsStillGranted()
        {
            var (app, store, _) = Build();
            PurchaseResult result = null;
            app.Shop.Buy(app.Shop.Catalog.Find("hints_50"), r => result = r);
            store.Listener.OnPurchaseFailed("hints_50", PurchaseFailure.Deferred);
            Assert.Equal(PurchaseOutcome.Deferred, result.Outcome);
            Assert.False(app.Shop.Busy);

            store.Listener.OnPurchased(new StoreTransaction("hints_50", "t9")); // approved later, no one waiting
            Assert.Equal(53, app.Wallet.Hints);
        }

        [Fact]
        public void UnknownProductsStayPending()
        {
            var (_, store, _) = Build();
            Assert.False(store.Listener.OnPurchased(new StoreTransaction("from_a_newer_build", "t1")));
        }

        [Fact]
        public void BuyingAStoryOpensItAndOwnershipIsSaved()
        {
            var (app, store, save) = Build();
            StoryData b = app.Stories.Library.Story("b");
            ProductDef unlock = app.Shop.Catalog.Find("story_b");
            Assert.False(app.Stories.IsStoryOpen(b));
            Assert.True(app.Shop.CanBuy(unlock));

            store.Listener.OnPurchased(new StoreTransaction("story_b", "t1"));
            Assert.True(app.Stories.IsStoryOpen(b));
            Assert.False(app.Shop.CanBuy(unlock));

            var (again, _, _) = Build(save);
            Assert.True(again.Stories.IsStoryOpen(again.Stories.Library.Story("b")));
        }

        [Fact]
        public void RemoveAdsIsOwned()
        {
            var (app, store, _) = Build();
            Assert.False(app.Shop.NoAds);
            store.Listener.OnPurchased(new StoreTransaction(ShopCatalog.RemoveAdsId, "t1"));
            Assert.True(app.Shop.NoAds);
            Assert.False(app.Shop.CanBuy(app.Shop.Catalog.RemoveAds));
        }

        [Fact]
        public void HeartPacks()
        {
            var (app, store, _) = Build();
            ProductDef refill = app.Shop.Catalog.Find("hearts_refill");
            Assert.False(app.Shop.CanBuy(refill)); // already full

            app.Hearts.LoseForWrongSubmit();
            app.Hearts.LoseForWrongSubmit();
            Assert.True(app.Shop.CanBuy(refill));
            PurchaseResult result = null;
            app.Shop.Buy(refill, r => result = r);
            store.Listener.OnPurchased(new StoreTransaction("hearts_refill", "t1"));
            Assert.Equal(10, app.Hearts.Current);
            Assert.Equal(2, result.HeartsAdded);

            store.Listener.OnPurchased(new StoreTransaction("hearts_1h", "t2"));
            Assert.True(app.Hearts.IsUnlimited);
            Assert.False(app.Shop.CanBuy(refill)); // nothing to refill while unlimited
        }

        [Fact]
        public void OwnershipFollowsTheStoresList()
        {
            var (app, store, save) = Build();
            store.Listener.OnOwnedFetched(new[] { ShopCatalog.RemoveAdsId, "story_b" }); // e.g. after a reinstall
            Assert.True(app.Shop.NoAds);
            Assert.True(app.Stories.IsStoryOpen(app.Stories.Library.Story("b")));
            Assert.Contains("story_b", save.Saved.Owned);

            store.Listener.OnOwnedFetched(new[] { "story_b" }); // Remove ads was refunded
            Assert.False(app.Shop.NoAds);
            Assert.True(app.Stories.IsStoryOpen(app.Stories.Library.Story("b")));
        }

        [Fact]
        public void AlreadyOwnedRestores()
        {
            var (app, store, _) = Build();
            PurchaseResult result = null;
            app.Shop.Buy(app.Shop.Catalog.RemoveAds, r => result = r);
            store.Listener.OnPurchaseFailed(ShopCatalog.RemoveAdsId, PurchaseFailure.AlreadyOwned);
            Assert.Equal(PurchaseOutcome.AlreadyOwned, result.Outcome);
            Assert.Equal(1, store.Restores);
        }

        [Fact]
        public void RefusedPurchasesSayWhy()
        {
            var (app, store, _) = Build();
            var results = new System.Collections.Generic.List<PurchaseOutcome>();
            app.Shop.Buy(app.Shop.Catalog.Find("hints_8"), r => results.Add(r.Outcome));
            app.Shop.Buy(app.Shop.Catalog.Find("hints_20"), r => results.Add(r.Outcome));          // first still open
            store.Listener.OnPurchaseFailed("hints_8", PurchaseFailure.Declined);
            app.Shop.Buy(app.Shop.Catalog.Find("hearts_refill"), r => results.Add(r.Outcome));     // hearts are full
            Assert.Equal(new[] { PurchaseOutcome.Busy, PurchaseOutcome.Failed, PurchaseOutcome.Unavailable }, results);
        }

        [Fact]
        public void StorePriceWinsOverTheSheetPrice()
        {
            var (app, _, _) = Build();
            Assert.Equal("25.000 ₫", app.Shop.Price(app.Shop.Catalog.Find("hints_8")));
            Assert.Equal("$1.99", app.Shop.Price(app.Shop.Catalog.Find("hints_20")));
        }
    }
}
