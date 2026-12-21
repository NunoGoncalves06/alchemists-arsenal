using System;
using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Audio;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.PhysicsKit;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// The Draught Kiln's log feeder. The firewood lies in a sloping crib, held back by a
    /// weighted pawl. Sent for, the pawl lifts and the lowest log rolls off the slope onto a
    /// slatted chain belt; the logs behind it roll down one place. The belt gathers speed under
    /// its load, a cleat keeps the log from slipping back, and it is tipped through a flap in the
    /// kiln's flank and rolls out onto the fire. The belt then runs on until its next cleat is
    /// ready under the slope, and stops.
    /// Lengths are the bench's own, x from the kiln's flank and y from the bench top.
    /// </summary>
    public sealed class LogFeeder : MonoBehaviour
    {
        private const float R = 0.2f;                                              // a log's radius
        private const float DrumL = 0.17f, DrumR = 1.63f, DrumY = 0.385f, DrumRadius = 0.155f;
        private const float DeckY = DrumY + DrumRadius + 0.018f;
        private const float Run = DrumR - DrumL, Arc = Mathf.PI * DrumRadius, Loop = 2f * (Run + Arc);
        private const int Slats = 22;
        private const float BeltTop = 1.5f, BeltPull = 2.6f;                        // its speed, and how hard it picks up and slows
        private const float LipX = 1.72f, LipY = 0.56f, GateX = 1.88f, GateY = 1.08f;
        private const float RollPull = 2.4f;                                       // a solid log on the slope, per second squared
        private const float HideX = -0.2f, Inside = 0.22f;
        private static readonly float Slope = Mathf.Atan2(0.24f, 1.83f);
        private static readonly int[] RowStart = { 0, 4, 7, 9, 10 };
        public const int Shown = 10;
        private const int OrderBack = 16, OrderWheel = 17, OrderSlat = 18, OrderLog = 19, OrderFlap = 21, OrderFront = 22, OrderGate = 23, OrderHatch = 24;
        private static readonly Color Dark = new Color(0.16f, 0.09f, 0.10f);

        private sealed class Log
        {
            public Transform T, Face;
            public SpriteRenderer Art, FaceArt;
            public Vector2 At, Speed;
            public float Roll, Wait, Age;
            public Leg Leg;
        }

        private enum Leg { Slope, Belt, Inside, Hearth }

        private readonly List<Log> _crib = new List<Log>();
        private readonly List<Log> _riding = new List<Log>();
        private readonly Transform[] _slats = new Transform[Slats];
        private Transform _wheelL, _wheelR, _gate, _flap;
        private Swing _flapSwing;
        private float _beltAt, _beltSpeed, _beltGoal, _gateAngle, _gateSpeed;
        private int _sent;
        private Vector2 _doorway, _hearth;
        private Action<Vector2> _delivered;
        private int _made;

        /// <summary>Logs sent for and not yet in the fire.</summary>
        public int Riding => _riding.Count + _sent;
        /// <summary>How fast the belt runs now (0 at rest).</summary>
        public float BeltSpeed => _beltSpeed;

        /// <param name="doorway">Where a log comes out of the dark inside the arch, and <paramref name="hearth"/> where it comes to rest: both in the world.</param>
        public static LogFeeder Create(Transform parent, Vector2 at, Vector2 doorway, Vector2 hearth, Action<Vector2> delivered)
        {
            var go = new GameObject("LogFeeder");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * 0.92f;   // so the crib's end stays on the bench
            var f = go.AddComponent<LogFeeder>();
            f._delivered = delivered;
            f._doorway = go.transform.InverseTransformPoint(doorway);
            f._hearth = go.transform.InverseTransformPoint(hearth);
            ShopArt.AddShadow(go.transform, new Vector2(1.9f, 0.02f), 4.1f, OrderBack - 1, 0.1f);

            var frame = new Vector2(10.24f / 512f, 9f / 232f);
            f.Part("Back", "feeder_back", frame, Vector2.zero, OrderBack);
            f.Part("Front", "feeder_front", frame, Vector2.zero, OrderFront);
            f.Part("Hatch", "feeder_hatch", new Vector2(0.7f, -0.3f), Vector2.zero, OrderHatch);
            f._flap = f.Part("Flap", "feeder_flap", new Vector2(0.5f, 0.907f), new Vector2(0.11f, 1.1f), OrderFlap);
            f._gate = f.Part("Gate", "feeder_gate", new Vector2(0.353f, 0.753f), new Vector2(GateX, GateY), OrderGate);
            f._wheelL = f.Part("WheelL", "feeder_wheel", Vector2.one * 0.5f, new Vector2(DrumL, DrumY), OrderWheel);
            f._wheelR = f.Part("WheelR", "feeder_wheel", Vector2.one * 0.5f, new Vector2(DrumR, DrumY), OrderWheel);
            for (int i = 0; i < Slats; i++)
                f._slats[i] = f.Part("Slat", i % (Slats / 2) == 0 ? "feeder_cleat" : "feeder_slat", new Vector2(0.5f, i % (Slats / 2) == 0 ? 0.308f : 0.5f), Vector2.zero, OrderSlat);
            f.DrawBelt();
            return f;
        }

        private Transform Part(string name, string key, Vector2 pivot, Vector2 at, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            MaltShared.AddArt(go.transform, MaltArt.Filed(key, pivot), order, 1f);
            return go.transform;
        }

        private Log NewLog(Vector2 at)
        {
            int kind = _made++ % 3;
            // Where the cut end sits in the picture of the whole log, so it can turn while the bark keeps its light.
            Vector2 end = kind == 0 ? new Vector2(50.5f, 56.8f) : kind == 1 ? new Vector2(51.4f, 56.1f) : new Vector2(53.4f, 56.5f);
            var go = new GameObject("Log");
            go.transform.SetParent(transform, false);
            var log = new Log { T = go.transform, At = at, Roll = kind * 40f };
            log.Art = MaltShared.AddArt(go.transform, MaltArt.Filed("feeder_log" + kind, new Vector2(end.x / 120f, 1f - end.y / 96f)), OrderLog, 1f);
            var face = new GameObject("Face");
            face.transform.SetParent(go.transform, false);
            log.Face = face.transform;
            log.FaceArt = MaltShared.AddArt(face.transform, MaltArt.Filed("feeder_face" + kind, new Vector2(0.5f, 0.5f)), OrderLog, 1f);
            return log;
        }

        // ------------------------------------------------------------ the crib

        private static float FloorAt(float x) => LipY + (x - LipX) * Mathf.Tan(Slope);

        /// <summary>Where the <paramref name="slot"/>th log of the pile lies: rows of four, three, two and one, each in the hollows of the last.</summary>
        public static Vector2 SlotAt(int slot)
        {
            int row = RowOf(slot), i = slot - RowStart[row];
            var along = new Vector2(Mathf.Cos(Slope), Mathf.Sin(Slope));
            var up = new Vector2(-along.y, along.x);
            var first = new Vector2(GateX + 0.04f + R, 0f);
            first.y = FloorAt(first.x) + R / Mathf.Cos(Slope);
            return first + along * ((i + row * 0.5f) * 2f * R) + up * (row * 2f * R * 0.866f);
        }

        private static int RowOf(int slot) { int r = 0; while (slot >= RowStart[r + 1]) r++; return r; }

        /// <summary>Shows as many logs as there are (up to a full crib); new ones are dropped in from above.</summary>
        public void Stock(int wood)
        {
            int want = Mathf.Min(wood + _sent, Shown);   // a log sent for lies there until the pawl lifts
            while (_crib.Count > want) { Destroy(_crib[_crib.Count - 1].T.gameObject); _crib.RemoveAt(_crib.Count - 1); }
            int fresh = 0;
            while (_crib.Count < want)
            {
                Log log = NewLog(SlotAt(_crib.Count) + new Vector2(0.12f, 0.75f));
                log.Wait = _settled ? 0.12f + 0.09f * fresh++ : 0f;
                if (!_settled) { log.At = SlotAt(_crib.Count); log.Age = 1f; }
                _crib.Add(log);
            }
            _settled = true;
        }
        private bool _settled;

        /// <summary>Sends one log to the fire.</summary>
        public void Send() => _sent++;

        public void Clear()
        {
            foreach (Log l in _riding) Destroy(l.T.gameObject);
            foreach (Log l in _crib) Destroy(l.T.gameObject);
            _riding.Clear(); _crib.Clear();
            _sent = 0; _settled = false;
            _beltAt = _beltGoal = _beltSpeed = 0f;
        }

        /// <summary>
        /// The lowest log goes. The bottom row rolls down one place under the rows on it, and the
        /// end of each row above rolls down into the gap left at the end of the one below.
        /// </summary>
        private Log Release()
        {
            if (_crib.Count == 0) return NewLog(SlotAt(0));
            Log gone = _crib[0];
            int n = _crib.Count;
            for (int row = 0; row < 4; row++)
            {
                int from = RowStart[row], to = Mathf.Min(n, RowStart[row + 1]) - 1;   // this row's logs
                if (from > to) break;
                if (row == 0) for (int i = from; i < to; i++) { _crib[i] = _crib[i + 1]; _crib[i].Wait = 0.05f * (i + 1); }
                int above = RowStart[row + 1], aboveLast = row < 3 ? Mathf.Min(n, RowStart[row + 2]) - 1 : -1;
                if (aboveLast < above || above >= n) { _crib.RemoveAt(to); break; }
                _crib[to] = _crib[aboveLast];
                _crib[to].Wait = 0.16f + 0.12f * row;
            }
            return gone;
        }

        // ------------------------------------------------------------- running

        public void Tick(float dt)
        {
            for (float left = Mathf.Min(dt, 0.25f); left > 0f; left -= 1f / 60f) Step(Mathf.Min(left, 1f / 60f));
            DrawBelt();
            foreach (Log l in _crib) Draw(l, OrderLog);
            foreach (Log l in _riding) Draw(l, l.Leg == Leg.Hearth ? 15 : OrderLog + 1);
        }

        private void Step(float dt)
        {
            // The pawl lifts for a log once the way is clear and the belt is nearly home.
            bool clear = _beltGoal - _beltAt < 0.25f;
            foreach (Log l in _riding) if (l.Leg == Leg.Slope) clear = false;
            if (_sent > 0 && clear)
            {
                _sent--;
                Log log = Release();
                log.Leg = Leg.Slope;
                log.Wait = 0.12f;   // the pawl has to be up first
                log.Speed = Vector2.zero;
                log.Age = 1f;
                _riding.Add(log);
                AudioManager.Play(Sfx.Tab);
            }

            bool open = false;
            foreach (Log l in _riding) if (l.Leg == Leg.Slope && l.At.x > GateX - R) open = true;
            _gateSpeed += ((open ? -78f : 0f) - _gateAngle) * 190f * dt - _gateSpeed * 11f * dt;
            _gateAngle += _gateSpeed * dt;
            if (_gateAngle > 4f) { _gateAngle = 4f; _gateSpeed *= -0.3f; }   // the stop it falls back on
            _gate.localRotation = Quaternion.Euler(0f, 0f, _gateAngle);

            // The belt: up to speed, then eased to a stop with the next cleat waiting.
            float go = Mathf.Max(0f, _beltGoal - _beltAt);
            float wanted = go < 0.002f ? 0f : Mathf.Min(BeltTop, Mathf.Sqrt(2f * BeltPull * go) + 0.02f);
            _beltSpeed = Mathf.MoveTowards(_beltSpeed, wanted, BeltPull * (wanted > _beltSpeed ? 1f : 1.6f) * dt);
            _beltAt = Mathf.Min(_beltGoal, _beltAt + _beltSpeed * dt);
            if (go < 0.002f) { _beltAt = _beltGoal = Mathf.Repeat(_beltGoal, Loop); _beltSpeed = 0f; }

            // The logs still in the crib: each rolls to its place and settles there.
            for (int i = 0; i < _crib.Count; i++)
            {
                Log l = _crib[i];
                if ((l.Wait -= dt) > 0f) continue;
                l.Age += dt;
                Vector2 before = l.At, off = SlotAt(i) - l.At;
                l.Speed += (Vector2.ClampMagnitude(off * 90f, 14f) - l.Speed * 12f) * dt;
                l.At += l.Speed * dt;
                l.Roll -= (l.At.x - before.x) / R * Mathf.Rad2Deg;
            }

            for (int i = _riding.Count - 1; i >= 0; i--) if (Ride(_riding[i], dt)) _riding.RemoveAt(i);

            // The flap hangs in the hatch's mouth; a log going in pushes it, and it slaps back.
            float push = 0f;
            foreach (Log l in _riding)
                if (l.Leg == Leg.Belt && l.At.x - R < 0.11f) push = Mathf.Max(push, Mathf.Clamp01((0.11f - (l.At.x - R)) / 0.42f));
            if (push > 0f) { _flapSwing.Angle = -push; _flapSwing.Speed = 0f; }
            else _flapSwing.Tick(dt, 0.35f, 3.2f, 0f);
            _flap.localRotation = Quaternion.Euler(0f, 0f, _flapSwing.Angle * Mathf.Rad2Deg);
        }

        /// <summary>Moves one log along; true when it is in the fire.</summary>
        private bool Ride(Log l, float dt)
        {
            if ((l.Wait -= dt) > 0f) return false;
            float before = l.At.x;
            switch (l.Leg)
            {
                case Leg.Slope:
                    l.Speed.x -= RollPull * dt;
                    l.At.x += l.Speed.x * dt;
                    l.At.y = FloorAt(l.At.x) + R / Mathf.Cos(Slope);
                    if (l.At.x < DrumR - 0.04f)
                    {
                        l.Leg = Leg.Belt;
                        l.Speed.y = -0.35f;
                        _beltGoal += Loop * 0.5f;   // round to the next cleat
                        AudioManager.Play(Sfx.Tab);
                    }
                    l.Roll -= (l.At.x - before) / R * Mathf.Rad2Deg;
                    break;

                case Leg.Belt:
                    // The slats drag it up to their own speed; until they match, it rolls on them.
                    l.Speed.x = Mathf.Lerp(l.Speed.x, -_beltSpeed, 1f - Mathf.Exp(-5f * dt));
                    if (l.At.x < DrumL + 0.1f) l.Speed.x = Mathf.Min(l.Speed.x, -0.9f);   // over the end drum, and in
                    l.At.x += l.Speed.x * dt;
                    float rest = DeckY + R - Dip(0f) - Mathf.Max(0f, DrumL - l.At.x) * 0.5f;
                    l.Speed.y += ((rest - l.At.y) * 320f - l.Speed.y * 15f) * dt;
                    l.At.y += l.Speed.y * dt;
                    l.Roll += (-l.Speed.x - _beltSpeed) / R * Mathf.Rad2Deg * dt;
                    if (l.At.x <= HideX) { l.Leg = Leg.Inside; l.Age = 0f; }
                    break;

                case Leg.Inside:
                    if ((l.Age += dt) < Inside) break;
                    l.Leg = Leg.Hearth;
                    l.At = _doorway;
                    l.Speed = Vector2.left * 2.2f;
                    l.Age = 0f;
                    break;

                case Leg.Hearth:
                    l.Age += dt;
                    l.At.x += l.Speed.x * dt;
                    l.Speed.x *= Mathf.Exp(-2.5f * dt);
                    l.At.y = _hearth.y + R;
                    l.Roll -= (l.At.x - before) / R * Mathf.Rad2Deg;
                    if (l.At.x > _hearth.x && l.Age < 0.6f) break;
                    _delivered?.Invoke(l.T.position);
                    Destroy(l.T.gameObject);
                    return true;
            }
            return false;
        }

        // -------------------------------------------------------------- drawing

        private void Draw(Log l, int order)
        {
            bool hidden = l.Leg == Leg.Inside;
            l.Art.enabled = l.FaceArt.enabled = !hidden;
            if (hidden) return;
            l.T.localPosition = new Vector3(l.At.x, l.At.y, -0.002f * l.At.x - 0.004f * l.At.y);
            l.Face.localRotation = Quaternion.Euler(0f, 0f, l.Roll);
            l.Face.localPosition = new Vector3(0f, 0f, -0.001f);
            l.Art.sortingOrder = l.FaceArt.sortingOrder = order;
            Color c = l.Leg == Leg.Hearth ? Color.Lerp(Dark, Color.white, l.Age / 0.35f) : Color.white;
            c.a = Mathf.Clamp01(l.Age / 0.12f);
            l.Art.color = l.FaceArt.color = c;
        }

        /// <summary>How far the belt sags <paramref name="dx"/> from a log lying on it.</summary>
        private static float Dip(float dx) => 0.03f * Mathf.Exp(-dx * dx / 0.06f);

        /// <summary>The slats round the two drums: along the top toward the fire, down, back underneath, and up.</summary>
        private void DrawBelt()
        {
            for (int i = 0; i < Slats; i++)
            {
                float s = Mathf.Repeat(_beltAt + Loop * i / Slats - Arc * 0.5f, Loop);   // 0: where the top run begins, at the right drum
                Vector2 at; float up;
                if (s < Run)
                {
                    at = new Vector2(DrumR - s, DrumY + DrumRadius); up = 0f;
                    foreach (Log l in _riding) if (l.Leg == Leg.Belt && l.At.x > DrumL) at.y -= Dip(at.x - l.At.x);
                }
                else if (s < Run + Arc) { float a = (s - Run) / DrumRadius; at = new Vector2(DrumL - Mathf.Sin(a) * DrumRadius, DrumY + Mathf.Cos(a) * DrumRadius); up = a * Mathf.Rad2Deg; }
                else if (s < 2f * Run + Arc)
                {
                    float x = s - Run - Arc;
                    at = new Vector2(DrumL + x, DrumY - DrumRadius - 0.035f * Mathf.Sin(Mathf.PI * x / Run)); up = 180f;   // the slack side hangs
                }
                else { float a = Mathf.PI + (s - 2f * Run - Arc) / DrumRadius; at = new Vector2(DrumR - Mathf.Sin(a) * DrumRadius, DrumY + Mathf.Cos(a) * DrumRadius); up = a * Mathf.Rad2Deg; }
                _slats[i].localPosition = at;
                _slats[i].localRotation = Quaternion.Euler(0f, 0f, up);
            }
            float turn = _beltAt / DrumRadius * Mathf.Rad2Deg;
            _wheelL.localRotation = Quaternion.Euler(0f, 0f, turn);
            _wheelR.localRotation = Quaternion.Euler(0f, 0f, turn + 12f);
        }
    }
}
