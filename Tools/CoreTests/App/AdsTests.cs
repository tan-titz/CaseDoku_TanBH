using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class AdsTests
    {
        private static (AppServices app, OfflineAdService ads, FakeClock clock, MemorySaveStore save) Build(MemorySaveStore save = null)
        {
            save = save ?? new MemorySaveStore();
            var ads = new OfflineAdService();
            var clock = FakeClock.LocalNoon(2026, 1, 5);
            var app = new AppServices(save, clock, ads, new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()));
            return (app, ads, clock, save);
        }

        [Fact]
        public void HeartAdsGiveOneHeartTenTimesADay()
        {
            var (app, _, clock, _) = Build();
            for (int i = 0; i < 10; i++)
            {
                AdWatch w = null;
                app.Ads.Watch(AdPlacement.Hearts, r => w = r);
                Assert.Equal(AdResult.Rewarded, w.Result);
                Assert.Equal(1, w.Amount);
            }
            Assert.False(app.Ads.CanWatch(AdPlacement.Hearts));
            Assert.Equal(20, app.Hearts.Current);
            clock.UtcNow = clock.UtcNow.AddDays(1);
            Assert.Equal(10, app.Ads.LeftToday(AdPlacement.Hearts));
        }

        [Fact]
        public void ShopAdsGiveTwoHintsFiveTimesADayAndThePopupAdHasNoLimit()
        {
            var (app, _, _, _) = Build();
            for (int i = 0; i < 5; i++) app.Ads.Watch(AdPlacement.ShopHints, null);
            Assert.Equal(0, app.Ads.LeftToday(AdPlacement.ShopHints));
            Assert.Equal(13, app.Wallet.Hints);
            for (int i = 0; i < 20; i++) app.Ads.Watch(AdPlacement.HintPopup, null);
            Assert.Equal(33, app.Wallet.Hints);
        }

        [Fact]
        public void AnAdButtonSaysWhetherItCanBeTapped()
        {
            var (app, ads, _, _) = Build();
            Assert.Equal(AdOffer.Ready, app.Ads.Offer(AdPlacement.ShopHints));
            ads.Loaded = false;
            Assert.Equal(AdOffer.NotLoaded, app.Ads.Offer(AdPlacement.ShopHints));
            AdWatch w = null;
            app.Ads.Watch(AdPlacement.ShopHints, r => w = r);
            Assert.Equal(AdResult.Failed, w.Result);
            Assert.Equal(0, ads.Shown);
            ads.Loaded = true;
            for (int i = 0; i < 5; i++) app.Ads.Watch(AdPlacement.ShopHints, null);
            Assert.Equal(AdOffer.NoneLeft, app.Ads.Offer(AdPlacement.ShopHints));
        }

        [Fact]
        public void EveryPurchaseProblemHasAMessageButACancelSaysNothing()
        {
            Assert.Null(PurchaseNotice.For(new PurchaseResult { Outcome = PurchaseOutcome.Granted }));
            Assert.Null(PurchaseNotice.For(new PurchaseResult { Outcome = PurchaseOutcome.Cancelled }));
            Assert.Equal(("buy.failed_title", "buy.declined_body"),
                PurchaseNotice.For(new PurchaseResult { Outcome = PurchaseOutcome.Failed, Reason = PurchaseFailure.Declined }));
            Assert.Equal(("buy.pending_title", "buy.pending_body"),
                PurchaseNotice.For(new PurchaseResult { Outcome = PurchaseOutcome.Failed, Reason = PurchaseFailure.PendingElsewhere }));
        }

        [Fact]
        public void ClosingEarlyOrFailingGivesNothingAndUsesNoTurn()
        {
            var (app, ads, _, _) = Build();
            foreach (AdResult result in new[] { AdResult.Closed, AdResult.Failed })
            {
                ads.NextResult = result;
                AdWatch w = null;
                app.Ads.Watch(AdPlacement.ShopHints, r => w = r);
                Assert.Equal(result, w.Result);
                Assert.Equal(0, w.Amount);
            }
            Assert.Equal(3, app.Wallet.Hints);
            Assert.Equal(5, app.Ads.LeftToday(AdPlacement.ShopHints));
        }

        [Fact]
        public void InterstitialRules()
        {
            var (app, ads, clock, _) = Build();
            app.Ads.RecordSubmit();
            app.Ads.RecordSubmit();
            Assert.Equal(InterstitialBlock.TooEarly, app.Ads.InterstitialBlockedBy());

            for (int i = 0; i < 5; i++) app.Cases.MarkSolved("c" + i);
            bool done = false;
            Assert.Equal(InterstitialBlock.None, app.Ads.ShowInterstitial(AdPlacement.AfterSubmit, () => done = true));
            Assert.True(done);
            Assert.Equal(1, ads.Shown);

            app.Ads.RecordSubmit();
            Assert.Equal(InterstitialBlock.NotYet, app.Ads.InterstitialBlockedBy());
            app.Ads.RecordSubmit();
            Assert.Equal(InterstitialBlock.Cooldown, app.Ads.InterstitialBlockedBy());
            clock.UtcNow = clock.UtcNow.AddSeconds(61);
            Assert.Equal(InterstitialBlock.None, app.Ads.InterstitialBlockedBy());

            app.Progress.Data.Owned.Add(ShopCatalog.RemoveAdsId);
            Assert.Equal(InterstitialBlock.NoAds, app.Ads.ShowInterstitial(AdPlacement.AfterSubmit, null));
            Assert.Equal(1, ads.Shown);
        }

        // An SDK that reports the same ad twice.
        private sealed class DoubleAds : IAdService
        {
            public bool RewardedReady => true;
            public bool InterstitialReady => true;
            public void ShowRewarded(string placement, Action<AdResult> done) { done(AdResult.Rewarded); done(AdResult.Rewarded); }
            public void ShowInterstitial(string placement, Action<AdResult> done) { done(AdResult.Closed); done(AdResult.Closed); }
        }

        [Fact]
        public void ADoubleCallbackGrantsOnce()
        {
            var app = new AppServices(new MemorySaveStore(), FakeClock.LocalNoon(2026, 1, 5), new DoubleAds(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()));
            int calls = 0;
            app.Ads.Watch(AdPlacement.ShopHints, _ => calls++);
            Assert.Equal(1, calls);
            Assert.Equal(5, app.Wallet.Hints);
            Assert.Equal(4, app.Ads.LeftToday(AdPlacement.ShopHints));
        }

        [Fact]
        public void TheBannerShowsWhenWantedAndNeverAfterRemoveAds()
        {
            var (app, ads, _, _) = Build();
            Assert.True(app.Ads.BannerAllowed);
            app.Ads.SetBanner(true);
            Assert.True(ads.BannerShown);
            app.Ads.SetBanner(false);
            Assert.False(ads.BannerShown);

            app.Ads.SetBanner(true);
            app.Progress.Data.Owned.Add(ShopCatalog.RemoveAdsId);
            Assert.False(app.Ads.BannerAllowed);
            app.Ads.SetBanner(true); // the game screen asks again next frame: Remove ads takes it down
            Assert.False(ads.BannerShown);
            Assert.False(app.Ads.BannerShown);
        }

        [Fact]
        public void AProviderWithoutABannerKeepsNoRoomForOne()
        {
            var app = new AppServices(new MemorySaveStore(), FakeClock.LocalNoon(2026, 1, 5), new DoubleAds(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()));
            Assert.False(app.Ads.BannerAllowed);
            app.Ads.SetBanner(true);
            Assert.False(app.Ads.BannerShown);
        }

        [Fact]
        public void AFailedInterstitialKeepsTheSubmitCount()
        {
            var (app, ads, _, _) = Build();
            for (int i = 0; i < 5; i++) app.Cases.MarkSolved("c" + i);
            app.Ads.RecordSubmit();
            app.Ads.RecordSubmit();
            ads.NextResult = AdResult.Failed;
            app.Ads.ShowInterstitial(AdPlacement.AfterSubmit, null);
            Assert.Equal(2, app.Progress.Data.SubmitsSinceInterstitial);
        }

        [Fact]
        public void VersionOneAdCountersMoveToPerPlacementCounts()
        {
            var save = new MemorySaveStore
            {
                Saved = new PlayerProgress { Version = 1, HeartAdsDay = "2026-01-05", HeartAdsUsed = 4, ShopAdsDay = "2026-01-05", ShopAdsUsed = 5 },
            };
            var (app, _, _, _) = Build(save);
            Assert.Equal(PlayerProgress.CurrentVersion, app.Progress.Data.Version);
            Assert.Equal(6, app.Ads.LeftToday(AdPlacement.Hearts));
            Assert.Equal(0, app.Ads.LeftToday(AdPlacement.ShopHints));
            Assert.Equal(0, app.Progress.Data.HeartAdsUsed);
        }
    }
}
