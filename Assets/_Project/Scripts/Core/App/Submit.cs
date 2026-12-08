using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // What one Submit did, for the result screen (S09 Failed, S10 Solved and the popups after it).
    public sealed class SubmitResult
    {
        public List<Violation> Violations;
        public DailyReward DailyReward;  // a solved Daily, first time today: the streak reward (S21)
        public XpAward Xp;               // solved: what the case earned (nothing for a replay)
        public string NewSuspect;        // solved: a collection card the case unlocked (S22)
        public StoryUnlocks Unlocks;     // solved story case: a plot chapter (S19) or the next story (S20) it opened

        public bool Solved => Violations.Count == 0;
    }

    // Everything a Submit changes in the player's progress, in one place: a wrong board costs a heart (T04); every
    // Submit counts for the interstitial (A04); a right one finishes the case: a Daily counts for the streak (not for
    // story progress), a story case is marked solved and may open a chapter or a story, the saved board is dropped, and
    // XP (first solve only), the days played and the murderer's card are recorded.
    public sealed class SubmitService
    {
        private readonly CaseProgressService _cases;
        private readonly StoryService _stories;
        private readonly DailyService _daily;
        private readonly HeartService _hearts;
        private readonly AdsService _ads;
        private readonly XpService _xp;
        private readonly StatsService _stats;
        private readonly CollectionService _collection;
        private readonly ResumeService _resume;
        private readonly ILeaderboardService _leaderboard;

        public SubmitService(CaseProgressService cases, StoryService stories, DailyService daily, HeartService hearts,
            AdsService ads, XpService xp, StatsService stats, CollectionService collection, ResumeService resume,
            ILeaderboardService leaderboard)
        {
            _cases = cases;
            _stories = stories;
            _daily = daily;
            _hearts = hearts;
            _ads = ads;
            _xp = xp;
            _stats = stats;
            _collection = collection;
            _resume = resume;
            _leaderboard = leaderboard;
        }

        // After a solve has been recorded (the player's standing for analytics changed).
        public event Action Solved;

        // Judges the board and records the outcome. seconds: the case clock, for the time XP.
        public SubmitResult Submit(PuzzleState state, float seconds)
        {
            var result = new SubmitResult { Violations = state.Submit() };
            GameEvents.CaseSubmitted(state, _cases.Tries(state.Case.CaseId), result.Solved, result.Violations.Count, seconds);
            if (!result.Solved) _hearts.LoseForWrongSubmit();
            _ads.RecordSubmit();
            if (!result.Solved) return result;

            CaseData c = state.Case;
            bool first;
            if (DailyPool.IsDaily(c))
            {
                result.DailyReward = _daily.Complete();
                first = result.DailyReward != null;
                if (first) _leaderboard.SubmitDaily(LocalDay.Key(_daily.Today), c.CaseId, (int)seconds);
            }
            else
            {
                first = !_cases.IsSolved(c.CaseId);
                StorySnapshot before = _stories.Snapshot(c.StoryId);
                _cases.MarkSolved(c.CaseId);
                result.Unlocks = _stories.Opened(before);
            }
            _resume.Clear();
            result.Xp = _xp.Award(c.Level, seconds, first);
            _stats.RecordSolve(result.DailyReward != null);
            result.NewSuspect = _collection.Unlock(c);
            Solved?.Invoke();
            return result;
        }
    }
}
