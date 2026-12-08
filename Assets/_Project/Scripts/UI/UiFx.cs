using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace CaseDoku.UI
{
    // The motion vocabulary of skin A (Art_Style §10): paper that pops in, lands with a squash and settles,
    // rubber stamps that slam down, numbers that count up. Every tween runs on unscaled time and dies with its owner
    // (LinkTo); callers that may restart an effect kill the previous one with DOKill on the same target first.
    // Sequences get their transform as target too (SetTarget): a sequence has none of its own, so without it DOKill
    // would miss it and two effects would fight over one scale when the player taps fast (spammed Undo).
    public static class UiFx
    {
        // Grows from `from` to the resting scale with a slight overshoot.
        public static Tween PopIn(Transform t, float delay = 0f, float duration = 0.3f, float from = 0f)
        {
            Vector3 rest = Vector3.one;
            t.DOKill();
            t.localScale = rest * from;
            return t.DOScale(rest, duration).SetEase(Ease.OutBack).SetDelay(delay).LinkTo(t);
        }

        // PopIn for a list (transforms, or any components: their transforms pop), one after another, skipping the
        // inactive ones; returns when the last one is done.
        public static float Stagger(IEnumerable<Component> items, float delay, float step, float duration = 0.3f, float from = 0f)
        {
            float end = delay;
            int order = 0;
            foreach (Component c in items)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                float d = delay + order++ * step;
                PopIn(c.transform, d, duration, from);
                end = d + duration;
            }
            return end;
        }

        // Lands like paper dropped on a desk: squashed wide, then springs back (placing a person).
        public static Sequence Land(Transform t, float delay = 0f)
        {
            t.DOKill();
            t.localScale = new Vector3(0.55f, 0.55f, 1f);
            return DOTween.Sequence()
                .AppendInterval(delay)
                .Append(t.DOScale(new Vector3(1.18f, 0.82f, 1f), 0.12f).SetEase(Ease.OutQuad))
                .Append(t.DOScale(Vector3.one, 0.32f).SetEase(Ease.OutElastic, 1.1f, 0.35f))
                .SetTarget(t)
                .LinkTo(t);
        }

        // A tap on something already in place: squashed wide for a beat, then springs back (selecting a chip).
        public static Sequence Squash(Transform t)
        {
            t.DOKill();
            t.localScale = Vector3.one;
            return DOTween.Sequence()
                .Append(t.DOScale(new Vector3(1.2f, 0.8f, 1f), 0.08f).SetEase(Ease.OutQuad))
                .Append(t.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutElastic, 1.1f, 0.35f))
                .SetTarget(t)
                .LinkTo(t);
        }

        // A pressed key: dips for a beat and springs back (a tap on a board cell that did something).
        public static Tween Press(Transform t, float depth = 0.07f)
        {
            t.DOComplete();
            return t.DOPunchScale(Vector3.one * -depth, 0.2f, 4, 0.5f).LinkTo(t);
        }

        // Types a text out letter by letter (a new hint); the layout is measured on the full text first, so nothing
        // around it moves while it types.
        public static Tween Typewriter(TMP_Text text, float delay = 0f, float charsPerSecond = 50f)
        {
            text.DOKill();
            text.ForceMeshUpdate();
            int total = text.textInfo.characterCount;
            text.maxVisibleCharacters = 0;
            return DOVirtual.Int(0, total, total / charsPerSecond, v => text.maxVisibleCharacters = v)
                .SetDelay(delay).SetEase(Ease.Linear).SetUpdate(true).SetLink(text.gameObject).SetTarget(text)
                .OnKill(() => { if (text != null) text.maxVisibleCharacters = int.MaxValue; });
        }

        // Shrinks away, then calls back (removing a person).
        public static Tween ShrinkOut(Transform t, Action done)
        {
            t.DOKill();
            return t.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InBack).LinkTo(t).OnComplete(() => done?.Invoke());
        }

        // A quick bump to say "this changed" (an X, a counter, a tag).
        public static Tween Punch(Transform t, float amount = 0.2f, float duration = 0.3f)
        {
            t.DOComplete();
            return t.DOPunchScale(Vector3.one * amount, duration, 6, 0.6f).LinkTo(t);
        }

        // A rubber stamp: starts big and turned, slams down onto its resting angle; onImpact fires as it lands
        // (burst, sound, haptics). `angle` is the stamp's resting tilt.
        public static Sequence Stamp(Transform t, float angle, float delay, Action onImpact = null, CanvasGroup group = null)
        {
            t.DOKill();
            t.localScale = Vector3.one * 2.3f;
            t.localEulerAngles = new Vector3(0f, 0f, angle - 20f);
            if (group != null) group.alpha = 0f;
            Sequence s = DOTween.Sequence().AppendInterval(delay);
            if (group != null) s.Append(group.DOFade(1f, 0.12f));
            s.Insert(delay, t.DOScale(Vector3.one, 0.3f).SetEase(Ease.InQuad))
             .Insert(delay, t.DOLocalRotate(new Vector3(0f, 0f, angle), 0.3f).SetEase(Ease.OutQuad))
             .InsertCallback(delay + 0.28f, () => onImpact?.Invoke())
             .Insert(delay + 0.3f, t.DOPunchScale(new Vector3(0.12f, -0.1f, 0f), 0.25f, 6, 0.6f));
            return s.SetTarget(t).LinkTo(t);
        }

        // "Press me": a slow breath on the one button the screen is waiting for (CLAIM, PLAY). Kill it with DOKill.
        public static Tween Breathe(Transform t, float delay = 0f)
        {
            t.DOKill();
            t.localScale = Vector3.one;
            return t.DOScale(1.05f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(delay).LinkTo(t);
        }

        // Counts a number up, formatting each step; a small bump at the end.
        public static Tween CountUp(TMP_Text text, float from, float to, float duration, Func<float, string> format, float delay = 0f)
        {
            text.DOKill();
            text.text = format(from);
            return DOVirtual.Float(from, to, duration, v => text.text = format(v))
                .SetEase(Ease.OutCubic).SetDelay(delay).SetUpdate(true).SetLink(text.gameObject).SetTarget(text);
        }
    }
}
