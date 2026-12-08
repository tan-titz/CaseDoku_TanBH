using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // A guided step over a screen: everything is dimmed except a hole around one target, which glows; a paper bubble
    // explains the step; on an action step a hand taps the target. The four dim panels around the hole catch every
    // tap, so only the target can be pressed. On a reading step a full-screen catcher takes any tap and raises
    // Continued instead. The hole follows the target every frame (it may scroll or move with the layout) and glides
    // from one target to the next.
    public class GuideView : MonoBehaviour
    {
        private const float Pad = 12f;          // hole margin around the target
        private const float Gap = 36f;          // bubble to the hole
        private const float HandReach = 250f;   // room the hand takes below the hole
        private const float Edge = 40f;         // bubble to the screen edge
        private const float ContinueDelay = 0.4f;
        private const float Glide = 16f;        // how fast the hole follows (1/s)

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform[] _dims;  // top, bottom, left, right of the hole
        [SerializeField] private Image _ring;
        [SerializeField] private RectTransform _bubble;
        [SerializeField] private TextMeshProUGUI _text;
        [SerializeField] private GameObject _tapLabel;
        [SerializeField] private RectTransform _hand;     // sits on the hole's centre
        [SerializeField] private RectTransform _handArt;  // pivot at the fingertip; bobs
        [SerializeField] private Button _catcher;

        public event Action Continued;

        private RectTransform _rect;
        private readonly List<RectTransform> _targets = new List<RectTransform>();
        private Rect _hole;
        private bool _snap;
        private float _shownAt;
        private readonly Vector3[] _corners = new Vector3[4];

        private void Awake() => Init();

        // The view starts hidden, so Show may come before Awake.
        private void Init()
        {
            if (_rect != null) return;
            _rect = (RectTransform)transform;
            _catcher.onClick.AddListener(OnCatcher);
        }

        // The targets light up as one box around them all (one cell, or a whole room). An action step shows the hand
        // on it and waits for the screen to move on; a reading step goes on with any tap. With no target nothing is
        // lit and the bubble sits in the middle.
        public void Show(IReadOnlyList<RectTransform> targets, string text, bool action)
        {
            Init();
            bool first = !gameObject.activeSelf;
            gameObject.SetActive(true);
            _targets.Clear();
            if (targets != null) _targets.AddRange(targets);
            bool lit = _targets.Count > 0;
            _shownAt = Time.unscaledTime;
            _catcher.gameObject.SetActive(!action);
            _tapLabel.SetActive(!action);
            _ring.gameObject.SetActive(lit);
            _hand.gameObject.SetActive(action && lit);

            _text.text = text;
            float width = _text.rectTransform.rect.width;
            float textHeight = _text.GetPreferredValues(text, width > 0 ? width : 820f, 0f).y;
            float bottom = action ? 40f : 84f; // room for "Tap to continue"
            _bubble.sizeDelta = new Vector2(_bubble.sizeDelta.x, textHeight + 44f + bottom);

            if (first)
            {
                _snap = true;
                _group.alpha = 0f;
                _group.DOKill();
                _group.DOFade(1f, 0.25f).SetUpdate(true).SetLink(gameObject);
                _ring.DOKill();
                _ring.color = new Color(_ring.color.r, _ring.color.g, _ring.color.b, 1f);
                _ring.DOFade(0.35f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
            }
            UpdateLayout(0f);
            UiFx.PopIn(_bubble, 0f, 0.28f, 0.85f);
            if (_hand.gameObject.activeSelf) Tap();
            else _handArt.DOKill(); // the loop would go on running on the hidden hand
        }

        public void Hide()
        {
            _targets.Clear();
            _handArt.DOKill();
            _ring.DOKill();
            gameObject.SetActive(false);
        }

        private void OnCatcher()
        {
            // The catcher is only on during a reading step; a quick double tap must not skip the next one unread.
            if (Time.unscaledTime - _shownAt < ContinueDelay) return;
            Continued?.Invoke();
        }

        // The hand pokes the target, lifts off, and again.
        private void Tap()
        {
            _handArt.DOKill();
            _handArt.localPosition = new Vector3(0f, -46f, 0f);
            _handArt.localScale = Vector3.one;
            DOTween.Sequence()
                .Append(_handArt.DOLocalMoveY(0f, 0.35f).SetEase(Ease.OutQuad))
                .Append(_handArt.DOScale(0.9f, 0.1f))
                .Append(_handArt.DOScale(1f, 0.12f))
                .Append(_handArt.DOLocalMoveY(-46f, 0.4f).SetEase(Ease.InOutQuad))
                .AppendInterval(0.15f)
                .SetLoops(-1)
                .SetUpdate(true)
                .SetTarget(_handArt)
                .SetLink(_handArt.gameObject);
        }

        private void LateUpdate() => UpdateLayout(Time.unscaledDeltaTime);

        private void UpdateLayout(float dt)
        {
            Rect area = _rect.rect;
            Rect goal = _targets.Count > 0 ? LocalRect() : new Rect(area.center, Vector2.zero);
            if (_snap)
            {
                _hole = goal;
                _snap = false;
            }
            else if (dt > 0f)
            {
                float k = 1f - Mathf.Exp(-Glide * dt);
                _hole = new Rect(Vector2.Lerp(_hole.position, goal.position, k), Vector2.Lerp(_hole.size, goal.size, k));
            }

            Rect h = _hole;
            SetRect(_dims[0], area, area.xMin, h.yMax, area.xMax, area.yMax);
            SetRect(_dims[1], area, area.xMin, area.yMin, area.xMax, h.yMin);
            SetRect(_dims[2], area, area.xMin, h.yMin, h.xMin, h.yMax);
            SetRect(_dims[3], area, h.xMax, h.yMin, area.xMax, h.yMax);
            if (_ring.gameObject.activeSelf) SetRect(_ring.rectTransform, area, h.xMin - 6f, h.yMin - 6f, h.xMax + 6f, h.yMax + 6f);
            if (_hand.gameObject.activeSelf) _hand.anchoredPosition = h.center - Anchor(area, _hand);

            // The bubble goes above the target when it fits there, else below it (under the hand, if any). It follows
            // where the hole is going, not where it is, so it does not flip sides while the hole glides.
            float bh = _bubble.rect.height;
            float y;
            if (_targets.Count == 0) y = area.center.y;
            else if (area.yMax - goal.yMax >= bh + Gap + Edge) y = goal.yMax + Gap + bh / 2f;
            else y = goal.yMin - (_hand.gameObject.activeSelf ? HandReach : Gap) - bh / 2f;
            y = Mathf.Clamp(y, area.yMin + Edge + bh / 2f, area.yMax - Edge - bh / 2f);
            _bubble.anchoredPosition = new Vector2(area.center.x, y) - Anchor(area, _bubble);
        }

        // The box around the targets in this view's local space, with the hole's margin.
        private Rect LocalRect()
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (RectTransform target in _targets)
            {
                if (target == null) continue;
                target.GetWorldCorners(_corners);
                Vector2 a = _rect.InverseTransformPoint(_corners[0]);
                Vector2 b = _rect.InverseTransformPoint(_corners[2]);
                min = Vector2.Min(min, Vector2.Min(a, b));
                max = Vector2.Max(max, Vector2.Max(a, b));
            }
            if (min.x > max.x) return new Rect(_rect.rect.center, Vector2.zero);
            min -= new Vector2(Pad, Pad);
            max += new Vector2(Pad, Pad);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // The local point a child's anchoredPosition is measured from.
        private static Vector2 Anchor(Rect area, RectTransform child) =>
            area.min + Vector2.Scale(child.anchorMin, area.size);

        private static void SetRect(RectTransform t, Rect area, float x0, float y0, float x1, float y1)
        {
            t.anchorMin = t.anchorMax = new Vector2(0.5f, 0.5f);
            t.pivot = Vector2.zero;
            t.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
            t.anchoredPosition = new Vector2(x0, y0) - area.center;
        }
    }
}
