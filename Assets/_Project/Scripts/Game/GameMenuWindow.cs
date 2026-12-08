using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    public class GameMenuParam
    {
        public string CaseLine;   // "Case #06 · Easy · Clock paused at 1:32"
        public bool CostsHeart;   // someone is on the board: Replay and Home cost a heart (T06)
        public Action OnReplay;
        public Action OnHome;
    }

    // S14-G: the gear in the game's top bar. The case clock stops while it is open (any popup stops it).
    // The everyday switches (sound, haptics, auto-mark), How to play, and the case itself: Replay, Home, Resume.
    // Language, purchases and the version stay in the Home Settings sheet.
    public class GameMenuWindow : UIBaseWindow
    {
        [SerializeField] private Button _dim;
        [SerializeField] private Button _close;
        [SerializeField] private TextMeshProUGUI _caseLine;
        [SerializeField] private ToggleView _sound;
        [SerializeField] private ToggleView _haptics;
        [SerializeField] private ToggleView _autoMark;
        [SerializeField] private Button _howToPlay;
        [SerializeField] private Button _replay;
        [SerializeField] private Button _home;
        [SerializeField] private GameObject _heartNote;
        [SerializeField] private Button _resume;

        private GameMenuParam _param;

        protected override void OnInit()
        {
            SettingsService s = Services.Settings;
            _dim.OnClicked(Close);
            _close.OnClicked(Close);
            _resume.OnClicked(Close);
            _sound.Init(s.Sound, on => s.Sound = on);
            _haptics.Init(s.Vibration, on =>
            {
                s.Vibration = on;
                Haptics.Play(Haptic.Medium); // turning it on gives a buzz, so the player feels it works
            });
            _autoMark.Init(s.AutoMark, on => s.AutoMark = on);
            _howToPlay.OnClicked(() => UIManager.Instance.Show(UiName.HowToPlay));
            _replay.OnClicked(() => Leave(_param?.OnReplay));
            _home.OnClicked(() => Leave(_param?.OnHome));
        }

        protected override void OnShow(object param)
        {
            _param = param as GameMenuParam;
            _caseLine.text = _param?.CaseLine ?? "";
            _heartNote.SetActive(_param != null && _param.CostsHeart);
            SettingsService s = Services.Settings;
            _sound.Set(s.Sound, false);
            _haptics.Set(s.Vibration, false);
            _autoMark.Set(s.AutoMark, false);
        }

        private void Close() => UIManager.Instance.Hide(UiName);

        // The menu closes first, so the confirm dialog (or the restarted case) shows on its own.
        private void Leave(Action then)
        {
            Close();
            then?.Invoke();
        }
    }
}
