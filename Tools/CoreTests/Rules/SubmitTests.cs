using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class SubmitTests
    {
        private static AppServices Build(CaseData c)
        {
            // One plot chapter that opens with the first solve, so a solve has something to open.
            var story = new StoryData { StoryId = c.StoryId, Chapters = new[] { new ChapterData { UnlockCases = 1 } } };
            return new AppServices(new MemorySaveStore(), new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(new[] { story }, new[] { c }));
        }

        // The answer, or the answer with two suspects swapped (some clue breaks: the solution is unique).
        private static PuzzleState Board(CaseData c, bool right)
        {
            var at = new System.Collections.Generic.Dictionary<string, Pos>();
            foreach (PlacementData p in c.Solution) at[p.CharacterId] = new Pos(p.Row, p.Col);
            if (!right)
            {
                var swap = new System.Collections.Generic.List<string>();
                foreach (SuspectData s in c.Suspects)
                    if (!s.IsVictim && swap.Count < 2) swap.Add(s.CharacterId);
                (at[swap[0]], at[swap[1]]) = (at[swap[1]], at[swap[0]]);
            }
            var state = new PuzzleState(c);
            foreach (var kv in at) state.Place(kv.Key, kv.Value);
            return state;
        }

        [Fact]
        public void AWrongBoardCostsAHeartAndCountsForTheInterstitialOnly()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            AppServices app = Build(c);
            SubmitResult r = app.Submits.Submit(Board(c, false), 30f);
            Assert.False(r.Solved);
            Assert.NotEmpty(r.Violations);
            Assert.Equal(9, app.Hearts.Current);
            Assert.Equal(1, app.Progress.Data.SubmitsSinceInterstitial);
            Assert.False(app.Cases.IsSolved(c.CaseId));
            Assert.Null(r.Xp);
            Assert.Equal(0, app.Stats.DaysPlayed);
        }

        [Fact]
        public void SolvingAStoryCaseRecordsItAndAReplayEarnsNothing()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            AppServices app = Build(c);
            app.Resume.Save(Board(c, true).ToSaved(12f));

            SubmitResult r = app.Submits.Submit(Board(c, true), 60f);
            Assert.True(r.Solved);
            Assert.True(app.Cases.IsSolved(c.CaseId));
            Assert.Equal(10, app.Hearts.Current);
            Assert.True(r.Xp.First);
            Assert.True(r.Xp.Total > 0);
            Assert.Equal(0, r.Unlocks.Chapter);
            Assert.Equal("bram", r.NewSuspect);
            Assert.Null(r.DailyReward);
            Assert.Null(app.Resume.Case);
            Assert.Equal(1, app.Stats.DaysPlayed);

            SubmitResult again = app.Submits.Submit(Board(c, true), 60f);
            Assert.True(again.Solved);
            Assert.Equal(0, again.Xp.Total);
            Assert.Null(again.NewSuspect);
            Assert.False(again.Unlocks.Any);
            Assert.Equal(2, app.Progress.Data.SubmitsSinceInterstitial);
        }

        [Fact]
        public void ADailyCountsForTheStreakNotTheStory()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            c.CaseId = "daily_easy_001";
            c.StoryId = DailyPool.StoryId;
            AppServices app = Build(c);

            SubmitResult r = app.Submits.Submit(Board(c, true), 60f);
            Assert.Equal(1, r.DailyReward.Day);
            Assert.True(r.Xp.Total > 0);
            Assert.Null(r.Unlocks);
            Assert.Equal(0, app.Cases.SolvedCount);
            Assert.Equal(1, app.Progress.Data.DailiesSolved);
            Assert.Equal(1, app.TotalSolved);

            SubmitResult again = app.Submits.Submit(Board(c, true), 60f);
            Assert.Null(again.DailyReward);
            Assert.Equal(0, again.Xp.Total);
            Assert.Equal(1, app.Progress.Data.DailiesSolved);
        }

        [Fact]
        public void AFirstDailySolveGoesToTheLeaderboard()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            c.CaseId = "daily_easy_001";
            c.StoryId = DailyPool.StoryId;
            AppServices app = Build(c);
            string day = LocalDay.Key(app.Daily.Today);

            LeaderboardPage before = null;
            app.Leaderboard.FetchDaily(day, 5, p => before = p);
            Assert.Equal(LeaderboardState.Offline, before.State);
            Assert.Null(before.Me);

            app.Submits.Submit(Board(c, true), 95.6f);
            LeaderboardPage after = null;
            app.Leaderboard.FetchDaily(day, 5, p => after = p);
            Assert.True(after.Me.IsMe);
            Assert.Equal(95, after.Me.Seconds);
            Assert.Equal(0, after.Me.Rank);

            app.Submits.Submit(Board(c, true), 30f); // a replay of a finished Daily does not count
            app.Leaderboard.FetchDaily(day, 5, p => after = p);
            Assert.Equal(95, after.Me.Seconds);

            LeaderboardPage other = null;
            app.Leaderboard.FetchDaily("2000-01-01", 5, p => other = p);
            Assert.Null(other.Me);
        }

        [Fact]
        public void TheOfflineLeaderboardKeepsTheBestTimeOfTheDay()
        {
            var save = new MemorySaveStore();
            var board = new OfflineLeaderboardService(new ProgressStore(save));
            board.SubmitDaily("2026-12-02", "daily_easy_001", 80);
            board.SubmitDaily("2026-12-02", "daily_easy_001", 120);
            board.SubmitDaily("2026-12-02", "daily_easy_001", 60);
            LeaderboardPage page = null;
            new OfflineLeaderboardService(new ProgressStore(save)).FetchDaily("2026-12-02", 5, p => page = p);
            Assert.Equal(60, page.Me.Seconds);
            board.SubmitDaily("2026-12-03", "daily_easy_002", 200);
            board.FetchDaily("2026-12-03", 5, p => page = p);
            Assert.Equal(200, page.Me.Seconds);
        }

        [Fact]
        public void TheStarterPackGivesHintsAndHeartsOnce()
        {
            var app = new AppServices(new MemorySaveStore(), new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()));
            ProductDef starter = app.Shop.Catalog.Find(ShopCatalog.StarterId);
            Assert.Equal("P40", starter.Code);
            Assert.Equal(ProductType.NonConsumable, starter.Type);
            int hints = app.Wallet.Hints;
            PurchaseResult result = null;
            app.Shop.Buy(starter, r => result = r);
            Assert.Equal(PurchaseOutcome.Granted, result.Outcome);
            Assert.Equal(hints + 25, app.Wallet.Hints);
            Assert.True(app.Hearts.IsUnlimited);
            Assert.False(app.Shop.CanBuy(starter));
            app.Shop.Buy(starter, r => result = r);
            Assert.NotEqual(PurchaseOutcome.Granted, result.Outcome);
            Assert.Equal(hints + 25, app.Wallet.Hints);
        }

        [Fact]
        public void SolvedCasesSurviveAReloadAndTheDebugClear()
        {
            var save = new MemorySaveStore();
            var cases = new CaseProgressService(new ProgressStore(save));
            cases.MarkSolved("a");
            cases.MarkSolved("a");
            Assert.Equal(1, cases.SolvedCount);
            var reloaded = new CaseProgressService(new ProgressStore(save));
            Assert.True(reloaded.IsSolved("a"));
            reloaded.ClearAll();
            Assert.False(reloaded.IsSolved("a"));
            Assert.Empty(save.Saved.SolvedCases);
        }

        [Fact]
        public void DayKeysIgnoreThePhonesCalendar()
        {
            System.Globalization.CultureInfo before = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("th-TH");
                Assert.Equal("2026-11-16", LocalDay.Key(new DateTime(2026, 11, 16)));
                Assert.True(LocalDay.TryParse("2026-11-16", out DateTime d));
                Assert.Equal(new DateTime(2026, 11, 16), d);
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = before;
            }
        }
    }
}
