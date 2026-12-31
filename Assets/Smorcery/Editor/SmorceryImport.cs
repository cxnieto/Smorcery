using System.IO;
using UnityEditor;
using UnityEngine;

public class SmorceryImport : AssetPostprocessor
{
    const string Root = "Assets/Smorcery/Resources/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (TextureImporter)assetImporter;
        string file = Path.GetFileNameWithoutExtension(assetPath);
        bool ui = assetPath.StartsWith(Root + "UI/"), tex = assetPath.StartsWith(Root + "Tex/"), sheet = assetPath.StartsWith(Root + "Sheets/");
        importer.textureType = ui ? TextureImporterType.Sprite : TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 4096;
        importer.wrapMode = tex || file == "grain" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.textureCompression = sheet || file.StartsWith("bg") || file.StartsWith("near") || file is "paper" ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        if (!ui) return;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.spriteBorder = file switch
        {
            "card" => Vector4.one * 60f,
            "plain" or "dark" => Vector4.one * 26f,
            "row" or "row_on" or "button" or "button_on" or "button_off" or "cell" => Vector4.one * 34f,
            _ => Vector4.zero,
        };
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
