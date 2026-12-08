using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Where an ad is shown (sheet tab Kiếm tiền, A01 to A04). Also the placement name passed to the SDK.
    public static class AdPlacement
    {
        public const string HintPopup = "hint_popup";   // A01: 1 hint, used at once; no daily limit
        public const string ShopHints = "shop_hints";   // A02: 2 hints, 5 a day
        public const string Hearts = "hearts";          // A03: 1 heart, 10 a day
        public const string AfterSubmit = "after_submit"; // A04: interstitial
    }

    // Ad numbers from the sheet (tab Kiếm tiền, ad table). PerDay 0 = no limit.
    public sealed class AdRules
    {
        public readonly Dictionary<string, (int reward, int perDay)> Rewarded = new Dictionary<string, (int, int)>
        {
            { AdPlacement.HintPopup, (1, 0) },
            { AdPlacement.ShopHints, (2, 5) },
            { AdPlacement.Hearts, (1, 10) },
        };

        public int InterstitialEverySubmits = 2;  // A04: after every 2 Submits, wrong ones too
        public int InterstitialFromSolved = 5;    // A04: only once 5 cases are solved
        public TimeSpan Cooldown = TimeSpan.FromSeconds(60); // proposed: no interstitial within a minute of any ad
    }

    // What one rewarded ad gave: Amount hints or hearts (0 unless Rewarded).
    public sealed class AdWatch
    {
        public AdResult Result;
        public int Amount;
    }

    // What a rewarded-ad button can do right now (S24): Ready to tap; NoneLeft (today's turns are used); NotLoaded (the
    // SDK has no ad yet: the button dims and says so, and the screen asks again while it is open); Busy (one is playing).
    public enum AdOffer { Ready, NoneLeft, NotLoaded, Busy }

    // Why an interstitial was not shown (the first rule that stopped it), for tests and the log.
    public enum InterstitialBlock { None, NoAds, TooEarly, NotYet, Cooldown, NotReady, Busy }

    // The one place for ad rules, between the game and the SDK (IAdService). Rewarded ads: the daily limit per placement,
    // and the reward handed out here when the SDK says it was earned (saved with the count). Interstitials: every rule
    // that may hold one back, checked in one place. Remove ads stops interstitials only.
    public sealed class AdsService
    {
        private readonly ProgressStore _store;
        private readonly IClock _clock;
        private readonly WalletService _wallet;
        private readonly HeartService _hearts;
        private readonly Func<bool> _noAds;
        private readonly Func<int> _solved;
        private DateTime _lastAdUtc = DateTime.MinValue;
        private bool _busy;

        public IAdService Provider { get; }
        public AdRules Rules { get; }

        public event Action Changed;

        public AdsService(ProgressStore store, IClock clock, IAdService provider, WalletService wallet, HeartService hearts,
            Func<bool> noAds, Func<int> solved, AdRules rules = null)
        {
            _store = store;
            _clock = clock;
            Provider = provider;
            _wallet = wallet;
            _hearts = hearts;
            _noAds = noAds;
            _solved = solved;
            Rules = rules ?? new AdRules();
        }

        private PlayerProgress Data => _store.Data;

        // ── Rewarded ──

        public int Reward(string placement) => Rules.Rewarded[placement].reward;

        public int PerDay(string placement) => Rules.Rewarded[placement].perDay;

        public int LeftToday(string placement)
        {
            int perDay = PerDay(placement);
            return perDay <= 0 ? int.MaxValue : Math.Max(0, perDay - UsedToday(placement));
        }

        public bool CanWatch(string placement) => !_busy && LeftToday(placement) > 0;

        public AdOffer Offer(string placement) =>
            LeftToday(placement) <= 0 ? AdOffer.NoneLeft
            : _busy ? AdOffer.Busy
            : !Provider.RewardedReady ? AdOffer.NotLoaded
            : AdOffer.Ready;

        // Shows a rewarded ad; on Rewarded, counts it and hands out the reward before `done` (one save for both).
        public void Watch(string placement, Action<AdWatch> done)
        {
            if (!CanWatch(placement)) { done?.Invoke(new AdWatch { Result = AdResult.Failed }); return; }
            if (!Provider.RewardedReady) { done?.Invoke(new AdWatch { Result = AdResult.Failed }); return; }
            _busy = true;
            Provider.ShowRewarded(placement, Once<AdResult>(result =>
            {
                _busy = false;
                _lastAdUtc = _clock.UtcNow;
                GameEvents.RewardedAd(placement, result);
                var watch = new AdWatch { Result = result };
                if (result == AdResult.Rewarded)
                {
                    Count(placement);
                    watch.Amount = Grant(placement);
                    Changed?.Invoke();
                }
                done?.Invoke(watch);
            }));
        }

        // An SDK that calls back twice must not grant twice (AdsKit makes every show callback fire exactly once).
        private static Action<T> Once<T>(Action<T> action)
        {
            bool called = false;
            return value =>
            {
                if (called) return;
                called = true;
                action(value);
            };
        }

        private int Grant(string placement)
        {
            int amount = Reward(placement);
            if (placement == AdPlacement.Hearts) _hearts.Add(amount); // saves
            else _wallet.AddHints(amount);                             // saves
            return amount;
        }

        private int UsedToday(string placement)
        {
            AdCount c = Find(placement);
            return c != null && c.Day == Today ? c.Used : 0;
        }

        // Counted without saving; the grant right after saves.
        private void Count(string placement)
        {
            AdCount c = Find(placement);
            if (c == null) Data.AdCounts.Add(c = new AdCount { Placement = placement });
            if (c.Day != Today) { c.Day = Today; c.Used = 0; }
            c.Used++;
        }

        private AdCount Find(string placement) => Data.AdCounts.Find(c => c.Placement == placement);

        private string Today => LocalDay.Key(LocalDay.Today(_clock));

        // ── Interstitial (A04) ──

        // Editor debug menu only: forget the last ad, so the cooldown does not hold the next interstitial back.
        public void ResetCooldown() => _lastAdUtc = DateTime.MinValue;

        // Every Submit counts, right or wrong.
        public void RecordSubmit()
        {
            Data.SubmitsSinceInterstitial++;
            _store.Save();
        }

        public InterstitialBlock InterstitialBlockedBy()
        {
            if (_noAds()) return InterstitialBlock.NoAds;
            if (_solved() < Rules.InterstitialFromSolved) return InterstitialBlock.TooEarly;
            if (Data.SubmitsSinceInterstitial < Rules.InterstitialEverySubmits) return InterstitialBlock.NotYet;
            if (_clock.UtcNow - _lastAdUtc < Rules.Cooldown) return InterstitialBlock.Cooldown;
            if (_busy) return InterstitialBlock.Busy;
            if (!Provider.InterstitialReady) return InterstitialBlock.NotReady;
            return InterstitialBlock.None;
        }

        // Shows an interstitial if every rule allows it, then `done` (at once when one is held back). A held-back one
        // keeps the Submit count, so it shows at the next chance.
        public InterstitialBlock ShowInterstitial(string placement, Action done)
        {
            InterstitialBlock block = InterstitialBlockedBy();
            if (block != InterstitialBlock.None) { done?.Invoke(); return block; }
            _busy = true;
            Provider.ShowInterstitial(placement, Once<AdResult>(result =>
            {
                _busy = false;
                _lastAdUtc = _clock.UtcNow;
                GameEvents.InterstitialAd(placement, result);
                if (result != AdResult.Failed)
                {
                    Data.SubmitsSinceInterstitial = 0;
                    _store.Save();
                }
                done?.Invoke();
            }));
            return InterstitialBlock.None;
        }

        // ── Banner ──

        private bool _bannerOn;

        // The provider has a banner and Remove ads is not bought. The game screen keeps room for it then, also while
        // a popup hides it or before one has loaded, so the board does not jump.
        public bool BannerAllowed => Provider is IBannerAdService && !_noAds();

        public bool BannerShown => _bannerOn;

        // Shows the banner while `wanted` and allowed, hides it otherwise. Cheap when nothing changes: the game screen
        // calls it every frame (wanted = it is the top window and not the guided case).
        public void SetBanner(bool wanted)
        {
            bool on = wanted && BannerAllowed;
            if (on == _bannerOn) return;
            _bannerOn = on;
            var banner = (IBannerAdService)Provider;
            if (on) banner.ShowBanner();
            else banner.HideBanner();
        }
    }
}
