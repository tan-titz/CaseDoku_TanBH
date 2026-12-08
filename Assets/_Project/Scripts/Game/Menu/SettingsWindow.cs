using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S14 Settings sheet. Every switch writes straight to SettingsService (which saves).
    // Upgrade: Remove ads (price, then "Owned") and Restore purchases (asks the store to resend non-consumables; Apple
    // requires the button). How to play (S05) and the Tutorial pages (S15) open over the sheet.
    public class SettingsWindow : UIBaseWindow
    {
        [SerializeField] private Button _close;           // the dim area above the sheet
        [SerializeField] private Button _language;
        [SerializeField] private TextMeshProUGUI _languageValue;
        [SerializeField] private ToggleView _sound;
        [SerializeField] private ToggleView _haptics;
        [SerializeField] private ToggleView _autoMark;
        [SerializeField] private Button _howToPlay;
        [SerializeField] private Button _tutorial;
        [SerializeField] private ProductButton _removeAds;
        [SerializeField] private Button _restore;
        [SerializeField] private TextMeshProUGUI _restoreValue;
        [SerializeField] private TextMeshProUGUI _version;

        protected override void OnInit()
        {
            SettingsService s = Services.Settings;
            _close.OnClicked(() => UIManager.Instance.Hide(UiName));
            _language.OnClicked(() => s.Language = s.Language == Lang.En ? Lang.Vi : Lang.En);
            _sound.Init(s.Sound, on => s.Sound = on);
            _haptics.Init(s.Vibration, on =>
            {
                s.Vibration = on;
                Haptics.Play(Haptic.Medium); // turning it on gives a buzz, so the player feels it works
            });
            _autoMark.Init(s.AutoMark, on => s.AutoMark = on);
            _howToPlay.OnClicked(() => UIManager.Instance.Show(UiName.HowToPlay));
            _tutorial.OnClicked(() => UIManager.Instance.Show(UiName.Tutorial));
            _removeAds.Init(Services);
            _restore.OnClicked(Restore);
            s.Changed += Refresh;
            Services.Shop.Changed += Refresh;
        }

        private void OnDestroy()
        {
            if (Services == null) return;
            Services.Settings.Changed -= Refresh;
            Services.Shop.Changed -= Refresh;
        }

        protected override void OnShow(object param)
        {
            _restoreValue.text = "";
            Refresh();
        }

        private void Restore()
        {
            _restore.interactable = false;
            Services.Shop.Restore(ok =>
            {
                _restore.interactable = true;
                _restoreValue.text = Strings.Get(ok ? "settings.restored" : "settings.restore_failed");
            });
        }

        private void Refresh()
        {
            SettingsService s = Services.Settings;
            _languageValue.text = Strings.Get("settings.language_value");
            _sound.Set(s.Sound, false);
            _haptics.Set(s.Vibration, false);
            _autoMark.Set(s.AutoMark, false);
            _removeAds.Refresh();
            _version.text = Application.version;
        }
    }
}
