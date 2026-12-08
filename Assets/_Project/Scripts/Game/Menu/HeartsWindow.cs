using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    public class HeartsParam
    {
        public Action OnGotHeart;  // the player now has a heart: carry on with what they were doing
        public Action OnClosed;    // closed without one
    }

    // S08 hearts popup: "Out of hearts" at zero, "Hearts" when opened from the header. Countdown to the next heart
    // and to full, a rewarded ad for +1 heart (limited per day), and three packs: refill, unlimited 1 hour, 24 hours.
    // What arrives flies to the popup's own counter, or to the screen underneath when the popup closes to let the
    // player carry on (out of hearts in a case).
    public class HeartsWindow : UIBaseWindow
    {
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _count;
        [SerializeField] private TextMeshProUGUI _next;
        [SerializeField] private TextMeshProUGUI _full;
        [SerializeField] private Button _ad;
        [SerializeField] private TextMeshProUGUI _adsLeft;
        [SerializeField] private ProductButton[] _packs;
        [SerializeField] private Button _close;
        [SerializeField] private Button _closeX;

        private HeartsParam _param;
        private SecondTick _tick;
        private string _choice;     // analytics, when opened at zero hearts: what the player did, sent on close

        protected override void OnInit()
        {
            _ad.OnClicked(WatchAd);
            foreach (ProductButton pack in _packs) pack.Init(Services, OnBought);
            _close.OnClicked(OnBack);
            _closeX.OnClicked(OnBack);
            RewardFly.Changed += Refresh;
            RewardFly.Register(RewardKind.Heart, (RectTransform)_count.transform.parent);
        }

        private void OnDestroy()
        {
            RewardFly.Changed -= Refresh;
            RewardFly.Unregister(RewardKind.Heart, (RectTransform)_count.transform.parent);
        }

        protected override void OnShow(object param)
        {
            _param = param as HeartsParam;
            _choice = Services.Hearts.CanPlay ? null : GameEvents.ChoiceClose;
            _title.text = Strings.Get(Services.Hearts.CanPlay ? "hearts.title" : "hearts.title_out");
            Refresh();
        }

        public override void OnBack()
        {
            Action closed = _param?.OnClosed;
            _param = null;
            UIManager.Instance.Hide(UiName);
            closed?.Invoke();
        }

        protected override void OnHide()
        {
            if (_choice != null) GameEvents.OutOfHeartsClosed(_choice);
            _choice = null;
        }

        private void WatchAd()
        {
            Services.Ads.Watch(AdPlacement.Hearts, watch =>
            {
                if (watch.Result != AdResult.Rewarded) { Refresh(); Notices.Ad(watch.Result); return; }
                if (_choice != null) _choice = GameEvents.ChoiceAd;
                Action got = _param?.OnGotHeart;
                if (got != null)
                {
                    _param = null;
                    UIManager.Instance.Hide(UiName);
                    got();
                }
                RewardFly.Play(RewardKind.Heart, _ad.transform, watch.Amount);
            });
        }

        // Hearts to play with now: close and carry on, like the ad does.
        private void OnBought(PurchaseResult result)
        {
            if (result.Outcome == PurchaseOutcome.Granted && _choice != null) _choice = GameEvents.ChoiceBuy;
            Action got = _param?.OnGotHeart;
            if (result.Outcome != PurchaseOutcome.Granted || got == null) { Refresh(); return; }
            _param = null;
            UIManager.Instance.Hide(UiName);
            got();
        }

        private void Update()
        {
            if (!_tick.Next()) return;
            Refresh();
        }

        private void Refresh()
        {
            HeartService hearts = Services.Hearts;
            _count.text = (hearts.Current - RewardFly.Pending(RewardKind.Heart)).ToString();
            TimeSpan? next = hearts.NextHeartIn;
            _next.text = next.HasValue ? Strings.Format("hearts.next", TimeText.Format(next.Value)) : Strings.Get("hearts.full");
            _full.text = hearts.FullIn.HasValue ? Strings.Format("hearts.full_in", TimeText.Format(hearts.FullIn.Value)) : "";
            AdsService ads = Services.Ads;
            Notices.AdButton(_ad, _adsLeft, ads, AdPlacement.Hearts,
                Strings.Format("hearts.ads_left", ads.LeftToday(AdPlacement.Hearts), ads.PerDay(AdPlacement.Hearts)));
            foreach (ProductButton pack in _packs) pack.Refresh();
        }
    }
}
