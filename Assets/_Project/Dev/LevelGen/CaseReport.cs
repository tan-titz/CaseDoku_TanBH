using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;

namespace CaseDoku.LevelGen
{
    public enum CheckLevel { Ok, Warn, Error }

    public sealed class CheckLine
    {
        public CheckLevel Level;
        public string Label;
        public string Text;

        public CheckLine(CheckLevel level, string label, string text) { Level = level; Label = label; Text = text; }
    }

    // What the Level Editor's CHECK panel shows for a case being edited (LE01, LE03): the verdict, one line each for
    // solutions, deduction, murderer and rows/columns, then the validator's remaining messages.
    // Ready means CaseValidator has nothing to say, so the case may go to Data/Cases; otherwise it is saved as a draft.
    public sealed class CaseReport
    {
        public readonly List<CheckLine> Lines = new List<CheckLine>();
        public readonly List<string> Problems = new List<string>(); // validator messages not already on a line
        public readonly List<string> Notes = new List<string>();    // soft warnings: the case is fine to ship
        public List<Placement> Solutions = new List<Placement>();   // up to 2 when everyone is placed
        public int Unplaced;
        public int Rounds = -1; // Deducer rounds (Easy, Medium) or depth (Hard), -1 when it does not solve
        public bool Ready;
        public string Verdict;

        public int WarningCount => Lines.Count(l => l.Level != CheckLevel.Ok) + Problems.Count + Notes.Count;

        public static CaseReport For(CaseData c)
        {
            var r = new CaseReport();
            List<string> errors = CaseValidator.Validate(c);
            var placed = new HashSet<string>((c.Solution ?? new PlacementData[0]).Select(p => p.CharacterId));
            r.Unplaced = (c.Suspects ?? new SuspectData[0]).Count(s => !placed.Contains(s.CharacterId));
            bool shapeOk = c.Cells != null && c.Cells.Length == c.GridSize * c.GridSize && c.Rooms != null && c.Rooms.Length > 0
                           && c.Suspects != null && c.Suspects.Length > 0 && c.Rooms.All(x => c.Cells.Any(cell => cell.RoomId == x.RoomId))
                           && c.Cells.All(cell => c.Rooms.Any(x => x.RoomId == cell.RoomId));

            if (!shapeOk || r.Unplaced > 0 || c.Clues == null || !c.Suspects[0].IsVictim)
            {
                string why = !shapeOk ? "every room needs cells and every cell a room"
                    : r.Unplaced > 0 ? $"place everyone first ({r.Unplaced} left)" : "the victim must come first";
                r.Lines.Add(new CheckLine(CheckLevel.Error, "Solutions", why));
                r.Problems.AddRange(errors);
                r.Verdict = "Not ready — " + why;
                return r;
            }

            var board = new Board(c);
            var solution = new Placement(board, c.Solution);
            List<string> rules = RuleProblems(board, solution, c);
            r.Lines.Add(rules.Count == 0
                ? new CheckLine(CheckLevel.Ok, "Rows & columns", "one person in each, nobody on a blocked cell")
                : new CheckLine(CheckLevel.Error, "Rows & columns", rules[0]));

            if (rules.Count == 0)
            {
                r.Solutions = SolutionCounter.Find(board, 2);
                int n = r.Solutions.Count;
                r.Lines.Insert(0, n == 1 ? new CheckLine(CheckLevel.Ok, "Solutions", "1 (unique)")
                    : n == 0 ? new CheckLine(CheckLevel.Error, "Solutions", "none: the clues contradict each other")
                    : new CheckLine(CheckLevel.Error, "Solutions", "2 or more: add or change a clue"));

                DeduceResult solved = Deducer.Solve(board, c.Clues);
                GenSpec spec = GenSpec.For(c.Level);
                if (solved.Solved && !solved.UsedTrial) r.Rounds = spec.Compound ? Deducer.Depth(board, c.Clues) : solved.Rounds;
                if (!solved.Solved || solved.UsedTrial)
                    r.Lines.Insert(1, new CheckLine(n == 1 ? CheckLevel.Error : CheckLevel.Warn, "Deduction",
                        solved.Solved ? "needs a guess (trial and error)" : $"stuck after {solved.Rounds} rounds"));
                else if (spec.Compound)
                {
                    int depth = r.Rounds;
                    bool fits = depth >= spec.MinDepth && depth <= spec.MaxDepth;
                    r.Lines.Insert(1, new CheckLine(fits ? CheckLevel.Ok : CheckLevel.Warn, "Deduction",
                        $"depth {depth} · {c.Level} wants {spec.MinDepth}–{spec.MaxDepth}"));
                }
                else
                {
                    bool fits = solved.Rounds >= spec.MinRounds && solved.Rounds <= spec.MaxRounds;
                    r.Lines.Insert(1, new CheckLine(fits ? CheckLevel.Ok : CheckLevel.Warn, "Deduction",
                        $"solved in {solved.Rounds} rounds · {c.Level} wants {spec.MinRounds}–{spec.MaxRounds}"));
                }
            }

            r.Lines.Insert(System.Math.Min(2, r.Lines.Count), MurdererLine(board, solution, c));

            foreach (string e in errors)
                if (!Covered(e)) r.Problems.Add(e);
            foreach (RoomData room in c.Rooms)
                if (Pieces(board, room.RoomId) > 1) r.Notes.Add(room.Name.en + " is in more than one piece");
            r.Ready = errors.Count == 0;
            CheckLine firstBad = r.Lines.FirstOrDefault(l => l.Level == CheckLevel.Error);
            r.Verdict = r.Ready ? "Ready to save — exactly one solution"
                : "Not ready — " + (firstBad != null ? firstBad.Label.ToLowerInvariant() + ": " + firstBad.Text : r.Problems[0]);
            return r;
        }

        // Rooms are drawn as one block each; a room painted in two places still plays, but reads as two rooms.
        private static int Pieces(Board b, int room)
        {
            var seen = new HashSet<Pos>();
            int pieces = 0;
            foreach (Pos start in b.AllCells())
            {
                if (b.RoomOf(start) != room || !seen.Add(start)) continue;
                pieces++;
                var stack = new Stack<Pos>();
                stack.Push(start);
                while (stack.Count > 0)
                    foreach (Pos next in b.Beside(stack.Pop()))
                        if (seen.Add(next)) stack.Push(next);
            }
            return pieces;
        }

        // Validator messages the lines above already say in their own words.
        private static bool Covered(string e) =>
            e == "No solution" || e == "More than one solution" || e == "Cannot be solved by deduction"
            || e == "MurdererId does not match the solution" || e.StartsWith("Solution breaks rule");

        private static List<string> RuleProblems(Board b, Placement at, CaseData c)
        {
            var list = new List<string>();
            foreach (Violation v in SubmitChecker.Check(b, at))
                if (v.Kind != RuleKind.Clue) list.Add(Explain(v.Kind));
            return list.Distinct().ToList();
        }

        private static string Explain(RuleKind k)
        {
            switch (k)
            {
                case RuleKind.OneInEachRow: return "two people share a row";
                case RuleKind.OneInEachColumn: return "two people share a column";
                case RuleKind.NotOnBlockedCell: return "someone stands on a blocked cell";
                case RuleKind.VictimWithOne: return "the Victim must share a room with exactly one person";
                default: return k.ToString();
            }
        }

        private static CheckLine MurdererLine(Board b, Placement at, CaseData c)
        {
            string victim = c.VictimId;
            if (victim == null || !at.TryGet(victim, out Pos v)) return new CheckLine(CheckLevel.Error, "Murderer", "place the Victim");
            int room = b.RoomOf(v);
            var with = at.All.Where(kv => kv.Key != victim && b.RoomOf(kv.Value) == room).Select(kv => kv.Key).ToList();
            if (with.Count != 1)
                return new CheckLine(CheckLevel.Error, "Murderer",
                    with.Count == 0 ? "nobody shares the Victim's room" : $"{with.Count} people share the Victim's room");
            string name = Catalog.CharacterName(with[0], Lang.En);
            return c.MurdererId == with[0]
                ? new CheckLine(CheckLevel.Ok, "Murderer", $"{name}: the only one in the Victim's room")
                : new CheckLine(CheckLevel.Error, "Murderer", $"MurdererId says '{c.MurdererId}', the board says {name}");
        }
    }
}
