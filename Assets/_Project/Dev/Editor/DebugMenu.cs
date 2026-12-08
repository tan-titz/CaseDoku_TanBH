using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.UI;
using UnityEditor;
using UnityEngine;

// Editor-only shortcuts for checking things before their real screens exist.
public static class DebugMenu
{
    // Switches the shown language without saving it (Settings saves the player's choice).
    // Labels and fonts switch at once; clue text follows on the next case (Back > Leave restarts it).
    [MenuItem("CaseDoku/Debug/Toggle Language (Play mode)")]
    private static void ToggleLanguage()
    {
        Locale.Current = Locale.Current == Lang.En ? Lang.Vi : Lang.En;
        Debug.Log("[CaseDoku] Language: " + Locale.Current);
    }

    [MenuItem("CaseDoku/Debug/Toggle Language (Play mode)", true)]
    private static bool CanToggleLanguage() => Application.isPlaying;

    [MenuItem("CaseDoku/Debug/Hearts: Empty (Play mode)")]
    private static void EmptyHearts() => WithServices(s => s.Hearts.Add(-s.Hearts.Current));

    [MenuItem("CaseDoku/Debug/Hearts: Refill (Play mode)")]
    private static void RefillHearts() => WithServices(s => s.Hearts.Add(s.Hearts.Max - s.Hearts.Current));

    [MenuItem("CaseDoku/Debug/Time: +15 minutes (Play mode)")]
    private static void SkipTime() => WithServices(s =>
    {
        if (s.Clock is SystemClock clock) clock.DebugOffset += System.TimeSpan.FromMinutes(15);
    });

    // Moves the game clock to the next day: a new Daily, and a way to walk the Daily streak.
    [MenuItem("CaseDoku/Debug/Time: +1 day (Play mode)")]
    private static void NextDay() => WithServices(s =>
    {
        if (s.Clock is SystemClock clock) clock.DebugOffset += System.TimeSpan.FromDays(1);
    });

    // Finish the open case at once (F9 win, F10 lose), to reach Solved, Failed and what follows them quickly.
    [MenuItem("CaseDoku/Debug/Case: Win now (Play mode) _F9")]
    private static void WinCase() => FinishCase(true);

    [MenuItem("CaseDoku/Debug/Case: Lose now (Play mode) _F10")]
    private static void LoseCase() => FinishCase(false);

    [MenuItem("CaseDoku/Debug/Case: Win now (Play mode) _F9", true)]
    [MenuItem("CaseDoku/Debug/Case: Lose now (Play mode) _F10", true)]
    private static bool CanFinishCase()
    {
        UIManager ui = UIManager.Instance;
        return Application.isPlaying && ui != null && ui.IsShowing(UiName.GameScreen)
               && !ui.IsShowing(UiName.Solved) && !ui.IsShowing(UiName.Failed);
    }

    private static void FinishCase(bool win)
    {
        if (!CanFinishCase()) return;
        GameScreenWindow game = Object.FindFirstObjectByType<GameScreenWindow>();
        if (game != null) game.DebugFinish(win);
    }

    // Just under the next rank: the next case solved shows the rank-up popup (S23).
    [MenuItem("CaseDoku/Debug/XP: Almost next rank (Play mode)")]
    private static void AlmostNextRank() => WithServices(s =>
    {
        XpRules rules = s.Xp.Rules;
        int next = s.Xp.RankIndex + 1;
        if (next < rules.Ranks.Length) s.Progress.Data.Xp = rules.Ranks[next].MinXp - 50;
        s.Progress.Save();
        Debug.Log("[CaseDoku] XP: " + s.Progress.Data.Xp);
    });

    // Empties the suspect collection, so the next solve shows the new-suspect popup (S22) again. Cases solved earlier
    // unlock their cards again at the next start.
    [MenuItem("CaseDoku/Debug/Collection: Clear (Play mode)")]
    private static void ClearCollection() => WithServices(s =>
    {
        s.Progress.Data.Collection.Clear();
        s.Progress.Save();
    });

    // Marks the first story's cases solved until one case is missing for its next plot chapter or the next story,
    // so the next solve there opens it (S19, S20). Story progress shows after reopening the tab.
    [MenuItem("CaseDoku/Debug/Story: One case before next unlock (Play mode)")]
    private static void OneBeforeUnlock() => WithServices(s =>
    {
        StoryData first = null;
        foreach (StoryData story in s.Stories.Library.Stories) { first = story; break; }
        if (first == null) return;
        int solved = s.Stories.SolvedCount(first.StoryId), target = int.MaxValue;
        if (first.Chapters != null)
            foreach (ChapterData c in first.Chapters)
                if (c.UnlockCases > solved) target = System.Math.Min(target, c.UnlockCases);
        foreach (StoryData story in s.Stories.Library.Stories)
            if (story != first && story.UnlockCasesRequired > solved) target = System.Math.Min(target, story.UnlockCasesRequired);
        if (target == int.MaxValue) { Debug.Log("[CaseDoku] Nothing left to unlock; use Cases: Clear solved."); return; }
        foreach (Difficulty d in CaseLibrary.Difficulties)
            foreach (CaseData c in s.Stories.Library.Cases(first.StoryId, d))
                if (s.Stories.SolvedCount(first.StoryId) < target - 1) s.Cases.MarkSolved(c.CaseId);
        Debug.Log($"[CaseDoku] {first.StoryId}: {s.Stories.SolvedCount(first.StoryId)} solved, next unlock at {target}.");
    });

    [MenuItem("CaseDoku/Debug/Cases: Clear solved (Play mode)")]
    private static void ClearSolved() => WithServices(s =>
    {
        s.Cases.ClearAll();
    });

    // The offline store makes the next purchase fail or be cancelled, to see what the UI does (S24).
    [MenuItem("CaseDoku/Debug/Store: Next purchase fails (Play mode)")]
    private static void NextPurchaseFails() => WithOfflineStore(s => s.DebugNextFailure = PurchaseFailure.Failed);

    [MenuItem("CaseDoku/Debug/Store: Next purchase cancelled (Play mode)")]
    private static void NextPurchaseCancelled() => WithOfflineStore(s => s.DebugNextFailure = PurchaseFailure.Cancelled);

    // Forgets Remove ads and story unlocks, so they can be bought again. Reopen the tab to see it.
    [MenuItem("CaseDoku/Debug/Store: Clear owned (Play mode)")]
    private static void ClearOwned() => WithServices(s =>
    {
        s.Progress.Data.Owned.Clear();
        s.Progress.Save();
    });

    // What the store reports at start: nothing owned (as after a refund) or Remove ads and every story (a reinstall).
    [MenuItem("CaseDoku/Debug/Store: Store says nothing is owned (Play mode)")]
    private static void StoreOwnsNothing() => WithOfflineStore(s => s.DebugOwnedFetched(new string[0]));

    [MenuItem("CaseDoku/Debug/Store: Store says everything is owned (Play mode)")]
    private static void StoreOwnsAll() => WithServices(s =>
    {
        if (!(s.Store is OfflineStoreService store)) return;
        var ids = new System.Collections.Generic.List<string> { ShopCatalog.RemoveAdsId };
        foreach (ProductDef p in s.Shop.Catalog.StoryUnlocks) ids.Add(p.Id);
        store.DebugOwnedFetched(ids);
    });

    private static void WithOfflineStore(System.Action<OfflineStoreService> action) => WithServices(s =>
    {
        if (s.Store is OfflineStoreService store) action(store);
    });

    // The next test ad has nothing to show (no fill), to see S24's message.
    [MenuItem("CaseDoku/Debug/Ads: Next ad fails (Play mode)")]
    private static void NextAdFails() => WithServices(s =>
    {
        if (s.Ads.Provider is PreviewAdService preview) preview.DebugNextFails = true;
    });

    [MenuItem("CaseDoku/Debug/Ads: Toggle no ad loaded (Play mode)")]
    private static void ToggleNoAd() => WithServices(s =>
    {
        if (s.Ads.Provider is PreviewAdService preview)
        {
            preview.DebugNoneLoaded = !preview.DebugNoneLoaded;
            Debug.Log("[CaseDoku] Rewarded ad loaded: " + preview.RewardedReady);
        }
    });

    // Makes the next Continue or Try Again show an interstitial: 5 cases solved, 2 Submits counted, no cooldown.
    // Remove ads still stops it.
    [MenuItem("CaseDoku/Debug/Ads: Interstitial on next Continue (Play mode)")]
    private static void InterstitialNext() => WithServices(s =>
    {
        for (int i = 0; s.TotalSolved < s.Ads.Rules.InterstitialFromSolved; i++)
            s.Cases.MarkSolved("debug_" + i);
        s.Progress.Data.SubmitsSinceInterstitial = s.Ads.Rules.InterstitialEverySubmits;
        s.Ads.ResetCooldown();
        Debug.Log("[CaseDoku] Interstitial: " + s.Ads.InterstitialBlockedBy());
    });

    [MenuItem("CaseDoku/Debug/Ads: Next ad fails (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Ads: Toggle no ad loaded (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Ads: Interstitial on next Continue (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Store: Store says nothing is owned (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Store: Store says everything is owned (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Store: Next purchase fails (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Store: Next purchase cancelled (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Store: Clear owned (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Story: One case before next unlock (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Cases: Clear solved (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Collection: Clear (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/XP: Almost next rank (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Hearts: Empty (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Hearts: Refill (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Time: +15 minutes (Play mode)", true)]
    [MenuItem("CaseDoku/Debug/Time: +1 day (Play mode)", true)]
    private static bool InPlayMode() => Application.isPlaying;

    private static void WithServices(System.Action<AppServices> action)
    {
        AppRoot app = Object.FindFirstObjectByType<AppRoot>();
        if (app != null && app.Services != null) action(app.Services);
    }

    [MenuItem("CaseDoku/Debug/Open Save Folder")]
    private static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath + "/");
}
