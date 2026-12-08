using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // Bottom bar with equal tabs. The selected tab rises onto a raised yellow tile; the tile slides to whichever tab
    // is picked, and the pages slide sideways the same way. Adding a tab is one more entry in the list.
    // The icon bounces when its tab is picked, and again when the open tab is tapped (Reselected).
    public class NavBar : MonoBehaviour
    {
        [Serializable]
        public struct Tab
        {
            public Button Button;
            public RectTransform Page;
            public CanvasGroup Group;
            public RectTransform Content;  // icon and label; lifted and enlarged when selected
            public Graphic[] Tinted;       // icon and label colours
        }

        [SerializeField] private List<Tab> _tabs = new();
        [SerializeField] private RectTransform _selector;   // the raised tile shared by all tabs
        [SerializeField] private Color _tintOff = Color.white;
        [SerializeField] private Color _tintOn = Color.black;
        [SerializeField] private float _lift = 44f;
        [SerializeField] private float _selectedScale = 1.2f;
        [SerializeField] private float _slideDuration = 0.25f;

        private int _current = -1;
        private Tween _showTween;
        private Tween _closeTween;

        public int Current => _current;

        public event Action<int> Changed;
        public event Action<int> Reselected;  // the open tab was tapped again

        // Call once, from the owning window's OnInit.
        public void Init()
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                int index = i;
                _tabs[i].Button.OnClicked(() => Select(index));
            }
        }

        // Jumps straight to a tab, without any animation.
        public void Open(int index)
        {
            _current = -1;
            Select(index, animate: false);
        }

        public void Select(int index)
        {
            if (index == _current)
            {
                Bounce(_tabs[index]);
                Reselected?.Invoke(index);
                return;
            }
            Select(index, _current >= 0);
        }

        private void Select(int index, bool animate)
        {
            if (index == _current) return;

            _showTween?.Kill();
            _closeTween?.Kill();
            int previous = _current;
            _current = index;

            MoveSelector(index, animate);
            for (int i = 0; i < _tabs.Count; i++)
            {
                Raise(_tabs[i], i == index, animate);
                if (i != index && i != previous)
                    _tabs[i].Page.gameObject.SetActive(false);
            }

            Tab next = _tabs[index];
            if (animate) Bounce(next);
            next.Page.gameObject.SetActive(true);
            UiAnimations.Reset(next.Page, next.Group);
            Changed?.Invoke(index);

            if (!animate || previous < 0) return;

            // A tab to the right comes in from the right and pushes the old page out to the left.
            bool movingRight = index > previous;
            IUiAnimation showAnimation = movingRight ? UiAnimations.SlideRight : UiAnimations.SlideLeft;
            IUiAnimation closeAnimation = movingRight ? UiAnimations.SlideLeft : UiAnimations.SlideRight;

            Tab old = _tabs[previous];
            UiAnimations.Reset(old.Page, old.Group);
            _showTween = showAnimation.PlayShow(next.Page, next.Group, _slideDuration);
            _closeTween = closeAnimation.PlayClose(old.Page, old.Group, _slideDuration)
                .OnComplete(() => old.Page.gameObject.SetActive(false));
        }

        private static void Bounce(Tab tab)
        {
            if (tab.Tinted != null && tab.Tinted.Length > 0 && tab.Tinted[0] != null) UiFx.Squash(tab.Tinted[0].transform);
        }

        private void MoveSelector(int index, bool animate)
        {
            if (_selector == null) return;
            float x = ((RectTransform)_tabs[index].Button.transform).anchoredPosition.x;
            _selector.DOKill();
            if (animate) _selector.DOAnchorPosX(x, _slideDuration).SetEase(Ease.OutBack).LinkTo(_selector);
            else _selector.anchoredPosition = new Vector2(x, _selector.anchoredPosition.y);
        }

        private void Raise(Tab tab, bool on, bool animate)
        {
            float y = on ? _lift : 0f;
            float scale = on ? _selectedScale : 1f;
            Color color = on ? _tintOn : _tintOff;

            RectTransform content = tab.Content;
            if (content != null)
            {
                content.DOKill();
                if (animate)
                {
                    content.DOAnchorPosY(y, _slideDuration).SetEase(Ease.OutQuad).LinkTo(content);
                    content.DOScale(scale, _slideDuration).SetEase(Ease.OutQuad).LinkTo(content);
                }
                else
                {
                    content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);
                    content.localScale = Vector3.one * scale;
                }
            }

            if (tab.Tinted == null) return;
            foreach (Graphic g in tab.Tinted)
            {
                if (g == null) continue;
                g.DOKill();
                if (animate) g.DOColor(color, _slideDuration).LinkTo(g);
                else g.color = color;
            }
        }
    }
}
