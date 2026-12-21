using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.Vfx
{
    /// <summary>
    /// A wood fire: soft flames behind, the burning logs, sharper flames licking up in
    /// front of them, sparks, and the light it throws on what stands around it. Both
    /// fires in the shop are this one; <see cref="Level"/> is how hard it burns.
    /// </summary>
    public class HearthFire : MonoBehaviour
    {
        private const int Frames = 20;
        internal const float FramesPerSecond = 20f;

        /// <summary>How hard it burns, 0 (out) to 1.</summary>
        public float Level { get; set; }
        /// <summary>Logs lying in it, 0..4.</summary>
        public int Logs { get; set; }

        private struct Flame { public SpriteRenderer Art; public Sprite[] Strip; public float Phase, Size, X; }

        private Flame[] _flames;
        private SpriteRenderer _logs, _heart, _light;
        private float _width, _height, _sparks;

        /// <summary>A fire <paramref name="width"/> wide and up to <paramref name="height"/> tall, standing on <paramref name="at"/>.</summary>
        public static HearthFire Create(Transform parent, Vector2 at, float width, float height, int order, int lightOrder)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var fire = go.AddComponent<HearthFire>();
            fire._width = width;
            fire._height = height;

            Sprite[] soft = Strip("flame_soft"), sharp = Strip("flame_sharp");
            // x across the fire, how tall, where in the loop it starts; the first three stand behind the logs.
            float[,] plan = { { -0.27f, 0.80f, 0.00f }, { 0.25f, 0.74f, 0.37f }, { 0f, 1f, 0.68f }, { -0.15f, 0.62f, 0.21f }, { 0.17f, 0.56f, 0.55f } };
            fire._flames = new Flame[plan.GetLength(0)];
            for (int i = 0; i < fire._flames.Length; i++)
            {
                bool back = i < 3;
                Sprite[] strip = back ? soft : sharp;
                if (strip == null) continue;
                var art = new GameObject(back ? "Flame" : "Lick");
                art.transform.SetParent(go.transform, false);
                var sr = art.AddComponent<SpriteRenderer>();
                sr.sprite = strip[0];
                sr.sharedMaterial = SpriteMaterials.For(strip[0]);
                sr.sortingOrder = order;
                sr.flipX = i % 2 == 1;
                fire._flames[i] = new Flame { Art = sr, Strip = strip, Phase = plan[i, 2], Size = plan[i, 1], X = plan[i, 0] };
                art.transform.localPosition = new Vector3(plan[i, 0] * width, back ? 0.03f * width : 0f, back ? -0.01f : -0.03f);
            }

            var logs = new GameObject("BurningLogs");
            logs.transform.SetParent(go.transform, false);
            logs.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            fire._logs = logs.AddComponent<SpriteRenderer>();
            fire._logs.sortingOrder = order;

            fire._heart = fire.Glow("Heart", new Vector3(0f, height * 0.18f, -0.04f), new Vector2(width * 1.25f, height * 0.8f), order);
            fire._light = fire.Glow("Light", new Vector3(0f, height * 0.5f, 0f), new Vector2(width * 4.2f, width * 3.4f), lightOrder);
            return fire;
        }

        private SpriteRenderer Glow(string what, Vector3 at, Vector2 size, int order)
        {
            Sprite s = Soft();
            if (s == null) return null;
            var go = new GameObject(what);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = SpriteMaterials.For(s);
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>A soft round glow, white.</summary>
        internal static Sprite Soft()
        {
            if (PixelCanvas.TryGet("glow_soft", out Sprite s)) return s;
            Texture2D tex = NewArt.Texture("glow_soft");
            return tex == null ? null : PixelCanvas.Keep("glow_soft", NewArt.Make(tex, tex.width, new Vector2(0.5f, 0.5f)));
        }

        /// <summary>The frames of a flame, cut from one strip; each is a unit tall and stands on its base.</summary>
        internal static Sprite[] Strip(string key)
        {
            var strip = new Sprite[Frames];
            Texture2D tex = null;
            for (int i = 0; i < Frames; i++)
            {
                if (PixelCanvas.TryGet(key + "#" + i, out strip[i])) continue;
                if (tex == null) tex = NewArt.Texture(key);
                if (tex == null) return null;
                float w = tex.width / (float)Frames;
                strip[i] = PixelCanvas.Keep(key + "#" + i, Sprite.Create(tex, new Rect(i * w, 0, w, tex.height),
                    new Vector2(0.5f, 0.02f), tex.height, 0, SpriteMeshType.FullRect));
            }
            return strip;
        }

        private void Update()
        {
            if (TimeControl.Paused) return;
            float t = Time.time, level = Mathf.Clamp01(Level);
            bool calm = SettingsService.ReduceMotion;
            bool lit = level > 0.02f;
            float flicker = calm ? 1f : 0.90f + 0.06f * Mathf.Sin(t * 9.1f) + 0.04f * Mathf.Sin(t * 23.7f + 1f);

            for (int i = 0; i < _flames.Length; i++)
            {
                Flame f = _flames[i];
                if (f.Art == null) continue;
                f.Art.enabled = lit;
                if (!lit) continue;
                int frame = (int)((t * (calm ? 6f : FramesPerSecond) / Frames + f.Phase) % 1f * Frames);
                f.Art.sprite = f.Strip[Mathf.Clamp(frame, 0, Frames - 1)];
                float tall = _height * f.Size * Mathf.Lerp(0.35f, 1f, level);
                f.Art.transform.localScale = new Vector3(_width * 0.92f * Mathf.Lerp(0.6f, 1f, level), tall, 1f);
                f.Art.color = new Color(1f, 1f, 1f, Mathf.Clamp01(level * 4f) * (i < 3 ? 0.92f : 0.85f));
            }

            int logs = Mathf.Clamp(Logs, 0, 4);
            _logs.enabled = logs > 0;
            if (logs > 0)
            {
                Lay(logs);
                _logs.color = Color.Lerp(new Color(0.62f, 0.58f, 0.58f), new Color(1f, 0.90f, 0.80f), level * flicker);
            }
            if (_heart != null) _heart.color = new Color(1f, 0.48f, 0.12f, 0.42f * level * flicker);
            if (_light != null) _light.color = new Color(1f, 0.52f, 0.20f, 0.17f * level * flicker);

            VfxWorld vfx = VfxWorld.Active;
            if (!lit || calm || vfx == null) return;
            _sparks += Time.deltaTime * 7f * level;
            while (_sparks >= 1f)
            {
                _sparks -= 1f;
                Vector2 from = (Vector2)transform.position + new Vector2((vfx.Random01() - 0.5f) * _width * 0.6f, _height * (0.2f + 0.4f * vfx.Random01()));
                vfx.Mote(from, new Vector2((vfx.Random01() - 0.5f) * 0.5f, 0.7f + 0.8f * vfx.Random01()),
                    new Color(1f, 0.62f + 0.25f * vfx.Random01(), 0.25f, 0.9f), 0.035f + 0.03f * vfx.Random01(), 0.5f + 0.5f * vfx.Random01(), glow: true);
            }
        }

        private void Lay(int n)
        {
            Sprite s = MaltArt.BurningLogs(n);
            if (s == null || _logs.sprite == s) return;
            _logs.sprite = s;
            _logs.sharedMaterial = SpriteMaterials.For(s);
            _logs.transform.localScale = Vector3.one * (_width * 0.95f / s.bounds.size.x);
        }
    }
}
