using UnityEngine;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// An instrument fixed to a bench, drawn in the world instead of a HUD meter: an
    /// oak measuring stick with a notched paper face, the good band painted on it,
    /// and either a pointer that travels along it or a column that rises in it (a
    /// thermometer). An optional line of chalk on a slate tag sits beside it.
    /// Horizontal or vertical; every bench uses this one.
    /// </summary>
    public sealed class BenchGauge
    {
        private static readonly Color BandColor = new Color(0.35f, 0.61f, 0.28f);
        private static readonly Color YellowColor = new Color(0.88f, 0.65f, 0.18f);
        private static readonly Color GreenColor = new Color(0.35f, 0.61f, 0.28f);
        private static readonly Color Red = new Color(0.61f, 0.21f, 0.16f);
        private static readonly Color Brass = new Color(0.94f, 0.76f, 0.35f);

        /// <summary>World size of one art pixel, and the width of the paper face.</summary>
        private const float Px = 0.045f, Face = 7f * Px;

        private Transform _root;
        private SpriteRenderer _band, _needle, _knob, _fill, _fillEdge, _green, _tag, _tagEdge;
        private int _order;
        private TextMeshPro _text;
        private float _len;
        private bool _vertical, _fillMode;

        public GameObject GameObject => _root != null ? _root.gameObject : null;

        private static readonly System.Collections.Generic.List<BenchGauge> LiveGauges =
            new System.Collections.Generic.List<BenchGauge>();

        /// <summary>
        /// Every gauge that is showing, and the world box it and its chalk take up.
        /// The tutorial's spotlight keeps these lit, so the dark never hides the
        /// instrument a lesson is about.
        /// </summary>
        public static System.Collections.Generic.List<Rect> VisibleWorldRects()
        {
            var rects = new System.Collections.Generic.List<Rect>();
            LiveGauges.RemoveAll(g => g._root == null);
            foreach (BenchGauge g in LiveGauges)
                if (g._root.gameObject.activeInHierarchy) rects.Add(g.WorldRect);
            return rects;
        }

        /// <summary>The world box the gauge and its chalk take up.</summary>
        public Rect WorldRect
        {
            get
            {
                Vector2 c = _root.position;
                float along = _len + 0.4f, across = 0.9f;
                Vector2 size = _vertical ? new Vector2(across, along) : new Vector2(along, across);
                var r = new Rect(c - size * 0.5f, size);
                if (_text != null && _text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(_text.text))
                {
                    Vector2 t = _text.transform.position;
                    r = Rect.MinMaxRect(Mathf.Min(r.xMin, t.x - 0.9f), Mathf.Min(r.yMin, t.y - 0.25f),
                                        Mathf.Max(r.xMax, t.x + 0.9f), Mathf.Max(r.yMax, t.y + 0.25f));
                }
                return r;
            }
        }

        /// <param name="length">World units along the gauge.</param>
        /// <param name="fillMode">A rising fill (a thermometer) instead of a needle.</param>
        public static BenchGauge Create(Transform parent, Vector2 world, float length, bool vertical, int order,
            bool fillMode = false, string name = "Gauge")
        {
            var g = new BenchGauge { _len = length, _vertical = vertical, _fillMode = fillMode, _order = order };
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = world;
            g._root = root.transform;
            LiveGauges.Add(g);

            int length01 = Mathf.RoundToInt(length / Px);
            float turn = vertical ? 0f : -90f;
            Drawn(g._root, "Stick", Stick(length01), order, turn);
            g._band = Part(g._root, "Band", BandColor, order + 2, g.Size(0f, Face), Vector2.zero);
            Drawn(g._root, "Notches", Notches(length01), order + 3, turn);
            if (fillMode)
            {
                g._fillEdge = Part(g._root, "FillEdge", PixelCanvas.Ink, order + 3, g.Size(0f, 5f * Px), Vector2.zero);
                g._fill = Part(g._root, "Fill", Red, order + 4, g.Size(0f, 3f * Px), Vector2.zero);
            }
            else
            {
                // The pointer's head hangs left of an upright stick, and under a lying one.
                g._needle = Drawn(g._root, "Needle", Pointer(false), order + 4, vertical ? 0f : 90f);
                g._needle.color = Red;
                g._knob = Drawn(g._needle.transform, "Knob", Pointer(true), order + 5, 0f);
                g._knob.color = Brass;   // until the bench gives it a state
            }
            return g;
        }

        private Vector3 Size(float along, float across) => _vertical ? new Vector3(across, along, 1f) : new Vector3(along, across, 1f);
        private Vector3 At(float along) => _vertical ? new Vector3(0f, along, 0f) : new Vector3(along, 0f, 0f);

        private static SpriteRenderer Part(Transform parent, string name, Color c, int order, Vector3 scale, Vector2 local)
        {
            SpriteRenderer sr = Drawn(parent, name, PixelArt.White, order, 0f);
            sr.transform.localPosition = local;
            sr.transform.localScale = scale;
            sr.color = c;
            return sr;
        }

        private static SpriteRenderer Drawn(Transform parent, string name, Sprite sprite, int order, float turn)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = SpriteMaterials.For(sr.sprite);
            sr.sortingOrder = order;
            return sr;
        }

        private static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>Oak with brass ends round a paper face <paramref name="face"/> pixels long.</summary>
        private static Sprite Stick(int face)
        {
            string key = "gauge_stick_" + face;
            if (PixelCanvas.TryGet(key, out Sprite cached)) return cached;
            int h = face + 8;
            var c = new PixelCanvas(11, h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < 11; x++)
            {
                bool cap = y < 3 || y >= h - 3;
                if ((x == 0 || x == 10) && (y < 2 || y >= h - 2)) continue;   // cut corners
                bool edge = x == 0 || x == 10 || y == 0 || y == h - 1;
                int colour = edge ? 0x1e0c12
                    : cap ? (x < 3 ? 0xe0b862 : x > 7 ? 0x7a5a24 : 0xb88a3c)
                    : x == 1 ? 0x8a5f3d : x == 9 ? 0x4a2f1e : 0x6b472b;
                if (x >= 2 && x <= 8 && y >= 4 && y < h - 4) colour = x == 8 ? 0xc9b27e : 0xe4d0a0;
                c.Set(x, y, Hex(colour));
            }
            return c.Bake(key, 1f / Px, new Vector2(0.5f, 0.5f));
        }

        /// <summary>The ink notches, drawn over the painted bands.</summary>
        private static Sprite Notches(int face)
        {
            string key = "gauge_notches_" + face;
            if (PixelCanvas.TryGet(key, out Sprite cached)) return cached;
            var c = new PixelCanvas(11, face + 8);
            for (int i = 0; i <= 10; i++)
            {
                int y = 4 + Mathf.RoundToInt((face - 1) * (1f - i / 10f));
                for (int x = 2; x <= (i % 5 == 0 ? 5 : 3); x++) c.Set(x, y, Hex(0x2b1d12));
            }
            return c.Bake(key, 1f / Px, new Vector2(0.5f, 0.5f));
        }

        /// <summary>The pointer in two white pieces, so each takes its own tint: the blade and its round head.</summary>
        private static Sprite Pointer(bool head)
        {
            string key = head ? "gauge_knob" : "gauge_blade";
            if (PixelCanvas.TryGet(key, out Sprite cached)) return cached;
            var c = new PixelCanvas(19, 7);
            Color32 white = Hex(0xffffff), shade = Hex(0xc4c4c4);
            if (head)
            {
                for (int y = 1; y <= 5; y++)
                for (int x = 1; x <= 5; x++)
                    if (!((x == 1 || x == 5) && (y == 1 || y == 5))) c.Set(x, y, x + y > 7 ? shade : white);
            }
            else
            {
                for (int y = 1; y <= 5; y++)
                for (int x = 6; x <= 11 - 2 * Mathf.Abs(y - 3); x++) c.Set(x, y, y > 3 ? shade : white);
            }
            c.Outline(PixelCanvas.Ink);
            return c.Bake(key, 1f / Px, new Vector2(0.5f, 0.5f));
        }

        /// <summary>Where the good band is now, as fractions of the gauge.</summary>
        public float BandMin { get; private set; }
        public float BandMax { get; private set; }

        /// <summary>The good band, as a fraction of the gauge (0 = left / bottom).</summary>
        public void SetBand(float min01, float max01)
        {
            if (_band == null) return;
            min01 = Mathf.Clamp01(min01); max01 = Mathf.Clamp01(Mathf.Max(min01, max01));
            BandMin = min01; BandMax = max01;
            float a = (min01 - 0.5f) * _len, b = (max01 - 0.5f) * _len;
            _band.transform.localPosition = At((a + b) * 0.5f);
            _band.transform.localScale = Size(b - a, Face);
        }

        /// <summary>
        /// The perfect zone inside the band: green, with the rest of the band turned yellow.
        /// A gauge that never calls this keeps a plain green band.
        /// </summary>
        public void SetPerfect(float min01, float max01)
        {
            if (_band == null) return;
            if (_green == null)
            {
                _green = Part(_root, "Perfect", GreenColor, _order + 2, Size(0f, Face), Vector2.zero);
                _band.color = YellowColor;
            }
            min01 = Mathf.Clamp01(min01); max01 = Mathf.Clamp01(Mathf.Max(min01, max01));
            PerfectMin = min01; PerfectMax = max01;
            float a = (min01 - 0.5f) * _len, b = (max01 - 0.5f) * _len;
            _green.transform.localPosition = At((a + b) * 0.5f) + new Vector3(0f, 0f, -0.01f);   // over the yellow
            _green.transform.localScale = Size(b - a, Face);
        }

        /// <summary>Where the green zone is now (0 when the gauge has none).</summary>
        public float PerfectMin { get; private set; }
        public float PerfectMax { get; private set; }

        /// <summary>Where the needle (or the top of the fill) is, 0..1, and its colour.</summary>
        public void SetValue(float value01, Color? color = null)
        {
            value01 = Mathf.Clamp01(value01);
            if (_fillMode && _fill != null)
            {
                float top = (value01 - 0.5f) * _len, bottom = -0.5f * _len;
                _fill.transform.localPosition = At((top + bottom) * 0.5f);
                _fill.transform.localScale = Size(top - bottom, 3f * Px);
                _fillEdge.transform.localPosition = _fill.transform.localPosition + new Vector3(0f, 0f, 0.01f);
                _fillEdge.transform.localScale = Size(top - bottom, 5f * Px);
                if (color.HasValue) _fill.color = color.Value;
            }
            else if (_needle != null)
            {
                _needle.transform.localPosition = At((value01 - 0.5f) * _len);
                if (color.HasValue) _knob.color = color.Value;   // the state shows on the head
            }
        }

        /// <summary>A short line of chalk beside the gauge ("12 / 18"); empty hides it.</summary>
        public void SetText(string text, int order = 40)
        {
            if (_text == null)
            {
                if (string.IsNullOrEmpty(text)) return;
                var go = new GameObject("Chalk");
                go.transform.SetParent(_root, false);
                go.transform.localPosition = _vertical ? new Vector3(0f, _len * 0.5f + 0.4f, 0f) : new Vector3(0f, 0.48f, 0f);
                _text = go.AddComponent<TextMeshPro>();
                _text.font = UI.UITheme.Mono;
                _text.fontSize = 2.2f;
                _text.alignment = TextAlignmentOptions.Center;
                _text.color = new Color(0.89f, 0.91f, 0.86f);
                _text.textWrappingMode = TextWrappingModes.NoWrap;
                _text.rectTransform.sizeDelta = new Vector2(3f, 0.5f);
                _text.sortingOrder = Mathf.Max(order, _order + 8);
                _tagEdge = Part(go.transform, "TagEdge", Look.On ? UI.UITheme.Brass : new Color(0.48f, 0.32f, 0.20f), _order + 6, Vector3.one, Vector2.zero);
                _tag = Part(go.transform, "Tag", Look.On ? UI.UITheme.Ground : new Color(0.15f, 0.19f, 0.17f), _order + 7, Vector3.one, Vector2.zero);
            }
            text ??= "";
            if (_text.text == text) return;
            _text.text = text;
            bool shown = text.Length > 0;
            _tag.enabled = _tagEdge.enabled = shown;
            if (!shown) return;
            float width = _text.GetPreferredValues(text).x + 0.2f;
            _tag.transform.localScale = new Vector3(width, 0.3f, 1f);
            _tagEdge.transform.localScale = new Vector3(width + 0.1f, 0.4f, 1f);
        }

        public void SetVisible(bool on)
        {
            if (_root != null && _root.gameObject.activeSelf != on) _root.gameObject.SetActive(on);
        }
    }
}
