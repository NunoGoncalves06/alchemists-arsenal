using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemistsArsenal.UI
{
    /// <summary>What a panel is made of. Flat is a plain tinted <see cref="Image"/>.</summary>
    public enum Skin { Flat, Oak, Paper, Slate, Painted, Leather, Brass }

    /// <summary>
    /// An <see cref="Image"/> that can draw itself as a pixel-art material. Only the pixels change:
    /// sprite, rect, raycast area and preferred layout size stay those of the plain Image, so a
    /// skin never moves anything or changes what can be clicked. The material is baked in the
    /// Image's own <c>color</c>, so code that recolours a panel keeps working.
    /// </summary>
    public class SkinImage : Image
    {
        private const float Texel = 5f;   // canvas units per art pixel

        private Skin _skin;
        public Skin Skin
        {
            get => _skin;
            set { if (_skin == value) return; _skin = value; SetVerticesDirty(); SetMaterialDirty(); }
        }

        /// <summary>The material a palette colour stands for.</summary>
        public static Skin For(Color c)
        {
            if (c.a < 0.9f) return Skin.Flat;
            if (Same(c, UITheme.Parchment)) return Skin.Paper;
            if (Same(c, UITheme.Surface) || Same(c, UITheme.SurfaceHi) || Same(c, UITheme.SurfaceTop) ||
                Same(c, UITheme.Wood)) return Skin.Oak;
            if (Same(c, UITheme.Slate)) return Skin.Slate;
            if (Same(c, UITheme.Madder) || Same(c, UITheme.Danger)) return Skin.Painted;
            if (Same(c, UITheme.Leather) || Same(c, UITheme.WoodDark)) return Skin.Leather;
            if (Same(c, UITheme.Brass)) return Skin.Brass;
            return Skin.Flat;
        }

        public static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f;

        private bool Drawn
        {
            get
            {
                if (_skin == Skin.Flat || type == Type.Filled) return false;   // bars must stay cut
                Vector2 s = rectTransform.rect.size;
                return s.x >= Texel * 4f && s.y >= Texel * 4f;   // rules and edges stay flat
            }
        }

        public override Texture mainTexture => !Drawn ? base.mainTexture : LookSkins.On ? LookSkins.Cut(this).Texture : Bake();

        public override void SetVerticesDirty()
        {
            base.SetVerticesDirty();
            if (_skin != Skin.Flat) SetMaterialDirty();   // size and colour pick the texture
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if (!Drawn) { base.OnPopulateMesh(vh); return; }
            if (LookSkins.On) { LookSkins.Cut(this).Draw(vh, GetPixelAdjustedRect(), color, For(color) == _skin); return; }
            Rect r = GetPixelAdjustedRect();
            var tint = new Color(1f, 1f, 1f, color.a);
            vh.Clear();
            vh.AddVert(new Vector3(r.xMin, r.yMin), tint, new Vector2(0f, 0f));
            vh.AddVert(new Vector3(r.xMin, r.yMax), tint, new Vector2(0f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMax), tint, new Vector2(1f, 1f));
            vh.AddVert(new Vector3(r.xMax, r.yMin), tint, new Vector2(1f, 0f));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        // ------------------------------------------------------------------ materials

        // shortcut: never trimmed; one texture per panel size, so clear it if the window becomes resizable
        private static readonly Dictionary<(Skin, int, int, Color32), Texture2D> Cache = new();

        private Texture2D Bake()
        {
            Vector2 size = rectTransform.rect.size;
            int w = Mathf.Clamp(Mathf.RoundToInt(size.x / Texel), 4, 512);
            int h = Mathf.Clamp(Mathf.RoundToInt(size.y / Texel), 4, 512);
            Color32 c = color;
            c.a = 255;
            var key = (_skin, w, h, c);
            if (Cache.TryGetValue(key, out Texture2D tex) && tex != null) return tex;

            var px = Paint(_skin, w, h, c);
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = $"skin_{_skin}_{w}x{h}" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            Cache[key] = tex;
            return tex;
        }

        private static Color32[] Paint(Skin skin, int w, int h, Color32 baseColor)
        {
            var px = new Color32[w * h];
            var rng = new System.Random(w * 7919 + h * 31 + (int)skin);
            Color32 Shade(Color32 c, float k) => new Color32(
                (byte)Mathf.Min(255f, c.r * k), (byte)Mathf.Min(255f, c.g * k), (byte)Mathf.Min(255f, c.b * k), c.a);
            void Put(int x, int y, Color32 c)   // y runs downwards, as it is drawn
            {
                if (x >= 0 && x < w && y >= 0 && y < h) px[(h - 1 - y) * w + x] = c;
            }
            void Row(int y, Color32 c) { for (int x = 0; x < w; x++) Put(x, y, c); }
            void Frame(int inset, Color32 c)
            {
                for (int x = inset; x < w - inset; x++) { Put(x, inset, c); Put(x, h - 1 - inset, c); }
                for (int y = inset; y < h - inset; y++) { Put(inset, y, c); Put(w - 1 - inset, y, c); }
            }
            void Speck(int count, float lo, float hi)
            {
                for (int i = 0; i < count; i++)
                {
                    int x = rng.Next(w), y = rng.Next(h);
                    Put(x, y, Shade(baseColor, rng.Next(2) == 0 ? lo : hi));
                }
            }

            for (int i = 0; i < px.Length; i++) px[i] = baseColor;

            switch (skin)
            {
                case Skin.Oak:
                case Skin.Painted:
                {
                    int plank = skin == Skin.Painted ? h : 11;
                    for (int y0 = 0; y0 < h; y0 += plank)
                    {
                        Color32 tone = Shade(baseColor, 0.9f + (float)rng.NextDouble() * 0.18f);
                        for (int y = y0; y < y0 + plank; y++) Row(y, tone);
                        for (int i = 0; i < w * Mathf.Min(plank, h) / 26; i++)
                        {
                            int x = rng.Next(w), y = y0 + 1 + rng.Next(Mathf.Max(1, plank - 2)), len = 2 + rng.Next(8);
                            Color32 grain = Shade(tone, rng.Next(2) == 0 ? 0.84f : 1.12f);
                            for (int j = 0; j < len; j++) Put(x + j, y, grain);
                        }
                        Row(y0, Shade(baseColor, 0.55f));
                        Row(y0 + 1, Shade(tone, 1.2f));
                    }
                    Frame(0, Shade(baseColor, 0.4f));
                    if (w > 14 && h > 8)
                        foreach (var (x, y) in new[] { (2, 2), (w - 4, 2), (2, h - 4), (w - 4, h - 4) })
                        {
                            for (int dx = 0; dx < 2; dx++)
                                for (int dy = 0; dy < 2; dy++) Put(x + dx, y + dy, new Color32(42, 38, 34, 255));
                            Put(x, y, new Color32(154, 146, 127, 255));
                        }
                    break;
                }
                case Skin.Paper:
                {
                    Speck(w * h / 9, 0.95f, 1.03f);
                    var clear = new Color32(0, 0, 0, 0);   // the worn edge
                    for (int x = 0; x < w; x++)
                    {
                        if (rng.NextDouble() < 0.18) Put(x, 0, clear);
                        if (rng.NextDouble() < 0.18) Put(x, h - 1, clear);
                    }
                    for (int y = 0; y < h; y++)
                    {
                        if (rng.NextDouble() < 0.18) Put(0, y, clear);
                        if (rng.NextDouble() < 0.18) Put(w - 1, y, clear);
                    }
                    for (int x = 1; x < w - 1; x++) Put(x, h - 2, Shade(baseColor, 0.85f));
                    for (int y = 1; y < h - 1; y++) Put(w - 2, y, Shade(baseColor, 0.87f));
                    break;
                }
                case Skin.Slate:
                {
                    Speck(w * h / 7, 0.9f, 1.2f);
                    for (int i = 0; i < w * h / 900; i++)
                    {
                        int x = rng.Next(w), y = rng.Next(h), len = 6 + rng.Next(16);
                        for (int j = 0; j < len; j++) Put(x + j, y + j / 9, Shade(baseColor, 1.18f));
                    }
                    Frame(0, new Color32(44, 28, 16, 255));   // the wooden frame
                    Frame(1, new Color32(122, 82, 50, 255));
                    Frame(2, new Color32(141, 96, 57, 255));
                    Frame(3, new Color32(74, 48, 28, 255));
                    break;
                }
                case Skin.Leather:
                case Skin.Brass:
                {
                    Speck(w * h / 8, 0.88f, 1.1f);
                    Frame(0, Shade(baseColor, 0.45f));
                    for (int x = 1; x < w - 1; x++) { Put(x, 1, Shade(baseColor, 1.4f)); Put(x, h - 2, Shade(baseColor, 0.65f)); }
                    if (skin == Skin.Leather)
                        for (int x = 3; x < w - 3; x += 3)
                        {
                            var stitch = new Color32(201, 162, 105, 255);
                            Put(x, 2, stitch); Put(x, h - 3, stitch);
                        }
                    break;
                }
            }
            return px;
        }
    }
}
