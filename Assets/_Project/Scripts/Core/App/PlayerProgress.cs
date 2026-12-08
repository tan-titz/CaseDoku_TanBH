using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Everything saved about the player, in one versioned file. Field defaults are what a new player gets
    // and also what an older save receives for fields it did not have yet.
    // Only ProgressStore reads or writes it to disk; services change it and ask the store to save.
    [Serializable]
    public class PlayerProgress
    {
        public const int CurrentVersion = 3;

        public int Version = CurrentVersion;
        public SettingsData Settings = new SettingsData();
        public List<string> SolvedCases = new List<string>();
        public int Hearts = 10;          // start full (tab Tham số); see HeartService
        public long HeartRegenFrom;      // UTC ticks the refilling heart started from; 0 = not refilling
        public int Hints = 3;    // 3 hints on install (tab Hint)
        public long UnlimitedHeartsUntil; // UTC ticks; hearts are not spent before then (day 7 Daily reward, later the Shop)
        public string DailyLastDone = ""; // local date (yyyy-MM-dd) of the last finished Daily
        public int DailyStreak;           // Daily days in a row up to DailyLastDone
        public int DailyBestStreak;
        public int Xp;                    // total XP (XpService)
        public List<string> PlayedDays = new List<string>(); // local dates (yyyy-MM-dd) with a case solved (StatsService)
        public int DailiesSolved;
        public List<CollectedSuspect> Collection = new List<CollectedSuspect>(); // unlock order (CollectionService)
        public List<string> Owned = new List<string>();        // non-consumable product ids (OwnedProducts)
        public List<string> Transactions = new List<string>(); // store transactions already granted, newest last (ShopService)
        public List<AdCount> AdCounts = new List<AdCount>(); // rewarded ads watched today, per placement (AdsService)
        public int SubmitsSinceInterstitial;                 // A04 (AdsService)
        public bool TutorialSeen;                            // the guided first case is solved (F01; version 3)
        public bool MoveTipSeen;                             // the one-time "drag people on the board" tip was shown
        public SavedBoard Unfinished = new SavedBoard();     // the case open when the app went away (ResumeService)
        public List<CaseTries> Tries = new List<CaseTries>(); // times each case was started afresh, for analytics (CaseProgressService)
        public string DailyTimeDay = "";   // local date of DailyTimeSeconds (OfflineLeaderboardService)
        public int DailyTimeSeconds;        // the player's best Daily solve time that day

        // Version 1 only: the heart-ad and Shop-ad counters before AdCounts. Upgrade moves them, then clears them.
        public string HeartAdsDay = "";
        public int HeartAdsUsed;
        public string ShopAdsDay = "";
        public int ShopAdsUsed;
    }

    [Serializable]
    public class CaseTries
    {
        public string CaseId;
        public int Count;
    }

    [Serializable]
    public class AdCount
    {
        public string Placement;
        public string Day = "";   // local date (yyyy-MM-dd) the count is for
        public int Used;
    }

    [Serializable]
    public class SettingsData
    {
        public bool Sound = true;
        public bool Vibration = true;
        public bool AutoMark = true;   // X on the row and column of a placed person (G-rule, on by default)
        public string Language = "en"; // "en" | "vi"
    }

    // Where the progress lives. The game uses a file; tests use memory.
    public interface ISaveStore
    {
        PlayerProgress Load();            // null when there is no save yet
        void Save(PlayerProgress progress);
    }

    public sealed class MemorySaveStore : ISaveStore
    {
        public PlayerProgress Saved;
        public int SaveCount;

        public PlayerProgress Load() => Saved;

        public void Save(PlayerProgress progress)
        {
            Saved = progress;
            SaveCount++;
        }
    }

    // Owns the loaded progress and is the single place that writes it.
    public sealed class ProgressStore
    {
        private readonly ISaveStore _store;

        public PlayerProgress Data { get; }

        public ProgressStore(ISaveStore store)
        {
            _store = store;
            Data = Upgrade(store.Load() ?? new PlayerProgress());
        }

        public void Save() => _store.Save(Data);

        // Brings any older or partly missing save up to CurrentVersion. A new field with a safe default needs
        // no version bump (missing fields keep their initializer); bump and add a step only to move or convert data.
        public static PlayerProgress Upgrade(PlayerProgress p)
        {
            if (p.Settings == null) p.Settings = new SettingsData();
            if (p.SolvedCases == null) p.SolvedCases = new List<string>();
            if (p.Settings.Language != "vi") p.Settings.Language = "en";
            if (p.Hearts < 0) p.Hearts = 0;
            if (p.Hints < 0) p.Hints = 0;
            if (p.HeartRegenFrom < 0) p.HeartRegenFrom = 0;
            if (p.DailyLastDone == null) p.DailyLastDone = "";
            if (p.DailyStreak < 0) p.DailyStreak = 0;
            if (p.UnlimitedHeartsUntil < 0) p.UnlimitedHeartsUntil = 0;
            if (p.Xp < 0) p.Xp = 0;
            if (p.PlayedDays == null) p.PlayedDays = new List<string>();
            if (p.Collection == null) p.Collection = new List<CollectedSuspect>();
            if (p.Owned == null) p.Owned = new List<string>();
            if (p.Transactions == null) p.Transactions = new List<string>();
            if (p.AdCounts == null) p.AdCounts = new List<AdCount>();
            if (p.Tries == null) p.Tries = new List<CaseTries>();
            if (p.DailyTimeDay == null) p.DailyTimeDay = "";
            if (p.Unfinished == null) p.Unfinished = new SavedBoard();
            if (p.Unfinished.CaseId == null) p.Unfinished.CaseId = "";
            if (p.Unfinished.People == null) p.Unfinished.People = new List<PlacementData>();
            if (p.Unfinished.Marks == null) p.Unfinished.Marks = new List<PlacementData>();
            if (p.Unfinished.Notes == null) p.Unfinished.Notes = new List<PlacementData>();
            if (p.Version < 2)
            {
                // The two ad counters became per-placement counts (step 11b).
                if (p.HeartAdsUsed > 0) p.AdCounts.Add(new AdCount { Placement = AdPlacement.Hearts, Day = p.HeartAdsDay ?? "", Used = p.HeartAdsUsed });
                if (p.ShopAdsUsed > 0) p.AdCounts.Add(new AdCount { Placement = AdPlacement.ShopHints, Day = p.ShopAdsDay ?? "", Used = p.ShopAdsUsed });
            }
            p.HeartAdsDay = p.ShopAdsDay = "";
            p.HeartAdsUsed = p.ShopAdsUsed = 0;
            // Version 3 added the tutorial: a player who has already solved something does not get it after updating.
            if (p.Version < 3 && (p.SolvedCases.Count > 0 || p.DailiesSolved > 0)) p.TutorialSeen = true;
            // if (p.Version < 4) { ...move or convert fields...; }
            p.Version = PlayerProgress.CurrentVersion;
            return p;
        }
    }
}
