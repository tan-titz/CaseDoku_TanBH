using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    // Events reach the sink with Firebase-ready names and parameters (Core GameEvents).
    public class AnalyticsTests : IDisposable
    {
        private sealed class Recorder : IAnalyticsSink
        {
            public readonly List<(string name, Dictionary<string, object> p)> Events = new List<(string, Dictionary<string, object>)>();

            public void Log(string name, IReadOnlyList<KeyValuePair<string, object>> parameters)
            {
                var p = new Dictionary<string, object>();
                foreach (var kv in parameters) p[kv.Key] = kv.Value;
                Events.Add((name, p));
            }

            public Dictionary<string, object> Last(string name) => Events.FindLast(e => e.name == name).p;

            public readonly Dictionary<string, string> User = new Dictionary<string, string>();

            public void SetUserProperty(string name, string value) => User[name] = value;
        }

        private readonly Recorder _events = new Recorder();

        public AnalyticsTests() => Analytics.SetSink(_events);

        public void Dispose() => Analytics.SetSink(null);

        [Fact]
        public void ASubmitLogsLevelEndWithTheCaseAndTheOutcome()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            c.StampVersion("{\"CaseId\":\"x\"}");
            var app = new AppServices(new MemorySaveStore(), new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(new[] { new StoryData { StoryId = c.StoryId } }, new[] { c }));
            app.Cases.StartTry(c.CaseId);
            app.Cases.StartTry(c.CaseId);
            var state = new PuzzleState(c);
            foreach (PlacementData p in c.Solution) state.Place(p.CharacterId, new Pos(p.Row, p.Col));
            state.RevealHint();
            app.Submits.Submit(state, 42.7f);

            var e = _events.Last(GameEvents.LevelEnd);
            Assert.Equal("nextdoor_easy_01", e["level_name"]);
            Assert.Equal(c.Version, e["level_version"]);
            Assert.Equal(8, ((string)e["level_version"]).Length);
            Assert.Equal(2L, e["attempt"]);
            Assert.Equal(1L, e["submit"]);
            Assert.Equal(100L, e["progress"]);
            Assert.Equal(0L, e["wrong"]);
            Assert.Equal(c.StoryId, e["story"]);
            Assert.Equal("Easy", e["difficulty"]);
            Assert.Equal(false, e["daily"]);
            Assert.Equal(true, e["success"]);
            Assert.Equal(42L, e["seconds"]);
            Assert.Equal(1L, e["hints_used"]);
            Assert.True(e.Count <= 25);
        }

        [Fact]
        public void AdsAndPurchasesAreLogged()
        {
            var ads = new OfflineAdService();
            var app = new AppServices(new MemorySaveStore(), new SystemClock(), ads, new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()));
            app.Ads.Watch(AdPlacement.Hearts, null);
            Assert.Equal("hearts", _events.Last(GameEvents.AdRewarded)["placement"]);
            Assert.Equal("rewarded", _events.Last(GameEvents.AdRewarded)["result"]);

            ads.NextResult = AdResult.Closed;
            app.Ads.Watch(AdPlacement.Hearts, null);
            Assert.Equal("closed", _events.Last(GameEvents.AdRewarded)["result"]);

            app.Shop.Buy(app.Shop.Catalog.Find("hints_50"), null);
            Assert.Equal("hints_50", _events.Last(GameEvents.PurchaseGranted)["product_id"]);
        }

        [Fact]
        public void AWrongSubmitLogsHowFarTheBoardGotAndTheRuleBreaks()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var app = new AppServices(new MemorySaveStore(), new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(new[] { new StoryData { StoryId = c.StoryId } }, new[] { c }));
            var state = new PuzzleState(c);
            app.Submits.Submit(state, 5f);   // only the victim on the board
            app.Submits.Submit(state, 9f);

            var e = _events.Last(GameEvents.LevelEnd);
            Assert.Equal(false, e["success"]);
            Assert.Equal(2L, e["submit"]);
            Assert.Equal(0L, e["progress"]);
            Assert.True((long)e["wrong"] > 0);
            Assert.Equal(1L, e["attempt"]);   // no StartTry yet: counts as the first

            GameEvents.CaseLeft(state, 1, 12f);
            Assert.Equal(2L, _events.Last(GameEvents.LevelQuit)["submits"]);
        }

        [Fact]
        public void TriesAreCountedPerCaseAndSaved()
        {
            var save = new MemorySaveStore();
            var cases = new CaseProgressService(new ProgressStore(save));
            Assert.Equal(1, cases.Tries("a"));
            Assert.Equal(1, cases.StartTry("a"));
            Assert.Equal(2, cases.StartTry("a"));
            Assert.Equal(1, cases.StartTry("b"));
            Assert.Equal(2, new CaseProgressService(new ProgressStore(save)).Tries("a"));
        }

        [Fact]
        public void SubmitsSurviveASavedBoard()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var state = new PuzzleState(c);
            state.Submit();
            var again = new PuzzleState(c);
            again.Restore(state.ToSaved(3f));
            Assert.Equal(1, again.Submits);
        }

        [Fact]
        public void PlayerPropertiesAreSentAtStartAndAfterASolve()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var app = new AppServices(new MemorySaveStore(), new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(new[] { new StoryData { StoryId = c.StoryId } }, new[] { c }));
            Assert.Equal("0", _events.User[GameEvents.SolvedTotal]);
            Assert.Equal("0", _events.User[GameEvents.NoAds]);
            var state = new PuzzleState(c);
            foreach (PlacementData p in c.Solution) state.Place(p.CharacterId, new Pos(p.Row, p.Col));
            app.Submits.Submit(state, 10f);
            Assert.Equal("1", _events.User[GameEvents.SolvedTotal]);
            app.Shop.Buy(app.Shop.Catalog.Find(ShopCatalog.RemoveAdsId), null);
            Assert.Equal("1", _events.User[GameEvents.NoAds]);
        }

        [Fact]
        public void ACaseVersionChangesWithItsTextButNotItsLineEndings()
        {
            string lf = "{\n  \"CaseId\": \"a\"\n}";
            Assert.Equal(CaseData.VersionOf(lf), CaseData.VersionOf(lf.Replace("\n", "\r\n")));
            Assert.Equal(CaseData.VersionOf(lf), CaseData.VersionOf("\uFEFF" + lf));
            Assert.NotEqual(CaseData.VersionOf(lf), CaseData.VersionOf(lf.Replace("a", "b")));
            Assert.Matches("^[0-9a-f]{8}$", CaseData.VersionOf(lf));
            Assert.Equal("", CaseData.VersionOf(""));
        }

        [Fact]
        public void EveryEventNameFitsFirebase()
        {
            foreach (string name in new[] { GameEvents.LevelStart, GameEvents.LevelEnd, GameEvents.LevelQuit,
                         GameEvents.TutorialBegin, GameEvents.TutorialComplete, GameEvents.HintUsed, GameEvents.AdRewarded,
                         GameEvents.AdInterstitial, GameEvents.AdImpression, GameEvents.PurchaseGranted, GameEvents.TutorialStep,
                         GameEvents.OutOfHints, GameEvents.OutOfHearts, GameEvents.ShopOpen })
                Assert.Matches("^[a-z][a-z0-9_]{0,39}$", name);
            foreach (string name in new[] { GameEvents.SolvedTotal, GameEvents.NoAds })
                Assert.Matches("^[a-z][a-z0-9_]{0,23}$", name);
        }
    }
}
