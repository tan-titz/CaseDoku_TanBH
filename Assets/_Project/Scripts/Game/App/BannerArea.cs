using UnityEngine;

namespace CaseDoku.Game
{
    // Where the banner sits on the phone: a standard 320x50 banner, bottom centre, just above the gesture bar (the
    // bottom of Screen.safeArea), as LevelPlay places it with "respect safe area". The game screen keeps this strip
    // free; the editor's test banner draws itself here.
    public static class BannerArea
    {
        public const float WidthDp = 320f;
        public const float HeightDp = 50f;

        private static float _density;

        // Android's dp scale. The editor has no phone density, so it guesses one from a typical phone width (411 dp).
        public static float Density
        {
            get
            {
                if (Application.isEditor) return Mathf.Max(1f, Screen.width / 411f); // the Game view may be resized
                if (_density <= 0f) _density = AndroidDensity();
                if (_density <= 0f) _density = Screen.dpi > 0f ? Screen.dpi / 160f : Mathf.Max(1f, Screen.width / 411f);
                return _density;
            }
        }

        public static float HeightPx => HeightDp * Density;
        public static float WidthPx => WidthDp * Density;

        // Screen pixels from the bottom of the screen to the top of the banner.
        public static float TopPx => Screen.safeArea.yMin + HeightPx;

        private static float AndroidDensity()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resources = activity.Call<AndroidJavaObject>("getResources"))
                using (var metrics = resources.Call<AndroidJavaObject>("getDisplayMetrics"))
                    return metrics.Get<float>("density");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[CaseDoku] Could not read the display density: " + e.Message);
            }
#endif
            return 0f;
        }
    }
}
