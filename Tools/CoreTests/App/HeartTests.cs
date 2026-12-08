using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class HeartTests
    {
        private static (HeartService hearts, FakeClock clock, MemorySaveStore save) Build()
        {
            var save = new MemorySaveStore();
            var clock = new FakeClock(new DateTime(2026, 10, 15, 8, 0, 0, DateTimeKind.Utc));
            return (new HeartService(new ProgressStore(save), clock), clock, save);
        }

        [Fact]
        public void StartsFullAndDoesNotRefillWhenFull()
        {
            var (h, clock, _) = Build();
            Assert.Equal(10, h.Current);
            Assert.Null(h.NextHeartIn);
            clock.Pass(60);
            Assert.Equal(10, h.Current);
        }

        [Fact]
        public void WrongSubmitCostsOneAndRefillsEveryFifteenMinutes()
        {
            var (h, clock, _) = Build();
            h.LoseForWrongSubmit();
            h.LoseForWrongSubmit();
            Assert.Equal(8, h.Current);
            Assert.Equal(TimeSpan.FromMinutes(15), h.NextHeartIn);
            Assert.Equal(TimeSpan.FromMinutes(30), h.FullIn);

            clock.Pass(14);
            Assert.Equal(8, h.Current);
            clock.Pass(2);           // 16 min: one heart, next one 14 min later
            Assert.Equal(9, h.Current);
            Assert.Equal(TimeSpan.FromMinutes(14), h.NextHeartIn);
            clock.Pass(120);         // long absence: capped at the max
            Assert.Equal(10, h.Current);
            Assert.Null(h.NextHeartIn);
        }

        [Fact]
        public void LeavingCostsOneHeartAndNeverGoesBelowZero()
        {
            var (h, _, _) = Build();
            h.LoseForLeaving();
            Assert.Equal(9, h.Current);
            Assert.Equal(TimeSpan.FromMinutes(15), h.NextHeartIn);
            for (int i = 0; i < 12; i++) h.LoseForLeaving();
            Assert.Equal(0, h.Current);
        }

        [Fact]
        public void ZeroHeartsBlocksPlay()
        {
            var (h, _, _) = Build();
            for (int i = 0; i < 12; i++) h.LoseForWrongSubmit();
            Assert.Equal(0, h.Current);
            Assert.False(h.CanPlay);
        }

        [Fact]
        public void HeartsOverTheMaxNeverRefill()
        {
            var (h, clock, _) = Build();
            h.Add(3);
            Assert.Equal(13, h.Current);
            h.LoseForWrongSubmit();
            clock.Pass(60);
            Assert.Equal(12, h.Current);
            Assert.Null(h.NextHeartIn);
        }

        [Fact]
        public void ClockSetBackGivesNothingUntilItCatchesUp()
        {
            var (h, clock, _) = Build();
            h.LoseForWrongSubmit();
            clock.Pass(-120);        // player moves the clock two hours back
            Assert.Equal(9, h.Current);
            clock.Pass(130);         // back past the saved moment
            Assert.Equal(9, h.Current);
            clock.Pass(10);
            Assert.Equal(10, h.Current);
        }

        [Fact]
        public void TimeIsKeptAcrossRestarts()
        {
            var (h, clock, save) = Build();
            h.LoseForWrongSubmit();
            h.LoseForWrongSubmit();
            clock.Pass(31);
            var reopened = new HeartService(new ProgressStore(save), clock);
            Assert.Equal(10, reopened.Current);
        }

        [Fact]
        public void TimeTextFormats()
        {
            Assert.Equal("12:30", TimeText.Format(TimeSpan.FromSeconds(750)));
            Assert.Equal("2:12:30", TimeText.Format(new TimeSpan(2, 12, 30)));
            Assert.Equal("0:00", TimeText.Elapsed(0));
            Assert.Equal("1:05", TimeText.Elapsed(65));
            Assert.Equal("75:05", TimeText.Elapsed(75 * 60 + 5)); // the case timer never shows hours
        }
    }
}
