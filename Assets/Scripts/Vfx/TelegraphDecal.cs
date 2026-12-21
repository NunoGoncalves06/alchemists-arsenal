using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.Vfx
{
    /// <summary>
    /// A mark on the ground where a boss blow is going to land. The guardian's own ring (the
    /// Woodwose's roots, the Matriarch's signs) shows the whole reach from the first frame, so
    /// there is no guessing how far to step; the ground cracks open from the middle and the cracks
    /// meet the ring at the moment of the blow. Everything is timed by the windup itself, so it
    /// reads the same at any fight speed. Where the blow lands the ground stays broken for a while.
    /// A ripple is a shockwave's front running out.
    ///
    /// It sits on the ground, under every body, and belongs to the arena, not to the
    /// boss, so it stays put while the boss moves and dies with the world.
    ///
    /// The pictures are the ground seen from the fight's high angle (a ring is an ellipse,
    /// lit from the top left), so they are never turned; the reach is their width. A mark
    /// with a "_glow" picture gets that light added over it, fading with it.
    /// </summary>
    public class TelegraphDecal : MonoBehaviour
    {
        public const int Order = -4;

        /// <summary>The warning colour every mark shares, whatever the element.</summary>
        public static readonly Color Danger = new Color(1f, 0.36f, 0.26f, 1f);

        private const float Flash = 0.3f, Scar = 1.8f;   // seconds after the blow

        private SpriteRenderer _ring, _cracks, _band, _scar;
        private readonly List<(SpriteRenderer mark, SpriteRenderer glow)> _glows = new List<(SpriteRenderer, SpriteRenderer)>();
        private Color _color;
        private float _radius, _seconds, _t, _landT = -1f, _fade;
        private bool _ripple;
        private float _rippleTint;

        public Vector2 Center => transform.position;
        public bool Landed => _landT >= 0f;

        /// <param name="ring">The guardian's warning mark (<see cref="BossArt.WarnMark"/>).</param>
        public static TelegraphDecal Circle(Transform parent, Vector2 center, float radius, Color element, float seconds, string ring)
        {
            var d = Make(parent, center, "Telegraph", radius, seconds, element);
            d._cracks = d.Layer("cracks", Order);
            d._ring = d.Layer(ring, Order + 1);
            d._band = d.Layer("band", Order + 2, additive: true);
            // Many marks at once should not be the same picture many times: the cracks run the other way on some.
            d._cracks.flipX = Mirrored(center);
            d.Apply(0f);
            return d;
        }

        /// <summary>
        /// A shockwave running out to <paramref name="radius"/>: the plain tinted front ("wave"), or a
        /// guardian's own split ground ("shock_*", drawn untinted: pass white), which takes a little longer to fade.
        /// </summary>
        public static TelegraphDecal Ripple(Transform parent, Vector2 center, float radius, Color color, string mark = "wave")
        {
            bool wave = mark == "wave";
            var d = Make(parent, center, "Ripple", radius, wave ? 0.38f : 0.6f, color);
            d._ripple = true;
            d._rippleTint = wave ? 0.55f : 0f;
            d._band = d.Layer(mark, Order + 3);
            d.Update();
            return d;
        }

        private static TelegraphDecal Make(Transform parent, Vector2 center, string name, float radius, float seconds, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var d = go.AddComponent<TelegraphDecal>();
            d._radius = Mathf.Max(0.2f, radius) / BossArt.MarkReach;
            d._seconds = Mathf.Max(0.05f, seconds);
            d._color = color;
            return d;
        }

        private static bool Mirrored(Vector2 c) => ((int)Mathf.Floor(c.x * 7.3f + c.y * 13.1f) & 1) == 1;

        private SpriteRenderer Layer(string mark, int order, bool additive = false)
        {
            SpriteRenderer sr = Renderer(mark, transform, BossArt.Mark(mark), order, additive);
            Sprite glow = BossArt.Mark(mark + "_glow");
            if (glow != null)
            {
                // Just in front of its mark (same order, nearer the camera), so it is added over it.
                SpriteRenderer g = Renderer("glow", sr.transform, glow, order, true);
                g.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                _glows.Add((sr, g));
            }
            return sr;
        }

        private static SpriteRenderer Renderer(string name, Transform parent, Sprite sprite, int order, bool additive)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            Material m = additive
                ? SpriteMaterials.Particle(SpriteMaterials.ParticleBlend.Additive, sprite != null ? sprite.texture : null)
                : SpriteMaterials.For(sprite);
            if (m != null) sr.sharedMaterial = m;
            return sr;
        }

        private void LateUpdate()
        {
            foreach (var (mark, glow) in _glows) glow.color = mark.color;
        }

        /// <summary>The blow has landed on this mark.</summary>
        public void Land()
        {
            if (_landT >= 0f) return;
            _landT = 0f;
            _scar = Layer("scar", Order);
            _scar.flipX = _cracks.flipX;
            _scar.transform.localScale = Vector3.one * _radius;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_ripple)
            {
                _t += dt;
                float p = Mathf.Clamp01(_t / _seconds);
                float run = SettingsService.ReduceMotion ? 1f : Mathf.Lerp(0.25f, 1.12f, 1f - (1f - p) * (1f - p));   // still: the broken ground shows at its reach and fades
                _band.transform.localScale = Vector3.one * (_radius * run);
                _band.color = WithAlpha(Color.Lerp(_color, Color.white, _rippleTint), 0.95f * (1f - p * p));
                if (p >= 1f) Destroy(gameObject);
                return;
            }

            if (_landT < 0f)
            {
                _t += dt;
                Apply(Mathf.Clamp01(_t / _seconds));
                // A mark whose blow never came (the boss died with a volley in the air) fades out, no crack.
                if (_t > _seconds + 0.5f)
                {
                    _fade += dt;
                    float k = 1f - _fade / 0.4f;
                    foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
                        sr.color = WithAlpha(sr.color, Mathf.Min(sr.color.a, Mathf.Max(0f, k)));
                    if (_fade >= 0.4f) Destroy(gameObject);
                }
                return;
            }

            _landT += dt;
            float hot = Mathf.Clamp01(1f - _landT / Flash);
            _cracks.transform.localScale = Vector3.one * _radius;
            _cracks.color = WithAlpha(Color.Lerp(_color, Color.white, hot), hot);
            _band.color = WithAlpha(Color.white, hot);
            _band.transform.localScale = Vector3.one * (_radius * (SettingsService.ReduceMotion ? 1f : 1f + 0.12f * (1f - hot)));
            _ring.color = WithAlpha(Color.white, hot);
            _scar.color = WithAlpha(Color.white, Mathf.Clamp01((Scar - _landT) / (Scar - Flash)));
            if (_landT >= Scar) Destroy(gameObject);
        }

        private void Apply(float p)
        {
            float risen = Mathf.Clamp01(_t / Mathf.Min(0.18f, _seconds * 0.3f));   // the reach band shows at once
            bool still = SettingsService.ReduceMotion;
            float grown = still ? 1f : Mathf.Clamp01(_t / Mathf.Min(0.3f, _seconds * 0.35f));   // the guardian's ring grows in out of the ground
            _ring.transform.localScale = Vector3.one * (_radius * Mathf.Lerp(0.35f, 1f, 1f - (1f - grown) * (1f - grown)));
            _ring.color = WithAlpha(Color.white, grown);
            _cracks.transform.localScale = Vector3.one * (_radius * Mathf.Lerp(0.15f, 1f, p));
            _cracks.color = WithAlpha(Color.Lerp(_color, Danger, 0.25f + 0.5f * p), Mathf.Lerp(0.55f, 0.95f, p));
            float beat = still ? 0.5f + 0.5f * p : 0.5f + 0.5f * Mathf.Sin(_t * Mathf.Lerp(7f, 24f, p));   // still: brightens steadily instead of throbbing
            _band.transform.localScale = Vector3.one * _radius;
            _band.color = WithAlpha(Danger, risen * Mathf.Lerp(0.55f, 1f, beat * (0.4f + 0.6f * p)));
        }

        private static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
