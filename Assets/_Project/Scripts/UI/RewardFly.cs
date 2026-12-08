using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    public enum RewardKind { Hint, Heart }

    // Reward pieces (bulbs, hearts) fly from where they were won to the counter that holds them, which bumps as each
    // one lands (step 9b wave 2). Lives on a full-screen layer above every window.
    //
    // Counters register themselves as targets; a flight goes to the one drawn on top among the open windows.
    // The reward is already in the wallet when the flight starts, so counters show `value - Pending(kind)` and
    // refresh on Changed: the number ticks up one piece at a time.
    public class RewardFly : MonoBehaviour
    {
        private const float PieceSize = 76f;
        private const float Spread = 110f;
        private const float BurstTime = 0.25f, FlyTime = 0.5f, Stagger = 0.08f;

        private static RewardFly _instance;
        private static readonly Dictionary<RewardKind, List<RectTransform>> Targets = new Dictionary<RewardKind, List<RectTransform>>
        {
            { RewardKind.Hint, new List<RectTransform>() },
            { RewardKind.Heart, new List<RectTransform>() },
        };
        private static readonly Dictionary<RewardKind, int> PendingCount = new Dictionary<RewardKind, int>
        {
            { RewardKind.Hint, 0 },
            { RewardKind.Heart, 0 },
        };

        // A held or landed piece changed what counters should show.
        public static event Action Changed;

        public static int Pending(RewardKind kind) => PendingCount[kind];

        public static void Register(RewardKind kind, RectTransform target)
        {
            if (target != null && !Targets[kind].Contains(target)) Targets[kind].Add(target);
        }

        public static void Unregister(RewardKind kind, RectTransform target) => Targets[kind].Remove(target);

        // Sends `count` pieces from `from` to the top counter of that kind, after `delay`. hold: the counter waits for
        // them (false when the reward is not a number, like unlimited hearts). `done` runs once the last one lands,
        // or straight away when there is nowhere to fly.
        public static void Play(RewardKind kind, Transform from, int count, float delay = 0f, Action done = null, bool hold = true)
        {
            if (count <= 0 || from == null || _instance == null) { done?.Invoke(); return; }
            int held = hold ? count : 0;
            Add(kind, held);
            DOVirtual.DelayedCall(delay, () => _instance.Launch(kind, from, count, held, done), true)
                .SetLink(_instance.gameObject);
        }

        // Statics outlive a play session in the editor when domain reload is off.
        private void Awake()
        {
            _instance = this;
            PendingCount[RewardKind.Hint] = PendingCount[RewardKind.Heart] = 0;
            foreach (List<RectTransform> list in Targets.Values) list.RemoveAll(t => t == null);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Launch(RewardKind kind, Transform from, int count, int held, Action done)
        {
            RectTransform target = Resolve(kind);
            if (target == null || from == null)
            {
                Add(kind, -held);
                done?.Invoke();
                return;
            }

            Theme theme = Theme.Current;
            Sprite sprite = theme.Icon(kind == RewardKind.Hint ? "bulb" : "heart");
            Color color = kind == RewardKind.Hint ? theme.colors.bulb : theme.colors.heart;
            Vector3 start = from.position;
            SoundPlayer.Play(Sfx.Reward);
            int landed = 0;
            for (int i = 0; i < count; i++)
            {
                Image piece = Piece(sprite, color, start);
                var rt = piece.rectTransform;
                Vector3 spread = rt.localPosition + (Vector3)(UnityEngine.Random.insideUnitCircle * Spread);
                DOTween.Sequence()
                    .Append(rt.DOScale(1f, BurstTime).SetEase(Ease.OutBack))
                    .Join(rt.DOLocalMove(spread, BurstTime).SetEase(Ease.OutCubic))
                    .AppendInterval(i * Stagger)
                    .Append(rt.DOMove(target.position, FlyTime).SetEase(Ease.InCubic))
                    .Join(rt.DOScale(0.6f, FlyTime).SetEase(Ease.InQuad))
                    .SetUpdate(true)
                    .SetLink(piece.gameObject)
                    .OnComplete(() =>
                    {
                        Destroy(piece.gameObject);
                        if (landed == 0) SoundPlayer.Play(Sfx.RewardLand);
                        if (landed < held) Add(kind, -1);
                        if (target != null) UiFx.Punch(target, 0.15f, 0.25f);
                        if (++landed == count) done?.Invoke();
                    });
            }
        }

        private Image Piece(Sprite sprite, Color color, Vector3 position)
        {
            var go = new GameObject("Reward", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            RectTransform rt = image.rectTransform;
            rt.sizeDelta = new Vector2(PieceSize, PieceSize);
            rt.position = position;
            rt.localScale = Vector3.zero;
            return image;
        }

        private static void Add(RewardKind kind, int amount)
        {
            if (amount == 0) return;
            PendingCount[kind] = Mathf.Max(0, PendingCount[kind] + amount);
            Changed?.Invoke();
        }

        // The registered counter drawn on top, among those on screen in an open window.
        private static RectTransform Resolve(RewardKind kind)
        {
            RectTransform best = null;
            foreach (RectTransform t in Targets[kind])
            {
                if (t == null || !t.gameObject.activeInHierarchy || !InOpenWindow(t)) continue;
                if (best == null || DrawsAfter(t, best)) best = t;
            }
            return best;
        }

        // A window playing its closing animation no longer counts.
        private static bool InOpenWindow(Transform t)
        {
            var window = t.GetComponentInParent<UIBaseWindow>();
            return window == null || UIManager.Instance == null || UIManager.Instance.IsShowing(window.UiName);
        }

        // UI draws in hierarchy order: compare the sibling indices from the root down.
        private static bool DrawsAfter(Transform a, Transform b)
        {
            List<int> pa = Path(a), pb = Path(b);
            for (int i = 0; i < pa.Count && i < pb.Count; i++)
                if (pa[i] != pb[i]) return pa[i] > pb[i];
            return pa.Count > pb.Count;
        }

        private static List<int> Path(Transform t)
        {
            var path = new List<int>();
            for (; t != null; t = t.parent) path.Insert(0, t.GetSiblingIndex());
            return path;
        }
    }
}
