using System;
using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;

namespace CaseDoku.LevelGen
{
    // Board size, room count and how hard the deduction should be, per difficulty (Architecture doc §3, level recipe).
    // Easy/Medium: one short clue per suspect, graded by Rounds (Deducer passes until every suspect is pinned; 1 means each
    // clue gives its person away on its own). Hard: compound clues of 1-3 parts, graded by Deducer.Depth and the part count.
    public sealed class GenSpec
    {
        public Difficulty Level;
        public int Size, Rooms, MinRounds, MaxRounds, TargetRounds;
        public double Density = 0.38, DensitySpread = 0.14; // share of a room's cells that hold an object
        public bool Compound;                                // Hard: clues of 1-3 parts
        public int MinDepth, MaxDepth, TargetDepth;          // Compound only
        public int MinParts, MaxParts;                       // Compound only: parts over all clues, the victim clue included
        public int MurdererOpen;                             // Compound only: cells the murderer's clue alone must leave open
        public bool RoomClue;                                // Medium: half the placements add one head count (C24 / C12)
        public int MaxRelations = 2;                         // clues between two people other than "with" (C13, C22, C23)

        public static GenSpec For(Difficulty d) => d switch
        {
            Difficulty.Easy => new GenSpec { Level = d, Size = 5, Rooms = 4, MinRounds = 2, MaxRounds = 3, TargetRounds = 3, MaxRelations = 1,
                                             MaxDepth = 6 }, // shipped Easy cases are depth 2-6
            Difficulty.Medium => new GenSpec { Level = d, Size = 6, Rooms = 5, MinRounds = 2, MaxRounds = 4, TargetRounds = 3, RoomClue = true },
            // Hard: 7x7, 6 rooms, 17-19 objects, 12-14 parts, depth 4, murderer's clue leaves 17-24 cells open.
            Difficulty.Hard => new GenSpec { Level = d, Size = 7, Rooms = 6, Density = 0.30, DensitySpread = 0.12, Compound = true,
                                             MinDepth = 4, MaxDepth = 7, TargetDepth = 5, MinParts = 11, MaxParts = 15, MurdererOpen = 12 },
            _ => null,
        };
    }

    public sealed class GenResult
    {
        public CaseData Case;
        public DeduceResult Solve;
        public int Depth;
        public double Score;
        public int Layouts;
    }

    // Makes one case: rectangular rooms, repeated objects, the victim on the board from the start,
    // exactly one short clue per suspect (on a rug / on a seat / beside an object / in a room / alone / with someone),
    // the murderer's clue never giving them away. Keeps only cases with one solution that Deducer solves without guessing.
    public static partial class Generator
    {
        private const int PlacementsPerLayout = 40;
        private const int MaxCombos = 1500;

        private const int LayoutsToCompare = 6;

        // Builds boards until LayoutsToCompare of them give a case, and keeps the best scoring one.
        public static GenResult Make(GenSpec spec, Random rng, int maxLayouts)
        {
            GenResult best = null;
            int found = 0;
            for (int layout = 1; layout <= maxLayouts && found < LayoutsToCompare; layout++)
            {
                CaseData c = Skeleton(spec, rng);
                if (c == null) continue;
                GenResult r = spec.Compound ? SearchCompound(spec, c, rng) : Search(spec, c, rng);
                if (r == null) continue;
                found++;
                r.Layouts = layout;
                if (best == null || r.Score > best.Score) best = r;
            }
            if (best != null) Finish(best.Case, rng);
            return best;
        }

        // ---------- board ----------

        private static CaseData Skeleton(GenSpec spec, Random rng)
        {
            int n = spec.Size;
            List<(int r, int c, int h, int w)> rects = Split(n, spec.Rooms, rng);
            if (rects == null) return null;

            RoomKind[] kinds = PickKinds(spec.Rooms, rng);
            var rooms = new RoomData[rects.Count];
            var roomOf = new int[n, n];
            for (int i = 0; i < rects.Count; i++)
            {
                rooms[i] = new RoomData { RoomId = i + 1, Floor = kinds[i].Floor, Name = new LocText(kinds[i].Name.en, kinds[i].Name.vi) };
                (int r0, int c0, int h, int w) = rects[i];
                for (int r = r0; r < r0 + h; r++)
                    for (int c = c0; c < c0 + w; c++) roomOf[r, c] = i + 1;
            }

            var objects = new string[n, n];
            for (int i = 0; i < rects.Count; i++) Furnish(rects[i], kinds[i], objects, spec, rng);

            // Every row and column needs room to place someone even after the victim takes a line.
            for (int k = 0; k < n; k++)
            {
                int inRow = 0, inCol = 0;
                for (int j = 0; j < n; j++)
                {
                    if (Catalog.CellTypeOf(objects[k, j]) != CellType.Block) inRow++;
                    if (Catalog.CellTypeOf(objects[j, k]) != CellType.Block) inCol++;
                }
                if (inRow < 2 || inCol < 2) return null;
            }

            var cells = new List<CellData>();
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    cells.Add(new CellData { Row = r, Col = c, RoomId = roomOf[r, c], ObjectId = objects[r, c] ?? "" });

            var cast = new List<SuspectData> { new SuspectData { CharacterId = "victim", IsVictim = true } };
            foreach (string id in Themes.Suspects().OrderBy(_ => rng.Next()).Take(n - 1))
                cast.Add(new SuspectData { CharacterId = id });

            return new CaseData
            {
                Difficulty = spec.Level.ToString(),
                GridSize = n,
                Rooms = rooms,
                Cells = cells.ToArray(),
                Suspects = cast.ToArray(),
                Clues = new ClueData[0],
            };
        }

        // Guillotine cuts: rectangles at least 2 cells on each side, no room over 40% of the board (rooms are big
        // but none swallows the board).
        private static List<(int r, int c, int h, int w)> Split(int n, int count, Random rng)
        {
            var rects = new List<(int r, int c, int h, int w)> { (0, 0, n, n) };
            while (rects.Count < count)
            {
                var open = rects.Where(x => x.h >= 4 || x.w >= 4).ToList();
                if (open.Count == 0) return null;
                var pick = open.OrderByDescending(x => x.h * x.w + rng.Next(8)).First();
                rects.Remove(pick);
                bool cutRows = pick.h >= 4 && (pick.w < 4 || pick.h > pick.w || (pick.h == pick.w && rng.Next(2) == 0));
                int side = cutRows ? pick.h : pick.w;
                int at = 2 + rng.Next(side - 3);
                if (cutRows) { rects.Add((pick.r, pick.c, at, pick.w)); rects.Add((pick.r + at, pick.c, pick.h - at, pick.w)); }
                else { rects.Add((pick.r, pick.c, pick.h, at)); rects.Add((pick.r, pick.c + at, pick.h, pick.w - at)); }
            }
            return rects.Max(x => x.h * x.w) * 10 > n * n * 4 ? null : rects;
        }

        private static RoomKind[] PickKinds(int count, Random rng)
        {
            var indoor = Themes.Rooms.Where(k => !k.Outdoor).OrderBy(_ => rng.Next()).ToList();
            var outdoor = Themes.Rooms.Where(k => k.Outdoor).OrderBy(_ => rng.Next()).ToList();
            var kinds = indoor.Take(count).ToList();
            if (rng.Next(2) == 0) kinds[rng.Next(count)] = outdoor[0];
            return kinds.ToArray();
        }

        // About 40-50% of a room's cells hold an object (10-13 on 5x5; Hard 30-42%, 17-19 on 7x7), 2 or 3 kinds per room so kinds repeat,
        // and at most a third of the room is blocked. The room's signature object goes in first, and big pieces
        // (Themes.OnePerRoom) appear once at most.
        private static void Furnish((int r, int c, int h, int w) rect, RoomKind kind, string[,] objects, GenSpec spec, Random rng)
        {
            var cells = new List<(int r, int c)>();
            for (int r = rect.r; r < rect.r + rect.h; r++)
                for (int c = rect.c; c < rect.c + rect.w; c++) cells.Add((r, c));
            cells = cells.OrderBy(_ => rng.Next()).ToList();

            int area = cells.Count;
            int count = Math.Clamp((int)Math.Round(area * (spec.Density + rng.NextDouble() * spec.DensitySpread)), 1, area - 2);
            string[] types = new[] { kind.Objects[0] }
                .Concat(kind.Objects.Skip(1).OrderBy(_ => rng.Next()).Take(area >= 6 ? 2 : 1)).ToArray();
            int maxBlocks = Math.Max(1, area / 3), blocks = 0;
            var placed = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                string[] allowed = (i == 0 ? types.Take(1) : types)
                    .Where(t => !(Themes.OnePerRoom.Contains(t) && placed.Contains(t)))
                    .Where(t => Catalog.CellTypeOf(t) != CellType.Block || blocks < maxBlocks).ToArray();
                if (allowed.Length == 0) break;
                string type = allowed[rng.Next(allowed.Length)];
                if (Catalog.CellTypeOf(type) == CellType.Block) blocks++;
                placed.Add(type);
                objects[cells[i].r, cells[i].c] = type;
            }
        }

        // ---------- people and clues ----------

        private static GenResult Search(GenSpec spec, CaseData c, Random rng)
        {
            var board = new Board(c);
            int n = board.Size;
            string[] suspects = c.Suspects.Where(s => !s.IsVictim).Select(s => s.CharacterId).ToArray();
            var standable = board.AllCells().Where(board.CanStand).ToList();
            var counts = board.AllCells().Select(board.ObjectAt).Where(o => o != "").GroupBy(o => o).ToDictionary(g => g.Key, g => g.Count());

            GenResult best = null;
            for (int t = 0; t < PlacementsPerLayout; t++)
            {
                Pos victimAt = standable[rng.Next(standable.Count)];
                PlacementData[] solution = Place(board, victimAt, suspects, rng);
                if (solution == null) continue;
                best = CluesFor(spec, c, board, suspects, counts, solution, rng, best);
            }
            return best;
        }

        // The best clue set found for one placement of the people (or `best` if none beats it).
        private static GenResult CluesFor(GenSpec spec, CaseData c, Board board, string[] suspects, Dictionary<string, int> counts,
            PlacementData[] solution, Random rng, GenResult best)
        {
            c.Solution = solution;
            var at = new Placement(board, solution);
            Pos victimAt = new Pos(solution[0].Row, solution[0].Col);
            string murderer = suspects.FirstOrDefault(s => at.TryGet(s, out Pos p) && board.RoomOf(p) == board.RoomOf(victimAt));
            if (murderer == null) return best;

            List<CluePart>[] options = suspects.Select(s => Options(board, at, s, rng)).ToArray();
            ClueData extra = spec.RoomClue && rng.Next(2) == 0 ? RoomFact(board, at, rng) : null;
            long product = options.Aggregate(1L, (a, o) => a * o.Count);
            IEnumerable<CluePart[]> combos = product <= MaxCombos ? Cartesian(options) : Sample(options, rng, MaxCombos);
            foreach (CluePart[] combo in combos)
            {
                if (!Fits(combo, board, murderer, counts, spec.MaxRelations)) continue;
                c.Clues = new[] { new ClueData { Parts = new[] { Part(ClueType.VictimAlone, "") } } }
                    .Concat(combo.Select(p => new ClueData { Parts = new[] { p } })).ToArray();
                if (extra != null) c.Clues = c.Clues.Append(extra).ToArray();
                if (SolutionCounter.Count(board, 2, out _) != 1) continue;
                DeduceResult solved = Deducer.Solve(board, c.Clues);
                if (!solved.Solved || solved.UsedTrial || solved.Rounds < spec.MinRounds || solved.Rounds > spec.MaxRounds) continue;
                if (spec.MaxDepth > 0 && Deducer.Depth(board, c.Clues) > spec.MaxDepth) continue;
                double score = Score(combo, counts, solved, murderer, spec) + (extra != null ? 0.5 : 0) + rng.NextDouble() * 0.5;
                if (best != null && score <= best.Score) continue;
                best = new GenResult { Case = Copy(c, murderer), Solve = solved, Score = score };
            }
            return best;
        }

        private static void Finish(CaseData c, Random rng, bool teaser = true)
        {
            for (int i = 0; i < c.Clues.Length; i++) c.Clues[i].ClueId = "c" + (i + 1);
            foreach (ClueData clue in c.Clues)              // R07: same meaning, varied wording
                foreach (CluePart p in clue.Parts) p.Say = rng.Next(ClueText.MaxWordings);
            var board = new Board(c);
            if (teaser) c.Teaser = Themes.Teaser(rng, board.Room(board.RoomOf(PuzzleState.FindVictimCell(c))), c.Suspects.Length);
            c.Hints = HintPlanner.Plan(c).ToArray();
        }

        // One person per row and column on cells they can stand on; exactly one suspect shares the victim's room (L10).
        private static PlacementData[] Place(Board b, Pos victimAt, string[] suspects, Random rng)
        {
            int n = b.Size, victimRoom = b.RoomOf(victimAt);
            for (int tries = 0; tries < 50; tries++)
            {
                int[] rows = Enumerable.Range(0, n).Where(r => r != victimAt.Row).OrderBy(_ => rng.Next()).ToArray();
                int[] cols = Enumerable.Range(0, n).Where(x => x != victimAt.Col).OrderBy(_ => rng.Next()).ToArray();
                Pos[] cells = rows.Select((r, i) => new Pos(r, cols[i])).ToArray();
                if (cells.Any(p => !b.CanStand(p)) || cells.Count(p => b.RoomOf(p) == victimRoom) != 1) continue;
                var list = new List<PlacementData> { new PlacementData { CharacterId = "victim", Row = victimAt.Row, Col = victimAt.Col } };
                string[] who = suspects.OrderBy(_ => rng.Next()).ToArray();
                for (int i = 0; i < who.Length; i++) list.Add(new PlacementData { CharacterId = who[i], Row = cells[i].Row, Col = cells[i].Col });
                return suspects.Select(s => list.First(p => p.CharacterId == s)).Prepend(list[0]).ToArray();
            }
            return null;
        }

        // The clue vocabulary for one suspect, true for this placement: the basic kinds, plus (2026-11-10) with an object
        // in the room (C03), not in a room (C09), same row/column as an object (C11), apart from someone (C13),
        // above/below and left/right of someone (C22, C23), indoors/outdoors (C25) and with exactly one other (C26).
        // Kinds that could list many facts keep a couple, picked at random, so the combinations stay searchable.
        private static List<CluePart> Options(Board b, Placement at, string s, Random rng)
        {
            at.TryGet(s, out Pos x);
            int room = b.RoomOf(x);
            var list = new List<CluePart>();
            string here = b.ObjectAt(x);
            if (here != "") list.Add(Part(Catalog.CellTypeOf(here) == CellType.Seat ? ClueType.OnSeat : ClueType.OnFloor, s, here));
            var beside = b.Beside(x).Select(b.ObjectAt).Where(o => o != "").Distinct().ToList();
            foreach (string o in beside) list.Add(Part(ClueType.BesideObject, s, o));
            list.Add(Part(ClueType.InRoom, s, room.ToString()));
            if (at.CountInRoom(room) == 1) list.Add(Part(ClueType.Alone, s));
            if (at.CountInRoom(room) == 2) list.Add(Part(ClueType.WithOneOther, s));
            foreach (KeyValuePair<string, Pos> kv in at.All)
            {
                if (kv.Key == s || kv.Key == b.Case.VictimId) continue;
                list.Add(Part(b.RoomOf(kv.Value) == room ? ClueType.WithPerson : ClueType.DifferentRooms, s, kv.Key));
            }
            list.AddRange(Pick(rng, 2, at.All.Where(kv => kv.Key != s).SelectMany(kv => new[]
            {
                Part(ClueType.RowOrder, s, kv.Key, x.Row < kv.Value.Row ? "Above" : "Below"),
                Part(ClueType.ColOrder, s, kv.Key, x.Col < kv.Value.Col ? "Left" : "Right"),
            })));
            list.AddRange(Pick(rng, 1, RoomObjects(b, room).Where(o => o != here && !beside.Contains(o))
                .Select(o => Part(ClueType.WithObject, s, o))));
            list.AddRange(Pick(rng, 2, LineObjects(b, x, true).Select(o => Part(ClueType.SameLineObject, s, o, "Row"))
                .Concat(LineObjects(b, x, false).Select(o => Part(ClueType.SameLineObject, s, o, "Col")))));
            list.AddRange(Pick(rng, 1, b.Rooms.Where(r => r.RoomId != room).Select(r => Part(ClueType.NotInRoom, s, r.RoomId.ToString()))));
            if (b.HasIndoorsAndOutdoors) list.Add(Part(ClueType.Outdoors, s, b.IsOutdoors(x) ? "Outdoors" : "Indoors"));
            return list;
        }

        // One head count for a room (C24 "had 2 people", or C12 "nobody") as an extra Medium clue.
        private static ClueData RoomFact(Board b, Placement at, Random rng)
        {
            RoomData r = b.Rooms.OrderBy(_ => rng.Next()).First();
            return new ClueData { Parts = new[] { new CluePart
            {
                Type = nameof(ClueType.RoomCount), Subject = "", Target = r.RoomId.ToString(), Axis = "", Count = at.CountInRoom(r.RoomId),
            } } };
        }

        private static IEnumerable<string> RoomObjects(Board b, int room) =>
            b.AllCells().Where(p => b.RoomOf(p) == room).Select(b.ObjectAt).Where(o => o != "").Distinct();

        // Object kinds in x's row (or column), x's own cell left out.
        private static IEnumerable<string> LineObjects(Board b, Pos x, bool row) =>
            Enumerable.Range(0, b.Size).Where(i => i != (row ? x.Col : x.Row))
                .Select(i => b.ObjectAt(row ? new Pos(x.Row, i) : new Pos(i, x.Col))).Where(o => o != "").Distinct();

        // C25 only says something when the board has both kinds of room.

        private static List<T> Pick<T>(Random rng, int count, IEnumerable<T> items) => items.OrderBy(_ => rng.Next()).Take(count).ToList();

        // The murderer's own clue is "beside / on / same line as" an object the board has more
        // than one of, no clue names the murderer as the other person, at most two "was in the X", no pair said twice
        // ("A with B" and "B with A"), and the new kinds stay a seasoning: one "not in", at most `maxRelations` clues
        // that place two people apart or above/left of each other (Easy 1, Medium 2), two "with a X".
        private static bool Fits(CluePart[] combo, Board b, string murderer, Dictionary<string, int> counts, int maxRelations)
        {
            int inRoom = 0, notIn = 0, relations = 0, withObject = 0;
            foreach (CluePart p in combo)
            {
                ClueType k = p.Kind;
                if (k == ClueType.InRoom && ++inRoom > 2) return false;
                if (k == ClueType.NotInRoom && ++notIn > 1) return false;
                if (k == ClueType.WithObject && ++withObject > 2) return false;
                if ((k == ClueType.DifferentRooms || k == ClueType.RowOrder || k == ClueType.ColOrder) && ++relations > maxRelations) return false;
                if (p.TargetIsCharacter)
                {
                    if (p.Target == murderer) return false;
                    foreach (CluePart q in combo)
                        if (q.Kind == k && q.Subject == p.Target && q.Target == p.Subject) return false;
                }
                if (p.Subject != murderer) continue;
                bool objectClue = k == ClueType.BesideObject || k == ClueType.OnSeat || k == ClueType.OnFloor || k == ClueType.SameLineObject;
                if (!objectClue || counts[p.Target] < 2) return false;
            }
            return true;
        }

        // Varied clue kinds, objects that repeat ("beside a fan" with three fans is the interesting kind), few "was in the X",
        // deduction close to the target number of rounds, and the murderer pinned down last rather than first.
        private static double Score(CluePart[] combo, Dictionary<string, int> counts, DeduceResult solved, string murderer, GenSpec spec)
        {
            double last = solved.FixedInRound[murderer] == solved.Rounds ? 2 : 0;
            double score = combo.Select(p => p.Type).Distinct().Count() * 3 + last;
            foreach (CluePart p in combo)
            {
                ClueType k = p.Kind;
                if ((k == ClueType.BesideObject || k == ClueType.OnSeat || k == ClueType.OnFloor) && counts[p.Target] > 1) score += 1.5;
                if (k == ClueType.InRoom) score -= 1;
            }
            return score - Math.Abs(solved.Rounds - spec.TargetRounds) * 2;
        }

        private static CaseData Copy(CaseData c, string murderer) => new CaseData
        {
            Difficulty = c.Difficulty,
            GridSize = c.GridSize,
            Rooms = c.Rooms,
            Cells = c.Cells,
            Suspects = c.Suspects,
            Solution = c.Solution,
            MurdererId = murderer,
            Clues = c.Clues.Select(x => new ClueData { Parts = x.Parts }).ToArray(),
        };

        private static CluePart Part(ClueType t, string subject, string target = "", string axis = "") =>
            new CluePart { Type = t.ToString(), Subject = subject, Target = target, Axis = axis, Count = 0 };

        private static IEnumerable<CluePart[]> Cartesian(List<CluePart>[] options)
        {
            var idx = new int[options.Length];
            while (true)
            {
                yield return idx.Select((k, i) => options[i][k]).ToArray();
                int j = options.Length - 1;
                while (j >= 0 && ++idx[j] == options[j].Count) { idx[j] = 0; j--; }
                if (j < 0) yield break;
            }
        }

        private static IEnumerable<CluePart[]> Sample(List<CluePart>[] options, Random rng, int count)
        {
            for (int i = 0; i < count; i++) yield return options.Select(o => o[rng.Next(o.Count)]).ToArray();
        }
    }
}
