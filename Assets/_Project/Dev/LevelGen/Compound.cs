using System;
using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;

namespace CaseDoku.LevelGen
{
    // Hard cases (Architecture doc §3): every suspect gets one clue of 1-3 parts,
    // each part loose on its own ("not beside a fridge", "beside a wall", "not in a corner of the room", "not beside any
    // furniture"), so a person is only pinned down by reading clues together. The murderer's clue is loose enough to leave
    // at least MurdererOpen cells, never names their room, and nobody is "with" them.
    //
    // Search per placement: give each suspect three true parts (the murderer one or two loose ones), keep the set if it
    // has one solution, then drop parts one by one while the solution stays unique until the part count reaches a target
    // picked in [MinParts, MaxParts]. Keep cases Deducer solves without guessing, with Depth in the spec's window.
    public static partial class Generator
    {
        private const int CompoundPlacements = 12;
        private const int CompoundTries = 6;

        private static GenResult SearchCompound(GenSpec spec, CaseData c, Random rng)
        {
            var board = new Board(c);
            string[] suspects = c.Suspects.Where(s => !s.IsVictim).Select(s => s.CharacterId).ToArray();
            var standable = board.AllCells().Where(board.CanStand).ToList();
            string[] types = board.AllCells().Select(board.ObjectAt).Where(o => o != "").Distinct().ToArray();

            GenResult best = null;
            for (int t = 0; t < CompoundPlacements; t++)
            {
                Pos victimAt = standable[rng.Next(standable.Count)];
                PlacementData[] solution = Place(board, victimAt, suspects, rng);
                if (solution == null) continue;
                best = CompoundFor(spec, c, board, suspects, types, solution, rng, best);
            }
            return best;
        }

        // The best Hard clue set found for one placement of the people (or `best` if none beats it).
        private static GenResult CompoundFor(GenSpec spec, CaseData c, Board board, string[] suspects, string[] types,
            PlacementData[] solution, Random rng, GenResult best)
        {
            c.Solution = solution;
            var at = new Placement(board, solution);
            Pos victimAt = new Pos(solution[0].Row, solution[0].Col);
            string murderer = suspects.FirstOrDefault(s => at.TryGet(s, out Pos p) && board.RoomOf(p) == board.RoomOf(victimAt));
            if (murderer == null) return best;
            var atoms = suspects.ToDictionary(s => s, s => Atoms(board, at, s, types, murderer, rng));
            if (atoms[murderer].Count == 0) return best;

            for (int attempt = 0; attempt < CompoundTries; attempt++)
            {
                var clues = new Dictionary<string, List<CluePart>>();
                foreach (string s in suspects)
                    clues[s] = atoms[s].OrderBy(_ => rng.Next()).Take(s == murderer ? 1 + rng.Next(2) : 3).ToList();
                if (Open(board, victimAt, murderer, clues[murderer], c.VictimId) < spec.MurdererOpen) continue;
                if (!Unique(c, board, suspects, clues)) continue;

                int target = spec.MinParts + rng.Next(spec.MaxParts - spec.MinParts + 1) - 1; // the victim clue is one part
                Prune(c, board, suspects, clues, target, rng);
                int parts = clues.Values.Sum(l => l.Count) + 1;
                if (parts < spec.MinParts || parts > spec.MaxParts) continue;

                c.Clues = Build(suspects, clues);
                DeduceResult solved = Deducer.Solve(board, c.Clues);
                if (!solved.Solved || solved.UsedTrial) continue;
                int depth = Deducer.Depth(board, c.Clues);
                if (depth < spec.MinDepth || depth > spec.MaxDepth) continue;

                double score = ScoreCompound(clues, solved, depth, murderer, spec) + rng.NextDouble() * 0.5;
                if (best != null && score <= best.Score) continue;
                best = new GenResult { Case = Copy(c, murderer), Solve = solved, Depth = depth, Score = score };
            }
            return best;
        }

        // Every fact true for s in this placement that a Hard clue may use. The murderer only gets loose ones.
        private static List<CluePart> Atoms(Board b, Placement at, string s, string[] types, string murderer, Random rng)
        {
            at.TryGet(s, out Pos x);
            int room = b.RoomOf(x);
            bool m = s == murderer;
            var list = new List<CluePart>();
            string here = b.ObjectAt(x);
            var beside = b.Beside(x).Select(b.ObjectAt).Where(o => o != "").Distinct().ToList();

            if (!m && here != "") list.Add(Part(Catalog.CellTypeOf(here) == CellType.Seat ? ClueType.OnSeat : ClueType.OnFloor, s, here));
            foreach (string o in beside) list.Add(Part(ClueType.BesideObject, s, o));
            // "not beside any furniture" already covers every "not beside a X"; otherwise two of those at most,
            // so they don't crowd out the other kinds.
            if (beside.Count == 0) list.Add(Part(ClueType.NoObjectBeside, s));
            else
                foreach (string o in types.Where(o => !beside.Contains(o)).OrderBy(_ => rng.Next()).Take(2))
                    list.Add(Part(ClueType.NotBesideObject, s, o));
            list.Add(Part(b.IsRoomCorner(x) ? ClueType.RoomCorner : ClueType.NotRoomCorner, s));
            if (b.IsOuter(x)) list.Add(Part(ClueType.Position, s, "OuterWall"));
            // Loose new kinds (2026-11-10), the murderer may get these too: not in a room (never their own), same row or
            // column as an object, indoors/outdoors.
            list.AddRange(Pick(rng, 1, b.Rooms.Where(r => r.RoomId != room).Select(r => Part(ClueType.NotInRoom, s, r.RoomId.ToString()))));
            list.AddRange(Pick(rng, 1, LineObjects(b, x, true).Select(o => Part(ClueType.SameLineObject, s, o, "Row"))
                .Concat(LineObjects(b, x, false).Select(o => Part(ClueType.SameLineObject, s, o, "Col")))));
            if (b.HasIndoorsAndOutdoors) list.Add(Part(ClueType.Outdoors, s, b.IsOutdoors(x) ? "Outdoors" : "Indoors"));
            if (!m)
            {
                list.Add(Part(ClueType.InRoom, s, room.ToString()));
                if (at.CountInRoom(room) == 1) list.Add(Part(ClueType.Alone, s));
                if (at.CountInRoom(room) == 2) list.Add(Part(ClueType.WithOneOther, s));
                list.AddRange(Pick(rng, 1, RoomObjects(b, room).Where(o => o != here && !beside.Contains(o))
                    .Select(o => Part(ClueType.WithObject, s, o))));
                // Pairs only one way round (A < B by id, or toward the victim), so two clues never state the same pair.
                var others = at.All.Where(kv => kv.Key != s && kv.Key != murderer).ToList();
                var oneWay = others.Where(kv => kv.Key == b.Case.VictimId || string.CompareOrdinal(s, kv.Key) < 0).ToList();
                foreach (KeyValuePair<string, Pos> kv in others)
                    if (kv.Key != b.Case.VictimId && b.RoomOf(kv.Value) == room)
                        list.Add(Part(ClueType.WithPerson, s, kv.Key));
                list.AddRange(Pick(rng, 1, oneWay.Where(kv => kv.Key != b.Case.VictimId && b.RoomOf(kv.Value) != room)
                    .Select(kv => Part(ClueType.DifferentRooms, s, kv.Key))));
                list.AddRange(Pick(rng, 1, oneWay.SelectMany(kv => new[]
                {
                    Part(ClueType.RowOrder, s, kv.Key, x.Row < kv.Value.Row ? "Above" : "Below"),
                    Part(ClueType.ColOrder, s, kv.Key, x.Col < kv.Value.Col ? "Left" : "Right"),
                })));
            }
            return list;
        }

        // Cells s could stand on from their own one-person parts (victim's row and column excluded).
        private static int Open(Board b, Pos victimAt, string s, List<CluePart> parts, string victimId)
        {
            var at = new Placement(b);
            int n = 0;
            foreach (Pos p in b.AllCells())
            {
                if (!b.CanStand(p) || p.Row == victimAt.Row || p.Col == victimAt.Col) continue;
                at.Set(s, p);
                if (parts.All(q => q.Kind == ClueType.Alone || q.TargetIsCharacter || ClueRules.Holds(q, b, at, victimId) != false)) n++;
            }
            return n;
        }

        private static bool Unique(CaseData c, Board b, string[] suspects, Dictionary<string, List<CluePart>> clues)
        {
            c.Clues = Build(suspects, clues);
            return SolutionCounter.Count(b, 2, out _) == 1;
        }

        // Drop parts in random order while the case keeps one solution, down to `target` parts; everyone keeps one.
        private static void Prune(CaseData c, Board b, string[] suspects, Dictionary<string, List<CluePart>> clues, int target, Random rng)
        {
            var order = clues.SelectMany(kv => kv.Value.Select(p => (who: kv.Key, part: p))).OrderBy(_ => rng.Next()).ToList();
            foreach ((string who, CluePart part) in order)
            {
                if (clues.Values.Sum(l => l.Count) <= target) return;
                List<CluePart> list = clues[who];
                if (list.Count == 1) continue;
                int i = list.IndexOf(part);
                list.RemoveAt(i);
                if (!Unique(c, b, suspects, clues)) list.Insert(i, part);
            }
        }

        private static ClueData[] Build(string[] suspects, Dictionary<string, List<CluePart>> clues) =>
            new[] { new ClueData { Parts = new[] { Part(ClueType.VictimAlone, "") } } }
                .Concat(suspects.Select(s => new ClueData { Parts = clues[s].ToArray() })).ToArray();

        // Varied part kinds, some negative parts, at most two "was in the X", parts near 12-14, depth near the
        // target, and the murderer pinned down last.
        private static double ScoreCompound(Dictionary<string, List<CluePart>> clues, DeduceResult solved, int depth, string murderer, GenSpec spec)
        {
            var all = clues.Values.SelectMany(l => l).ToList();
            double score = all.Select(p => p.Kind).Distinct().Count() * 2;
            int negatives = all.Count(p => p.Kind == ClueType.NotBesideObject || p.Kind == ClueType.NotRoomCorner || p.Kind == ClueType.NoObjectBeside);
            score += Math.Min(negatives, 5);
            score -= Math.Max(0, all.Count(p => p.Kind == ClueType.InRoom) - 2) * 3;
            score -= Math.Abs(depth - spec.TargetDepth) * 2;
            score -= Math.Abs(all.Count + 1 - 13) * 0.5;
            if (solved.FixedInRound[murderer] == solved.Rounds) score += 2;
            return score;
        }
    }
}
