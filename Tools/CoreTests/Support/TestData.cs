using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using CaseDoku.Core;
using Xunit;

// Locale is static, so tests run one at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace CaseDoku.Tests
{
    // Frozen copies of a few cases (Fixtures/*.json, copied next to the test dll). Tests of the rules, the clue text
    // and the solver use these, so reworking or renumbering the game's levels never breaks them.
    internal static class Fixture
    {
        public static string Path(string id) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", id + ".json");

        public static CaseData Case(string id) => GameData.Parse(File.ReadAllText(Path(id)));
    }

    // The game's own data in Assets/_Project/Data, for ShippedDataTests only.
    internal static class GameData
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };
        private static string _folder;

        public static string Folder => _folder ?? (_folder = FindFolder());

        public static string Text(string file) => File.ReadAllText(System.IO.Path.Combine(Folder, file));

        public static CaseData Case(string id) => Parse(Text(System.IO.Path.Combine("Cases", id + ".json")));

        public static IEnumerable<object[]> CaseIds()
        {
            foreach (string f in Directory.GetFiles(System.IO.Path.Combine(Folder, "Cases"), "*.json"))
                yield return new object[] { System.IO.Path.GetFileNameWithoutExtension(f) };
        }

        public static CaseData Parse(string json) => JsonSerializer.Deserialize<CaseData>(json, Options);

        private static string FindFolder()
        {
            string dir = AppContext.BaseDirectory;
            while (!Directory.Exists(System.IO.Path.Combine(dir, "Assets"))) dir = System.IO.Path.GetDirectoryName(dir);
            return System.IO.Path.Combine(dir, "Assets", "_Project", "Data");
        }
    }
}
