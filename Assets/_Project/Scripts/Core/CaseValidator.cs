using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Data checks from the sheet tab "Dữ liệu level" (KIỂM TRA). Returns human-readable problems;
    // an empty list means the case can ship: valid data, one solution, solvable by deduction (Deducer),
    // and hints that are true facts which never name the murderer (tab Hint).
    public static class CaseValidator
    {
        public const int MaxRoomNameLength = 11;

        // Clue limit per difficulty: Easy N, Medium N+2, Hard N+4 (tab Tham số).
        public static int MaxClues(Difficulty d, int n) => n + (d == Difficulty.Easy ? 0 : d == Difficulty.Medium ? 2 : 4);

        public static List<string> Validate(CaseData c)
        {
            var errors = new List<string>();
            int n = c.GridSize;

            if (c.Cells == null || c.Cells.Length != n * n) errors.Add($"Cells: expected {n * n}");
            if (c.Suspects == null || c.Suspects.Length != n) errors.Add($"Suspects: expected {n}");
            if (errors.Count > 0) return errors;

            int victims = 0;
            foreach (SuspectData s in c.Suspects)
            {
                if (s.IsVictim) victims++;
                if (!Catalog.Characters.TryGetValue(s.CharacterId, out CharacterInfo who)) errors.Add($"Unknown character '{s.CharacterId}'");
                else if (who.VictimOnly != s.IsVictim)
                    errors.Add(s.IsVictim ? $"'{s.CharacterId}' is a suspect, not a victim" : $"'{s.CharacterId}' can only be a victim");
            }
            if (victims != 1) errors.Add("Need exactly one victim");
            if (!c.Suspects[0].IsVictim) errors.Add("The victim must be the first suspect");

            var rooms = new HashSet<int>();
            foreach (RoomData r in c.Rooms)
            {
                rooms.Add(r.RoomId);
                // The room tag sits in one cell; longer names get cut by the wall on a 7x7 board.
                foreach (string name in new[] { r.Name?.en, r.Name?.vi })
                    if (string.IsNullOrEmpty(name) || name.Length > MaxRoomNameLength)
                        errors.Add($"Room {r.RoomId} name '{name}' must be 1-{MaxRoomNameLength} characters in EN and VI");
            }
            foreach (CellData cell in c.Cells)
            {
                if (!rooms.Contains(cell.RoomId)) errors.Add($"Cell ({cell.Row},{cell.Col}) has unknown room {cell.RoomId}");
                if (!string.IsNullOrEmpty(cell.ObjectId) && !Catalog.Objects.ContainsKey(cell.ObjectId))
                    errors.Add($"Unknown object '{cell.ObjectId}'");
            }

            if (c.Teaser == null || string.IsNullOrEmpty(c.Teaser.en) || string.IsNullOrEmpty(c.Teaser.vi))
                errors.Add("Teaser needs EN and VI");

            bool hasVictimClue = false;
            foreach (ClueData clue in c.Clues)
                foreach (CluePart p in clue.Parts)
                    if (p.Kind == ClueType.VictimAlone) hasVictimClue = true;
            if (!hasVictimClue) errors.Add("Missing the victim clue (C08)");
            if (c.Clues.Length > MaxClues(c.Level, n)) errors.Add($"Too many clues ({c.Clues.Length} > {MaxClues(c.Level, n)})");

            var people = new HashSet<string>();
            foreach (SuspectData s in c.Suspects) people.Add(s.CharacterId);
            foreach (ClueData[] list in new[] { c.Clues, c.Hints ?? new ClueData[0] })
                foreach (ClueData clue in list)
                    foreach (CluePart p in clue.Parts)
                    {
                        string bad = Shape(p, people);
                        if (bad != null) errors.Add($"{clue.ClueId}: {p.Type} {bad}");
                    }
            if (errors.Count > 0) return errors;

            var board = new Board(c);
            var solution = new Placement(board, c.Solution);
            foreach (Violation v in SubmitChecker.Check(board, solution))
                errors.Add(v.Kind == RuleKind.Clue ? $"Solution breaks clue {v.Clue.ClueId}: {ClueText.Build(v.Clue, board, Lang.En, false)}"
                                                    : $"Solution breaks rule {v.Kind}");
            if (SubmitChecker.FindMurderer(board, solution, c.VictimId) != c.MurdererId)
                errors.Add("MurdererId does not match the solution");

            int count = SolutionCounter.Count(board, 2, out _);
            if (count != 1) errors.Add(count == 0 ? "No solution" : "More than one solution");
            else if (!Deducer.Solve(board, c.Clues).Solved) errors.Add("Cannot be solved by deduction");

            foreach (ClueData hint in c.Hints ?? new ClueData[0])
            {
                string text = ClueText.Build(hint, board, Lang.En, false);
                if (hint.Parts == null || hint.Parts.Length != 1 || System.Array.IndexOf(HintPlanner.Kinds, hint.Parts[0].Kind) < 0)
                    errors.Add($"Hint {hint.ClueId} must be one fact of a hint kind: {text}");
                else if (ClueRules.Holds(hint, board, solution, c.VictimId) != true)
                    errors.Add($"Hint {hint.ClueId} is not true: {text}");
                else if (Repeats(hint.Parts[0], c.Clues))
                    errors.Add($"Hint {hint.ClueId} repeats a clue: {text}");
                foreach (string id in hint.Characters(c.VictimId))
                    if (id == c.MurdererId) errors.Add($"Hint {hint.ClueId} names the murderer: {text}");
            }
            return errors;
        }

        // Fields the clue kind needs (ClueData), or null when they are fine.
        private static string Shape(CluePart p, HashSet<string> people)
        {
            ClueType k = p.Kind;
            if (p.TargetIsCharacter && (!people.Contains(p.Target) || p.Target == p.Subject))
                return $"needs another person of this case as Target, not '{p.Target}'";
            if (k == ClueType.RowOrder && p.Axis != "Above" && p.Axis != "Below") return "needs Axis Above or Below";
            if (k == ClueType.ColOrder && p.Axis != "Left" && p.Axis != "Right") return "needs Axis Left or Right";
            if (k == ClueType.Outdoors && p.Target != "Outdoors" && p.Target != "Indoors") return "needs Target Outdoors or Indoors";
            if (k == ClueType.RoomCount && p.Count < 0) return "needs Count 0 or more";
            return null;
        }

        // Same fact as a clue part ("A with B" also matches "B with A"): the hint would tell the player nothing.
        private static bool Repeats(CluePart h, ClueData[] clues)
        {
            foreach (ClueData clue in clues)
                foreach (CluePart p in clue.Parts)
                {
                    if (p.Type != h.Type) continue;
                    if (p.Subject == h.Subject && p.Target == h.Target) return true;
                    if (h.TargetIsCharacter && p.Subject == h.Target && p.Target == h.Subject) return true;
                }
            return false;
        }
    }
}
