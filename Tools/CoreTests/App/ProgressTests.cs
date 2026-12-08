using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class ProgressTests
    {
        private static AppServices NewApp(ISaveStore save) =>
            new AppServices(save, new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), Array.Empty<CaseData>()));

        [Fact]
        public void NewPlayerGetsDefaults()
        {
            var app = NewApp(new MemorySaveStore());
            Assert.True(app.Settings.AutoMark);
            Assert.True(app.Settings.Sound);
            Assert.Equal(Lang.En, app.Settings.Language);
            Assert.Equal(0, app.Cases.SolvedCount);
            Assert.Equal(10, app.Hearts.Current);
            Assert.Equal(3, app.Wallet.Hints);
        }

        [Fact]
        public void AnUnfinishedCaseIsKeptUntilCleared()
        {
            CaseData c = Fixture.Case("nextdoor_easy_01");
            var save = new MemorySaveStore();
            AppServices app = new AppServices(save, new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), new[] { c }));
            Assert.Null(app.Resume.Case);
            app.Resume.Save(new PuzzleState(c).ToSaved(5f));
            AppServices again = new AppServices(save, new SystemClock(), new OfflineAdService(), new OfflineStoreService(),
                new CaseLibrary(Array.Empty<StoryData>(), new[] { c }));
            Assert.Same(c, again.Resume.Case);
            again.Resume.Clear();
            Assert.Null(again.Resume.Case);
            Assert.Equal("", save.Saved.Unfinished.CaseId);
        }

        [Fact]
        public void AnUnfinishedCaseThatIsGoneIsNotReopened()
        {
            var save = new MemorySaveStore { Saved = new PlayerProgress() };
            save.Saved.Unfinished.CaseId = "daily_easy_001"; // yesterday's Daily, not in the library
            Assert.Null(NewApp(save).Resume.Case);
        }

        [Fact]
        public void UpgradeRepairsAnOldOrDamagedSave()
        {
            var old = new PlayerProgress { Version = 0, Settings = null, SolvedCases = null, Unfinished = null };
            PlayerProgress p = ProgressStore.Upgrade(old);
            Assert.Equal(PlayerProgress.CurrentVersion, p.Version);
            Assert.NotNull(p.Settings);
            Assert.NotNull(p.SolvedCases);
            Assert.Equal("", p.Unfinished.CaseId);
        }

        [Fact]
        public void OnlyANewPlayerGetsTheTutorialAfterTheUpdate()
        {
            Assert.False(NewApp(new MemorySaveStore()).GuideDone);
            var fresh = new PlayerProgress { Version = 2 };
            Assert.False(ProgressStore.Upgrade(fresh).TutorialSeen);
            var playing = new PlayerProgress { Version = 2 };
            playing.SolvedCases.Add("nextdoor_easy_01");
            Assert.True(ProgressStore.Upgrade(playing).TutorialSeen);
            var daily = new PlayerProgress { Version = 2, DailiesSolved = 1 };
            Assert.True(ProgressStore.Upgrade(daily).TutorialSeen);

            var save = new MemorySaveStore();
            var app = NewApp(save);
            app.MarkGuideDone();
            Assert.True(save.Saved.TutorialSeen);
        }

        [Fact]
        public void SolvedCasesAreSavedOnce()
        {
            var save = new MemorySaveStore();
            var app = NewApp(save);
            app.Cases.MarkSolved("nextdoor_easy_01");
            app.Cases.MarkSolved("nextdoor_easy_01");
            Assert.Equal(1, save.SaveCount);

            var reloaded = NewApp(save);
            Assert.True(reloaded.Cases.IsSolved("nextdoor_easy_01"));
        }

        [Fact]
        public void LanguageSettingDrivesLocale()
        {
            var app = NewApp(new MemorySaveStore());
            try
            {
                app.Settings.Language = Lang.Vi;
                Assert.Equal(Lang.Vi, Locale.Current);
            }
            finally { Locale.Current = Lang.En; }
        }
    }
}
