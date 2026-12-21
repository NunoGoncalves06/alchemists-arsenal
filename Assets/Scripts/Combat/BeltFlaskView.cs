using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.Combat
{
    /// <summary>
    /// The flask at a fighter's belt, shown while they have one to throw. After the
    /// last throw the hand is empty: a fighter walking off the field dry carries nothing.
    /// The ammo has already gone down when <see cref="UtilityAI_CombatController.OnBombThrowRequested"/>
    /// fires, so the count read there is what is left after this throw.
    /// <para>
    /// This object is the belt: a child of the body's drawn "Art", moved every frame to the
    /// waist of the frame being shown (the drawn frames bob, lunge and crouch on their own),
    /// so it follows the walk, the facing flip and the squash with the art. The flask hangs
    /// from it by its neck and swings on a damped spring driven by the body's speed changes
    /// and the throw. Drawing only: no body, no collider, nothing in the fight sees it.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(50)]   // after BodyVisuals has picked this frame's sprite and facing
    public sealed class BeltFlaskView : MonoBehaviour
    {
        private const float MaxSwing = 35f, MaxLean = 15f;   // degrees; a running body trails its flask a little
        private const float ThrowKick = 220f;   // deg/s, the jolt of the throwing arm

        /// <summary>Where the belt sat before it followed the frames; still used for art without drawn frames.</summary>
        private static readonly Vector2 Fallback = new Vector2(-0.07f, -0.02f);

        private UtilityAI_CombatController _ai;
        private SpriteRenderer[] _renderers;
        private SpriteRenderer _bodyArt;
        private Rigidbody2D _rb;
        private DampedSwing _swing;

        /// <summary>True while the belt flask is drawn.</summary>
        public bool Visible { get; private set; } = true;

        /// <summary>The flask's swing from hanging straight down, in degrees (world, counter-clockwise).</summary>
        public float SwingDegrees => _swing.Angle;

        public void Bind(UtilityAI_CombatController ai)
        {
            if (_ai != null) _ai.OnBombThrowRequested -= OnThrow;
            _ai = ai;
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _bodyArt = transform.parent != null ? transform.parent.GetComponent<SpriteRenderer>() : null;
            _rb = GetComponentInParent<Rigidbody2D>(true);   // bound while the body is still inactive
            if (_ai != null) _ai.OnBombThrowRequested += OnThrow;
            Show(true);   // built only for a fighter handed a flask; the ammo may load after this
        }

        private void OnThrow(BombThrowRequest r)
        {
            if (_ai != null && _ai.FlasksLeft <= 0) Show(false);
            _swing.Jolt(r.TargetPosition.x - transform.position.x, ThrowKick);
        }

        private void Show(bool on)
        {
            Visible = on;
            if (_renderers == null) return;
            foreach (var r in _renderers) if (r != null) r.enabled = on;
        }

        private void LateUpdate()
        {
            if (_bodyArt != null && _bodyArt.sprite != null)
                transform.localPosition = SpotOf(_bodyArt.sprite, Spot.Belt) ?? Fallback;

            _swing.Step(_rb != null ? _rb.linearVelocity : Vector2.zero, Time.deltaTime, MaxSwing, MaxLean);

            // Under the mirrored art a local turn shows the other way round in the world.
            bool mirrored = transform.parent != null && transform.parent.localScale.x < 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, mirrored ? -_swing.Angle : _swing.Angle);
        }

        private void OnDestroy()
        {
            if (_ai != null) _ai.OnBombThrowRequested -= OnThrow;
        }

        // ---------------------------------------------------------------- the swing

        /// <summary>
        /// A carried thing's swing, in degrees counter-clockwise in the world: a damped spring
        /// (under-damped, a swing or two then still) pushed by the carrier's speed changes.
        /// </summary>
        public struct DampedSwing
        {
            private const float Stiffness = 60f, Damping = 8f;
            private const float SwingPerSpeedChange = 60f;   // deg/s of swing per unit/s the body speeds up or slows
            private const float LeanPerSpeed = 4f;

            public float Angle, Spin;
            private Vector2 _lastV;

            /// <summary>The arm goes forward, the carried thing jerks back.</summary>
            public void Jolt(float towardsX, float kick)
            {
                if (Mathf.Abs(towardsX) > 0.05f) Spin -= Mathf.Sign(towardsX) * kick;
            }

            public void Step(Vector2 v, float dt, float maxSwing, float maxLean)
            {
                dt = Mathf.Min(dt, 0.1f);
                if (dt > 0f)
                {
                    // A pendulum's pivot speeding up to the right leaves the bob behind, to the left.
                    Spin -= (v.x - _lastV.x) * SwingPerSpeedChange;
                    _lastV = v;
                    float rest = Mathf.Clamp(-v.x * LeanPerSpeed, -maxLean, maxLean);
                    for (float left = dt; left > 0f; left -= 1f / 60f)   // fixed small steps: a slow frame never blows the spring up
                    {
                        float h = Mathf.Min(left, 1f / 60f);
                        Spin += (-Stiffness * (Angle - rest) - Damping * Spin) * h;
                        Angle += Spin * h;
                        if (Mathf.Abs(Angle) > maxSwing) { Angle = Mathf.Sign(Angle) * maxSwing; Spin = 0f; }
                    }
                }
                if (SettingsService.ReduceMotion) Angle = Spin = 0f;
            }
        }

        // ---------------------------------------------------------------- where things hang on a drawn frame

        /// <summary>A point on a drawn body that something is carried at.</summary>
        public enum Spot { Belt, FrontHand }

        private static readonly Dictionary<Sprite, Vector2[]> Spots = new Dictionary<Sprite, Vector2[]>();

        /// <summary>The spot on this frame, in the frame's own units, measured once per frame; null for art without drawn frames.</summary>
        public static Vector2? SpotOf(Sprite s, Spot spot)
        {
            if (s == null) return null;
            if (!Spots.TryGetValue(s, out Vector2[] at)) Spots[s] = at = Measure(s);
            return at != null ? at[(int)spot] : (Vector2?)null;
        }

        private static Vector2[] Measure(Sprite s)
        {
            // The sprite's own texture is no longer readable once made, so the drawing is read again.
            string name = s.texture != null ? s.texture.name : "";
            if (!name.StartsWith("art_")) return null;
            Texture2D tex = NewArt.Texture(name.Substring(4));
            if (tex == null) return null;
            Vector2? waist = null, hand = null;
            if (tex.width == (int)s.rect.width && tex.height == (int)s.rect.height)
            {
                Color32[] px = tex.GetPixels32();
                waist = Waist(px, tex.width, tex.height);
                hand = FrontHand(px, tex.width, tex.height);
            }
            Object.Destroy(tex);
            if (waist == null || hand == null) return null;
            return new[] { (waist.Value - s.pivot) / s.pixelsPerUnit, (hand.Value - s.pivot) / s.pixelsPerUnit };
        }

        /// <summary>The lowest and highest drawn rows (rows bottom-up); false if nothing is drawn.</summary>
        private static bool Height(Color32[] px, int w, int h, out int bottom, out int tall)
        {
            int top = -1;
            bottom = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 128) { if (bottom < 0) bottom = y; top = y; break; }
            tall = top - bottom;
            return bottom >= 0;
        }

        /// <summary>
        /// The belt's pixel in a drawn body facing right (rows bottom-up): half way up the
        /// figure, at the middle of what is drawn there, a little towards the back. Null if empty.
        /// </summary>
        public static Vector2? Waist(Color32[] px, int w, int h)
        {
            if (!Height(px, w, h, out int bottom, out int tall)) return null;
            int waist = bottom + tall / 2;
            var xs = new List<int>();
            for (int y = Mathf.Max(0, waist - 4); y <= Mathf.Min(h - 1, waist + 4); y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 128) xs.Add(x);
            if (xs.Count == 0) return null;
            xs.Sort();
            return new Vector2(xs[xs.Count / 2] - 0.06f * tall, waist);
        }

        /// <summary>
        /// The front hand's pixel in a drawn body facing right (rows bottom-up): the front edge
        /// of the figure 55% of the way up, a little inside it. Null if empty.
        /// </summary>
        public static Vector2? FrontHand(Color32[] px, int w, int h)
        {
            if (!Height(px, w, h, out int bottom, out int tall)) return null;
            int at = bottom + (int)(tall * 0.55f), front = -1;
            for (int y = Mathf.Max(0, at - 2); y <= Mathf.Min(h - 1, at + 2); y++)
                for (int x = w - 1; x > front; x--)
                    if (px[y * w + x].a > 128) { front = x; break; }
            return front < 0 ? (Vector2?)null : new Vector2(front - 0.04f * tall, at);
        }
    }
}
