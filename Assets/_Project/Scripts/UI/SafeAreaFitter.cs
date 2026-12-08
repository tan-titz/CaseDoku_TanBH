using UnityEngine;

namespace CaseDoku.UI
{
    // Keeps a full-screen layer clear of the phone's status bar, camera cut-out and gesture bar (Screen.safeArea).
    // The Figma frames already leave a strip at the top (and a little at the bottom) for those, so the layer only moves
    // in by the part of each inset that is larger than that strip: a phone whose cut-out fits the strip keeps the
    // designed layout, a deeper notch pushes the content down. Values are canvas units (1080 wide).
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private float _reservedTop = 100f;
        [SerializeField] private float _reservedBottom = 20f;

        private Rect _safe;
        private Vector2Int _screen;
        private float _scale;
        private Canvas _canvas;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (_canvas == null) return;
            if (Screen.safeArea != _safe || Screen.width != _screen.x || Screen.height != _screen.y ||
                !Mathf.Approximately(_canvas.scaleFactor, _scale))
                Apply();
        }

        private void Apply()
        {
            if (_canvas == null)
            {
                Canvas parent = GetComponentInParent<Canvas>();
                if (parent == null) return;
                _canvas = parent.rootCanvas;
            }
            _safe = Screen.safeArea;
            _screen = new Vector2Int(Screen.width, Screen.height);
            _scale = _canvas.scaleFactor;
            if (_scale <= 0f || Screen.width <= 0 || Screen.height <= 0) return;

            float top = (Screen.height - _safe.yMax) / _scale;
            float bottom = _safe.yMin / _scale;
            float left = _safe.xMin / _scale;
            float right = (Screen.width - _safe.xMax) / _scale;

            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, Mathf.Max(0f, bottom - _reservedBottom));
            rect.offsetMax = new Vector2(-right, -Mathf.Max(0f, top - _reservedTop));
        }
    }
}
