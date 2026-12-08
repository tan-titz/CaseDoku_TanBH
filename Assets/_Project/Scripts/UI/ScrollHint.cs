using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // Tells the player a scroll area has more below: a fade over its bottom edge and a gently bobbing arrow,
    // shown only while the content is taller than the view and not scrolled to the end. Tapping the arrow
    // scrolls down most of a page.
    public class ScrollHint : MonoBehaviour
    {
        private const float EndSlack = 4f;   // px from the end that count as "at the bottom"

        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private GameObject _hint;    // fade + arrow
        [SerializeField] private Button _arrow;
        [SerializeField] private RectTransform _arrowIcon;

        private Tween _bob;
        private float _restY;

        private void Awake()
        {
            _restY = _arrowIcon.anchoredPosition.y;
            _arrow.OnClicked(PageDown);
        }

        private void OnEnable()
        {
            _bob = _arrowIcon.DOAnchorPosY(-6f, 0.6f).SetRelative().SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).LinkTo(_arrowIcon);
        }

        private void OnDisable()
        {
            _bob?.Kill();
            _bob = null;
            _arrowIcon.anchoredPosition = new Vector2(_arrowIcon.anchoredPosition.x, _restY);
        }

        private void LateUpdate()
        {
            RectTransform content = _scroll.content;
            float hidden = content.rect.height - _scroll.viewport.rect.height;
            bool more = hidden > EndSlack && content.anchoredPosition.y < hidden - EndSlack;
            if (_hint.activeSelf != more) _hint.SetActive(more);
        }

        private void PageDown()
        {
            RectTransform content = _scroll.content;
            float hidden = content.rect.height - _scroll.viewport.rect.height;
            if (hidden <= 0f) return;
            float target = Mathf.Min(hidden, content.anchoredPosition.y + _scroll.viewport.rect.height * 0.8f);
            _scroll.StopMovement();
            content.DOKill();
            content.DOAnchorPosY(target, 0.3f).SetEase(Ease.OutQuad).LinkTo(content);
        }
    }
}
