using System.Collections.Generic;
using UnityEngine;

namespace AlchemistsArsenal.Art
{
    /// <summary>
    /// The look the game wears: the library. Presentation only: it changes no collider,
    /// timing or number.
    /// </summary>
    public static class Look
    {
        public enum Kind { None, Library, Crypt, Workshop }

        public static readonly Kind Now = Kind.Library;
        public static bool On => Now != Kind.None;

        public static T Pick<T>(T now, T library, T crypt, T workshop) => Now switch
        {
            Kind.Library => library,
            Kind.Crypt => crypt,
            Kind.Workshop => workshop,
            _ => now,
        };

        /// <summary>The Resources folder of the look's own art and fonts.</summary>
        public static readonly string Folder = Pick("", "Look_lib/", "Look_goth/", "Look_lpc/");

        /// <summary>Rendered art is smooth; pixel art is not.</summary>
        public static bool Smooth => Now == Kind.Library;

        /// <summary>
        /// Where the bench column lies on the screen. Always the size it has today, so a
        /// bench is as many pixels wide, and a drag as long, as it ever was.
        /// </summary>
        public static readonly Rect Bench = Pick(
            new Rect(0.085f, 0f, 0.615f, 0.935f), new Rect(0.195f, 0.125f, 0.615f, 0.935f),
            new Rect(0.1925f, 0.125f, 0.615f, 0.935f), new Rect(0.3425f, 0f, 0.615f, 0.935f));

        /// <summary>The shop camera's full-screen size at today's pixels per unit.</summary>
        public const float FullOrtho = 3.4f / 0.70f;

        /// <summary>The window's shape; the test captures are always 16:9.</summary>
        public static float Aspect => Application.isBatchMode ? 16f / 9f : Screen.width / (float)Mathf.Max(1, Screen.height);

        /// <summary>How far the full-screen shop camera moves so a bench lands in <see cref="Bench"/>.</summary>
        public static Vector2 CameraShift => On ? ShiftFor(Bench.center, FullOrtho) : Vector2.zero;

        /// <summary>How far a full-screen camera of orthographic size <paramref name="ortho"/> moves so its centre lands at screen point <paramref name="at01"/>.</summary>
        public static Vector2 ShiftFor(Vector2 at01, float ortho) =>
            new Vector2((0.5f - at01.x) * 2f * ortho * Aspect, (0.5f - at01.y) * 2f * ortho);

        /// <summary>Who drew it, as the credits say it.</summary>
        public static readonly string Artist = Pick("", "Quaternius", "Ansimuz (Luis Zuno)", "the artists of the Liberated Pixel Cup");

        // ---------------------------------------------------------------- interface art

        private static readonly Dictionary<string, Sprite> Ui = new();

        /// <summary>
        /// Interface art by name, or null. Pixel art is enlarged first and filtered after,
        /// so its pixels stay even at any window size.
        /// </summary>
        public static Sprite Sprite(string key)
        {
            if (Ui.TryGetValue(key, out Sprite s)) return s;
            Texture2D tex = NewArt.Texture(key);
            if (tex != null && !Smooth && tex.width <= 512) tex = Enlarge(tex, Grow);
            return Ui[key] = tex == null ? null
                : UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>How many texels one pixel of interface art becomes.</summary>
        public static int Grow => Smooth ? 1 : 4;

        private static Texture2D Enlarge(Texture2D src, int k)
        {
            int w = src.width, h = src.height;
            Color32[] a = src.GetPixels32();
            var b = new Color32[w * k * h * k];
            for (int y = 0; y < h * k; y++)
                for (int x = 0; x < w * k; x++) b[y * w * k + x] = a[y / k * w + x / k];
            var tex = new Texture2D(w * k, h * k, TextureFormat.RGBA32, true)
            { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = src.name + "_ui" };
            tex.SetPixels32(b);
            tex.Apply(true, true);
            return tex;
        }

        // ---------------------------------------------------------------- walking frames

        private static readonly Dictionary<Sprite, Sprite[]> Walks = new();

        /// <summary>The other frames of a drawn body ("key#1", "key#2"...), the still one first; null if it has none.</summary>
        public static Sprite[] Walk(Sprite still)
        {
            if (!On || still == null || !still.texture.name.StartsWith("art_")) return null;
            if (Walks.TryGetValue(still, out Sprite[] known)) return known;
            string key = still.texture.name.Substring(4);
            var frames = new List<Sprite> { still };
            for (int i = 1; i < 8; i++)
            {
                Texture2D tex = NewArt.Texture($"{key}#{i}");
                if (tex == null) break;
                var pivot = new Vector2(still.pivot.x / still.rect.width, still.pivot.y / still.rect.height);
                frames.Add(NewArt.Make(tex, still.pixelsPerUnit, pivot));
            }
            return Walks[still] = frames.Count > 1 ? frames.ToArray() : null;
        }

        private static readonly Dictionary<(Sprite, string), Sprite[]> Sets = new();

        /// <summary>
        /// A drawn body's named frames ("key_r0", "key_r1"...: r run, w walk, i idle, t throw, h hit), or null.
        /// They may be wider than the still one; the middle of the feet stays where it is.
        /// </summary>
        public static Sprite[] Frames(Sprite still, string set)
        {
            if (!On || still == null || !still.texture.name.StartsWith("art_")) return null;
            if (Sets.TryGetValue((still, set), out Sprite[] known)) return known;
            string key = still.texture.name.Substring(4);
            var frames = new List<Sprite>();
            var pivot = new Vector2(still.pivot.x / still.rect.width, still.pivot.y / still.rect.height);
            while (NewArt.Texture($"{key}_{set}{frames.Count}") is Texture2D tex)
                frames.Add(NewArt.Make(tex, still.pixelsPerUnit, pivot));
            return Sets[(still, set)] = frames.Count > 0 ? frames.ToArray() : null;
        }
    }
}
