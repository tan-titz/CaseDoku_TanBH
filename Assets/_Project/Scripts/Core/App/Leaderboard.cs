using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // One line of a leaderboard. Rank 0 = not ranked (offline, or the server has not placed the player yet).
    public sealed class LeaderboardEntry
    {
        public int Rank;
        public string Name;      // "" for the player: the view shows "You"
        public int Seconds;      // the Daily's solve time; lower is better
        public bool IsMe;
    }

    public enum LeaderboardState
    {
        Online,   // Top is the real board
        Offline,  // no server yet: only the player's own time (Me)
        Failed,   // the server did not answer; Me may still hold the local time
    }

    // What a fetch returns: the best times and the player's own line.
    public sealed class LeaderboardPage
    {
        public LeaderboardState State;
        public List<LeaderboardEntry> Top = new List<LeaderboardEntry>();
        public LeaderboardEntry Me;   // null: no time today
    }

    // The Daily leaderboard (S13, tab Everyone): each day's Daily ranked by solve time. The game only talks to this
    // interface; a server adapter (its own assembly, like the ad and store SDKs) registers in LeaderboardRegistry,
    // and until one exists OfflineLeaderboardService keeps the player's own time. day is the local yyyy-MM-dd key.
    public interface ILeaderboardService
    {
        void SubmitDaily(string day, string caseId, int seconds);
        void FetchDaily(string day, int count, Action<LeaderboardPage> done);
    }

    // Same pattern as AdRegistry and StoreRegistry: a server adapter registers a factory; AppRoot asks for it.
    public static class LeaderboardRegistry
    {
        private static Func<ILeaderboardService> _factory;

        public static void Register(Func<ILeaderboardService> factory) => _factory = factory;

        public static ILeaderboardService Create() => _factory?.Invoke();
    }

    // No server: remembers the player's best time for the day in the save and shows it as their own line.
    public sealed class OfflineLeaderboardService : ILeaderboardService
    {
        private readonly ProgressStore _store;

        public OfflineLeaderboardService(ProgressStore store) => _store = store;

        public void SubmitDaily(string day, string caseId, int seconds)
        {
            PlayerProgress p = _store.Data;
            if (p.DailyTimeDay == day && p.DailyTimeSeconds > 0 && p.DailyTimeSeconds <= seconds) return;
            p.DailyTimeDay = day;
            p.DailyTimeSeconds = Math.Max(1, seconds);
            _store.Save();
        }

        public void FetchDaily(string day, int count, Action<LeaderboardPage> done)
        {
            PlayerProgress p = _store.Data;
            var page = new LeaderboardPage { State = LeaderboardState.Offline };
            if (p.DailyTimeDay == day && p.DailyTimeSeconds > 0)
                page.Me = new LeaderboardEntry { Rank = 0, Name = "", Seconds = p.DailyTimeSeconds, IsMe = true };
            done?.Invoke(page);
        }
    }
}
