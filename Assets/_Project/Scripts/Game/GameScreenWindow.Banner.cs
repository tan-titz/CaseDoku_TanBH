using CaseDoku.UI;
using UnityEngine;

namespace CaseDoku.Game
{
    // S04 and the banner ad: it shows while the game screen is the top window (any popup, sheet, result screen or
    // full-screen ad hides it, so it never covers their buttons), never in the guided first case, never with Remove
    // ads. The screen keeps a strip at the bottom for it whenever it may show, so the board does not jump.
    public partial class GameScreenWindow
    {
        private void UpdateBanner()
        {
            if (Services == null || UIManager.Instance == null) return;
            Services.Ads.SetBanner(!Guided && UIManager.Instance.Top == this);
        }

        private void HideBanner()
        {
            if (Services != null) Services.Ads.SetBanner(false);
        }

        // Canvas units, measured from the bottom of this window, that the banner covers (0 when it never shows here).
        private float BannerSpace()
        {
            if (Services == null || Guided || !Services.Ads.BannerAllowed) return 0f;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return 0f;
            float scale = canvas.rootCanvas.scaleFactor;
            if (scale <= 0f) return 0f;
            // The window's own bottom edge in screen pixels (the safe area may already lift it). Overlay canvas: no camera.
            var corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);
            float bottomPx = RectTransformUtility.WorldToScreenPoint(null, corners[0]).y;
            return Mathf.Max(0f, BannerArea.TopPx - bottomPx) / scale;
        }
    }
}
