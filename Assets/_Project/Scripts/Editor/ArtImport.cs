using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Import settings for everything under Assets/_Project/Art (made by ArtSource/tools/export_unity_art.py):
// UI sprites, no mipmaps (except the plain circle and ring), and 9-slice borders for Art/UI read from Art/UI/borders.json.
public class ArtImport : AssetPostprocessor
{
    private const string ArtRoot = "Assets/_Project/Art/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtRoot)) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = 2048;

        if (assetPath.StartsWith(ArtRoot + "UI/"))
        {
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // required for clean 9-slice
            ti.SetTextureSettings(settings);
            string name = Path.GetFileNameWithoutExtension(assetPath);
            ti.spriteBorder = ReadBorder(name);
            // The plain circle and ring are drawn large and shown at many sizes: mipmaps keep small ones smooth.
            if (name == "ui_circle_white" || name == "ui_ring_white") ti.mipmapEnabled = true;
        }
    }

    // borders.json: { "ui_card": [left, bottom, right, top], ... }
    private static Vector4 ReadBorder(string name)
    {
        string file = ArtRoot + "UI/borders.json";
        if (!File.Exists(file)) return Vector4.zero;
        Match m = Regex.Match(File.ReadAllText(file),
            "\"" + Regex.Escape(name) + "\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)");
        if (!m.Success) return Vector4.zero;
        return new Vector4(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value),
                           int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value));
    }
}
