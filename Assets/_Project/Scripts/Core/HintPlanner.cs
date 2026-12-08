using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Writes a case's hint list (sheet tab Hint, H03-H06): one plain fact per hint,
    // in the order the step-by-step solver pins people down. Each suspect except the murderer gets one fact,
    // and each empty room gets "Nobody was in the ...". The murderer is never named, so the last step is the player's.
    //
    // For each suspect the fact is the one that narrows them most when read with their own clue and the people
    // already hinted ("Yara was in column 2" + "Yara was beside a fridge" = one cell). Ties go to the fact kind
    // used least so far, so the list reads varied. An empty room is only hinted while someone could still seem to be there.
    public static class HintPlanner
    {
        // Fact kinds a hint may use (H03), in tie-break order.
        // RoomCount covers "Nobody was in the ..." and C24 "The ... had 2 people" (the planner only writes the first).
        public static readonly ClueType[] Kinds =
        {
            ClueType.InCol, ClueType.InRow, ClueType.WithPerson, ClueType.InRoom,
            ClueType.RowOrder, ClueType.ColOrder, ClueType.Outdoors, ClueType.RoomCount,
        };

        public static List<ClueData> Plan(CaseData c)
        {
            var b = new Board(c);
            var solution = new Placement(b, c.Solution);
            DeduceResult solved = Deducer.Solve(b, c.Clues);
            var hints = new List<ClueData>();
            if (!solved.Solved) return hints;

            // Events in solving order: (round, rooms before people, chip order).
            var events = new List<(int round, int order, string who, int room)>();
            foreach (RoomData r in b.Rooms)
                if (solution.CountInRoom(r.RoomId) == 0 && !CluesSayEmpty(c, r.RoomId))
                    events.Add((solved.EmptyInRound.TryGetValue(r.RoomId, out int er) ? er : solved.Rounds + 1, -1, null, r.RoomId));
            for (int i = 0; i < c.Suspects.Length; i++)
            {
                string id = c.Suspects[i].CharacterId;
                if (c.Suspects[i].IsVictim || id == c.MurdererId) continue;
                events.Add((solved.FixedInRound[id], i, id, 0));
            }
            events.Sort((x, y) => x.round != y.round ? x.round.CompareTo(y.round) : x.order.CompareTo(y.order));

            var known = new List<string>();  // people already hinted: the player can place them
            var empty = new List<int>();     // rooms already hinted empty
            var used = new Dictionary<ClueType, int>();
            foreach (var e in events)
            {
                CluePart fact = e.who == null
                    ? EmptyRoom(c, b, solution, e.room, known, empty)
                    : BestFact(c, b, solution, e.who, known, empty, used);
                if (fact == null) continue;
                used[fact.Kind] = (used.TryGetValue(fact.Kind, out int u) ? u : 0) + 1;
                hints.Add(new ClueData { ClueId = "h" + (hints.Count + 1), Parts = new[] { Fill(fact) } });
                if (e.who != null) known.Add(e.who); else empty.Add(e.room);
            }
            return hints;
        }

        private static CluePart BestFact(CaseData c, Board b, Placement solution, string who, List<string> known, List<int> empty, Dictionary<ClueType, int> used)
        {
            solution.TryGet(who, out Pos at);

            var options = new List<CluePart>
            {
                new CluePart { Type = nameof(ClueType.InCol), Subject = who, Target = at.Col.ToString() },
                new CluePart { Type = nameof(ClueType.InRow), Subject = who, Target = at.Row.ToString() },
            };
            foreach (string other in known)
            {
                if (!solution.TryGet(other, out Pos q)) continue;
                if (b.RoomOf(q) == b.RoomOf(at) && !SaysPair(c, ClueType.WithPerson, who, other))
                    options.Add(new CluePart { Type = nameof(ClueType.WithPerson), Subject = who, Target = other });
                if (!SaysPair(c, ClueType.RowOrder, who, other))
                    options.Add(new CluePart { Type = nameof(ClueType.RowOrder), Subject = who, Target = other, Axis = at.Row < q.Row ? "Above" : "Below" });
                if (!SaysPair(c, ClueType.ColOrder, who, other))
                    options.Add(new CluePart { Type = nameof(ClueType.ColOrder), Subject = who, Target = other, Axis = at.Col < q.Col ? "Left" : "Right" });
            }
            if (!HasClue(c, who, ClueType.InRoom))
                options.Add(new CluePart { Type = nameof(ClueType.InRoom), Subject = who, Target = b.RoomOf(at).ToString() });
            if (b.HasIndoorsAndOutdoors && !HasClue(c, who, ClueType.Outdoors))
                options.Add(new CluePart { Type = nameof(ClueType.Outdoors), Subject = who, Target = b.IsOutdoors(at) ? "Outdoors" : "Indoors" });

            CluePart best = null;
            int bestCount = int.MaxValue, bestUsed = int.MaxValue, bestRank = int.MaxValue;
            foreach (CluePart o in options)
            {
                int count = Local(c, b, solution, who, known, empty, o).Count;
                int u = used.TryGetValue(o.Kind, out int n) ? n : 0;
                int rank = System.Array.IndexOf(Kinds, o.Kind);
                if (count < bestCount || (count == bestCount && (u < bestUsed || (u == bestUsed && rank < bestRank))))
                {
                    best = o; bestCount = count; bestUsed = u; bestRank = rank;
                }
            }
            return best;
        }

        // "Nobody was in the ..." only while a player could still think someone stands there.
        private static CluePart EmptyRoom(CaseData c, Board b, Placement solution, int room, List<string> known, List<int> empty)
        {
            foreach (SuspectData s in c.Suspects)
            {
                if (s.IsVictim || known.Contains(s.CharacterId)) continue;
                foreach (Pos p in Local(c, b, solution, s.CharacterId, known, empty, null))
                    if (b.RoomOf(p) == room)
                        return new CluePart { Type = nameof(ClueType.RoomCount), Target = room.ToString(), Count = 0 };
            }
            return null;
        }

        // Cells left for `who` from what a player reads at a glance: their own clues read against the people already
        // hinted, the extra fact, rooms hinted empty, and the rows and columns taken by the victim and the hinted people.
        private static List<Pos> Local(CaseData c, Board b, Placement solution, string who, List<string> known, List<int> empty, CluePart fact)
        {
            var taken = new List<Pos> { PuzzleState.FindVictimCell(c) };
            foreach (string id in known) if (solution.TryGet(id, out Pos q)) taken.Add(q);

            var parts = new List<CluePart>();
            foreach (ClueData clue in c.Clues)
                foreach (CluePart p in clue.Parts)
                    if ((p.Subject == who || (p.TargetIsCharacter && p.Target == who)) && IsSingle(p.Kind)) parts.Add(p);
            if (fact != null) parts.Add(fact);

            var cells = new List<Pos>();
            var at = new Placement(b);
            foreach (string id in known) if (solution.TryGet(id, out Pos q)) at.Set(id, q);
            foreach (Pos p in b.AllCells())
            {
                if (!b.CanStand(p) || empty.Contains(b.RoomOf(p))) continue;
                bool free = true;
                foreach (Pos t in taken) if (t.Row == p.Row || t.Col == p.Col) { free = false; break; }
                if (!free) continue;
                at.Set(who, p);
                bool ok = true;
                foreach (CluePart part in parts) if (ClueRules.Holds(part, b, at, c.VictimId) == false) { ok = false; break; }
                if (ok) cells.Add(p);
            }
            return cells;
        }

        // Room counts need everyone on the board, so they say nothing about one person yet. Clues about two people
        // count once the other one is hinted (Holds is null while they are not).
        private static bool IsSingle(ClueType k) => k != ClueType.VictimAlone && k != ClueType.RoomCount && k != ClueType.WithOneOther;

        private static bool HasClue(CaseData c, string who, ClueType kind)
        {
            foreach (ClueData clue in c.Clues)
                foreach (CluePart p in clue.Parts)
                    if (p.Subject == who && p.Kind == kind) return true;
            return false;
        }

        // A clue already relates the two this way, either way round ("A above B" = "B below A"): the hint would repeat it.
        private static bool SaysPair(CaseData c, ClueType kind, string a, string b)
        {
            foreach (ClueData clue in c.Clues)
                foreach (CluePart p in clue.Parts)
                    if (p.Kind == kind && ((p.Subject == a && p.Target == b) || (p.Subject == b && p.Target == a))) return true;
            return false;
        }

        private static bool CluesSayEmpty(CaseData c, int room)
        {
            foreach (ClueData clue in c.Clues)
                foreach (CluePart p in clue.Parts)
                    if (p.Kind == ClueType.RoomCount && p.Count == 0 && p.TargetRoom == room) return true;
            return false;
        }

        // Same field layout as hand-written clues in the case files.
        private static CluePart Fill(CluePart p) => new CluePart
        {
            Type = p.Type, Subject = p.Subject ?? "", Target = p.Target ?? "", Axis = p.Axis ?? "", Count = p.Count
        };
    }
}
