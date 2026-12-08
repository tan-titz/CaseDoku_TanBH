using System.Collections.Generic;
using System.Text;

namespace CaseDoku.Core
{
    // Every text shown in the UI, by key, in EN and VI. Loaded once from Data/Strings.csv (key,en,vi).
    // Case content (clues, room names, teasers) carries its own EN/VI and does not go through here.
    public static class Strings
    {
        private static Dictionary<string, LocText> _table = new Dictionary<string, LocText>();

        public static void Load(string csv) => _table = Parse(csv);

        // A missing key shows as [key] so it is easy to spot on screen.
        public static string Get(string key) =>
            _table.TryGetValue(key, out LocText t) ? t.Get(Locale.Current) : "[" + key + "]";

        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        public static bool Has(string key) => _table.ContainsKey(key);

        // A difficulty's name: Easy / Dễ (keys difficulty.easy, .medium, .hard).
        public static string Level(Difficulty d) => Get("difficulty." + d.ToString().ToLowerInvariant());

        // A whole number with thousands grouped the local way: 1,940 in English, 1.940 in Vietnamese.
        public static string Number(int n) => n.ToString("#,0", Locale.Current == Lang.Vi ? ViNumbers : EnNumbers);

        private static readonly System.Globalization.NumberFormatInfo EnNumbers =
            new System.Globalization.NumberFormatInfo { NumberGroupSeparator = "," };
        private static readonly System.Globalization.NumberFormatInfo ViNumbers =
            new System.Globalization.NumberFormatInfo { NumberGroupSeparator = "." };

        // Every UI text in one language, joined: used to pre-render the font atlases behind the loading screen.
        public static string AllText(Lang lang)
        {
            var sb = new StringBuilder();
            foreach (LocText t in _table.Values) sb.Append(t.Get(lang));
            return sb.ToString();
        }

        // CSV with a header row; fields may be quoted ("a, b" or "say ""hi"""). Lines starting with # are comments.
        public static Dictionary<string, LocText> Parse(string csv)
        {
            var table = new Dictionary<string, LocText>();
            bool header = true;
            foreach (List<string> row in Rows(csv))
            {
                if (header) { header = false; continue; }
                if (row.Count == 0 || row[0].Length == 0 || row[0].StartsWith("#")) continue;
                string en = row.Count > 1 ? row[1] : "";
                string vi = row.Count > 2 ? row[2] : "";
                table[row[0].Trim()] = new LocText(en, vi);
            }
            return table;
        }

        private static IEnumerable<List<string>> Rows(string csv)
        {
            var row = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < csv.Length; i++)
            {
                char c = csv[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else field.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
                else if (c == '\n' || c == '\r')
                {
                    if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') i++;
                    row.Add(field.ToString());
                    field.Clear();
                    yield return row;
                    row = new List<string>();
                }
                else field.Append(c);
            }
            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                yield return row;
            }
        }
    }
}
