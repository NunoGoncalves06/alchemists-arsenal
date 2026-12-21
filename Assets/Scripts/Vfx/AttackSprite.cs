using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.Vfx
{
    /// <summary>
    /// A guardian's blow as it looks from the fight's high angle: a strike bursting up out of the ground
    /// and settling back into it, a volley's impact flaring and fading, or an orb's wisp
    /// trail kept behind it in flight. Presentation only: it never touches the attack.
    /// </summary>
    public class AttackSprite : MonoBehaviour
    {
        private enum Kind { Strike, Burst, Trail }

        private const float StrikeRise = 0.14f, StrikeHold = 0.55f, StrikeEnd = 1.1f;
        private const float BurstPeak = 0.12f, BurstEnd = 0.5f, TrailGrow = 0.2f, TrailFade = 0.2f;

        private Kind _kind;
        private SpriteRenderer _sr;
        private Rigidbody2D _rb;
        private float _t, _scale, _goneT = -1f, _goneX = 1f;

        /// <summary>A strike: up out of the ground at <paramref name="at"/>, held, then sunk back.</summary>
        public static AttackSprite Strike(Transform parent, Vector2 at, Sprite sprite, float scale) =>
            Spawn(parent, at, sprite, scale, Kind.Strike, GroundOrder(at));

        /// <summary>A volley's impact at <paramref name="at"/>: a quick flare that fades.</summary>
        public static AttackSprite Burst(Transform parent, Vector2 at, Sprite sprite, float scale) =>
            Spawn(parent, at, sprite, scale, Kind.Burst, GroundOrder(at));

        /// <summary>A trail that follows <paramref name="body"/> and points away from its flight; fades once the body is gone.</summary>
        public static AttackSprite Trail(Transform parent, Rigidbody2D body, Sprite sprite, int order)
        {
            if (body == null) return null;
            AttackSprite a = Spawn(parent, body.position, sprite, 1f, Kind.Trail, order);
            if (a != null) { a._rb = body; a.LateUpdate(); }
            return a;
        }

        /// <summary>In front of whoever stands on the same spot (the bodies' own y-sort).</summary>
        private static int GroundOrder(Vector2 at) => 100 - Mathf.RoundToInt(at.y * 8f) + 1;

        private static AttackSprite Spawn(Transform parent, Vector2 at, Sprite sprite, float scale, Kind kind, int order)
        {
            if (sprite == null) return null;
            var go = new GameObject("Attack_" + sprite.name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            Material m = SpriteMaterials.For(sprite);
            if (m != null) sr.sharedMaterial = m;
            sr.sortingOrder = order;
            var a = go.AddComponent<AttackSprite>();
            a._kind = kind;
            a._sr = sr;
            a._scale = scale;
            if (kind != Kind.Trail) a.LateUpdate();   // first frame drawn already in its starting shape
            return a;
        }

        private void LateUpdate()
        {
            _t += Time.deltaTime;
            switch (_kind)
            {
                case Kind.Strike: StrikeFrame(); break;
                case Kind.Burst: BurstFrame(); break;
                default: TrailFrame(); break;
            }
        }

        private void StrikeFrame()
        {
            float sy, sx, a = 1f;
            if (SettingsService.ReduceMotion)
            {
                // Still: there at once, then fades where it stands.
                sy = sx = 1f; a = 1f - Mathf.Clamp01((_t - StrikeHold) / (StrikeEnd - StrikeHold));
            }
            else if (_t < StrikeRise)
            {
                float p = _t / StrikeRise;
                sy = OutBack(p); sx = Mathf.Lerp(0.8f, 1f, p);
            }
            else if (_t < StrikeHold) { sy = 1f; sx = 1f; }
            else
            {
                // Settles: sinks back into the ground it came out of, dimming as it goes.
                float p = Mathf.Clamp01((_t - StrikeHold) / (StrikeEnd - StrikeHold));
                sy = 1f - p * p; sx = 1f + 0.1f * p; a = 1f - p;
            }
            transform.localScale = new Vector3(_scale * sx, _scale * Mathf.Max(0.001f, sy), 1f);
            _sr.color = new Color(1f, 1f, 1f, a);
            if (_t >= StrikeEnd) Destroy(gameObject);
        }

        private void BurstFrame()
        {
            float grow = SettingsService.ReduceMotion ? 1f : Mathf.Clamp01(_t / BurstPeak);
            float s = Mathf.Lerp(0.45f, 1f, 1f - (1f - grow) * (1f - grow)) + 0.08f * Mathf.Clamp01((_t - BurstPeak) / (BurstEnd - BurstPeak));
            transform.localScale = new Vector3(_scale * s, _scale * s, 1f);
            _sr.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((_t - BurstPeak) / (BurstEnd - BurstPeak)));
            if (_t >= BurstEnd) Destroy(gameObject);
        }

        private void TrailFrame()
        {
            if (_rb != null)
            {
                transform.position = _rb.transform.position;   // the drawn (interpolated) spot, not the physics one
                Vector2 v = _rb.linearVelocity;
                if (v.sqrMagnitude > 0.01f)
                {
                    // The art runs to +x behind an orb flying -x; mirrored for one flying +x, so it stays upright.
                    bool right = v.x > 0f;
                    _sr.flipX = right;
                    float ang = right ? Mathf.Atan2(v.y, v.x) : Mathf.Atan2(-v.y, -v.x);
                    transform.rotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                }
                // Draws out of the orb as it leaves the hand.
                transform.localScale = new Vector3(Mathf.Lerp(0.1f, 1f, Mathf.Clamp01(_t / TrailGrow)), 1f, 1f);
                return;
            }
            // The orb has burst: the wisp draws in to where it was and fades.
            if (_goneT < 0f) { _goneT = _t; _goneX = transform.localScale.x; }
            float p = Mathf.Clamp01((_t - _goneT) / TrailFade);
            transform.localScale = new Vector3(_goneX * (1f - p * 0.5f), 1f, 1f);
            _sr.color = new Color(1f, 1f, 1f, 1f - p);
            if (p >= 1f) Destroy(gameObject);
        }

        private static float OutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
