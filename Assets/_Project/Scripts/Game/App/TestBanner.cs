using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // The test ads' banner (PreviewAdService): a 320x50 dp strip in BannerArea on its own overlay canvas, above every
    // window and catching taps like a native banner. Made in code, so it needs no prefab and no Build Scene.
    public sealed class TestBanner : MonoBehaviour
    {
        private RectTransform _strip;
        private Text _label;
        private Rect _safe;
        private Vector2Int _screen;

        public static TestBanner Create()
        {
            var root = new GameObject("TestBanner", typeof(Canvas), typeof(GraphicRaycaster));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000; // a native banner draws over the whole app

            var strip = new GameObject("Strip", typeof(RectTransform), typeof(Image));
            strip.transform.SetParent(root.transform, false);
            strip.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f, 0.92f);

            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(strip.transform, false);
            var text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = "TEST BANNER 320x50";
            text.raycastTarget = false;
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

            var banner = root.AddComponent<TestBanner>();
            banner._strip = (RectTransform)strip.transform;
            banner._label = text;
            banner.Place();
            return banner;
        }

        // Follows the Game view size and safe area, as the real banner follows the phone.
        private void Update()
        {
            if (Screen.safeArea != _safe || Screen.width != _screen.x || Screen.height != _screen.y) Place();
        }

        private void Place()
        {
            _safe = Screen.safeArea;
            _screen = new Vector2Int(Screen.width, Screen.height);
            // The canvas has no scaler, so its units are screen pixels.
            _strip.anchorMin = _strip.anchorMax = new Vector2(0.5f, 0f);
            _strip.pivot = new Vector2(0.5f, 0f);
            _strip.sizeDelta = new Vector2(BannerArea.WidthPx, BannerArea.HeightPx);
            _strip.anchoredPosition = new Vector2(0f, _safe.yMin);
            _label.fontSize = Mathf.RoundToInt(16f * BannerArea.Density);
        }
    }
}
