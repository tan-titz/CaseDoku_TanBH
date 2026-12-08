using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class DailyTests
    {
        // Local noon, so the local calendar day never depends on the machine's time zone.
        private static CaseData Case(string id) => new CaseData { CaseId = id, StoryId = DailyPool.StoryId };

        private static (AppServices app, FakeClock clock) Build(int perLevel = 3)
        {
            var entries = new System.Collections.Generic.List<DailyEntry>();
            foreach (Difficulty d in CaseLibrary.Difficulties)
                for (int i = 1; i <= perLevel; i++)
                {
                    string id = $"daily_{d.ToString().ToLowerInvariant()}_{i:000}";
                    entries.Add(new DailyEntry(d, i, () => Case(id)));
                }
            var clock = new FakeClock();
            clock.SetLocal(2026, 1, 5); // a Monday
            var app = new AppServices(new MemorySaveStore(), clock, new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()), new DailyPool(entries));
            return (app, clock);
        }

        [Fact]
        public void DifficultyFollowsTheWeekday()
        {
            Assert.Equal(Difficulty.Easy, DailyRules.DifficultyOn(DayOfWeek.Monday));
            Assert.Equal(Difficulty.Easy, DailyRules.DifficultyOn(DayOfWeek.Tuesday));
            Assert.Equal(Difficulty.Medium, DailyRules.DifficultyOn(DayOfWeek.Wednesday));
            Assert.Equal(Difficulty.Medium, DailyRules.DifficultyOn(DayOfWeek.Friday));
            Assert.Equal(Difficulty.Hard, DailyRules.DifficultyOn(DayOfWeek.Saturday));
            Assert.Equal(Difficulty.Hard, DailyRules.DifficultyOn(DayOfWeek.Sunday));
        }

        [Fact]
        public void PoolWalksEachDifficultyInOrderAndWraps()
        {
            var (app, _) = Build();
            DailyPool pool = app.Daily.Pool;
            Assert.Equal("daily_easy_001", pool.CaseFor(new DateTime(2026, 1, 5)).CaseId);   // Monday, week 0
            Assert.Equal("daily_easy_002", pool.CaseFor(new DateTime(2026, 1, 6)).CaseId);   // Tuesday
            Assert.Equal("daily_medium_001", pool.CaseFor(new DateTime(2026, 1, 7)).CaseId); // Wednesday
            Assert.Equal("daily_hard_002", pool.CaseFor(new DateTime(2026, 1, 11)).CaseId);  // Sunday
            Assert.Equal("daily_easy_003", pool.CaseFor(new DateTime(2026, 1, 12)).CaseId);  // next Monday
            Assert.Equal("daily_easy_001", pool.CaseFor(new DateTime(2026, 1, 13)).CaseId);  // wraps after 3
            Assert.Same(pool.CaseFor(new DateTime(2026, 1, 5)), pool.CaseFor(new DateTime(2026, 1, 5)));
            Assert.NotNull(pool.CaseFor(new DateTime(2025, 12, 31)));                        // before the epoch
        }

        [Fact]
        public void IdsParse()
        {
            Assert.True(DailyPool.TryParseId("daily_medium_012", out Difficulty d, out int n));
            Assert.Equal(Difficulty.Medium, d);
            Assert.Equal(12, n);
            Assert.False(DailyPool.TryParseId("nextdoor_easy_01", out _, out _));
        }

        [Fact]
        public void StreakPaysHintsAndResetsAfterAMissedDay()
        {
            var (app, clock) = Build();
            DailyService daily = app.Daily;
            Assert.Equal(1, daily.TodayCycleDay);
            DailyReward first = daily.Complete();
            Assert.Equal(1, first.Day);
            Assert.Equal(5, app.Wallet.Hints); // 3 on install + 2
            Assert.True(daily.DoneToday);
            Assert.Null(daily.Complete());     // once a day

            clock.Days(1);
            Assert.False(daily.DoneToday);
            Assert.Equal(1, daily.Streak);     // yesterday still counts
            Assert.Equal(2, daily.Complete().Day);

            clock.Days(1);
            clock.Days(1);                   // a day missed
            Assert.Equal(0, daily.Streak);
            Assert.Equal(1, daily.Complete().Day);
        }

        [Fact]
        public void DaySevenGivesAnHourOfUnlimitedHeartsAndTheCycleRestarts()
        {
            var (app, clock) = Build();
            DailyReward reward = null;
            for (int i = 0; i < 7; i++)
            {
                reward = app.Daily.Complete();
                if (i < 6) { Assert.Equal(TimeSpan.Zero, reward.Unlimited); clock.Days(1); }
            }
            Assert.Equal(7, reward.Day);
            Assert.Equal(TimeSpan.FromHours(1), reward.Unlimited);
            Assert.True(app.Hearts.IsUnlimited);
            app.Hearts.LoseForWrongSubmit();
            Assert.Equal(10, app.Hearts.Current);

            clock.Days(1);
            Assert.False(app.Hearts.IsUnlimited);
            Assert.Equal(0, app.Daily.CycleDone);   // a fresh cycle before today's Daily
            Assert.Equal(1, app.Daily.TodayCycleDay);
            Assert.Equal(1, app.Daily.Complete().Day);
            Assert.Equal(8, app.Daily.Streak);
        }
    }
}
