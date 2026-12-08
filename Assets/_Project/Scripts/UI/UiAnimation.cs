using DG.Tweening;
using UnityEngine;

namespace CaseDoku.UI
{
    // How a panel appears and disappears. Windows, popups and tabs pick one of these
    // instead of animating themselves, so a new kind of animation never touches a window.
    // Both methods return the running tween; the caller keeps it to kill it or to add OnComplete.
    public interface IUiAnimation
    {
        Tween PlayShow(RectTransform panel, CanvasGroup group, float duration);
        Tween PlayClose(RectTransform panel, CanvasGroup group, float duration);
    }

    // What a window prefab can ask for in the Inspector.
    public enum UiAnimationType
    {
        None,
        Scale,
        Fade
    }

    // The shared animation instances. They keep no state, so one of each serves the whole game.
    // A null animation means "no animation": the panel appears and disappears at once.
    public static class UiAnimations
    {
        public static readonly IUiAnimation Scale = new ScaleAnimation();
        public static readonly IUiAnimation Fade = new FadeAnimation();

        // Named after the side of the screen the panel comes in from, or leaves to.
        public static readonly IUiAnimation SlideLeft = new SlideAnimation(-1f);
        public static readonly IUiAnimation SlideRight = new SlideAnimation(1f);

        public static IUiAnimation Get(UiAnimationType type)
        {
            switch (type)
            {
                case UiAnimationType.Scale: return Scale;
                case UiAnimationType.Fade: return Fade;
                default: return null;
            }
        }

        // Puts a panel back to its resting look, whatever a killed animation left behind.
        public static void Reset(RectTransform panel, CanvasGroup group)
        {
            panel.localScale = Vector3.one;
            panel.anchoredPosition = Vector2.zero;
            if (group != null) group.alpha = 1f;
        }

        // Every UI tween runs on unscaled time (still plays if the game is paused with timeScale)
        // and dies with its panel.
        public static T LinkTo<T>(this T tween, Component owner) where T : Tween
        {
            return tween.SetUpdate(true).SetLink(owner.gameObject);
        }
    }

    // Popups: the card grows in with a slight overshoot while the whole popup fades in.
    public class ScaleAnimation : IUiAnimation
    {
        private const float SmallScale = 0.8f;

        public Tween PlayShow(RectTransform panel, CanvasGroup group, float duration)
        {
            panel.localScale = Vector3.one * SmallScale;
            Sequence sequence = DOTween.Sequence();
            sequence.Join(panel.DOScale(1f, duration).SetEase(Ease.OutBack));
            if (group != null)
            {
                group.alpha = 0f;
                sequence.Join(group.DOFade(1f, duration * 0.6f));
            }
            return sequence.LinkTo(panel);
        }

        public Tween PlayClose(RectTransform panel, CanvasGroup group, float duration)
        {
            Sequence sequence = DOTween.Sequence();
            sequence.Join(panel.DOScale(SmallScale, duration).SetEase(Ease.InQuad));
            if (group != null)
                sequence.Join(group.DOFade(0f, duration));
            return sequence.LinkTo(panel);
        }
    }

    // Full-screen windows: a plain cross-fade. Needs a CanvasGroup; without one there is no animation.
    public class FadeAnimation : IUiAnimation
    {
        public Tween PlayShow(RectTransform panel, CanvasGroup group, float duration)
        {
            if (group == null) return null;
            group.alpha = 0f;
            return group.DOFade(1f, duration).LinkTo(panel);
        }

        public Tween PlayClose(RectTransform panel, CanvasGroup group, float duration)
        {
            if (group == null) return null;
            return group.DOFade(0f, duration).LinkTo(panel);
        }
    }

    // Tabs: the panel travels one parent width sideways.
    public class SlideAnimation : IUiAnimation
    {
        private readonly float _side; // -1 = left edge, 1 = right edge

        public SlideAnimation(float side)
        {
            _side = side;
        }

        public Tween PlayShow(RectTransform panel, CanvasGroup group, float duration)
        {
            panel.anchoredPosition = new Vector2(Offset(panel), 0f);
            return panel.DOAnchorPosX(0f, duration).SetEase(Ease.OutCubic).LinkTo(panel);
        }

        public Tween PlayClose(RectTransform panel, CanvasGroup group, float duration)
        {
            return panel.DOAnchorPosX(Offset(panel), duration).SetEase(Ease.OutCubic).LinkTo(panel);
        }

        private float Offset(RectTransform panel)
        {
            return _side * ((RectTransform)panel.parent).rect.width;
        }
    }
}
