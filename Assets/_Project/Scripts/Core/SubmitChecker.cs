using System.Collections.Generic;

namespace CaseDoku.Core
{
    // The rules a Submit can break. The Failed screen lists these, never the wrong cells (L18).
    public enum RuleKind
    {
        OneInEachRow,       // L06
        OneInEachColumn,    // L06
        NotOnBlockedCell,   // L04
        VictimWithOne,      // L10
        Clue                // a clue sentence is false
    }

    public readonly struct Violation
    {
        public readonly RuleKind Kind;
        public readonly ClueData Clue; // set when Kind == Clue

        public Violation(RuleKind kind, ClueData clue = null) { Kind = kind; Clue = clue; }
    }

    public static class SubmitChecker
    {
        // Empty list = solved. The case has one solution (checked by the solver), so meeting every rule
        // means the board is that solution.
        public static List<Violation> Check(Board b, Placement at)
        {
            var list = new List<Violation>();
            CaseData c = b.Case;
            string victim = c.VictimId;

            var rows = new int[b.Size];
            var cols = new int[b.Size];
            bool blocked = false;
            foreach (Pos p in at.All.Values)
            {
                rows[p.Row]++;
                cols[p.Col]++;
                if (!b.CanStand(p)) blocked = true;
            }
            if (Any(rows, n => n != 1)) list.Add(new Violation(RuleKind.OneInEachRow));
            if (Any(cols, n => n != 1)) list.Add(new Violation(RuleKind.OneInEachColumn));
            if (blocked) list.Add(new Violation(RuleKind.NotOnBlockedCell));

            if (at.TryGet(victim, out Pos v) && at.CountInRoom(b.RoomOf(v)) != 2)
                list.Add(new Violation(RuleKind.VictimWithOne));

            foreach (ClueData clue in c.Clues)
            {
                if (IsVictimRuleOnly(clue)) continue; // already reported as VictimWithOne
                if (ClueRules.Holds(clue, b, at, victim) != true)
                    list.Add(new Violation(RuleKind.Clue, clue));
            }
            return list;
        }

        // The person alone with the victim (L10), or null if there is not exactly one.
        public static string FindMurderer(Board b, Placement at, string victimId)
        {
            if (!at.TryGet(victimId, out Pos v)) return null;
            int room = b.RoomOf(v);
            string found = null;
            foreach (KeyValuePair<string, Pos> kv in at.All)
            {
                if (kv.Key == victimId || b.RoomOf(kv.Value) != room) continue;
                if (found != null) return null;
                found = kv.Key;
            }
            return found;
        }

        private static bool IsVictimRuleOnly(ClueData clue) =>
            clue.Parts.Length == 1 && clue.Parts[0].Kind == ClueType.VictimAlone;

        private static bool Any(int[] a, System.Func<int, bool> f)
        {
            foreach (int n in a) if (f(n)) return true;
            return false;
        }
    }
}
