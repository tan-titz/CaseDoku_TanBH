using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using CaseDoku.Core;

// Prints each case's board, clues and hints (EN + VI), how the step-by-step solver did, and the validator result.
// Exit code 1 if any case fails. With --hints, first rewrites each case's hint list from HintPlanner.
bool writeHints = args.Contains("--hints");
args = args.Where(a => a != "--hints").ToArray();
string path = args.Length > 0 ? args[0] : "Assets/_Project/Data/Cases";
string[] files = Directory.Exists(path) ? Directory.GetFiles(path, "*.json").OrderBy(f => f).ToArray() : new[] { path };
var opts = new JsonSerializerOptions { IncludeFields = true };
var writeOpts = new JsonSerializerOptions
{
    IncludeFields = true,
    WriteIndented = true,
    IndentSize = 1, // the layout the case files already use
    IgnoreReadOnlyProperties = true, // computed helpers such as CluePart.Kind
    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};
int failed = 0;

foreach (string file in files)
{
    CaseData c = JsonSerializer.Deserialize<CaseData>(File.ReadAllText(file), opts);
    if (writeHints)
    {
        c.Hints = HintPlanner.Plan(c).ToArray();
        File.WriteAllText(file, JsonSerializer.Serialize(c, writeOpts) + "\n");
    }
    var board = new Board(c);
    Console.WriteLine($"== {c.CaseId} ({c.Difficulty} {c.GridSize}x{c.GridSize}, {c.Clues.Length} clues)");
    var sol = new Placement(board, c.Solution);
    for (int r = 0; r < c.GridSize; r++)
    {
        string line = "";
        for (int col = 0; col < c.GridSize; col++)
        {
            var p = new Pos(r, col);
            string who = sol.WhoIsAt(p);
            string obj = board.ObjectAt(p);
            string room = board.Room(board.RoomOf(p)).Floor;
            line += (room + (who != null ? who.Substring(0, 2) : string.IsNullOrEmpty(obj) ? ".." : obj.Substring(0, 2).ToUpper())).PadRight(5);
        }
        Console.WriteLine("   " + line);
    }
    foreach (ClueData clue in c.Clues.Concat(c.Hints ?? new ClueData[0]))
        Console.WriteLine($"   {clue.ClueId}: {ClueText.Build(clue, board, Lang.En, false)} | {ClueText.Build(clue, board, Lang.Vi, false)}");
    DeduceResult solved = Deducer.Solve(board, c.Clues);
    Console.WriteLine($"   solver: {(solved.Solved ? "solved" : "stuck")} in {solved.Rounds} rounds, depth {Deducer.Depth(board, c.Clues)}{(solved.UsedTrial ? ", needed trial" : "")}; order "
        + string.Join(" ", solved.FixedInRound.OrderBy(kv => kv.Value).Select(kv => $"{kv.Key}@{kv.Value}")));

    var errors = CaseValidator.Validate(c);
    if (errors.Count == 0) Console.WriteLine("   OK: unique solution, data valid");
    else { failed++; foreach (string e in errors) Console.WriteLine("   ERROR: " + e); }
}
return failed > 0 ? 1 : 0;
