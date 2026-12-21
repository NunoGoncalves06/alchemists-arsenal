using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.PhysicsKit;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// The seed sack of the Steep bench: a heavy bag on a rope. It comes off its hook with the
    /// hand, lags behind it, tips over the jar's neck, and swings itself still on the hook again.
    /// </summary>
    public class SeedSack : MonoBehaviour
    {
        private const float Scale = 1.1f;
        /// <summary>From the rope's top to the middle of the bag, and the bag's own half height.</summary>
        private const float Rope = 18.75f / MaltArt.PPU * Scale, HalfBag = 0.62f;
        // The middle of the bag and its mouth, from each picture's own pivot.
        private static readonly Vector2 HangBelly = new Vector2(0.5f, -18.75f) * (Scale / MaltArt.PPU);
        private static readonly Vector2 PourBelly = new Vector2(-2.75f, -11.9f) * (Scale / MaltArt.PPU);
        private static readonly Vector2 PourMouth = new Vector2(10.25f, -11.1f) * (Scale / MaltArt.PPU);
        /// <summary>How far the bag turns from hanging to pouring, in degrees.</summary>
        private const float TipTurn = -137f;

        private SpriteRenderer _art;
        private Vector2 _home, _at, _speed;
        private Swing _swing;
        private float _tip, _tipSpeed, _stretch, _stretchSpeed, _floor, _shake;

        /// <summary>The mouth is over <see cref="Tick"/>'s spout and turned down: only now does grain run.</summary>
        public bool Pours { get; private set; }

        public static SeedSack Create(Transform parent, Vector2 hookLocal, float benchLocalY)
        {
            var go = new GameObject("Sack");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = hookLocal;
            var s = go.AddComponent<SeedSack>();
            s._art = MaltShared.AddArt(go.transform, MaltArt.Sack(), 10, Scale);
            s._home = s._at = go.transform.position;
            s._floor = parent.position.y + benchLocalY + HalfBag + Rope;
            s.Place();
            return s;
        }

        /// <summary>
        /// Moves the bag for one frame. <paramref name="hand"/> is where the rope's top is being pulled to
        /// (null: nobody is dragging it), <paramref name="pour"/> whether it should tip over <paramref name="spout"/>.
        /// </summary>
        public void Tick(float dt, Vector2? hand, bool pour, Vector2 spout)
        {
            if (dt <= 0f) return;
            Vector2 overJar = spout + new Vector2(0f, 0.12f) - PourMouth + new Vector2(0f, Rope);
            Vector2 to = pour ? overJar : hand ?? _home;
            if (!pour) to.y = Mathf.Max(to.y, _floor);          // it rests on the bench, it does not sink into it

            // A weight on a spring: quick in the hand, slower to drift home.
            float w = pour || hand != null ? 11f : 7.5f, z = hand != null && !pour ? 0.95f : 0.82f;
            Vector2 accel = (to - _at) * (w * w) - _speed * (2f * z * w);
            accel = Vector2.ClampMagnitude(accel, 95f);
            _speed += accel * dt;
            _at += _speed * dt;

            _swing.Tick(dt, 0.95f, pour ? 5f : 1.9f, accel.x * 0.55f);

            bool near = pour && Vector2.Distance(_at, overJar) < 1.2f;
            _tipSpeed += (((near ? 1f : 0f) - _tip) * 110f - _tipSpeed * 17f) * dt;
            _tip = Mathf.Clamp01(_tip + _tipSpeed * dt);

            // The bag sags as it is lifted and bunches as it drops.
            _stretchSpeed += (accel.y * 0.12f - _stretch * 260f - _stretchSpeed * 15f) * dt;
            _stretch = Mathf.Clamp(_stretch + _stretchSpeed * dt, -0.07f, 0.07f);

            Pours = pour && _tip > 0.92f && Vector2.Distance(_at, overJar) < 0.15f;
            _shake = Pours ? _shake + dt : 0f;
            Place();
        }

        private void Place()
        {
            float lean = _swing.Angle * Mathf.Rad2Deg;
            Vector2 belly = _at + (Vector2)(Quaternion.Euler(0f, 0f, lean) * new Vector3(0f, -Rope, 0f));
            // Two pictures of one bag: hanging for the first half of the turn, mouth down for the second.
            bool down = _tip > 0.5f;
            float turn = lean + TipTurn * (down ? _tip - 1f : _tip) + (_shake > 0f ? Mathf.Sin(_shake * 19f) * 1.6f : 0f);
            MaltShared.SetArt(_art, down ? MaltArt.SackPouring() : MaltArt.Sack());
            Quaternion q = Quaternion.Euler(0f, 0f, turn);
            transform.SetPositionAndRotation(belly, q);
            Vector3 stretch = new Vector3(1f - _stretch * 0.6f, 1f + _stretch, 1f);
            _art.transform.localScale = stretch * Scale;
            _art.transform.localPosition = -Vector2.Scale(down ? PourBelly : HangBelly, stretch);
        }
    }
}
