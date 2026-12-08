using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Daily numbers and calendar (sheet tab Nội dung, Daily rows; Q43).
    public sealed class DailyRules
    {
        public int StreakLength = 7;                              // the reward cycle restarts after day 7
        public int HintReward = 2;                                // every finished Daily
        public TimeSpan LastDayUnlimited = TimeSpan.FromHours(1); // extra on day 7: unlimited hearts

        // Monday, Tuesday Easy; Wednesday to Friday Medium; weekend Hard.
        public static Difficulty DifficultyOn(DayOfWeek day) =>
            day == DayOfWeek.Monday || day == DayOfWeek.Tuesday ? Difficulty.Easy :
            day == DayOfWeek.Saturday || day == DayOfWeek.Sunday ? Difficulty.Hard : Difficulty.Medium;
    }

    // One Daily case in the pool; parsed only when its day comes (the pool holds a year of cases).
    public sealed class DailyEntry
    {
        public readonly Difficulty Level;
        public readonly int Number;
        private readonly Func<CaseData> _load;
        private CaseData _case;

        public DailyEntry(Difficulty level, int number, Func<CaseData> load)
        {
            Level = level;
            Number = number;
            _load = load;
        }

        public CaseData Case => _case ?? (_case = _load());
    }

    // The ready-made Daily cases (Data/Daily, made by Tools/LevelGen with --story daily), picked by date so every
    // player gets the same case on the same day and it works offline. Each difficulty walks its own list in order,
    // so 104 Easy + 156 Medium + 104 Hard cover 52 weeks before repeating.
    public sealed class DailyPool
    {
        public const string StoryId = "daily";

        // A fixed Monday: day 0 of the calendar.
        private static readonly DateTime Epoch = new DateTime(2026, 1, 5);

        private readonly Dictionary<Difficulty, List<DailyEntry>> _byLevel = new Dictionary<Difficulty, List<DailyEntry>>();

        public DailyPool(IEnumerable<DailyEntry> entries)
        {
            foreach (DailyEntry e in entries)
            {
                if (!_byLevel.TryGetValue(e.Level, out List<DailyEntry> list)) _byLevel[e.Level] = list = new List<DailyEntry>();
                list.Add(e);
            }
            foreach (List<DailyEntry> list in _byLevel.Values) list.Sort((a, b) => a.Number.CompareTo(b.Number));
        }

        public static DailyPool Empty => new DailyPool(Array.Empty<DailyEntry>());

        public static bool IsDaily(CaseData c) => c != null && c.StoryId == StoryId;

        // "daily_medium_012" -> Medium, 12. False for anything else.
        public static bool TryParseId(string id, out Difficulty level, out int number)
        {
            level = Difficulty.Easy;
            number = 0;
            string[] parts = id.Split('_');
            return parts.Length == 3 && parts[0] == StoryId
                && Enum.TryParse(parts[1], true, out level) && int.TryParse(parts[2], out number);
        }

        public int Count(Difficulty d) => _byLevel.TryGetValue(d, out List<DailyEntry> list) ? list.Count : 0;

        // The case for a local calendar date, or null when the pool has no case of that day's difficulty.
        public CaseData CaseFor(DateTime date)
        {
            Difficulty d = DailyRules.DifficultyOn(date.DayOfWeek);
            if (!_byLevel.TryGetValue(d, out List<DailyEntry> list) || list.Count == 0) return null;
            int days = (int)Math.Floor((date.Date - Epoch).TotalDays);
            int week = FloorDiv(days, 7);
            int weekday = (int)date.DayOfWeek;                         // Sunday = 0
            int slot, perWeek;
            if (d == Difficulty.Easy) { slot = weekday - 1; perWeek = 2; }        // Mon 0, Tue 1
            else if (d == Difficulty.Medium) { slot = weekday - 3; perWeek = 3; } // Wed 0, Thu 1, Fri 2
            else { slot = weekday == 6 ? 0 : 1; perWeek = 2; }                     // Sat 0, Sun 1
            int index = week * perWeek + slot;
            index = ((index % list.Count) + list.Count) % list.Count;
            return list[index].Case;
        }

        private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
    }

    // What finishing today's Daily gave.
    public sealed class DailyReward
    {
        public int Day;              // 1-7 in the reward cycle
        public int Streak;           // days in a row
        public int Hints;
        public TimeSpan Unlimited;   // zero except on day 7
    }

    // Today's Daily, the Daily streak and its rewards (S13, S21). The streak counts days in a row with the Daily
    // finished; missing a day starts again from day 1. Days are the player's local calendar days.
    public sealed class DailyService
    {
        private readonly ProgressStore _store;
        private readonly IClock _clock;
        private readonly WalletService _wallet;
        private readonly HeartService _hearts;

        public DailyPool Pool { get; }
        public DailyRules Rules { get; }

        public DailyService(ProgressStore store, IClock clock, DailyPool pool, WalletService wallet, HeartService hearts, DailyRules rules = null)
        {
            _store = store;
            _clock = clock;
            Pool = pool;
            _wallet = wallet;
            _hearts = hearts;
            Rules = rules ?? new DailyRules();
        }

        private PlayerProgress Data => _store.Data;

        public DateTime Today => LocalDay.Today(_clock);
        public Difficulty TodayLevel => DailyRules.DifficultyOn(Today.DayOfWeek);
        public CaseData TodayCase => Pool.CaseFor(Today);
        public bool DoneToday => Data.DailyLastDone == Key(Today);

        // Time left until the next Daily (local midnight).
        public TimeSpan NextIn => Today.AddDays(1) - _clock.UtcNow.ToLocalTime();

        // Days in a row, still alive: finished today or yesterday. 0 once a day was missed.
        public int Streak => DoneToday || Data.DailyLastDone == Key(Today.AddDays(-1)) ? Data.DailyStreak : 0;

        // Days of the current 7-day cycle already finished (the ticks on the streak row).
        public int CycleDone
        {
            get
            {
                int s = Streak;
                if (s == 0) return 0;
                int inCycle = (s - 1) % Rules.StreakLength + 1;
                // Before today's Daily, a finished cycle shows as a fresh one (today is day 1 again).
                return !DoneToday && inCycle == Rules.StreakLength ? 0 : inCycle;
            }
        }

        // The cycle day today's Daily counts as (1-7).
        public int TodayCycleDay => DoneToday ? CycleDone : CycleDone + 1;

        public static bool IsRewardDay(int day, DailyRules rules) => day == rules.StreakLength;

        // Records today's Daily as finished and pays the reward; null if it was already done today.
        public DailyReward Complete()
        {
            if (DoneToday) return null;
            int streak = Streak + 1;
            Data.DailyStreak = streak;
            Data.DailyLastDone = Key(Today);
            if (streak > Data.DailyBestStreak) Data.DailyBestStreak = streak;
            _store.Save();

            int day = (streak - 1) % Rules.StreakLength + 1;
            var reward = new DailyReward { Day = day, Streak = streak, Hints = Rules.HintReward };
            _wallet.AddHints(reward.Hints);
            if (IsRewardDay(day, Rules))
            {
                reward.Unlimited = Rules.LastDayUnlimited;
                _hearts.AddUnlimited(reward.Unlimited);
            }
            return reward;
        }

        private static string Key(DateTime date) => LocalDay.Key(date);
    }
}
