using System;

namespace CaseDoku.Core
{
    // XP numbers (sheet tab Tham số, XP and Rank rows; tab Nội dung N30, N31).
    public sealed class XpRules
    {
        public int CaseSolved = 100;
        public int TimeMax = 100;

        // Rank names are string keys (rank.<key>); minimum total XP for each, lowest first.
        public readonly (string Key, int MinXp)[] Ranks =
        {
            ("unranked", 0), ("rookie", 500), ("detective", 3000), ("inspector", 10000), ("chief", 25000), ("legend", 60000),
        };

        public int LevelXp(Difficulty d) => d == Difficulty.Easy ? 100 : d == Difficulty.Medium ? 250 : 500;

        // Solving slower than this earns the minimum 1 time XP.
        public double ParMinutes(Difficulty d) => d == Difficulty.Easy ? 6 : d == Difficulty.Medium ? 10 : 15;

        // MAX(1; round(TimeMax x (1 - time / par))): falls evenly with the time taken.
        public int TimeXp(Difficulty d, float seconds)
        {
            double share = 1.0 - seconds / 60.0 / ParMinutes(d);
            return Math.Max(1, (int)Math.Round(TimeMax * share, MidpointRounding.AwayFromZero));
        }

        public int RankIndex(int xp)
        {
            int index = 0;
            for (int i = 0; i < Ranks.Length; i++)
                if (xp >= Ranks[i].MinXp) index = i;
            return index;
        }
    }

    // What one solved case earned. A replay (case already solved, or today's Daily already done) earns nothing.
    public sealed class XpAward
    {
        public Difficulty Level;
        public float Seconds;
        public bool First;
        public int LevelXp;
        public int TimeXp;
        public int SolvedXp;
        public int Before;   // total XP before this case
        public int After;

        public int Total => LevelXp + TimeXp + SolvedXp;
    }

    // The player's total XP and rank.
    public sealed class XpService
    {
        private readonly ProgressStore _store;

        public XpRules Rules { get; } = new XpRules();

        public XpService(ProgressStore store) { _store = store; }

        public int Total => _store.Data.Xp;
        public int RankIndex => Rules.RankIndex(Total);

        // Scores a solved case and adds it to the total. first: the first time this case (or today's Daily) is solved.
        public XpAward Award(Difficulty level, float seconds, bool first)
        {
            var award = new XpAward { Level = level, Seconds = seconds, First = first, Before = Total };
            if (first)
            {
                award.LevelXp = Rules.LevelXp(level);
                award.TimeXp = Rules.TimeXp(level, seconds);
                award.SolvedXp = Rules.CaseSolved;
                _store.Data.Xp += award.Total;
                _store.Save();
            }
            award.After = Total;
            return award;
        }
    }
}
