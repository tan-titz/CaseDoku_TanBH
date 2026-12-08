using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.UI;
using UnityEngine;

namespace CaseDoku.LevelEditor
{
    // The repository the tool edits: the open Unity project.
    public static class Repo
    {
        public const string StoryDaily = "daily";

        private static string _root;

        public static string Root => _root ?? (_root = Path.GetFullPath(Path.Combine(Application.dataPath, "..")));
        public static string Data => Path.Combine(Root, "Assets", "_Project", "Data");
        public static string Cases => Path.Combine(Data, "Cases");
        public static string Daily => Path.Combine(Data, "Daily");
        public static string Drafts => Path.Combine(Root, "Assets", "_Project", "Dev", "Drafts"); // cases without exactly one solution; never in the game
        public static string Art => Path.Combine(Root, "Assets", "_Project", "Art");

        // Path relative to the repo, with forward slashes, for the status bar.
        public static string Short(string path) =>
            path == null ? "(not saved)" : path.StartsWith(Root) ? path.Substring(Root.Length + 1).Replace('\\', '/') : path;

        public static IEnumerable<string> CaseFiles(string folder) =>
            Directory.Exists(folder) ? Directory.GetFiles(folder, "*.json").OrderBy(f => f, StringComparer.Ordinal) : Enumerable.Empty<string>();

        // JsonUtility never leaves a class field null, so an absent TextOverride comes back empty; put it back to
        // null so the file is written as it was read (CaseWriter skips nulls, as System.Text.Json does).
        public static CaseData Load(string path) => Parse(File.ReadAllText(path));

        public static CaseData Parse(string text)
        {
            CaseData c = CaseJson.Parse(text);
            foreach (ClueData clue in (c.Clues ?? new ClueData[0]).Concat(c.Hints ?? new ClueData[0]))
                if (clue.TextOverride != null && string.IsNullOrEmpty(clue.TextOverride.en) && string.IsNullOrEmpty(clue.TextOverride.vi))
                    clue.TextOverride = null;
            return c;
        }

        public static void LoadStrings()
        {
            string path = Path.Combine(Data, "Strings.csv");
            if (File.Exists(path)) Strings.Load(File.ReadAllText(path));
        }

        public static StoryData[] Stories()
        {
            string path = Path.Combine(Data, "Stories.json");
            return File.Exists(path) ? CaseJson.ParseStories(File.ReadAllText(path)) : new StoryData[0];
        }

        // Cases and drafts are written in the command-line tools' layout, so a diff shows only real changes.
        public static void Save(CaseData c, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, CaseWriter.Write(c));
        }

        // A copy of the game's theme whose characters, floors and items come straight from the PNGs in Art/,
        // so art added to the repo shows up before CaseDoku > Build Skin registers it. Sprites the repo lacks keep the built-in one.
        public static Theme LiveTheme(Theme baked)
        {
            Theme theme = UnityEngine.Object.Instantiate(baked);
            Replace(theme.characters, "Characters", "char_");
            Replace(theme.floors, "Floors", "floor_");
            Replace(theme.items, "Items", "item_");
            theme.Activate();
            return theme;
        }

        private static void Replace(List<Theme.Entry> list, string folder, string prefix)
        {
            string dir = Path.Combine(Art, folder);
            if (!Directory.Exists(dir)) return;
            foreach (string file in Directory.GetFiles(dir, prefix + "*.png"))
            {
                string key = Path.GetFileNameWithoutExtension(file).Substring(prefix.Length);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = prefix + key };
                if (!tex.LoadImage(File.ReadAllBytes(file))) continue;
                Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f,
                    0, SpriteMeshType.FullRect);
                sprite.name = prefix + key;
                int i = list.FindIndex(e => e.key == key);
                var entry = new Theme.Entry { key = key, sprite = sprite };
                if (i >= 0) list[i] = entry; else list.Add(entry);
            }
        }
    }
}
