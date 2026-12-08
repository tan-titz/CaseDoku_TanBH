using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // A short line on a dark pill that pops in, stays a moment and fades away by itself ("Eraser is on").
    // It never takes taps. Shown again while still up, it restarts its wait with a little nudge, so a repeated tap
    // is answered too. The pill hugs the text (its layout group and size fitter are set by the builder); a line longer
    // than MaxTextWidth wraps instead, so a whole tip still fits on the screen.
    public class ToastView : MonoBehaviour
    {
        private const float FadeIn = 0.15f, FadeOut = 0.35f;
        public const float DefaultHold = 1.2f; // long enough to read a few words, short enough not to get in the way
        private const float MaxTextWidth = 820f;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TextMeshProUGUI _text;
        [SerializeField] private LayoutElement _textSize;

        private Sequence _show;

        public void Show(string text, float hold = DefaultHold)
        {
            bool up = gameObject.activeSelf && _group.alpha > 0f;
            _text.text = text;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
            bool wrap = _text.GetPreferredValues(text).x > MaxTextWidth;
            _text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            _textSize.preferredWidth = wrap ? MaxTextWidth : -1f;
            gameObject.SetActive(true);
            _show?.Kill();
            transform.DOKill();
            transform.localScale = Vector3.one;
            if (up) transform.DOPunchScale(Vector3.one * 0.08f, 0.25f, 6, 0.6f).LinkTo(this);
            else
            {
                _group.alpha = 0f;
                transform.localScale = Vector3.one * 0.9f;
                transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).LinkTo(this);
            }
            _show = DOTween.Sequence()
                .Append(_group.DOFade(1f, FadeIn))
                .AppendInterval(hold)
                .Append(_group.DOFade(0f, FadeOut))
                .OnComplete(() => gameObject.SetActive(false))
                .LinkTo(this);
        }

        public void Hide()
        {
            _show?.Kill();
            transform.DOKill();
            _group.alpha = 0f;
            gameObject.SetActive(false);
        }
    }
}
