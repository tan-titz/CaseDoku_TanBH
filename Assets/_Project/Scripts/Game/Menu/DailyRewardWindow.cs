using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S21 "Daily complete!" over the Solved screen. The reward is already paid when the Daily is solved
    // (DailyService.Complete); CLAIM only closes the popup, and the Daily tab then shows the reward landing.
    // Entrance (step 9b wave 2): a paper sunburst turns behind the rewards, the rewards pop out
    // with a puff of paper, the hint count runs up, and CLAIM breathes.
    public class DailyRewardWindow : UIBaseWindow
    {
        private const float PairOffset = 190f; // hint and unlimited circles side by side on day 7
        private const float RaySpeed = -12f;   // degrees per second

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _day;
        [SerializeField] private RectTransform _rays;
        [SerializeField] private RectTransform _hintItem;
        [SerializeField] private TextMeshProUGUI _hintText;
        [SerializeField] private RectTransform _unlimitedItem;
        [SerializeField] private TextMeshProUGUI _unlimitedText;
        [SerializeField] private TextMeshProUGUI _note;
        [SerializeField] private Button _claim;
        [SerializeField] private BurstView _burst;

        protected override void OnInit() => _claim.OnClicked(OnBack);

        protected override void OnShow(object param)
        {
            var r = (DailyReward)param;
            int length = Services.Daily.Rules.StreakLength;
            bool unlimited = r.Unlimited > System.TimeSpan.Zero;
            _day.text = Strings.Format("daily.reward_day", r.Day, length);
            _unlimitedItem.gameObject.SetActive(unlimited);
            _unlimitedText.text = Strings.Format("daily.reward_unlimited", (int)r.Unlimited.TotalHours);
            Vector2 at = _hintItem.anchoredPosition;
            _hintItem.anchoredPosition = new Vector2(unlimited ? -PairOffset : 0f, at.y);
            _note.text = r.Day >= length
                ? Strings.Format("daily.reward_cycle", r.Streak)
                : Strings.Format("daily.reward_next", r.Day + 1);
            Play(r.Hints, unlimited);
        }

        public override void OnBack()
        {
            _claim.transform.DOKill();
            _claim.transform.localScale = Vector3.one;
            UIManager.Instance.Hide(UiName);
        }

        private void Play(int hints, bool unlimited)
        {
            UiFx.PopIn(_title.transform, 0.05f, 0.35f, 0.6f);
            UiFx.PopIn(_rays, 0.1f, 0.6f);
            UiFx.PopIn(_hintItem, 0.25f, 0.35f);
            if (unlimited) UiFx.PopIn(_unlimitedItem, 0.35f, 0.35f);
            DOVirtual.DelayedCall(0.35f, () =>
            {
                SoundPlayer.Play(Sfx.Gift);
                _burst.Play(_rays.position, 14, 300f);
            }, true).SetLink(gameObject);
            UiFx.CountUp(_hintText, 0f, hints, 0.5f, v => Strings.Format("daily.reward_hints", Mathf.RoundToInt(v)), 0.35f);
            UiFx.Breathe(_claim.transform, 0.9f);
        }

        private void Update() => _rays.Rotate(0f, 0f, RaySpeed * Time.unscaledDeltaTime);
    }
}
