using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Days played and the play streak (tab Nội dung N32, N33; S12). A day played is a local calendar day with at least
    // one case solved, Daily or story, first time or not. The play streak only shows in Stats: it pays nothing.
    public sealed class StatsService
    {
        private readonly ProgressStore _store;
        private readonly IClock _clock;
        private HashSet<string> _days;

        public StatsService(ProgressStore store, IClock clock)
        {
            _store = store;
            _clock = clock;
        }

        private PlayerProgress Data => _store.Data;
        private HashSet<string> Days => _days ?? (_days = new HashSet<string>(Data.PlayedDays));

        public DateTime Today => LocalDay.Today(_clock);
        public int DaysPlayed => Days.Count;
        public int DailiesSolved => Data.DailiesSolved;

        public bool Played(DateTime day) => Days.Contains(Key(day));

        // Call on every solve; daily: today's Daily was finished for the first time.
        public void RecordSolve(bool daily)
        {
            bool changed = false;
            string today = Key(Today);
            if (Days.Add(today))
            {
                Data.PlayedDays.Add(today);
                changed = true;
            }
            if (daily)
            {
                Data.DailiesSolved++;
                changed = true;
            }
            if (changed) _store.Save();
        }

        // Days in a row up to today, or up to yesterday while today has not been played yet.
        public int CurrentStreak
        {
            get
            {
                DateTime day = Played(Today) ? Today : Today.AddDays(-1);
                int streak = 0;
                while (Played(day))
                {
                    streak++;
                    day = day.AddDays(-1);
                }
                return streak;
            }
        }

        public int BestStreak
        {
            get
            {
                var dates = new List<DateTime>();
                foreach (string key in Days)
                    if (LocalDay.TryParse(key, out DateTime d))
                        dates.Add(d);
                dates.Sort();
                int best = 0, run = 0;
                for (int i = 0; i < dates.Count; i++)
                {
                    run = i > 0 && (dates[i] - dates[i - 1]).Days == 1 ? run + 1 : 1;
                    best = Math.Max(best, run);
                }
                return best;
            }
        }

        // Monday of the current week; the streak row in Stats shows Monday to Sunday.
        public DateTime WeekStart => Today.AddDays(-(((int)Today.DayOfWeek + 6) % 7));

        private static string Key(DateTime date) => LocalDay.Key(date);
    }
}
