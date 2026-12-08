using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class StatsTests
    {
        [Fact]
        public void StreaksCountDaysInARow()
        {
            var clock = new FakeClock();
            clock.SetLocal(2026, 10, 19); // a Monday
            var stats = new StatsService(new ProgressStore(new MemorySaveStore()), clock);
            Assert.Equal(new DateTime(2026, 10, 19), stats.WeekStart);

            stats.RecordSolve(false);
            stats.RecordSolve(true);            // same day: still one day played
            Assert.Equal(1, stats.DaysPlayed);
            Assert.Equal(1, stats.DailiesSolved);
            clock.Days(1); stats.RecordSolve(false);
            clock.Days(1); stats.RecordSolve(false);
            Assert.Equal(3, stats.CurrentStreak);
            clock.Days(1);                      // not played yet today: the streak still counts to yesterday
            Assert.Equal(3, stats.CurrentStreak);
            clock.Days(1);                      // a day missed
            Assert.Equal(0, stats.CurrentStreak);
            stats.RecordSolve(false);
            Assert.Equal(1, stats.CurrentStreak);
            Assert.Equal(3, stats.BestStreak);
            Assert.Equal(4, stats.DaysPlayed);
            Assert.Equal(new DateTime(2026, 10, 19), stats.WeekStart); // Friday 23 is in the same week
        }
    }
}
