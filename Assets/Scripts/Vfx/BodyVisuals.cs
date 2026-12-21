using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.PhysicsKit;

namespace AlchemistsArsenal.Vfx
{
    /// <summary>
    /// Makes a combatant read as alive. Every sprite in the arena used to be a
    /// frozen image sliding around: no walk, no facing, no reaction to a hit, and a
    /// body that simply vanished 1.2 s after dying. This adds:
    /// <list type="bullet">
    /// <item>a walk (a run above a walking pace) stepped by the ground it covers, so the
    /// feet keep up with the body, facing the way it moves;</item>
    /// <item>for a fighter, a throw: it turns to its target, winds up as the flask comes
    /// ready, and lets go on the frame the flask leaves; knocked back, it keeps facing the blow;</item>
    /// <item>a squash and a white flash when hit (a baked silhouette, because a tint
    /// can only darken a sprite);</item>
    /// <item>Y-sorting, so whoever stands lower on screen draws in front;</item>
    /// <item>on death, a real physics tumble: the corpse moves to the Debris layer
    /// (it still bounces off the arena walls but no longer blocks anyone), is
    /// shoved away from the blow and spun, then fades.</item>
    /// </list>
    /// All of it moves only the visual "Art" child, except the death tumble, which is
    /// forces on the body's own Rigidbody2D once it is out of the fight.
    /// </summary>
    [DisallowMultipleComponent]
    public class BodyVisuals : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private CombatantBody _body;
        private Transform _art;
        private SpriteRenderer _sprite, _flash;
        private Vector3 _artPos, _artScale;
        private float _phase, _squash, _flashT, _deadT = -1f, _kneel;
        private bool _faceLeft;
        private Vector2 _lastHitFrom;
        private Sprite[] _walk;
        private float _walkT;
        private SpriteRenderer _shield;   // a bulwark's shield, held out in front and turned with the body
        private static Sprite _shieldArt;

        // A fighter's drawn sets (null for monsters, which have only the one walk).
        private Sprite[] _idle, _stroll, _run, _throw, _hit;
        private UtilityAI_CombatController _ai;
        private AdventurerMovementController _legs;
        private float _throwT = -1f, _hitT, _idleT, _armT;
        private const float StrollStride = 1.3f, RunStride = 4f;   // world units one full cycle of each carries a body
        private const float RunAbove = 1.6f;
        private const float WindUp = 0.24f;
        /// <summary>When each throw frame ends, from the moment the flask leaves; the first two are the wind-up.</summary>
        private static readonly float[] ThrowEnds = { 0f, 0f, 0.04f, 0.11f, 0.2f, 0.42f };

        /// <summary>Which way the body is drawn facing, and its frame, for the tests.</summary>
        public bool FacingLeft => _faceLeft;
        public Sprite Shown => _sprite != null ? _sprite.sprite : null;
        public bool Throwing => _throwT >= 0f || _armT > 0f;
        public bool Flinching => _hitT > 0f;

        private readonly List<(SpriteRenderer sr, int baseOrder)> _sorted = new List<(SpriteRenderer, int)>();

        /// <summary>Wire it up while the body is still inactive (before Awake).</summary>
        public static BodyVisuals Attach(GameObject root, Transform art)
        {
            var v = root.AddComponent<BodyVisuals>();
            v._art = art;
            return v;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _body = GetComponent<CombatantBody>();
            if (_art == null) _art = transform;
            _sprite = _art.GetComponent<SpriteRenderer>();
            _artPos = _art.localPosition;
            _artScale = _art.localScale;

            _walk = _sprite != null ? Look.Walk(_sprite.sprite) : null;
            _ai = GetComponent<UtilityAI_CombatController>();
            _legs = GetComponent<AdventurerMovementController>();
            if (_sprite != null && _legs != null)
            {
                _run = Look.Frames(_sprite.sprite, "r");
                _stroll = Look.Frames(_sprite.sprite, "w");
                _throw = Look.Frames(_sprite.sprite, "t");
                _hit = Look.Frames(_sprite.sprite, "h");
                _idle = Look.Frames(_sprite.sprite, "i");
            }
            if (_sprite != null)
            {
                Sprite white = PixelSprites.Silhouette(_sprite.sprite);
                if (white != null)
                {
                    var f = new GameObject("Flash");
                    f.transform.SetParent(_art, false);
                    _flash = f.AddComponent<SpriteRenderer>();
                    _flash.sprite = white;
                    Material m = SpriteMaterials.For(white);
                    if (m != null) _flash.sharedMaterial = m;
                    _flash.color = new Color(1f, 1f, 1f, 0f);
                }
            }

            if (_legs != null && _legs.HasArchetype && _legs.Archetype.Id == "bulwark" && _sprite != null)
            {
                if (_shieldArt == null && NewArt.Texture("shield_bulwark") is Texture2D tex)
                    _shieldArt = NewArt.Make(tex, 384f, new Vector2(0.5f, 0.483f));   // fighter art scale; the pivot is the grip
                if (_shieldArt != null)
                {
                    // A child of the art: it hops, squashes, flips and shrinks with the body by itself.
                    var sh = new GameObject("Shield");
                    sh.transform.SetParent(_art, false);
                    Vector3 k = _art.lossyScale;
                    float kx = Mathf.Max(1e-4f, Mathf.Abs(k.x)), ky = Mathf.Max(1e-4f, Mathf.Abs(k.y));
                    sh.transform.localPosition = new Vector3(0.3f / kx, 0.05f / ky, 0f);
                    sh.transform.localScale = new Vector3(1f / kx, 1f / ky, 1f);
                    _shield = sh.AddComponent<SpriteRenderer>();
                    _shield.sprite = _shieldArt;
                    _shield.sortingOrder = _sprite.sortingOrder + 2;
                }
            }

            // Everything drawn for this body at spawn time (sprite, flash, marker);
            // health bars come later and sort on their own band, above the field.
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                int baseOrder = sr == _flash && _sprite != null ? _sprite.sortingOrder + 1 : sr.sortingOrder;
                _sorted.Add((sr, baseOrder));
            }
            _faceLeft = _body != null && _body.Team == Team.Monster; // monsters walk in from the right
        }

        private void OnEnable()
        {
            if (_body == null) return;
            _body.OnDamaged += OnHit;
            _body.OnDied += OnDied;
            if (_ai != null) _ai.OnBombThrowRequested += OnThrow;
        }

        private void OnDisable()
        {
            if (_ai != null) _ai.OnBombThrowRequested -= OnThrow;
            if (_body == null) return;
            _body.OnDamaged -= OnHit;
            _body.OnDied -= OnDied;
        }

        private void OnHit(DamageInfo info)
        {
            if (info.Amount <= 0) return;
            _squash = 1f;
            _flashT = 1f;
            _hitT = 0.22f;
            _lastHitFrom = info.SourcePoint;
        }

        private void OnDied(CombatantBody body)
        {
            _deadT = 0f;
            if (_rb == null) return;

            // Out of the fight: onto the Debris layer (walls yes, people no), free to
            // spin, and shoved away from whatever landed the blow.
            GameLayers.Assign(gameObject, GameLayers.Debris);
            _rb.freezeRotation = false;
            _rb.linearDamping = 2.2f;
            _rb.angularDamping = 1.6f;
            Vector2 away = _rb.position - _lastHitFrom;
            if (away.sqrMagnitude < 0.0001f) away = _faceLeft ? Vector2.right : Vector2.left;
            away.Normalize();
            _rb.AddForce(away * (3.2f * _rb.mass), ForceMode2D.Impulse);
            _rb.AddTorque((away.x >= 0f ? -1f : 1f) * 0.35f * _rb.mass, ForceMode2D.Impulse);

            if (VfxWorld.Active != null)
                VfxWorld.Active.Puff(_rb.position, new Color(0.25f, 0.21f, 0.28f, 0.45f), 5, 0.35f, 0.4f);
        }

        /// <summary>The next drawn frame while the body moves; monsters never quite stand still.</summary>
        private void Step(float speed, float dt)
        {
            bool moving = speed > 0.25f || (_body != null && _body.Team == Team.Monster && !SettingsService.ReduceMotion);
            _walkT = moving ? _walkT + dt * (_walk.Length > 4 ? Mathf.Max(0.6f, speed) / StrollStride * _walk.Length : 7f) : 0f;
            Show(_walk[(int)_walkT % _walk.Length]);
        }

        /// <summary>A fighter's frame: throwing, then flinching, then running or walking, then standing.</summary>
        private Sprite Pose(float speed, float dt)
        {
            if (_throw != null && _throwT >= 0f)
            {
                for (int i = 2; i < _throw.Length; i++) if (_throwT < ThrowEnds[i]) return _throw[i];
                _throwT = -1f;
            }
            if (_hit != null && _hitT > 0f) return _hit[0];
            if (_throw != null && WindingUp(out float left))
            {
                _armT += dt;
                if (_armT < 0.8f)
                {
                    FaceNearest();
                    return _throw[left > WindUp * 0.5f ? 0 : 1];
                }
            }
            else _armT = 0f;
            if (speed > 0.25f && _run != null && _stroll != null)
            {
                bool run = speed > RunAbove;
                Sprite[] set = run ? _run : _stroll;
                _walkT += dt * speed / (run ? RunStride : StrollStride);   // in cycles, so the change of pace keeps its step
                return set[(int)(_walkT * set.Length) % set.Length];
            }
            _idleT += dt * 1.6f;
            return _idle != null ? _idle[SettingsService.ReduceMotion ? 0 : (int)_idleT % _idle.Length] : null;
        }

        private void FaceNearest()
        {
            float best = float.MaxValue, dx = 0f;
            foreach (ICombatant m in MonsterRegistry.ActiveMonsters)
            {
                if (m == null || !m.IsAlive) continue;
                Vector2 to = m.Position - (Vector2)transform.position;
                if (to.sqrMagnitude < best) { best = to.sqrMagnitude; dx = to.x; }
            }
            if (Mathf.Abs(dx) > 0.2f) _faceLeft = dx < 0f;
        }

        /// <summary>In place, a target in reach, and the next flask nearly ready (or in the hand, waiting for its moment).</summary>
        private bool WindingUp(out float left)
        {
            left = _ai != null ? _ai.CooldownRemaining : 0f;
            // Kneeling with the flask drawn back (a marksman's aim): the first wind-up frame.
            if (_legs != null && _legs.Kneeling) { left = WindUp; return true; }
            return _ai != null && left < WindUp && _ai.FlasksLeft > 0 && MonsterRegistry.ActiveMonsters.Count > 0
                && _legs != null && _legs.State == AdventurerMovementController.MoveState.Throw;
        }

        private void OnThrow(BombThrowRequest r)
        {
            if (_throw == null) return;
            _throwT = 0f;
            float dx = r.TargetPosition.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f) _faceLeft = dx < 0f;
        }

        private void Show(Sprite now)
        {
            if (now == null || _sprite.sprite == now) return;
            _sprite.sprite = now;
            _sprite.sharedMaterial = SpriteMaterials.For(now);
            if (_flash == null || PixelSprites.Silhouette(now) is not Sprite white) return;
            _flash.sprite = white;
            _flash.sharedMaterial = SpriteMaterials.For(white);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector2 v = _rb != null ? _rb.linearVelocity : Vector2.zero;
            bool alive = _body == null || _body.IsAlive;

            if (_throwT >= 0f) _throwT += dt;
            _hitT = Mathf.Max(0f, _hitT - dt);
            if (_run != null && alive) Show(Pose(v.magnitude, dt));
            else if (_walk != null && alive) Step(v.magnitude, dt);

            float hop = 0f;
            if (alive)
            {
                float speed = v.magnitude;
                _phase += dt * (5f + speed * 2.2f);
                // Drawn legs rise and fall on their own; only a body without them needs the hop.
                if (_run == null) hop = Mathf.Abs(Mathf.Sin(_phase)) * Mathf.Min(1f, speed / 3.5f) * 0.09f;
                // A knock or a throw never turns a body round: only its own steps do.
                if (!Throwing && !Flinching)
                {
                    if (v.x < -0.25f) _faceLeft = true;
                    else if (v.x > 0.25f) _faceLeft = false;
                }
            }

            _squash = Mathf.Max(0f, _squash - dt * 6f);
            float sq = _squash * _squash;
            float sx = 1f + 0.22f * sq, sy = 1f - 0.18f * sq;
            // Down on one knee while aiming: the body sinks.
            _kneel = Mathf.MoveTowards(_kneel, _legs != null && _legs.Kneeling ? 1f : 0f, dt * 8f);
            sy *= 1f - 0.16f * _kneel;

            float fade = 1f, shrink = 1f;
            if (_deadT >= 0f)
            {
                _deadT += dt;
                fade = Mathf.Clamp01(1f - _deadT / 1.05f);
                shrink = Mathf.Lerp(0.7f, 1f, fade);
            }

            _art.localPosition = _artPos + new Vector3(0f, hop, 0f);
            _art.localScale = new Vector3(_artScale.x * (_faceLeft ? -1f : 1f) * sx * shrink,
                _artScale.y * sy * shrink, _artScale.z);

            if (_shield != null) _shield.color = new Color(1f, 1f, 1f, fade);   // fades out with a fallen body

            _flashT = Mathf.Max(0f, _flashT - dt * 8f);
            if (_flash != null) _flash.color = new Color(1f, 1f, 1f, 0.9f * _flashT * fade);

            // Y-sort: lower on screen draws in front. 8 orders per world unit keeps
            // each body's own layering (marker < sprite < flash) intact.
            int ySort = 100 - Mathf.RoundToInt(transform.position.y * 8f);
            for (int i = 0; i < _sorted.Count; i++)
            {
                var (sr, baseOrder) = _sorted[i];
                if (sr == null) continue;
                sr.sortingOrder = ySort + baseOrder;
                if (_deadT >= 0f && sr != _flash)
                {
                    Color c = sr.color;
                    if (c.a > fade) { c.a = fade; sr.color = c; }
                }
            }
        }
    }
}
