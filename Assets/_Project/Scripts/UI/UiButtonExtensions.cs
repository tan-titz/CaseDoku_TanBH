using System;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    public static class UiButtonExtensions
    {
        // Two taps closer than this count as one, so a fast double tap cannot open a window twice
        // or submit twice.
        private const float RepeatGuardSeconds = 0.25f;

        // Menu buttons bind through here so the click feedback and the double-tap guard live in one place.
        public static void OnClicked(this Button button, Action action) => button.OnClicked(action, Sfx.Click);

        // Same, with its own sound instead of the plain click (tools, for example).
        public static void OnClicked(this Button button, Action action, Sfx sound)
        {
            float last = float.NegativeInfinity;
            button.onClick.AddListener(() =>
            {
                float now = Time.unscaledTime;
                if (now - last < RepeatGuardSeconds) return;
                last = now;
                SoundPlayer.Play(sound);
                action?.Invoke();
            });
        }

        // A tab, tool or filter drawn as a paper card: yellow while it is the one picked.
        public static void ShowSelected(this Button button, bool selected) =>
            ((Image)button.targetGraphic).sprite = Theme.Current.Card(selected);
    }
}
