#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports everything under Resources/Sprites (and Art/SpriteSheets) as UI sprites
/// so SpriteLoader's Resources.Load&lt;Sprite&gt; works. Textures added before this
/// script compiled can be fixed with the menu item below.
/// </summary>
public class SpriteImportProcessor : AssetPostprocessor {
    static bool IsGameSprite(string path) {
        path = path.Replace('\\', '/');
        return path.Contains("/Resources/Sprites/") || path.Contains("/Art/SpriteSheets/");
    }

    void OnPreprocessTexture() {
        if (!IsGameSprite(assetPath)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType         = TextureImporterType.Sprite;
        ti.spriteImportMode    = SpriteImportMode.Single;
        ti.mipmapEnabled       = false;
        ti.alphaIsTransparency = true;
        ti.filterMode          = FilterMode.Bilinear;
        ti.maxTextureSize      = 1024;
        ti.spritePixelsPerUnit = 100;
    }

    [MenuItem("Little Math Stars/Setup/9. Reimport All Sprites")]
    public static void ReimportAllSprites() {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/MathSafari/Resources/Sprites" });
        foreach (var guid in guids) {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        Debug.Log($"[SpriteImport] Reimported {guids.Length} sprites as UI sprites.");
    }
}
#endif
