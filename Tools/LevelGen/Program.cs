using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CaseDoku.Core;
using CaseDoku.LevelGen;

// Generates new cases and writes them next to the existing ones, numbered after the last case of the same
// story and difficulty. Every case written passes CaseValidator (one solution, solved by deduction, valid hints).
//   -d, --difficulty Easy|Medium|Hard
//   -n, --count N                  how many cases (default 1)
//   -s, --seed N                   same seed = same cases (default: random, printed)
//       --story ID                 default nextdoor
//   -o, --out DIR                  default Assets/_Project/Data/Cases (the Daily pool: --story daily -o Assets/_Project/Data/Daily)
//       --dry                      print only, write nothing
//       --teasers                  rewrite only the generated teasers of --story in --out (hand-written ones stay)
var opt = new Dictionary<string, string>();
for (int i = 0; i < args.Length; i++)
{
    string key = args[i] switch { "-d" => "--difficulty", "-n" => "--count", "-s" => "--seed", "-o" => "--out", _ => args[i] };
    opt[key] = key == "--dry" || key == "--teasers" ? "1" : i + 1 < args.Length ? args[++i] : "";
}

var readOpts = new JsonSerializerOptions { IncludeFields = true };
var writeOpts = new JsonSerializerOptions
{
    IncludeFields = true,
    WriteIndented = true,
    IndentSize = 1, // the layout the case files already use
    IgnoreReadOnlyProperties = true,
    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};

if (opt.ContainsKey("--teasers")) return RewriteTeasers();

if (!opt.TryGetValue("--difficulty", out string diffText) || !Enum.TryParse(diffText, true, out Difficulty level))
{
    Console.WriteLine("Usage: LevelGen -d Easy|Medium|Hard [-n count] [-s seed] [--story id] [-o dir] [--dry]");
    return 2;
}
GenSpec spec = GenSpec.For(level);

int count = opt.TryGetValue("--count", out string n) ? int.Parse(n) : 1;
int seed = opt.TryGetValue("--seed", out string s) ? int.Parse(s) : Environment.TickCount & 0xFFFF;
string story = opt.TryGetValue("--story", out string st) ? st : "nextdoor";
string outDir = opt.TryGetValue("--out", out string o) ? o : "Assets/_Project/Data/Cases";
bool dry = opt.ContainsKey("--dry");

int last = 0;
if (Directory.Exists(outDir))
    foreach (string file in Directory.GetFiles(outDir, "*.json"))
    {
        CaseData old = JsonSerializer.Deserialize<CaseData>(File.ReadAllText(file), readOpts);
        if (old.StoryId == story && old.Level == level) last = Math.Max(last, old.CaseNumber);
    }

Console.WriteLine($"LevelGen {level} x{count}, seed {seed}, story {story}, numbers from {last + 1}");
var clock = Stopwatch.StartNew();
var results = new GenResult[count];
Parallel.For(0, count, i => results[i] = Generator.Make(spec, new Random(seed * 1000 + i), 300));

int failed = 0;
for (int i = 0; i < count; i++)
{
    GenResult r = results[i];
    if (r == null) { Console.WriteLine($"== #{i + 1}: nothing found"); failed++; continue; }
    CaseData c = r.Case;
    c.StoryId = story;
    c.CaseNumber = last + 1 + i;
    c.CaseId = $"{story}_{level.ToString().ToLowerInvariant()}_{c.CaseNumber.ToString(story == DailyPool.StoryId ? "000" : "00")}";
    Print(c, r);

    List<string> errors = CaseValidator.Validate(c);
    if (errors.Count > 0) { failed++; foreach (string e in errors) Console.WriteLine("   ERROR: " + e); continue; }
    if (dry) continue;
    Directory.CreateDirectory(outDir);
    string path = Path.Combine(outDir, c.CaseId + ".json");
    File.WriteAllText(path, JsonSerializer.Serialize(c, writeOpts) + "\n");
    Console.WriteLine("   wrote " + path);
}
Console.WriteLine($"{count - failed}/{count} cases in {clock.Elapsed.TotalSeconds:F1}s");
return failed > 0 ? 1 : 0;

// The first generator's six placeholder lines (before 2026-11-01); only cases still carrying one get a new teaser.
int RewriteTeasers()
{
    string[] placeholders =
    {
        "The party next door ended badly in the ", "Someone stopped breathing in the ", "A quiet evening. Too quiet in the ",
        "The neighbours heard a thud from the ", "Nobody saw who left the ", "Dinner was served. One guest never left the ",
    };
    string story = opt.TryGetValue("--story", out string st) ? st : "nextdoor";
    string dir = opt.TryGetValue("--out", out string o) ? o : "Assets/_Project/Data/Cases";
    var rng = new Random(opt.TryGetValue("--seed", out string s) ? int.Parse(s) : 2026);
    var cases = Directory.GetFiles(dir, "*.json")
        .Select(f => (file: f, data: JsonSerializer.Deserialize<CaseData>(File.ReadAllText(f), readOpts)))
        .Where(x => x.data.StoryId == story)
        .OrderBy(x => x.data.Level).ThenBy(x => x.data.CaseNumber).ToList();
    var used = new HashSet<string>(cases.Select(x => x.data.Teaser.en)); // hand-written lines count as used
    int changed = 0;
    foreach ((string file, CaseData c) in cases)
    {
        foreach (RoomData r in c.Rooms)
            if (r.Name.vi == "Phòng chờ") r.Name.vi = "Phòng nghỉ"; // Lounge, renamed 2026-11-01
        if (placeholders.Any(p => c.Teaser.en.StartsWith(p)))
        {
            var board = new Board(c);
            c.Teaser = Themes.Teaser(rng, board.Room(board.RoomOf(PuzzleState.FindVictimCell(c))), c.Suspects.Length, used);
            changed++;
            Console.WriteLine($"{c.CaseId}: {c.Teaser.en} | {c.Teaser.vi}");
        }
        if (!opt.ContainsKey("--dry")) File.WriteAllText(file, JsonSerializer.Serialize(c, writeOpts) + "\n");
    }
    Console.WriteLine($"{changed} teasers rewritten in {cases.Count} {story} cases");
    return 0;
}

static void Print(CaseData c, GenResult r)
{
    var board = new Board(c);
    var sol = new Placement(board, c.Solution);
    int objects = c.Cells.Count(x => x.ObjectId != "");
    Console.WriteLine($"== {c.CaseId} ({c.Difficulty} {c.GridSize}x{c.GridSize}, {c.Rooms.Length} rooms, {objects} objects, layout #{r.Layouts})");
    for (int row = 0; row < c.GridSize; row++)
    {
        string line = "";
        for (int col = 0; col < c.GridSize; col++)
        {
            var p = new Pos(row, col);
            string who = sol.WhoIsAt(p), obj = board.ObjectAt(p);
            string mark = who != null ? who.Substring(0, 2) : obj == "" ? ".." : obj.Substring(0, 2).ToUpperInvariant();
            line += (board.Room(board.RoomOf(p)).Floor + mark).PadRight(5);
        }
        Console.WriteLine("   " + line);
    }
    Console.WriteLine($"   {c.Teaser.en} | {c.Teaser.vi}");
    foreach (ClueData clue in c.Clues.Concat(c.Hints))
        Console.WriteLine($"   {clue.ClueId}: {ClueText.Build(clue, board, Lang.En, false)} | {ClueText.Build(clue, board, Lang.Vi, false)}");
    Console.WriteLine($"   murderer {c.MurdererId}; solver {r.Solve.Rounds} rounds, depth {Deducer.Depth(board, c.Clues)}, {c.Clues.Sum(x => x.Parts.Length)} parts, order "
        + string.Join(" ", r.Solve.FixedInRound.OrderBy(kv => kv.Value).Select(kv => $"{kv.Key}@{kv.Value}")) + $"; score {r.Score:F1}");
}
