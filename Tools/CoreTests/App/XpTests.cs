using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class XpTests
    {
        private static XpService Build() => new XpService(new ProgressStore(new MemorySaveStore()));

        [Fact]
        public void TimeXpMatchesTheSheet()
        {
            var rules = new XpRules();
            Assert.Equal(50, rules.TimeXp(Difficulty.Medium, 5 * 60));   // Tham số example
            Assert.Equal(38, rules.TimeXp(Difficulty.Medium, 6 * 60 + 12)); // Figma S10: Medium 6:12
            Assert.Equal(1, rules.TimeXp(Difficulty.Medium, 9 * 60 + 57));  // Medium 9:57 gives 1
            Assert.Equal(1, rules.TimeXp(Difficulty.Easy, 30 * 60));        // slower than par
            Assert.Equal(100, rules.TimeXp(Difficulty.Hard, 0));
        }

        [Fact]
        public void FirstSolveScoresAndAReplayDoesNot()
        {
            XpService xp = Build();
            XpAward first = xp.Award(Difficulty.Medium, 6 * 60 + 12, true);
            Assert.Equal(388, first.Total);                                // Figma S10: 250 + 38 + 100
            Assert.Equal(0, first.Before);
            Assert.Equal(388, first.After);
            XpAward replay = xp.Award(Difficulty.Medium, 60, false);
            Assert.Equal(0, replay.Total);
            Assert.Equal(388, xp.Total);
        }

        [Fact]
        public void RanksFollowTheThresholds()
        {
            var rules = new XpRules();
            Assert.Equal("unranked", rules.Ranks[rules.RankIndex(0)].Key);
            Assert.Equal("unranked", rules.Ranks[rules.RankIndex(499)].Key);
            Assert.Equal("rookie", rules.Ranks[rules.RankIndex(500)].Key);
            Assert.Equal("rookie", rules.Ranks[rules.RankIndex(1940)].Key);
            Assert.Equal("detective", rules.Ranks[rules.RankIndex(3000)].Key);
            Assert.Equal("legend", rules.Ranks[rules.RankIndex(1000000)].Key);
        }
    }
}
