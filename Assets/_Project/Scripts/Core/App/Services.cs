using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    public interface IClock
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemClock : IClock
    {
#if UNITY_EDITOR
        // Editor debug menu only: pretends time has passed (e.g. to watch hearts refill).
        public TimeSpan DebugOffset { get; set; }

        public DateTime UtcNow => DateTime.UtcNow + DebugOffset;
#else
        public DateTime UtcNow => DateTime.UtcNow;
#endif
    }

    // Player settings (S14). Every change is saved at once and announced.
    public sealed class SettingsService
    {
        private readonly ProgressStore _store;

        public event Action Changed;

        public SettingsService(ProgressStore store)
        {
            _store = store;
            Locale.Current = Language;
        }

        private SettingsData Data => _store.Data.Settings;

        public bool Sound
        {
            get => Data.Sound;
            set { if (Data.Sound != value) { Data.Sound = value; Commit(); } }
        }

        public bool Vibration
        {
            get => Data.Vibration;
            set { if (Data.Vibration != value) { Data.Vibration = value; Commit(); } }
        }

        public bool AutoMark
        {
            get => Data.AutoMark;
            set { if (Data.AutoMark != value) { Data.AutoMark = value; Commit(); } }
        }

        public Lang Language
        {
            get => Data.Language == "vi" ? Lang.Vi : Lang.En;
            set
            {
                string code = value == Lang.Vi ? "vi" : "en";
                if (Data.Language == code) return;
                Data.Language = code;
                Locale.Current = value;
                Commit();
            }
        }

        private void Commit()
        {
            _store.Save();
            Changed?.Invoke();
        }
    }

    // Which story cases the player has solved (Dailies are not kept: DailyService has the streak). The save keeps them
    // as a list in solve order; the menus ask IsSolved for every case they show, so a set answers that.
    public sealed class CaseProgressService
    {
        private readonly ProgressStore _store;
        private readonly HashSet<string> _solved;

        public CaseProgressService(ProgressStore store)
        {
            _store = store;
            _solved = new HashSet<string>(store.Data.SolvedCases);
        }

        public int SolvedCount => _store.Data.SolvedCases.Count;
        public bool IsSolved(string caseId) => _solved.Contains(caseId);

        // Which try this is: StartTry counts a fresh start (not a reopened board); Tries is the count so far, at least 1.
        public int StartTry(string caseId)
        {
            CaseTries t = FindTries(caseId);
            if (t == null) _store.Data.Tries.Add(t = new CaseTries { CaseId = caseId });
            t.Count++;
            _store.Save();
            return t.Count;
        }

        public int Tries(string caseId) => Math.Max(1, FindTries(caseId)?.Count ?? 0);

        private CaseTries FindTries(string caseId) => _store.Data.Tries.Find(t => t.CaseId == caseId);

        public void MarkSolved(string caseId)
        {
            if (!_solved.Add(caseId)) return;
            _store.Data.SolvedCases.Add(caseId);
            _store.Save();
        }

        // Editor debug menu only.
        public void ClearAll()
        {
            _solved.Clear();
            _store.Data.SolvedCases.Clear();
            _store.Save();
        }
    }

    // The player's hints (tab Hint): 3 on install, one spent per revealed fact. Hearts: HeartService.
    public sealed class WalletService
    {
        private readonly ProgressStore _store;

        public event Action Changed;

        public WalletService(ProgressStore store) { _store = store; }

        public int Hints => _store.Data.Hints;

        public bool TrySpendHint()
        {
            if (_store.Data.Hints <= 0) return false;
            _store.Data.Hints--;
            _store.Save();
            Changed?.Invoke();
            return true;
        }

        public void AddHints(int count)
        {
            if (count <= 0) return;
            _store.Data.Hints += count;
            _store.Save();
            Changed?.Invoke();
        }
    }

    // Everything the app shares, built once by AppRoot and handed to each window when it is created.
    // Services are plain C#; Unity-specific parts come in through the interfaces.
    public sealed class AppServices
    {
        public IClock Clock { get; }
        public ProgressStore Progress { get; }
        public SettingsService Settings { get; }
        public CaseProgressService Cases { get; }
        public StoryService Stories { get; }
        public WalletService Wallet { get; }
        public HeartService Hearts { get; }
        public DailyService Daily { get; }
        public XpService Xp { get; }
        public StatsService Stats { get; }
        public CollectionService Collection { get; }
        public ShopService Shop { get; }
        public AdsService Ads { get; }
        public ResumeService Resume { get; }
        public SubmitService Submits { get; }
        public IStoreService Store { get; }
        public ILeaderboardService Leaderboard { get; }

        // Story cases and Dailies solved: the level the ad rules and the Stats overview count.
        public int TotalSolved => Cases.SolvedCount + Progress.Data.DailiesSolved;

        public AppServices(ISaveStore save, IClock clock, IAdService ads, IStoreService store, CaseLibrary library, DailyPool daily = null,
            ILeaderboardService leaderboard = null)
        {
            Clock = clock;
            Progress = new ProgressStore(save);
            Settings = new SettingsService(Progress);
            Cases = new CaseProgressService(Progress);
            var owned = new OwnedProducts(Progress);
            Stories = new StoryService(library, Cases, owned);
            Wallet = new WalletService(Progress);
            Hearts = new HeartService(Progress, clock);
            Daily = new DailyService(Progress, clock, daily ?? DailyPool.Empty, Wallet, Hearts);
            Xp = new XpService(Progress);
            Stats = new StatsService(Progress, clock);
            Collection = new CollectionService(Progress);
            var solved = new List<CaseData>();
            foreach (string id in Progress.Data.SolvedCases)
            {
                CaseData c = library.Find(id);
                if (c != null) solved.Add(c);
            }
            Collection.Catch(solved);
            Store = store;
            Shop = new ShopService(Progress, store, new ShopCatalog(library.AllStories), owned, Wallet, Hearts, Stories);
            Ads = new AdsService(Progress, clock, ads, Wallet, Hearts, () => Shop.NoAds, () => TotalSolved);
            Resume = new ResumeService(Progress, library, Daily);
            Leaderboard = leaderboard ?? new OfflineLeaderboardService(Progress);
            Submits = new SubmitService(Cases, Stories, Daily, Hearts, Ads, Xp, Stats, Collection, Resume, Leaderboard);
            Submits.Solved += ReportPlayer;
            Shop.Changed += ReportPlayer;
            ReportPlayer();
        }

        // Analytics user properties: cases solved and Remove ads, so reports can be split by them.
        private void ReportPlayer() => GameEvents.Player(TotalSolved, Shop.NoAds);

        // F01: the guided first case is done (until then every start opens it). Saved as TutorialSeen, the name it
        // had when the first start showed the S15 pages instead.
        public bool GuideDone => Progress.Data.TutorialSeen;

        public void MarkGuideDone()
        {
            if (Progress.Data.TutorialSeen) return;
            Progress.Data.TutorialSeen = true;
            Progress.Save();
            GameEvents.GuideFinished();
        }

        // The tip that people on the board can be dragged (and swapped) is shown once, the first time the player moves
        // someone the long way (their chip, then a cell). True only that first time; the save remembers it.
        public bool TakeMoveTip()
        {
            if (Progress.Data.MoveTipSeen) return false;
            Progress.Data.MoveTipSeen = true;
            Progress.Save();
            return true;
        }
    }
}
