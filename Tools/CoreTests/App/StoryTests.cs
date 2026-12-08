using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

namespace CaseDoku.Tests
{
    public class StoryTests
    {
        // Story A has 10 Easy cases and 2 Medium ones; story B opens after 3 solved cases of A.
        private static (StoryService stories, CaseProgressService progress) Build()
        {
            var cases = new System.Collections.Generic.List<CaseData>();
            for (int i = 1; i <= 10; i++) cases.Add(Case("a", "Easy", i));
            for (int i = 1; i <= 2; i++) cases.Add(Case("a", "Medium", i));
            cases.Add(Case("b", "Easy", 1));
            var stories = new[]
            {
                new StoryData { StoryId = "a", Order = 1, UnlockCasesRequired = 0 },
                new StoryData { StoryId = "b", Order = 2, UnlockCasesRequired = 3 },
                new StoryData { StoryId = "x", Order = 3, IsExclusive = true },
            };
            var progress = new CaseProgressService(new ProgressStore(new MemorySaveStore()));
            return (new StoryService(new CaseLibrary(stories, cases), progress), progress);
        }

        private static CaseData Case(string story, string difficulty, int n) =>
            new CaseData { CaseId = $"{story}_{difficulty}_{n}", StoryId = story, Difficulty = difficulty, CaseNumber = n };

        private static CaseData Find(StoryService s, string id) => s.Library.Find(id);

        [Fact]
        public void ASolveReportsTheChapterAndTheStoryItOpens()
        {
            var (stories, progress) = Build();
            StoryData a = stories.Library.Story("a");
            a.Chapters = new[]
            {
                new ChapterData { UnlockCases = 2, Title = new LocText("One", "Một"), Text = new LocText("", "") },
                new ChapterData { UnlockCases = 3, Title = new LocText("Two", "Hai"), Text = new LocText("", "") },
            };
            progress.MarkSolved("a_Easy_1");
            StorySnapshot before = stories.Snapshot("a");
            progress.MarkSolved("a_Easy_2");
            StoryUnlocks first = stories.Opened(before);
            Assert.Equal(0, first.Chapter);
            Assert.Null(first.NewStory);

            before = stories.Snapshot("a");
            progress.MarkSolved("a_Easy_3");                 // 3 solved: chapter 2, and story b (needs 3)
            StoryUnlocks second = stories.Opened(before);
            Assert.Equal(1, second.Chapter);
            Assert.Equal("b", second.NewStory.StoryId);

            before = stories.Snapshot("a");
            progress.MarkSolved("a_Easy_4");
            Assert.False(stories.Opened(before).Any);
            Assert.Equal(2, stories.ChaptersOpen(a));
        }

        [Fact]
        public void SixUnsolvedCasesAreOpenPerDifficulty()
        {
            var (stories, progress) = Build();
            Assert.Equal(CaseState.Open, stories.StateOf(Find(stories, "a_Easy_6")));
            Assert.Equal(CaseState.Locked, stories.StateOf(Find(stories, "a_Easy_7")));

            progress.MarkSolved("a_Easy_2");
            Assert.Equal(CaseState.Solved, stories.StateOf(Find(stories, "a_Easy_2")));
            Assert.Equal(CaseState.Open, stories.StateOf(Find(stories, "a_Easy_7")));
            Assert.Equal(CaseState.Locked, stories.StateOf(Find(stories, "a_Easy_8")));
        }

        [Fact]
        public void NextStoryOpensAfterEnoughSolvedCases()
        {
            var (stories, progress) = Build();
            StoryData b = stories.Library.Story("b");
            Assert.False(stories.IsStoryOpen(b));
            Assert.Equal(CaseState.Locked, stories.StateOf(Find(stories, "b_Easy_1")));

            progress.MarkSolved("a_Easy_1");
            progress.MarkSolved("a_Easy_2");
            progress.MarkSolved("a_Medium_1");
            Assert.True(stories.IsStoryOpen(b));
        }

        [Fact]
        public void ExclusiveStoriesStayOutOfTheListAndLocked()
        {
            var (stories, _) = Build();
            Assert.DoesNotContain(stories.Library.Stories, s => s.StoryId == "x");
            Assert.False(stories.IsStoryOpen(stories.Library.Story("x")));
        }

        [Fact]
        public void NextCaseIsTheFirstOpenUnsolvedOne()
        {
            var (stories, progress) = Build();
            Assert.Equal("a_Easy_1", stories.NextCase().CaseId);
            progress.MarkSolved("a_Easy_1");
            Assert.Equal("a_Easy_2", stories.NextCase().CaseId);
            Assert.Equal("a_Medium_1", stories.NextCase("a", Difficulty.Medium).CaseId);
        }
    }
}
