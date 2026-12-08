using UnityEngine;

namespace CaseDoku.UI
{
    public enum Haptic
    {
        None,
        Light,    // a tick: a person or an X lands on a cell, a reward lands
        Medium,   // a knock: a wrong move, an unlock
        Heavy,    // a thump: the HARD CASE seal
        Success,  // two rising taps: case solved
        Failure   // two even knocks: wrong answer
    }

    // Short vibrations. Haptics.Play(Haptic.X) from anywhere; SoundPlayer also plays the one set for each sound.
    // Follows the Vibration setting (AppRoot keeps Enabled in sync), independent of the Sound setting.
    //
    // Android: short pulses with a strength (VibrationEffect, Android 8+); Android 7 gets the same lengths at
    // full strength. Unity's Handheld.Vibrate is about half a second, far too long for a tap, so it is only the
    // last fallback (it also makes Unity add the VIBRATE permission to the build).
    // iOS: Handheld.Vibrate is all Unity offers without a native plugin, so only Heavy and Failure use it.
    // Editor: nothing vibrates; Last shows what would have.
    public static class Haptics
    {
        public static bool Enabled { get; set; } = true;

        // The last haptic asked for while enabled (for tests in the editor).
        public static Haptic Last { get; private set; }

        public static void Play(Haptic haptic)
        {
            if (!Enabled || haptic == Haptic.None) return;
            Last = haptic;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidVibrator.Play(haptic);
#elif UNITY_IOS && !UNITY_EDITOR
            if (haptic == Haptic.Heavy || haptic == Haptic.Failure) Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static class AndroidVibrator
        {
            private static AndroidJavaObject _vibrator;
            private static AndroidJavaClass _effect;   // android.os.VibrationEffect, Android 8+ only
            private static bool _initDone;
            private static bool _broken;

            public static void Play(Haptic haptic)
            {
                if (_broken) return;
                try
                {
                    Init();
                    if (_vibrator == null) return;
                    (long[] timings, int[] strengths) = Pattern(haptic);
                    if (_effect != null)
                    {
                        AndroidJavaObject effect = timings.Length == 1
                            ? _effect.CallStatic<AndroidJavaObject>("createOneShot", timings[0], strengths[0])
                            : _effect.CallStatic<AndroidJavaObject>("createWaveform", timings, strengths, -1);
                        _vibrator.Call("vibrate", effect);
                    }
                    else if (timings.Length == 1) _vibrator.Call("vibrate", timings[0]);
                    else _vibrator.Call("vibrate", timings, -1);
                }
                catch (System.Exception e)
                {
                    _broken = true;
                    Debug.LogWarning("[Haptics] Vibrator failed, falling back to Handheld.Vibrate: " + e.Message);
                    if (haptic == Haptic.Heavy || haptic == Haptic.Failure) Handheld.Vibrate();
                }
            }

            // Off/on times in ms and strengths 1-255 (a waveform starts with a 0 ms off step).
            private static (long[], int[]) Pattern(Haptic haptic)
            {
                switch (haptic)
                {
                    case Haptic.Light: return (new long[] { 12 }, new[] { 80 });
                    case Haptic.Medium: return (new long[] { 25 }, new[] { 160 });
                    case Haptic.Heavy: return (new long[] { 45 }, new[] { 255 });
                    case Haptic.Success: return (new long[] { 0, 20, 70, 35 }, new[] { 0, 120, 0, 230 });
                    default: return (new long[] { 0, 40, 80, 40 }, new[] { 0, 200, 0, 200 }); // Failure
                }
            }

            private static void Init()
            {
                if (_initDone) return;
                _initDone = true;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator"))
                {
                    _vibrator = null;
                    return;
                }
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    if (version.GetStatic<int>("SDK_INT") >= 26) _effect = new AndroidJavaClass("android.os.VibrationEffect");
            }
        }
#endif
    }
}
