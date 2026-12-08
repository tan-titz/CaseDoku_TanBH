using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    public class AdPreviewParam
    {
        public bool Rewarded;
        public string Placement;
        public Action<AdResult> Done;
    }

    // The "test ad" PreviewAdService shows in place of a real one: which kind and placement, a countdown, then Close.
    // A rewarded one can be skipped before the end (no reward), like closing a real ad early. Back does nothing.
    public class AdPreviewWindow : UIBaseWindow
    {
        private const float Seconds = 3f;

        [SerializeField] private TextMeshProUGUI _kind;
        [SerializeField] private TextMeshProUGUI _countdown;
        [SerializeField] private Button _close;
        [SerializeField] private Button _skip;

        private AdPreviewParam _param;
        private float _left;

        protected override void OnInit()
        {
            _close.OnClicked(() => Finish(_param.Rewarded ? AdResult.Rewarded : AdResult.Closed));
            _skip.OnClicked(() => Finish(AdResult.Closed));
        }

        protected override void OnShow(object param)
        {
            _param = (AdPreviewParam)param;
            _left = Seconds;
            _kind.text = Strings.Format(_param.Rewarded ? "ad.rewarded" : "ad.interstitial", _param.Placement);
            _countdown.text = Mathf.CeilToInt(_left).ToString();
            _close.gameObject.SetActive(false);
            _skip.gameObject.SetActive(_param.Rewarded);
        }

        public override void OnBack() { }

        private void Update()
        {
            if (_param == null || _left <= 0f) return;
            _left -= Time.unscaledDeltaTime;
            if (_left > 0f)
            {
                _countdown.text = Mathf.CeilToInt(_left).ToString();
                return;
            }
            _countdown.text = "";
            _skip.gameObject.SetActive(false);
            _close.gameObject.SetActive(true);
        }

        private void Finish(AdResult result)
        {
            if (_param == null) return;
            Action<AdResult> done = _param.Done;
            _param = null;
            UIManager.Instance.Hide(UiName);
            done?.Invoke(result);
        }
    }
}
