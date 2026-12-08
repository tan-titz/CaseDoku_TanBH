using System;
using CaseDoku.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // The top bar of the menu screens: heart pill (tap: hearts popup), refill countdown under it, optional hint pill,
    // optional back button, Settings. Follows the hearts and the wallet as they change; both pills are RewardFly targets.
    public class HeaderView : MonoBehaviour
    {
        [SerializeField] private Button _heartsButton;
        [SerializeField] private TextMeshProUGUI _hearts;
        [SerializeField] private GameObject _heartsInfinity; // replaces the number while hearts are unlimited
        [SerializeField] private TextMeshProUGUI _heartTimer;
        [SerializeField] private TextMeshProUGUI _hints;   // optional
        [SerializeField] private Button _back;             // optional
        [SerializeField] private Button _settings;

        private AppServices _services;
        private SecondTick _tick;

        public void Bind(AppServices services, Action onBack = null)
        {
            _services = services;
            services.Wallet.Changed += Refresh;
            services.Hearts.Changed += Refresh;
            RewardFly.Changed += Refresh;
            RewardFly.Register(RewardKind.Heart, (RectTransform)_heartsButton.transform);
            if (_hints != null) RewardFly.Register(RewardKind.Hint, (RectTransform)_hints.transform.parent);
            _settings.OnClicked(() => UIManager.Instance.Show(UiName.Settings));
            _heartsButton.OnClicked(() => UIManager.Instance.Show(UiName.Hearts));
            if (_back != null && onBack != null) _back.OnClicked(onBack);
            Refresh();
        }

        public void Refresh()
        {
            if (_services == null) return;
            HeartService hearts = _services.Hearts;
            int count = hearts.Current - RewardFly.Pending(RewardKind.Heart);
            ShowHearts(hearts, count, _hearts, _heartsInfinity);
            // Under the pill: time left while unlimited, the next heart while refilling, nothing when full.
            TimeSpan? next = hearts.NextHeartIn;
            _heartTimer.text = hearts.IsUnlimited ? TimeText.Format(hearts.UnlimitedLeft)
                : next.HasValue ? Strings.Format("header.heart_next", TimeText.Format(next.Value))
                : "";
            if (_hints != null) _hints.text = (_services.Wallet.Hints - RewardFly.Pending(RewardKind.Hint)).ToString();
        }

        // A heart pill: "7/10" (the max smaller and muted, the count red at 0), or an infinity sign while unlimited.
        public static void ShowHearts(HeartService hearts, int count, TextMeshProUGUI text, GameObject infinity)
        {
            bool unlimited = hearts.IsUnlimited;
            infinity.SetActive(unlimited);
            text.gameObject.SetActive(!unlimited);
            if (unlimited) return;
            Theme theme = Theme.Current;
            text.color = count == 0 ? theme.colors.accent : theme.colors.ink;
            text.text = $"{count}<size=62%><color=#{ColorUtility.ToHtmlStringRGB(theme.colors.muted)}>/{hearts.Max}</color></size>";
        }

        // The countdown changes every second; refresh only then.
        private void Update()
        {
            if (_services == null) return;
            if (!_tick.Next()) return;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_services == null) return;
            _services.Wallet.Changed -= Refresh;
            _services.Hearts.Changed -= Refresh;
            RewardFly.Changed -= Refresh;
            RewardFly.Unregister(RewardKind.Heart, (RectTransform)_heartsButton.transform);
            if (_hints != null) RewardFly.Unregister(RewardKind.Hint, (RectTransform)_hints.transform.parent);
        }
    }
}
