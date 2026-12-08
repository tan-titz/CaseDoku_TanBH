using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    public class HintsParam
    {
        public Action OnGotHint;  // a hint was added: use it now (H11)
    }

    // S07 "No hints left" sheet: a rewarded ad gives one hint, which flies to the Hint button and is used as it lands.
    // Or buy one of three packs (8, 20, 50): the sheet closes, the hints fly to the Hint button and one is used the same
    // way, since the player tapped Hint for one. Or "Not now".
    public class HintsWindow : UIBaseWindow
    {
        [SerializeField] private Button _ad;
        [SerializeField] private TextMeshProUGUI _adNote;   // "Watch an ad", or "Ad not available" (S24)
        [SerializeField] private ProductButton[] _packs;
        [SerializeField] private Button _notNow;
        [SerializeField] private Button _dim;

        private HintsParam _param;
        private Action _got;
        private string _choice;     // analytics: what the player did here, sent when the sheet closes
        private SecondTick _tick;

        protected override void OnInit()
        {
            _ad.OnClicked(WatchAd);
            foreach (ProductButton pack in _packs) pack.Init(Services, OnBought, UseHint);
            _notNow.OnClicked(OnBack);
            _dim.OnClicked(OnBack);
        }

        protected override void OnShow(object param)
        {
            _param = param as HintsParam;
            _choice = GameEvents.ChoiceClose;
            foreach (ProductButton pack in _packs) pack.Refresh();
            RefreshAd();
        }

        // An ad may finish loading while the sheet is open: ask again once a second.
        private void Update()
        {
            if (!_tick.Next()) return;
            RefreshAd();
        }

        private void RefreshAd() =>
            Notices.AdButton(_ad, _adNote, Services.Ads, AdPlacement.HintPopup, Strings.Get("hints.ad_note"));

        // Closes before the flight; the pack's landing then uses one hint.
        private void OnBought(PurchaseResult result)
        {
            if (result.Outcome != PurchaseOutcome.Granted) return;
            _choice = GameEvents.ChoiceBuy;
            _got = _param?.OnGotHint;
            _param = null;
            UIManager.Instance.Hide(UiName);
        }

        private void UseHint()
        {
            Action got = _got;
            _got = null;
            got?.Invoke();
        }

        public override void OnBack()
        {
            _param = null;
            UIManager.Instance.Hide(UiName);
        }

        protected override void OnHide()
        {
            if (_choice != null) GameEvents.OutOfHintsClosed(_choice);
            _choice = null;
        }

        private void WatchAd()
        {
            Services.Ads.Watch(AdPlacement.HintPopup, watch =>
            {
                if (watch.Result != AdResult.Rewarded) { RefreshAd(); Notices.Ad(watch.Result); return; }
                _choice = GameEvents.ChoiceAd;
                Action got = _param?.OnGotHint;
                _param = null;
                UIManager.Instance.Hide(UiName);
                RewardFly.Play(RewardKind.Hint, _ad.transform, watch.Amount, done: got);
            });
        }
    }
}
