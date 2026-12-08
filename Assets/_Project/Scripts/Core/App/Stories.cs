using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // One story (sheet "Dữ liệu level", Story table). Loaded from Data/Stories.json.
    [Serializable]
    public class StoryData
    {
        public string StoryId;
        public LocText Name;
        public string Cover;                  // cover sprite key ("nextdoor" -> cover_nextdoor)
        public int Order;
        public int UnlockCasesRequired = 20;  // cases of the previous story to solve before this one opens (N05)
        public bool IsExclusive;              // bought from the Exclusive popup, not in the story list (S18)
        public string ProductId;
        public bool ComingSoon;               // shown locked with a COMING SOON stamp: no cases yet, not on sale (S02)
        public ChapterData[] Chapters;        // the plot (S19), opened chapter by chapter (N06)
    }

    // One chapter of a story's plot: opens once this many of the story's cases are solved.
    [Serializable]
    public class ChapterData
    {
        public int UnlockCases;
        public LocText Title;
        public LocText Text;
    }

    // What the cases solved so far had opened, taken before a solve to see what the solve opens.
    public sealed class StorySnapshot
    {
        public string StoryId;
        public int Chapters;
        public HashSet<string> OpenStories;
    }

    // What one solve opened: a plot chapter of its story (-1: none) and a story that was locked (null: none).
    public sealed class StoryUnlocks
    {
        public string StoryId;
        public int Chapter = -1;
        public StoryData NewStory;

        public bool Any => Chapter >= 0 || NewStory != null;
    }

    [Serializable]
    public class StoryList
    {
        public StoryData[] Stories;
    }

    public enum CaseState { Locked, Open, Solved }

    // Every story and case the game ships with, indexed for the menus.
    public sealed class CaseLibrary
    {
        private readonly List<StoryData> _stories = new List<StoryData>();
        private readonly Dictionary<string, CaseData> _cases = new Dictionary<string, CaseData>();
        private readonly Dictionary<string, List<CaseData>> _byTrack = new Dictionary<string, List<CaseData>>();

        public CaseLibrary(IEnumerable<StoryData> stories, IEnumerable<CaseData> cases)
        {
            _stories.AddRange(stories);
            _stories.Sort((a, b) => a.Order.CompareTo(b.Order));
            foreach (CaseData c in cases)
            {
                _cases[c.CaseId] = c;
                string track = Track(c.StoryId, c.Level);
                if (!_byTrack.TryGetValue(track, out List<CaseData> list)) _byTrack[track] = list = new List<CaseData>();
                list.Add(c);
            }
            foreach (List<CaseData> list in _byTrack.Values) list.Sort((a, b) => a.CaseNumber.CompareTo(b.CaseNumber));
        }

        public IEnumerable<StoryData> Stories
        {
            get { foreach (StoryData s in _stories) if (!s.IsExclusive) yield return s; }
        }

        // Exclusive ones too (they are sold, not listed).
        public IReadOnlyList<StoryData> AllStories => _stories;

        public StoryData Story(string storyId) => _stories.Find(s => s.StoryId == storyId);

        public CaseData Find(string caseId) => _cases.TryGetValue(caseId, out CaseData c) ? c : null;

        // The cases of one difficulty in one story, by case number.
        public IReadOnlyList<CaseData> Cases(string storyId, Difficulty difficulty) =>
            _byTrack.TryGetValue(Track(storyId, difficulty), out List<CaseData> list) ? list : (IReadOnlyList<CaseData>)Array.Empty<CaseData>();

        public int CaseCount(string storyId)
        {
            int n = 0;
            foreach (Difficulty d in Difficulties) n += Cases(storyId, d).Count;
            return n;
        }

        public static readonly Difficulty[] Difficulties = { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard };

        private static string Track(string storyId, Difficulty d) => storyId + "/" + d;
    }

    // What is open (N04, N05) and what to play next. Pure rules over the library and the saved progress.
    public sealed class StoryService
    {
        // Each difficulty always has this many unsolved cases open (N04).
        public const int OpenUnsolvedPerDifficulty = 6;

        private readonly CaseProgressService _progress;
        private readonly OwnedProducts _owned;

        public CaseLibrary Library { get; }

        public StoryService(CaseLibrary library, CaseProgressService progress, OwnedProducts owned = null)
        {
            Library = library;
            _progress = progress;
            _owned = owned;
        }

        // The first story is always open; each later one opens when enough cases of the story before it are solved,
        // or once bought (P20). Exclusive stories open only when bought (P21).
        public bool IsStoryOpen(StoryData story)
        {
            if (story.ComingSoon) return false;
            if (_owned != null && _owned.Owns(story.ProductId)) return true;
            if (story.IsExclusive) return false;
            StoryData previous = null;
            foreach (StoryData s in Library.Stories)
            {
                if (s.StoryId == story.StoryId) return previous == null || SolvedCount(previous.StoryId) >= story.UnlockCasesRequired;
                previous = s;
            }
            return false;
        }

        public int ChaptersOpen(StoryData story)
        {
            if (story?.Chapters == null) return 0;
            int solved = SolvedCount(story.StoryId), n = 0;
            foreach (ChapterData c in story.Chapters)
                if (solved >= c.UnlockCases) n++;
            return n;
        }

        public StorySnapshot Snapshot(string storyId)
        {
            var open = new HashSet<string>();
            foreach (StoryData s in Library.Stories)
                if (IsStoryOpen(s)) open.Add(s.StoryId);
            return new StorySnapshot { StoryId = storyId, Chapters = ChaptersOpen(Library.Story(storyId)), OpenStories = open };
        }

        // Compares now with a snapshot taken before the solve.
        public StoryUnlocks Opened(StorySnapshot before)
        {
            var result = new StoryUnlocks { StoryId = before.StoryId };
            int chapters = ChaptersOpen(Library.Story(before.StoryId));
            if (chapters > before.Chapters) result.Chapter = chapters - 1;
            foreach (StoryData s in Library.Stories)
                if (!before.OpenStories.Contains(s.StoryId) && IsStoryOpen(s)) { result.NewStory = s; break; }
            return result;
        }

        public int SolvedCount(string storyId)
        {
            int n = 0;
            foreach (Difficulty d in CaseLibrary.Difficulties) n += SolvedCount(storyId, d);
            return n;
        }

        public int SolvedCount(string storyId, Difficulty d)
        {
            int n = 0;
            foreach (CaseData c in Library.Cases(storyId, d)) if (_progress.IsSolved(c.CaseId)) n++;
            return n;
        }

        public CaseState StateOf(CaseData c)
        {
            if (_progress.IsSolved(c.CaseId)) return CaseState.Solved;
            StoryData story = Library.Story(c.StoryId);
            if (story == null || !IsStoryOpen(story)) return CaseState.Locked;
            int unsolvedBefore = 0;
            foreach (CaseData other in Library.Cases(c.StoryId, c.Level))
            {
                if (other == c) break;
                if (!_progress.IsSolved(other.CaseId)) unsolvedBefore++;
            }
            return unsolvedBefore < OpenUnsolvedPerDifficulty ? CaseState.Open : CaseState.Locked;
        }

        // The case Home offers: the first open, unsolved case, story by story, Easy first. Null when none is left.
        public CaseData NextCase()
        {
            foreach (StoryData s in Library.Stories)
            {
                if (!IsStoryOpen(s)) continue;
                foreach (Difficulty d in CaseLibrary.Difficulties)
                    foreach (CaseData c in Library.Cases(s.StoryId, d))
                        if (StateOf(c) == CaseState.Open) return c;
            }
            return null;
        }

        // The first open unsolved case of one difficulty, shown as NEXT in case select.
        public CaseData NextCase(string storyId, Difficulty d)
        {
            foreach (CaseData c in Library.Cases(storyId, d))
                if (StateOf(c) == CaseState.Open) return c;
            return null;
        }
    }
}
