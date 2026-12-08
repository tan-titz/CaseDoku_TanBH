using System;
using System.Collections.Generic;
using CaseDoku.Core;
using TMPro;
using UnityEngine;

namespace CaseDoku.UI
{
    // What a text is for; the Theme maps each role to a font per language.
    public enum FontRole { Title, Body, BodySemiBold, BodyBold, BodyItalic, Label }

    // Skin A "Paper Dossier" in one asset: colour tokens, fonts and every sprite by key
    // (keys match the Figma skin library and the case data: "bram", "H", "fridge", "back"...).
    // Built by CaseDoku > Build Skin; swapping skins later means swapping this asset.
    [CreateAssetMenu(menuName = "CaseDoku/Theme", fileName = "Theme")]
    public class Theme : ScriptableObject
    {
        public static Theme Current { get; private set; }

        [Serializable]
        public class Palette
        {
            public Color bg = Hex(0xEADBB8);       // screen background (manila)
            public Color surface = Hex(0xFBF5E6);  // card face, secondary button
            public Color paper2 = Hex(0xF3E8CF);   // secondary card, stat tile
            public Color ink = Hex(0x1F2A44);      // main text, borders, primary button, nav bar
            public Color ink2 = Hex(0x3A4560);
            public Color muted = Hex(0x6F6650);    // secondary text
            public Color line = Hex(0xCDBE98);     // rules, locked cells
            public Color accent = Hex(0xC8473A);   // stamp red: player X, badges, VICTIM / MURDERER
            public Color sel = Hex(0xE9B949);      // selection yellow, gold CTA, hint cells
            public Color folder = Hex(0xD7B577);
            public Color folderDk = Hex(0xC9A562);
            public Color green = Hex(0x4F7D4A);    // success
            public Color heart = Hex(0xC8473A);
            public Color bulb = Hex(0xD9A21F);
            public Color blue = Hex(0x9DB7D5);     // ruled lines in the clue notebook
        }

        [Serializable]
        public struct Entry
        {
            public string key;
            public Sprite sprite;
        }

        public Palette colors = new Palette();

        [Header("Fonts")]
        public TMP_FontAsset title;         // Alfa Slab One: titles, numbers, big buttons
        public TMP_FontAsset body;          // Zilla Slab Medium: body, clues
        public TMP_FontAsset bodySemiBold;
        public TMP_FontAsset bodyBold;      // names, buttons
        public TMP_FontAsset bodyItalic;    // hints, meta
        public TMP_FontAsset label;         // Courier Prime Bold: tags, room names, stamps

        // Zilla Slab and Courier Prime lack about 45 Vietnamese letters (ơ, ư, ạ...). Mixing fonts inside a word
        // looks broken, so Vietnamese swaps the whole set instead of using a TMP fallback. Empty = keep the EN font.
        [Header("Fonts for Vietnamese")]
        public TMP_FontAsset viBody;        // Roboto Slab Medium
        public TMP_FontAsset viBodySemiBold;
        public TMP_FontAsset viBodyBold;
        public TMP_FontAsset viLabel;       // IBM Plex Mono Bold

        [Header("Sprites")]
        public List<Entry> characters = new List<Entry>();
        public List<Entry> floors = new List<Entry>();
        public List<Entry> items = new List<Entry>();
        public List<Entry> icons = new List<Entry>();
        public List<Entry> ui = new List<Entry>();
        public List<Entry> covers = new List<Entry>();

        private Dictionary<string, Sprite> _lookup;

        public TMP_FontAsset Font(FontRole role, Lang lang)
        {
            TMP_FontAsset en = role switch
            {
                FontRole.Title => title,
                FontRole.BodySemiBold => bodySemiBold,
                FontRole.BodyBold => bodyBold,
                FontRole.BodyItalic => bodyItalic,
                FontRole.Label => label,
                _ => body
            };
            if (lang != Lang.Vi) return en;
            TMP_FontAsset vi = role switch
            {
                FontRole.Body => viBody,
                FontRole.BodyItalic => viBody,
                FontRole.BodySemiBold => viBodySemiBold,
                FontRole.BodyBold => viBodyBold,
                FontRole.Label => viLabel,
                _ => null // Alfa Slab One already has every Vietnamese letter
            };
            return vi != null ? vi : en;
        }

        // The distinct fonts used in one language (for warming their atlases).
        public IEnumerable<TMP_FontAsset> FontsFor(Lang lang)
        {
            var seen = new HashSet<TMP_FontAsset>();
            foreach (FontRole role in (FontRole[])Enum.GetValues(typeof(FontRole)))
            {
                TMP_FontAsset f = Font(role, lang);
                if (f != null && seen.Add(f)) yield return f;
            }
        }

        public void Activate()
        {
            _lookup = null; // the lists may have been refilled by Build Skin
            Current = this;
        }

        public Sprite Character(string id) => Get("char_", id);
        public Sprite Floor(string roomKey) => Get("floor_", roomKey);
        public Sprite Item(string id) => Get("item_", id);
        public Sprite Icon(string id) => Get("icon_", id);
        public Sprite Ui(string id) => Get("ui_", id);
        public Sprite Card(bool selected) => Ui(selected ? "card_sel" : "card"); // tabs, tools, chips: yellow when picked
        public Sprite Cover(string id) => Get("cover_", id);

        private Sprite Get(string prefix, string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_lookup == null) BuildLookup();
            if (_lookup.TryGetValue(prefix + key, out Sprite s)) return s;
            Debug.LogWarning($"Theme: no sprite '{prefix}{key}'");
            return null;
        }

        private void BuildLookup()
        {
            _lookup = new Dictionary<string, Sprite>();
            Add("char_", characters);
            Add("floor_", floors);
            Add("item_", items);
            Add("icon_", icons);
            Add("ui_", ui);
            Add("cover_", covers);
        }

        private void Add(string prefix, List<Entry> list)
        {
            foreach (Entry e in list) _lookup[prefix + e.key] = e.sprite;
        }

        private void OnValidate() => _lookup = null;

        public static Color Hex(uint rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
