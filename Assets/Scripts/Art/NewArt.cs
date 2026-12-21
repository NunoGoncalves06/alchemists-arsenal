using System.Collections.Generic;
using UnityEngine;

namespace AlchemistsArsenal.Art
{
    /// <summary>
    /// Drawn sprites that replace the code-built ones: a PNG in Resources/Art named after the
    /// sprite's key, with a .bytes extension so the importer never resamples the pixels.
    /// A key with no file keeps its code-built art.
    /// </summary>
    public static class NewArt
    {
        private static readonly Dictionary<Sprite, Sprite> Silhouettes = new();

        /// <summary>The drawing for <paramref name="key"/>, or null. The pivot is 0..1.</summary>
        public static Texture2D Texture(string key)
        {
            TextAsset file = Look.On ? Resources.Load<TextAsset>(Look.Folder + key) : null;
            bool smooth = file != null && Look.Smooth;
            if (file == null) file = Resources.Load<TextAsset>("Art/" + key);
            if (file == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, smooth);
            if (!tex.LoadImage(file.bytes))
            {
                Debug.LogError($"[NewArt] Art/{key} is not a readable image.");
                return null;
            }
            tex.filterMode = smooth ? FilterMode.Trilinear : FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.name = "art_" + key;
            return tex;
        }

        public static Sprite Make(Texture2D tex, float ppu, Vector2 pivot01)
        {
            var area = new Rect(0, 0, tex.width, tex.height);
            Color32[] px = tex.GetPixels32();
            tex.Apply(false, true);
            // The whole frame, never trimmed to the visible pixels: benches measure drag areas and scale by these bounds.
            Sprite sprite = Sprite.Create(tex, area, pivot01, ppu, 0, SpriteMeshType.FullRect);

            for (int i = 0; i < px.Length; i++)
                if (px[i].a > 0) px[i] = new Color32(255, 255, 255, px[i].a);
            var white = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false)
            { filterMode = tex.filterMode, wrapMode = TextureWrapMode.Clamp, name = tex.name + "_white" };
            white.SetPixels32(px);
            white.Apply(false, true);
            Silhouettes[sprite] = Sprite.Create(white, area, pivot01, ppu, 0, SpriteMeshType.FullRect);
            return sprite;
        }

        /// <summary>The white hit-flash shape of a drawn sprite, or null.</summary>
        public static Sprite SilhouetteOf(Sprite sprite) =>
            sprite != null && Silhouettes.TryGetValue(sprite, out Sprite s) ? s : null;
    }
}
