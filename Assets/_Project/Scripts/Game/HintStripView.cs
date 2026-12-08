using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // The revealed hints above the board (tab Hint H02): chips flow left to right and wrap;
    // short facts share a line. Past MaxLines the strip scrolls and glides to the newest chip.
    public class HintStripView : MonoBehaviour
    {
        public const float Gap = 10f;
        private const int MaxLines = 2;

        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private HintChipView _chipPrefab;

        private readonly List<HintChipView> _chips = new List<HintChipView>();
        private int _lines;

        // Height the strip takes on screen (0 with no hints).
        public float VisibleHeight => _lines == 0 ? 0f : LinesHeight(Mathf.Min(_lines, MaxLines));

        public void Clear()
        {
            foreach (HintChipView chip in _chips) Destroy(chip.gameObject);
            _chips.Clear();
            _lines = 0;
            Resize();
        }

        public void Add(ClueData hint, Board board, bool animate)
        {
            RectTransform content = _scroll.content;
            float width = ((RectTransform)_scroll.transform).rect.width;
            HintChipView chip = Instantiate(_chipPrefab, content, false);
            float w = chip.Setup(hint, board, width);

            // Next to the last chip if it fits, otherwise on a new line.
            float x = 0f;
            if (_chips.Count > 0)
            {
                var last = (RectTransform)_chips[_chips.Count - 1].transform;
                float right = last.anchoredPosition.x + last.sizeDelta.x + Gap;
                if (right + w <= width) x = right;
            }
            if (_chips.Count == 0 || x == 0f) _lines++;
            var rect = (RectTransform)chip.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -LinesHeight(_lines - 1) - (_lines > 1 ? Gap : 0f));
            _chips.Add(chip);
            Resize();

            if (!animate) return;
            rect.localScale = Vector3.one * 0.6f;
            rect.DOScale(1f, 0.3f).SetEase(Ease.OutBack).LinkTo(rect);
            chip.TypeOut(0.15f);
            _scroll.StopMovement();
            content.DOKill();
            float bottom = Mathf.Max(0f, content.sizeDelta.y - VisibleHeight);
            content.DOAnchorPosY(bottom, 0.25f).SetEase(Ease.OutQuad).LinkTo(content);
        }

        private void Resize()
        {
            var view = (RectTransform)_scroll.transform;
            view.sizeDelta = new Vector2(view.sizeDelta.x, VisibleHeight);
            _scroll.content.sizeDelta = new Vector2(0f, _lines == 0 ? 0f : LinesHeight(_lines));
            _scroll.vertical = _lines > MaxLines;
            if (_lines <= MaxLines) _scroll.content.anchoredPosition = Vector2.zero;
        }

        private static float LinesHeight(int lines) => lines <= 0 ? 0f : lines * HintChipView.Height + (lines - 1) * Gap;
    }
}
