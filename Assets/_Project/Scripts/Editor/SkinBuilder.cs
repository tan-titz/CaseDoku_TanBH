using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaseDoku.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

// CaseDoku > Build Skin: reimports Assets/_Project/Art with ArtImport's settings, creates the TMP font
// assets, and fills the Theme asset with every sprite by key. Safe to run again after new art lands.
public static class SkinBuilder
{
    private const string Art = "Assets/_Project/Art";
    public const string ThemePath = "Assets/_Project/Settings/Theme.asset";

    // The menu re-imports every sprite (use it after changing ArtImport); Build Scene only picks up new files.
    [MenuItem("CaseDoku/Build Skin")]
    public static void BuildFromMenu() => Build(true);

    public static void Build(bool forceReimport)
    {
        AssetDatabase.ImportAsset(Art, forceReimport
            ? ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate
            : ImportAssetOptions.ImportRecursive);
        BuildFonts();

        Theme theme = AssetDatabase.LoadAssetAtPath<Theme>(ThemePath);
        if (theme == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
            theme = ScriptableObject.CreateInstance<Theme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
        }

        theme.title = Font("AlfaSlabOne-Regular");
        theme.body = Font("ZillaSlab-Medium");
        theme.bodySemiBold = Font("ZillaSlab-SemiBold");
        theme.bodyBold = Font("ZillaSlab-Bold");
        theme.bodyItalic = Font("ZillaSlab-Italic");
        theme.label = Font("CourierPrime-Bold");
        theme.viBody = Font("RobotoSlab-Medium");
        theme.viBodySemiBold = Font("RobotoSlab-SemiBold");
        theme.viBodyBold = Font("RobotoSlab-Bold");
        theme.viLabel = Font("IBMPlexMono-Bold");
        BakeAtlases(theme);

        theme.characters = Sprites("Characters", "char_");
        theme.floors = Sprites("Floors", "floor_");
        theme.items = Sprites("Items", "item_");
        theme.icons = Sprites("Icons", "icon_");
        theme.ui = Sprites("UI", "ui_");
        theme.covers = Sprites("Covers", "cover_");

        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        Debug.Log($"Skin built: {theme.characters.Count} characters, {theme.floors.Count} floors, {theme.items.Count} items, " +
                  $"{theme.icons.Count} icons, {theme.ui.Count} UI sprites, {theme.covers.Count} covers.");
    }

    // TMP's own "Create > TextMeshPro > Font Asset > SDF" (dynamic atlas) for each .ttf without one yet.
    private static void BuildFonts()
    {
        Font[] missing = AssetDatabase.FindAssets("t:Font", new[] { Art + "/Fonts" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".ttf") && !File.Exists(SdfPath(p)))
            .Select(AssetDatabase.LoadAssetAtPath<Font>)
            .ToArray();
        if (missing.Length == 0) return;

        Object[] selection = Selection.objects;
        Selection.objects = missing;
        EditorApplication.ExecuteMenuItem("Assets/Create/TextMeshPro/Font Asset/SDF");
        Selection.objects = selection;
        AssetDatabase.Refresh();
    }

    // Every letter the game can show, drawn into the atlases now instead of at runtime. A full 1024 atlas at 90 pt
    // holds only about 150 glyphs, so the fonts used for Vietnamese overflowed and TMP drew the missing letters
    // (Ê in "NHÀ BÊN") with its thin default fallback. Pre-filled atlases also stop TMP from rewriting the
    // font .asset files during play. Fonts stay dynamic, so an unexpected character is still added on demand.
    private const string VietnameseUpper =
        "ÀÁẢÃẠÂẦẤẨẪẬĂẰẮẲẴẶÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴĐ";
    private const string Symbols = "·×›…•–—‘’“”";

    private static void BakeAtlases(Theme theme)
    {
        string ascii = new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray());
        string english = ascii + Symbols;
        string vietnamese = english + VietnameseUpper + VietnameseUpper.ToLowerInvariant();

        var viFonts = new HashSet<TMP_FontAsset>(theme.FontsFor(CaseDoku.Core.Lang.Vi));
        foreach (TMP_FontAsset font in theme.FontsFor(CaseDoku.Core.Lang.En).Concat(viFonts).Distinct())
        {
            bool vi = viFonts.Contains(font);
            BakeAtlas(font, vi ? vietnamese : english, vi ? 2048 : 1024, 1024);
        }
    }

    // Same steps as TMP's font asset inspector when the atlas size changes, then the characters are added.
    private static void BakeAtlas(TMP_FontAsset font, string characters, int width, int height)
    {
        var so = new SerializedObject(font);
        so.FindProperty("m_AtlasWidth").intValue = width;
        so.FindProperty("m_AtlasHeight").intValue = height;
        so.FindProperty("m_IsMultiAtlasTexturesEnabled").boolValue = true; // safety net if a font still runs out
        so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;    // the build ships the filled atlas
        so.ApplyModifiedPropertiesWithoutUndo();

        Material material = font.material;
        material.SetFloat(ShaderUtilities.ID_TextureWidth, width);
        material.SetFloat(ShaderUtilities.ID_TextureHeight, height);
        EditorUtility.SetDirty(material);

        font.ClearFontAssetData(false); // resizes the atlas texture to the new size
        if (!font.TryAddCharacters(characters, out string missing) && !string.IsNullOrEmpty(missing))
            Debug.Log($"Build Skin: {font.name} has no glyph for '{missing}' (TMP falls back for these).");
        EditorUtility.SetDirty(font);
    }

    private static string SdfPath(string ttfPath) =>
        Path.ChangeExtension(ttfPath, null) + " SDF.asset";

    private static TMP_FontAsset Font(string name)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Art}/Fonts/{name} SDF.asset");
        if (font == null) Debug.LogError($"Build Skin: missing font asset '{name} SDF'");
        return font;
    }

    private static List<Theme.Entry> Sprites(string folder, string prefix)
    {
        return AssetDatabase.FindAssets("t:Sprite", new[] { $"{Art}/{folder}" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Distinct()
            .OrderBy(p => p)
            .Select(p => new Theme.Entry
            {
                key = Path.GetFileNameWithoutExtension(p).Substring(prefix.Length),
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p)
            })
            .Where(e => e.sprite != null)
            .ToList();
    }
}
