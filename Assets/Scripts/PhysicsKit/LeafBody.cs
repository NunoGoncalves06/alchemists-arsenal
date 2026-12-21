using System;
using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;

namespace AlchemistsArsenal.PhysicsKit
{
    /// <summary>
    /// A leaf (or a tied bunch of them) that behaves like one: two thin plates joined by a
    /// springy vein, so it bends over whatever it lies on, stacks and slides off its neighbours,
    /// and hangs from the fingers that hold it. Air meets each plate far harder face-on than
    /// edge-on, which is all it takes for a falling leaf to rock and glide instead of dropping.
    /// The picture is a strip of mesh bent along the two plates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LeafBody : MonoBehaviour
    {
        private const int Columns = 9;
        private const float FaceDrag = 6f, EdgeDrag = 0.6f, Rocking = -8f, AirSpin = 1.8f;   // per second, per m/s, per second
        private const float Overlap = 0.12f;   // how much of the length the two plates share at the vein

        private static readonly List<LeafBody> All = new List<LeafBody>();
        private static readonly int[] Quads = BuildQuads();

        private float _length, _halfWidth, _rest, _roll, _seed;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Transform _art;
        private Sprite _sprite;
        private bool _upright;
        private readonly Vector3[] _verts = new Vector3[Columns * 2];
        private readonly Vector2[] _uv = new Vector2[Columns * 2];
        private readonly Color[] _colors = new Color[Columns * 2];

        /// <summary>The plate with the stem: the body that is picked up and clicked on.</summary>
        public Rigidbody2D Stem { get; private set; }
        public Rigidbody2D Tip { get; private set; }

        /// <summary>The air holds it up. Off for a leaf thrown on an arc that has been worked out.</summary>
        public bool InAir { get; set; } = true;
        public Color Tint { get; set; } = Color.white;
        /// <summary>How big it is drawn (its plates keep their size).</summary>
        public float DrawScale { get; set; } = 1f;
        /// <summary>How far its middle is pulled up: a leaf curls as it dries.</summary>
        public float Curl { get; set; }
        /// <summary>Where a point of it is drawn, when that is not where it is (inside the mortar).</summary>
        public Func<Vector2, Vector2> View { get; set; }

        /// <summary>Passes through everything, for a leaf pulled out from under the others. It keeps its weight and its turn.</summary>
        public bool Loose
        {
            set { Stem.GetComponent<Collider2D>().isTrigger = Tip.GetComponent<Collider2D>().isTrigger = value; }
        }

        public Vector2 Centre => (Stem.position + Tip.position) * 0.5f;
        /// <summary>The middle of it, as drawn.</summary>
        public Vector2 DrawnAt => View != null ? View(Centre) : Centre;
        public float Mass => Stem.mass + Tip.mass;

        /// <param name="upright">The art grows upward (a tied bunch) rather than along x.</param>
        public static LeafBody Create(Transform parent, string name, Vector2 at, Sprite art, float length, float thickness,
                                      float mass, int order, bool upright = false, int seed = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at + Vector2.left * (length * 0.25f);
            var leaf = go.AddComponent<LeafBody>();
            leaf._length = length;
            leaf._upright = upright;
            leaf._seed = seed;
            leaf._rest = upright ? 0.92f : 0.5f + 0.35f * Mathf.Repeat(seed * 0.618f, 1f);   // each lies a little more or less on its side
            leaf.Stem = Plate(go, length, thickness, mass);

            var tip = new GameObject("Tip");
            tip.transform.SetParent(parent, false);   // beside the stem, not under it: both are moved by the physics
            tip.transform.position = at + Vector2.right * (length * 0.25f);
            leaf.Tip = Plate(tip, length, thickness, mass);
            var vein = tip.AddComponent<FixedJoint2D>();
            vein.connectedBody = leaf.Stem;
            vein.autoConfigureConnectedAnchor = false;
            vein.anchor = Vector2.left * (length * 0.25f);
            vein.connectedAnchor = Vector2.right * (length * 0.25f);
            vein.frequency = upright ? 7f : 4.5f;
            vein.dampingRatio = 0.35f;

            leaf.BuildArt(order);
            leaf.SetArt(art);
            return leaf;
        }

        private static Rigidbody2D Plate(GameObject go, float length, float thickness, float mass)
        {
            Rigidbody2D rb = Capsule(go, new Vector2(length * (0.5f + Overlap), thickness), 0.02f, 1.2f).attachedRigidbody;
            rb.mass = mass * 0.5f;
            return rb;
        }

        /// <summary>
        /// The body every loose bit of plant on the benches stands on: a capsule that slides, rolls and
        /// stacks, swept so it cannot pass through a wall, and drawn where the physics puts it between steps.
        /// A leaf is two of these joined so it bends; a seed is one, so it stays rigid.
        /// </summary>
        public static CapsuleCollider2D Capsule(GameObject go, Vector2 size, float linearDamping, float angularDamping)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.linearDamping = linearDamping;
            rb.angularDamping = angularDamping;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = size;
            col.sharedMaterial = PhysicsMaterials.Herb;
            GameLayers.Assign(go, GameLayers.ShopProp);
            return col;
        }

        private void BuildArt(int order)
        {
            _art = new GameObject("Art").transform;
            _art.SetParent(transform, false);
            _mesh = new Mesh { name = "Leaf" };
            _mesh.MarkDynamic();
            _art.gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _art.gameObject.AddComponent<MeshRenderer>();
            _renderer.sortingOrder = order;
            for (int i = 0; i < _verts.Length; i++) _verts[i] = Vector3.zero;
            _mesh.vertices = _verts;
            _mesh.triangles = Quads;
        }

        private static int[] BuildQuads()
        {
            var t = new int[(Columns - 1) * 6];
            for (int i = 0; i < Columns - 1; i++)
            {
                int v = i * 2, k = i * 6;
                t[k] = v; t[k + 1] = v + 1; t[k + 2] = v + 2;
                t[k + 3] = v + 2; t[k + 4] = v + 1; t[k + 5] = v + 3;
            }
            return t;
        }

        public void SetArt(Sprite art)
        {
            if (art == null || art == _sprite) return;
            _sprite = art;
            _renderer.sharedMaterial = SpriteMaterials.Particle(SpriteMaterials.ParticleBlend.Alpha, art.texture);
            Vector2 size = art.bounds.size;
            _halfWidth = _length * (_upright ? size.x / size.y : size.y / size.x) * 0.5f;
            Rect r = art.textureRect;
            float w = art.texture.width, h = art.texture.height;
            for (int i = 0; i < Columns; i++)
            {
                float t = i / (Columns - 1f);
                for (int side = 0; side < 2; side++)
                {
                    float u = _upright ? 1f - side : t, v = _upright ? t : side;
                    _uv[i * 2 + side] = new Vector2((r.x + u * r.width) / w, (r.y + v * r.height) / h);
                }
            }
            _mesh.uv = _uv;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (Tip != null) Destroy(Tip.gameObject);
        }

        // ---------------------------------------------------------------- pushes

        /// <summary>Changes its speed all at once, whatever it weighs. Call from a physics step.</summary>
        public void Push(Vector2 speed, float spin = 0f)
        {
            Stem.AddForce(speed * Stem.mass, ForceMode2D.Impulse);
            Tip.AddForce(speed * Tip.mass, ForceMode2D.Impulse);
            if (spin != 0f) Tip.AddTorque(spin * Tip.inertia, ForceMode2D.Impulse);
        }

        public void SetVelocity(Vector2 v)
        {
            Stem.linearVelocity = Tip.linearVelocity = v;
            Stem.angularVelocity = Tip.angularVelocity = 0f;
        }

        public void SetDamping(float linear, float angular)
        {
            Stem.linearDamping = Tip.linearDamping = linear;
            Stem.angularDamping = Tip.angularDamping = angular;
        }

        /// <summary>Puts it down flat somewhere, at rest.</summary>
        public void Place(Vector2 at)
        {
            Stem.rotation = Tip.rotation = 0f;
            Stem.position = at + Vector2.left * (_length * 0.25f);
            Tip.position = at + Vector2.right * (_length * 0.25f);
            SetVelocity(Vector2.zero);
        }

        /// <summary>
        /// A hand drawn through the leaves: those near <paramref name="p"/> are carried along with
        /// it and lifted a little, the nearest most. Call from a physics step.
        /// </summary>
        public static void Brush(Vector2 p, Vector2 handSpeed, float reach)
        {
            if (handSpeed.sqrMagnitude < 0.25f) return;
            Vector2 push = Vector2.ClampMagnitude(handSpeed, 7f) * 0.11f;
            foreach (LeafBody leaf in All)
            {
                float near = 1f - Vector2.Distance(leaf.Centre, p) / reach;
                if (near <= 0f) continue;
                leaf.Push((push + Vector2.up * (push.magnitude * 0.45f)) * near, (leaf._seed % 2 < 1 ? 1f : -1f) * 260f * push.magnitude * near);
            }
        }

        // ------------------------------------------------------------------- air

        private void FixedUpdate()
        {
            if (!InAir) return;
            Air(Stem);
            Air(Tip);
        }

        private static void Air(Rigidbody2D plate)
        {
            if (!plate.IsAwake()) return;
            AirOn(plate.linearVelocity, plate.rotation * Mathf.Deg2Rad, plate.angularVelocity * Mathf.Deg2Rad, out Vector2 accel, out float spin);
            plate.AddForce(accel * plate.mass);
            plate.AddTorque(spin * plate.inertia);
        }

        /// <summary>What the air does to a thin plate moving at <paramref name="v"/>: hard drag on its face, little on its edge, and a turn that makes it rock.</summary>
        public static void AirOn(Vector2 v, float angle, float spinning, out Vector2 accel, out float spin)
        {
            var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var face = new Vector2(-along.y, along.x);
            float edgeOn = Vector2.Dot(v, along), faceOn = Vector2.Dot(v, face);
            accel = -FaceDrag * faceOn * face - EdgeDrag * edgeOn * along;
            spin = Rocking * faceOn * edgeOn - AirSpin * spinning;
        }

        // --------------------------------------------------------------- picture

        private void LateUpdate()
        {
            if (_sprite == null) return;
            if (Tip == null) return;
            Vector2 axisA = Stem.transform.right, axisB = Tip.transform.right, stem = Stem.transform.position, tip = Tip.transform.position;
            float quarter = _length * 0.25f;
            Vector2 a = stem - axisA * quarter, b = tip + axisB * quarter;
            Vector2 joint = (stem + axisA * quarter + tip - axisB * quarter) * 0.5f;

            // It turns over as it falls: the broad side narrows and opens again. At rest it lies at its own tilt.
            float speed = Stem.linearVelocity.magnitude;
            _roll += speed * Time.deltaTime * 3.2f;
            float open = Mathf.Lerp(_rest, 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(_roll + _seed)), InAir && !_upright ? Mathf.Clamp01(speed - 0.4f) : 0f);

            Vector2 middle = joint * 2f - (a + b) * 0.5f + new Vector2(-(b - a).y, (b - a).x) * Curl;   // the curve goes through the joint
            Vector2 origin = stem;
            _art.SetPositionAndRotation(new Vector3(origin.x, origin.y, transform.position.z - 0.0005f * _seed), Quaternion.identity);
            for (int i = 0; i < Columns; i++)
            {
                float t = i / (Columns - 1f), u = 1f - t;
                Vector2 p = u * u * a + 2f * u * t * middle + t * t * b;
                Vector2 dir = (2f * u * (middle - a) + 2f * t * (b - middle)).normalized;
                Vector2 side = new Vector2(-dir.y, dir.x) * (_halfWidth * open);
                for (int s = 0; s < 2; s++)
                {
                    Vector2 w = joint + (p + side * (s * 2 - 1) - joint) * DrawScale;
                    if (View != null) w = View(w);
                    _verts[i * 2 + s] = w - origin;
                    _colors[i * 2 + s] = Tint;
                }
            }
            _mesh.vertices = _verts;
            _mesh.colors = _colors;
            _mesh.RecalculateBounds();
        }
    }
}
