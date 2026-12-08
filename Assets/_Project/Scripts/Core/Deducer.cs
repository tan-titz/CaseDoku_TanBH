using System.Collections.Generic;

namespace CaseDoku.Core
{
    // What the step-by-step solver found.
    public sealed class DeduceResult
    {
        public bool Solved;          // every suspect down to one cell
        public bool Contradiction;   // the clues allow no board at all
        public int Rounds;           // passes over all techniques until nothing changed
        public bool UsedTrial;       // needed "assume a cell and hit a contradiction" at least once
        public readonly Dictionary<string, int> FixedInRound = new Dictionary<string, int>(); // suspect -> round it became certain
        public readonly Dictionary<int, int> EmptyInRound = new Dictionary<int, int>();      // room -> round it was known to be empty
        public Dictionary<string, HashSet<Pos>> Candidates;
    }

    // Solves a case the way a player does: cross out cells per suspect until one is left (roadmap step 6).
    // Each round applies, until nothing changes: single-person clues, clues between two people (with, apart,
    // above/below, left/right), head counts per room (victim alone, alone, with one other, room counts), and the
    // row/column rule (k people sharing k rows own them).
    // Only when that is stuck does it try "assume this cell, propagate, contradiction" (UsedTrial).
    // The victim is fixed at its solution cell, as on the real board.
    public static class Deducer
    {
        public static DeduceResult Solve(Board b, IEnumerable<ClueData> clues)
        {
            var s = new State(b, clues);
            var result = new DeduceResult();
            while (true)
            {
                bool changed = s.Pass();
                if (!changed && !s.Broken && !s.AllFixed && s.Trial()) { changed = true; result.UsedTrial = true; }
                if (s.Broken) { result.Contradiction = true; break; }
                if (!changed) break;
                result.Rounds++;
                Record(s, result);
            }
            result.Solved = !result.Contradiction && s.AllFixed;
            result.Candidates = s.Cand;
            return result;
        }

        // How deep the reasoning goes: the number of waves needed when every technique in a wave only uses what was
        // known when the wave started (Solve chains deductions inside one round, so its Rounds stay small on 7x7).
        // -1 when waves alone get stuck. Used by the level generator to grade difficulty.
        public static int Depth(Board b, IEnumerable<ClueData> clues)
        {
            var s = new State(b, clues);
            int waves = 0;
            while (!s.AllFixed)
            {
                if (!s.Wave() || s.Broken) return -1;
                waves++;
            }
            return waves;
        }

        private static void Record(State s, DeduceResult r)
        {
            foreach (KeyValuePair<string, HashSet<Pos>> kv in s.Cand)
                if (kv.Value.Count == 1 && !r.FixedInRound.ContainsKey(kv.Key)) r.FixedInRound[kv.Key] = r.Rounds;
            foreach (RoomData room in s.B.Rooms)
                if (!r.EmptyInRound.ContainsKey(room.RoomId) && s.MayIn(room.RoomId).Count == 0 && room.RoomId != s.VictimRoom)
                    r.EmptyInRound[room.RoomId] = r.Rounds;
        }

        private sealed class State
        {
            public readonly Board B;
            public readonly Dictionary<string, HashSet<Pos>> Cand = new Dictionary<string, HashSet<Pos>>();
            public readonly int VictimRoom;
            private readonly List<CluePart> _parts = new List<CluePart>();
            private readonly string _victim;
            private readonly Pos _victimAt;

            public bool Broken;

            public State(Board b, IEnumerable<ClueData> clues)
            {
                B = b;
                CaseData c = b.Case;
                _victim = c.VictimId;
                _victimAt = PuzzleState.FindVictimCell(c);
                VictimRoom = b.RoomOf(_victimAt);
                foreach (ClueData clue in clues)
                    _parts.AddRange(clue.Parts); // a compound clue holds when each part holds, so parts work alone
                foreach (SuspectData sus in c.Suspects)
                {
                    if (sus.IsVictim) continue;
                    var set = new HashSet<Pos>();
                    foreach (Pos p in b.AllCells())
                        if (b.CanStand(p) && p.Row != _victimAt.Row && p.Col != _victimAt.Col) set.Add(p);
                    Cand[sus.CharacterId] = set;
                }
            }

            private State(State o)
            {
                B = o.B;
                VictimRoom = o.VictimRoom;
                _parts = o._parts;
                _victim = o._victim;
                _victimAt = o._victimAt;
                foreach (KeyValuePair<string, HashSet<Pos>> kv in o.Cand) Cand[kv.Key] = new HashSet<Pos>(kv.Value);
            }

            public bool AllFixed
            {
                get
                {
                    foreach (HashSet<Pos> set in Cand.Values) if (set.Count != 1) return false;
                    return true;
                }
            }

            // One pass over every clue and both line rules. True when any cell was crossed out.
            public bool Pass()
            {
                bool changed = false;
                foreach (CluePart part in _parts)
                {
                    changed |= Apply(part);
                    if (Broken) return changed;
                }
                changed |= Lines(true);
                if (!Broken) changed |= Lines(false);
                return changed;
            }

            // Every technique on its own copy of the state at the start of the wave; then all their crossings at once.
            public bool Wave()
            {
                var start = new State(this);
                var drop = new List<(string id, Pos p)>();
                void Run(System.Action<State> technique)
                {
                    var t = new State(start);
                    technique(t);
                    if (t.Broken) { Broken = true; return; }
                    foreach (KeyValuePair<string, HashSet<Pos>> kv in start.Cand)
                        foreach (Pos p in kv.Value)
                            if (!t.Cand[kv.Key].Contains(p)) drop.Add((kv.Key, p));
                }
                foreach (CluePart part in _parts) Run(t => t.Apply(part));
                Run(t => t.Lines(true));
                Run(t => t.Lines(false));
                if (Broken) return false;
                foreach ((string id, Pos p) in drop) Cand[id].Remove(p);
                foreach (HashSet<Pos> set in Cand.Values) if (set.Count == 0) Broken = true;
                return drop.Count > 0;
            }

            // Assume each open cell in turn; a cell whose assumption breaks the board is crossed out.
            public bool Trial()
            {
                foreach (KeyValuePair<string, HashSet<Pos>> kv in Cand)
                {
                    if (kv.Value.Count < 2) continue;
                    foreach (Pos p in new List<Pos>(kv.Value))
                    {
                        var test = new State(this);
                        test.Cand[kv.Key].Clear();
                        test.Cand[kv.Key].Add(p);
                        while (test.Pass() && !test.Broken) { }
                        if (!test.Broken) continue;
                        kv.Value.Remove(p);
                        if (kv.Value.Count == 0) Broken = true;
                        return true;
                    }
                }
                return false;
            }

            private bool Apply(CluePart part)
            {
                switch (part.Kind)
                {
                    case ClueType.VictimAlone: return Count(VictimRoom, 2);
                    case ClueType.RoomCount: return Count(part.TargetRoom, part.Count);
                    case ClueType.Alone: return Alone(part.Subject);
                    case ClueType.WithOneOther: return WithOneOther(part.Subject);
                    case ClueType.WithPerson:
                    case ClueType.DifferentRooms:
                    case ClueType.RowOrder:
                    case ClueType.ColOrder:
                        return Pair(part, part.Subject, part.Target, true) | Pair(part, part.Target, part.Subject, false);
                    default: return Single(part);
                }
            }

            private bool Single(CluePart part)
            {
                if (!Cand.TryGetValue(part.Subject, out HashSet<Pos> set)) return false;
                var at = new Placement(B);
                return Remove(part.Subject, p =>
                {
                    at.Set(part.Subject, p);
                    return ClueRules.Holds(part, B, at, _victim) == false;
                });
            }

            // Keep x's cells that leave y somewhere to stand (another row and column) with the relation true.
            // xIsSubject: x is the clue's subject (matters for above/below and left/right).
            private bool Pair(CluePart part, string x, string y, bool xIsSubject)
            {
                if (!Cand.ContainsKey(x)) return false;
                IEnumerable<Pos> ys = y == _victim ? new[] { _victimAt } : (IEnumerable<Pos>)Cand[y];
                return Remove(x, p =>
                {
                    foreach (Pos q in ys)
                        if (q.Row != p.Row && q.Col != p.Col && Relation(part, xIsSubject ? p : q, xIsSubject ? q : p)) return false;
                    return true;
                });
            }

            private bool Relation(CluePart part, Pos subject, Pos target)
            {
                switch (part.Kind)
                {
                    case ClueType.WithPerson: return B.RoomOf(subject) == B.RoomOf(target);
                    case ClueType.DifferentRooms: return B.RoomOf(subject) != B.RoomOf(target);
                    default: return ClueRules.Order(part, subject, target);
                }
            }

            // The room holds exactly `total` people (the victim counts).
            private bool Count(int room, int total)
            {
                int need = total - (room == VictimRoom ? 1 : 0);
                List<string> must = MustIn(room), may = MayIn(room);
                if (must.Count > need || may.Count < need) { Broken = true; return false; }
                bool changed = false;
                if (must.Count == need)
                    foreach (string id in may)
                        if (!must.Contains(id)) changed |= Remove(id, p => B.RoomOf(p) == room);
                if (may.Count == need)
                    foreach (string id in may)
                        changed |= Remove(id, p => B.RoomOf(p) != room);
                return changed;
            }

            private bool Alone(string x)
            {
                if (!Cand.ContainsKey(x)) return false;
                bool changed = Remove(x, p =>
                {
                    int room = B.RoomOf(p);
                    if (room == VictimRoom) return true;
                    foreach (string other in MustIn(room)) if (other != x) return true;
                    return false;
                });
                foreach (RoomData r in B.Rooms)
                    if (MustIn(r.RoomId).Contains(x))
                        foreach (string other in MayIn(r.RoomId))
                            if (other != x) changed |= Remove(other, p => B.RoomOf(p) == r.RoomId);
                return changed;
            }

            // x's room holds exactly 2 people (C26; the victim counts). Cross out rooms that already hold two others
            // or where nobody else can be; once x is sure of the room, it is a head count of 2.
            private bool WithOneOther(string x)
            {
                if (!Cand.ContainsKey(x)) return false;
                bool changed = Remove(x, p =>
                {
                    int room = B.RoomOf(p);
                    int victim = room == VictimRoom ? 1 : 0;
                    int must = victim, may = victim;
                    foreach (string id in MustIn(room)) if (id != x) must++;
                    foreach (string id in MayIn(room)) if (id != x) may++;
                    return must > 1 || may < 1;
                });
                foreach (RoomData r in B.Rooms)
                    if (!Broken && MustIn(r.RoomId).Contains(x)) changed |= Count(r.RoomId, 2);
                return changed;
            }

            // Rows (or columns): if k people can only use k lines between them, nobody else uses those lines.
            private bool Lines(bool rows)
            {
                var ids = new List<string>(Cand.Keys);
                int n = ids.Count;
                bool changed = false;
                for (int mask = 1; mask < (1 << n) - 1; mask++)
                {
                    var lines = new HashSet<int>();
                    int k = 0;
                    for (int i = 0; i < n; i++)
                    {
                        if ((mask & (1 << i)) == 0) continue;
                        k++;
                        foreach (Pos p in Cand[ids[i]]) lines.Add(rows ? p.Row : p.Col);
                    }
                    if (lines.Count < k) { Broken = true; return changed; }
                    if (lines.Count > k) continue;
                    for (int i = 0; i < n; i++)
                        if ((mask & (1 << i)) == 0)
                            changed |= Remove(ids[i], p => lines.Contains(rows ? p.Row : p.Col));
                }
                return changed;
            }

            private List<string> MustIn(int room)
            {
                var list = new List<string>();
                foreach (KeyValuePair<string, HashSet<Pos>> kv in Cand)
                {
                    bool all = kv.Value.Count > 0;
                    foreach (Pos p in kv.Value) if (B.RoomOf(p) != room) { all = false; break; }
                    if (all) list.Add(kv.Key);
                }
                return list;
            }

            public List<string> MayIn(int room)
            {
                var list = new List<string>();
                foreach (KeyValuePair<string, HashSet<Pos>> kv in Cand)
                    foreach (Pos p in kv.Value)
                        if (B.RoomOf(p) == room) { list.Add(kv.Key); break; }
                return list;
            }

            private bool Remove(string id, System.Func<Pos, bool> drop)
            {
                HashSet<Pos> set = Cand[id];
                int removed = set.RemoveWhere(p => drop(p));
                if (set.Count == 0) Broken = true;
                return removed > 0;
            }
        }
    }
}
