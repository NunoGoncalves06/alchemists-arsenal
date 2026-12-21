using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Audio;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.PhysicsKit;
using AlchemistsArsenal.Systems;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>One seed (or an empty husk) as a physics body, on the Steep bench.</summary>
    public sealed class Grain
    {
        public Rigidbody2D Body;
        public Collider2D Collider;
        public SpriteRenderer Art;
        public bool Husk, Skimmed;
        /// <summary>Which plant it is: each element grows from its own seed.</summary>
        public Combat.ElementType Kind;
        /// <summary>The seed's body at art scale 1 (length, thickness); the collider is this times <see cref="MaltShared.ArtScale"/> and the full swell.</summary>
        public Vector2 Size;
        /// <summary>The sprouting stage drawn: 0 a seed, 1 with its root tip. Vats show no more than that.</summary>
        public int Stage, StageGoal;
        /// <summary>Settling in: ignores the other seeds until it reaches <see cref="SinkGoalY"/> or a free spot.</summary>
        public bool Sinking, Wet, Flying;
        /// <summary>Seen inside the vat's walls: from then on <see cref="SteepBench.KeepInVat"/> holds it there.</summary>
        public bool InVat;
        public float SinkGoalY, SinkX, SinkT, Phase, KeptDamping, FlyT;
        public Vector2 FlyV;
        public int KeptExclude;
        public readonly List<Collider2D> Ignored = new List<Collider2D>();
    }

    /// <summary>
    /// What the two malting benches share: the grain bodies, their art, and how they
    /// score. Both write the order's <see cref="ActiveOrder.maltPoints"/>, which is what
    /// <see cref="ActiveOrder.MaltQuality01"/> is worked out from when the kiln is done,
    /// so the budget (<see cref="Data.QualityBudget.MaltMax"/>) is the same as when they
    /// were one bench; only the station label on each line says which bench it was.
    /// </summary>
    public static class MaltShared
    {
        /// <summary>Half a seed's thickness; it is twice as long as it is thick.</summary>
        public const float GrainRadius = 0.1f;
        public const int OrderGrain = 11;

        public static SpriteRenderer AddArt(Transform parent, Sprite s, int order, float scale)
        {
            var go = new GameObject("Art");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = SpriteMaterials.For(s);
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>The bounds of the first sprite drawn under <paramref name="root"/>: what a spotlight on that object centres on.</summary>
        public static Bounds FirstArtBounds(Transform root)
        {
            if (root != null)
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>())
                    if (r.enabled && r.sprite != null) return r.bounds;
            return new Bounds(root != null ? root.position : Vector3.zero, Vector3.zero);
        }

        public static Vector2[] ToLocal(Transform t, List<Vector2> world)
        {
            var local = new Vector2[world.Count];
            for (int i = 0; i < world.Count; i++) local[i] = t.InverseTransformPoint(world[i]);
            return local;
        }

        /// <summary>The launch velocity that carries a body from <paramref name="from"/> to <paramref name="to"/> in <paramref name="t"/> seconds.</summary>
        public static Vector2 Launch(Vector2 from, Vector2 to, float t)
        {
            float g = -Physics2D.gravity.y;
            return new Vector2((to.x - from.x) / t, (to.y - from.y + 0.5f * g * t * t) / t);
        }

        /// <summary>Every seed's art scale (one shape and size for all plants) and how far it swells when soaked.</summary>
        public const float ArtScale = 0.6f, SwellMax = 1.3f;

        /// <summary>A seed's body at art scale 1 (length, thickness): the same for every plant.</summary>
        public static Vector2 SeedSize(Combat.ElementType kind) => new Vector2(0.45f, 0.24f);

        private static readonly Vector2 HuskSize = new Vector2(0.44f, 0.26f);

        /// <summary>Which plant the <paramref name="n"/>th seed or leaf of an order is: the recipe's steps in turn.</summary>
        public static Combat.ElementType KindOf(ActiveOrder o, int n)
        {
            var steps = o?.Mixture?.Recipe?.Steps;
            if (steps != null && steps.Length > 0) return steps[((n % steps.Length) + steps.Length) % steps.Length];
            return o != null ? o.element : Combat.ElementType.Nature;
        }

        /// <summary>The <paramref name="n"/>th leaf of an order: the plant its seed was, or <see cref="KindOf"/> when none were recorded.</summary>
        public static Combat.ElementType LeafKind(ActiveOrder o, int n) =>
            o != null && o.leafKinds != null && n >= 0 && n < o.leafKinds.Count ? o.leafKinds[n] : KindOf(o, n);

        public static Grain SpawnGrain(Transform parent, Vector2 at, bool husk, Combat.ElementType kind)
        {
            var go = new GameObject(husk ? "Husk" : "Grain");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            Vector2 size = husk ? HuskSize : SeedSize(kind);
            // The collider is sized once, for the swollen seed: it is never resized (that drops contacts and shakes the pile).
            CapsuleCollider2D col = LeafBody.Capsule(go, size * ArtScale * (husk ? 1f : SwellMax), 0.1f, 0.6f);
            Rigidbody2D rb = col.attachedRigidbody;
            rb.useAutoMass = true;
            // A sound seed is dense and sinks; an empty husk floats. The buoyancy does the sorting.
            col.density = husk ? 0.35f : 2.2f;
            var art = AddArt(go.transform, husk ? MaltArt.Grain(true, 0) : MaltArt.Seed(kind, 0), OrderGrain, ArtScale);
            if (!husk)
            {
                // The root tip is a small fixed round body on the glass only: it keeps the drawn root off the wall.
                var tip = go.AddComponent<CircleCollider2D>();
                tip.radius = 0.03f;
                tip.offset = RootTip * ArtScale;
                tip.density = 0.01f;
                tip.sharedMaterial = PhysicsMaterials.Herb;
                tip.excludeLayers = ~GameLayers.ContactsOf(GameLayers.ShopProp) | GameLayers.ShopPropMask;
            }
            return new Grain { Body = rb, Collider = col, Art = art, Husk = husk, Kind = kind, Size = size, Phase = at.x * 17f };
        }

        /// <summary>A soaking seed swells (1 to <see cref="SwellMax"/>) and darkens: by its picture only, the collider is already the swollen size.</summary>
        public static void SetSwell(Grain g, float scale)
        {
            if (g.Art == null || g.Husk) return;
            g.Art.transform.localScale = Vector3.one * (ArtScale * scale);
            g.Art.color = Color.Lerp(Color.white, new Color(0.78f, 0.72f, 0.62f), Mathf.InverseLerp(1f, SwellMax, scale));
        }

        // Where the root's tip reaches, from the seed's middle, at art scale 1.
        private static readonly Vector2 RootTip = new Vector2(-0.32f, -0.06f);

        /// <summary>The picture of a seed at <paramref name="sprout"/>: 0 plain, 1 with its root tip (a vat never grows further).</summary>
        public static void SetGrainArt(Grain g, int sprout)
        {
            if (g.Art == null || g.Husk) return;
            g.StageGoal = g.Stage = Mathf.Clamp(sprout, 0, 1);
            SetArt(g.Art, MaltArt.Seed(g.Kind, g.Stage));
        }

        // ------------------------------------------------------------- settling in

        /// <summary>
        /// A new seed sinks through the others without touching them, down to somewhere inside the pile
        /// (<paramref name="frac"/> of the way from its bottom to its top), then collides normally: it settles in among them.
        /// </summary>
        public static void Sink(Grain g, IList<Grain> all, float frac)
        {
            float top = float.MinValue, bottom = float.MaxValue, x = 0f;
            int n = 0;
            foreach (var o in all)
            {
                if (o == g || o.Husk || o.Sinking || o.Skimmed || o.Body == null || !o.Body.simulated) continue;
                top = Mathf.Max(top, o.Body.position.y); bottom = Mathf.Min(bottom, o.Body.position.y);
                x += o.Body.position.x; n++;
            }
            if (top < bottom) return;   // an empty jar: nothing to settle in among
            g.Sinking = true;
            Sinkers.Add(g.Collider);
            g.SinkT = 0f;
            g.SinkGoalY = bottom + frac * (top - bottom);
            g.SinkX = x / n;
            foreach (var o in all)
                if (o != g && !o.Husk && o.Collider != null) { Physics2D.IgnoreCollision(g.Collider, o.Collider, true); g.Ignored.Add(o.Collider); }
        }

        private static readonly ContactPoint2D[] Above = new ContactPoint2D[16];
        // The seeds sinking right now: never passed through by another sinking one.
        private static readonly HashSet<Collider2D> Sinkers = new HashSet<Collider2D>();
        private static bool Gone(Collider2D c) => c == null;   // a destroyed seed's collider

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSinkers() => Sinkers.Clear();   // domain reload off: nothing stale survives

        /// <summary>A new day starts with no sinking seeds.</summary>
        public static void ClearSinkers() => Sinkers.Clear();

        /// <summary>Each physics step of a sinking seed: a small sideways drift, and the end of it once it is deep enough and clear of the others.</summary>
        public static void SinkStep(Grain g, float dt)
        {
            if (!g.Sinking || g.Body == null) return;
            Sinkers.RemoveWhere(Gone);
            g.SinkT += dt;
            g.Body.AddForce(new Vector2(Mathf.Sin(g.SinkT * 4f + g.Phase) * 0.5f, 0f) * g.Body.mass);
            bool deep = g.Body.position.y <= g.SinkGoalY || g.SinkT > 3f;
            if (!deep) return;
            // Each pair is switched on again only once the two are apart.
            for (int i = g.Ignored.Count - 1; i >= 0; i--)
            {
                Collider2D c = g.Ignored[i];
                if (c != null && c.attachedRigidbody != null && c.attachedRigidbody.simulated)
                {
                    ColliderDistance2D d = g.Collider.Distance(c);
                    if (d.isValid && d.distance < 0.005f) continue;
                }
                if (c != null) Physics2D.IgnoreCollision(g.Collider, c, false);
                g.Ignored.RemoveAt(i);
            }
            if (g.Ignored.Count == 0) { g.Sinking = false; Sinkers.Remove(g.Collider); return; }
            if (g.SinkT <= 4f) return;
            // Still inside a settled seed after a while (a packed jar): rise slowly to a free place, never switch on inside one.
            // It passes through the settled seeds in its way, or they would pin it where it is, and slides toward the
            // middle of the pile (the open neck) when the glass's shoulder stops it. Two sinking seeds that are only
            // inside each other are pushed apart sideways.
            Vector2 away = Vector2.zero;
            bool inSettled = false, inAny = false;
            foreach (Collider2D c in g.Ignored)
            {
                if (c == null || c.attachedRigidbody == null) continue;
                ColliderDistance2D d = g.Collider.Distance(c);
                if (!d.isValid || d.distance >= 0.005f) continue;   // clear: switched on again above
                inAny = true;
                away += d.normal;
                inSettled |= !Sinkers.Contains(c);
            }
            if (!inAny) return;
            float side = away.sqrMagnitude > 1e-6f ? away.normalized.x * 0.3f : 0f;
            Vector2 v = g.Body.linearVelocity;
            if (!inSettled) { g.Body.linearVelocity = new Vector2(side, v.y); return; }
            // Straight up, slow and steady (it never leaps out); toward the middle only once the glass stops it rising.
            bool pinned = v.y < 0.1f;
            v = new Vector2(pinned ? Mathf.Clamp((g.SinkX - g.Body.position.x) * 2f, -0.3f, 0.3f) : 0f, 1f);
            g.Body.linearVelocity = v;
            int k = g.Body.GetContacts(Above);
            for (int i = 0; i < k; i++)
            {
                Collider2D other = Above[i].collider == g.Collider ? Above[i].otherCollider : Above[i].collider;
                if (other is CapsuleCollider2D && other.attachedRigidbody != null && other.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic
                    && Vector2.Dot(Above[i].point - g.Body.position, v) > 0f && !Sinkers.Contains(other) && !g.Ignored.Contains(other))
                {
                    Physics2D.IgnoreCollision(g.Collider, other, true);
                    g.Ignored.Add(other);
                }
            }
        }

        // ---------------------------------------------------------------- husks

        /// <summary>Flicks a husk up over the jar's rim and across to <paramref name="landing"/>; it passes the glass, then lands.</summary>
        public static void Flick(Grain g, Vector2 landing, float apexY)
        {
            g.Flying = true;
            g.KeptDamping = g.Body.linearDamping;
            g.Body.linearDamping = 0f;
            g.KeptExclude = g.Collider.excludeLayers;
            g.Collider.excludeLayers = ~0;
            float grav = -Physics2D.gravity.y * g.Body.gravityScale;
            Vector2 from = g.Body.position;
            float up = Mathf.Sqrt(2f * grav * Mathf.Max(0.3f, apexY - from.y));
            float t = up / grav + Mathf.Sqrt(2f * Mathf.Max(0.1f, apexY - landing.y) / grav);
            g.FlyV = g.Body.linearVelocity = new Vector2((landing.x - from.x) / t, up);
            g.FlyT = 0f;
            g.Body.angularVelocity = 540f;
        }

        /// <summary>Each physics step of a flicked husk: once it is falling beyond <paramref name="clearX"/> it touches things again.</summary>
        public static void FlightStep(Grain g, float clearX)
        {
            if (!g.Flying || g.Body == null) return;
            if (g.Body.linearVelocity.y < 0f && g.Body.position.x > clearX) { g.Collider.excludeLayers = g.KeptExclude; g.Body.linearDamping = g.KeptDamping; g.Flying = false; return; }
            // Held to the arc worked out at the flick: the jar's water would otherwise drag it short, back into the jar.
            g.Body.linearVelocity = g.FlyV + Physics2D.gravity * g.Body.gravityScale * g.FlyT;
            g.FlyT += Time.fixedDeltaTime;
        }

        /// <summary>Swaps a picture, with the material its texture needs.</summary>
        public static void SetArt(SpriteRenderer art, Sprite s)
        {
            if (art == null || art.sprite == s) return;
            art.sprite = s;
            art.sharedMaterial = SpriteMaterials.For(s);
        }

        public static void Pay(ActiveOrder o, int points, string station, string reason)
        {
            if (o == null || points <= 0) return;
            o.ApplyBonus(points, station, reason);
            o.maltPoints += points;
        }

        public static void Charge(ActiveOrder o, int points, string station, string reason)
        {
            if (o == null || points <= 0) return;
            o.ApplyDeduction(points, station, reason);
            o.maltPoints -= points;
            AudioManager.Play(Sfx.Deny);
        }

        public static bool HasUpgrade(string id) =>
            SaveSystem.Instance != null && SaveSystem.Instance.State != null && SaveSystem.Instance.State.HasUpgrade(id);
    }
}
