using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Loads sprites from Assets/Resources/Sprites/, preserving the curriculum's
// sub-path so "sprites/objects/star.png" and "sprites/shapes/star.png" resolve
// to different assets (Resources/Sprites/objects/star vs Sprites/shapes/star).
// Falls back to a flat basename lookup for projects with a flat Sprites folder.
public static class SpriteLoader {
    private static readonly Dictionary<string, Sprite> _cache = new();

    public static void Load(string path, System.Action<Sprite> callback) {
        if (string.IsNullOrEmpty(path)) { callback?.Invoke(null); return; }
        if (_cache.TryGetValue(path, out var cached)) { callback?.Invoke(cached); return; }

        // Preferred: keep the relative path after the leading "sprites/".
        string noExt = Path.ChangeExtension(path, null).Replace('\\', '/');
        string rel   = noExt.StartsWith("sprites/") ? noExt.Substring("sprites/".Length) : noExt;
        var sprite   = Resources.Load<Sprite>("Sprites/" + rel);

        // Fallback: flat layout (Resources/Sprites/<basename>).
        if (sprite == null)
            sprite = Resources.Load<Sprite>("Sprites/" + Path.GetFileNameWithoutExtension(path));

        if (sprite != null) _cache[path] = sprite;
        callback?.Invoke(sprite);
    }

    public static void ClearCache() => _cache.Clear();
}
