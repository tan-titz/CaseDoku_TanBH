using System;
using CaseDoku.Core;
using CaseDoku.UI;
using UnityEngine;

namespace CaseDoku.Game
{
    // Buys a product and shows what arrived: hints and hearts fly from the tapped button to their counters,
    // a story unlock opens S20 with PLAY NOW. The goods are already saved when the flight starts.
    public static class PurchaseFlow
    {
        // A 500-hint pack flies this many bulbs; the counter jumps by the rest.
        private const int MaxPieces = 10;

        public static void Buy(AppServices s, ProductDef p, Transform from, Action<PurchaseResult> bought = null, Action landed = null)
        {
            if (p == null) return;
            s.Shop.Buy(p, r =>
            {
                // Cancelled closes quietly; every other problem gets its S24 message (Deferred and AlreadyOwned still
                // arrive later through the store).
                if (r.Outcome != PurchaseOutcome.Granted && r.Outcome != PurchaseOutcome.Cancelled)
                    Debug.LogWarning($"[CaseDoku] Purchase {p.Id}: {r.Outcome} {r.Reason}");
                bought?.Invoke(r);
                if (r.Outcome == PurchaseOutcome.Granted) Show(s, r, from, landed);
                else Notices.Purchase(r);
            });
        }

        private static void Show(AppServices s, PurchaseResult r, Transform from, Action landed)
        {
            ProductDef p = r.Product;
            // Hints and hearts fly to their counters (RewardFly sounds them); the rest get the purchase jingle.
            if (p.Hints > 0) RewardFly.Play(RewardKind.Hint, from, Math.Min(p.Hints, MaxPieces), done: landed);
            else if (r.HeartsAdded > 0) RewardFly.Play(RewardKind.Heart, from, r.HeartsAdded, done: landed);
            else if (p.Unlimited > TimeSpan.Zero) RewardFly.Play(RewardKind.Heart, from, 1, done: landed, hold: false);
            else
            {
                SoundPlayer.Play(Sfx.Purchase);
                if (p.StoryId != null) UIManager.Instance.Show(UiName.NewStory, s.Stories.Library.Story(p.StoryId));
                landed?.Invoke();
            }
        }
    }
}
