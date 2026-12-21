using System;
using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Audio;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Data;
using AlchemistsArsenal.PhysicsKit;
using AlchemistsArsenal.Systems;
using AlchemistsArsenal.Vfx;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// Bottling as a physical bench, in the same three moves as before.
    /// <list type="number">
    /// <item><b>Pour.</b> The big screw press stands on its wall shelf. Drag its T-bar side
    /// to side and the screw turns down on the pulp. The faster it turns, the faster the
    /// brew runs out of the short spout and drips off its tip as real droplets
    /// (<see cref="PourStream2D"/>) into the flask on the ledge beside it, built from edge
    /// colliders; the pressed-out dregs go down the chute into the dregs pan. Too fast and
    /// the pulp tears and lets dregs through the spout too.
    /// How full the flask is, is how many droplets are in it; the glass draws the
    /// brew they make as a level that rises with them, and hides each droplet once
    /// it is under the surface. Poured to the brim, what still comes runs over the
    /// lip and down the outside of the glass onto the bench.</item>
    /// <item><b>Seal.</b> The cork waits in a dish on the bench. Carry it over the
    /// neck and let go: dropped true it is driven home along a <see cref="SliderJoint2D"/>;
    /// dropped off-centre it glances off the lip and waits over the neck for another try.</item>
    /// <item><b>Label.</b> Paper tags hang on a rail; drag the right one onto the glass.</item>
    /// </list>
    /// Every move is made on the bench itself, not with a button. The public calls
    /// (<see cref="PourHeld"/>, <see cref="Seal"/>, <see cref="ApplyLabel"/>) remain
    /// for the playtest driver.
    /// Points are the button version's (<see cref="QualityBudget"/>).
    /// </summary>
    public class BottlingBench : MonoBehaviour
    {
        public static BottlingBench Instance { get; private set; }

        public enum Step { Pour, Seal, Label, Done }

        public const float BenchTopY = -1.9f;
        /// <summary>The line to pour to: wider with the self-turning screw, which presses at an even pace.</summary>
        public static float TargetLow => SelfTurning ? 0.74f : 0.78f;
        public static float TargetHigh => SelfTurning ? 0.98f : 0.96f;

        /// <summary>The self-turning screw (an upgrade): the press turns itself at an even pace and stops at the line.</summary>
        public static bool SelfTurning =>
            SaveSystem.Instance != null && SaveSystem.Instance.State != null
            && SaveSystem.Instance.State.HasUpgrade(UpgradeCatalog.TurningScrew);
        /// <summary>The flask stands on the press's ledge, its lip just under the spout's tip.</summary>
        private const float FlaskScale = 0.34f;
        /// <summary>The bench's sizes were set for a flask at 1.5: everything cut to the flask follows it.</summary>
        private const float K = FlaskScale / 1.5f;
        /// <summary>A droplet's collider (world radius): small, so the stream falls cleanly through the neck.</summary>
        private const float DropletRadius = 0.012f;
        /// <summary>How big a droplet is drawn (world units across).</summary>
        private const float DropletDraw = 0.2f * K;
        /// <summary>
        /// The brew one droplet stands for, as the radius of a drop packed in a pile
        /// (circle packing ~0.82 in 2D). This, not the collider, sets how many
        /// droplets fill the flask to the line.
        /// </summary>
        private const float DropletVolumeRadius = 0.09f * K;

        private const int OrderDroplets = 12, OrderGlass = 16, OrderCork = OrderGlass + BottleView.CorkAbove;

        /// <summary>Cork rest height above the mouth while it waits.</summary>
        private const float CorkRestAbove = 0.3f;
        /// <summary>The cork's centre when seated, in flask art rows: half of it is down in the neck, behind the lip.</summary>
        private const float CorkSeatRow = 3.2f;

        private PourStream2D _stream;
        private Transform _flask;
        private Rigidbody2D _cork;
        private SliderJoint2D _slider;
        private SpriteRenderer _corkArt, _flaskLabel;
        private BottleView _bottle;
        private Camera _cam;

        // Hands on the bench: the press's bar turned, the cork carried, a tag carried.
        private Vector2 _corkCarryTo;
        private BenchGauge _fillGauge;

        /// <summary>The glass, neck to foot, in world space (the tutorial keeps it lit during the pour).</summary>
        public Rect FlaskWorldRect
        {
            get
            {
                if (_flask == null) return new Rect((Vector2)transform.position, Vector2.one);
                Vector2 a = FlaskLocalToWorld(0f, ShopArt.FlaskH), b = FlaskLocalToWorld(ShopArt.FlaskW, 0f);
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }
        }
        private bool _corkCarried, _corkFree;
        private int _tagCarried = -1;
        public bool CorkCarried => _corkCarried;
        public bool LabelCarried => _tagCarried >= 0;
        private Transform _tagRail;
        private readonly List<(ElementType element, Transform t, Vector2 home)> _tags =
            new List<(ElementType, Transform, Vector2)>();

        /// <summary>Where the cork waits for a hand, on the bench right of the press.</summary>
        public Vector2 CorkDishWorld => _corkDishArt != null && _corkArt != null
            ? (Vector2)_corkDishArt.bounds.center + new Vector2(0f, _corkArt.bounds.extents.y * 0.5f)   // dead centre of the dish, sitting in it
            : (Vector2)transform.position + new Vector2(1.1f, BenchTopY + 0.28f * K);
        private SpriteRenderer _corkDishArt;

        /// <summary>A tag on the rail, by element (for the playtest's drag).</summary>
        public Vector2 TagWorld(ElementType e)
        {
            foreach (var t in _tags) if (t.element == e && t.t != null) return t.t.position;
            return transform.position;
        }

        /// <summary>The middle of the glass's bulb, where a label goes.</summary>
        public Vector2 LabelSpotWorld => _flask != null ? BulbCentre : (Vector2)transform.position;

        /// <summary>True while a label is stuck on the glass.</summary>
        public bool Labelled => _flaskLabel != null && _flaskLabel.enabled;

        /// <summary>A short line about what the bench wants next, for the station's caption.</summary>
        public string Hint
        {
            get
            {
                if (Order == null) return Working != null && Working.stage > BrewStage.Bottling ? "Sealed and labelled." : "Waiting for a brew from the cauldron.";
                return Current switch
                {
                    Step.Pour => SelfTurning ? "The screw is turning itself." : "Drag the press's T-bar side to side to turn the screw. Steady to the gold lines: too fast floods it and lets the dregs through.",
                    Step.Seal => CorkSeated ? "" : "Carry the cork to the neck and let go.",
                    Step.Label => "Drag the right label onto the flask.",
                    _ => "",
                };
            }
        }
        private float _emitDebt, _sinceLastDrop = 99f;
        private int _capacity = 98;
        private int _level = ShopArt.FlaskH;
        private int _overSide;
        private bool _pourScored;
        private Color _brewColor = Color.white;

        // Cached tests (no delegate allocated per step).
        private Func<Vector2, bool> _insideGlass, _underSurface, _onBench;
        private Func<Vector2, Vector2, bool> _comingDownNeck;
        private Func<Vector2, Vector2, (Vector2, Vector2)> _overLip;
        private float _surfaceY, _benchY;

        public bool Attended { get; set; }
        public Step Current { get; private set; } = Step.Pour;
        public int SealsLeft { get; private set; } = QualityBudget.SealAttempts;
        public float SealHalfWidth { get; private set; } = 0.09f;

        /// <summary>Held by the playtest: a steady hand's torque on the screw.</summary>
        public bool PourHeld { get; set; }

        /// <summary>0..1+ : droplets in the glass over what fills it to the line.</summary>
        public float Fill01 { get; private set; }
        public int Spilled { get; private set; }
        /// <summary>How fast the screw is turning, against the pace that runs the brew at full flow.</summary>
        public float Turn01 => _turnSpeed / FullTurn;

        /// <summary>The top row (flask art pixels) the drawn brew reaches; <see cref="ShopArt.FlaskH"/> is empty.</summary>
        public int LiquidLevelRow => _level;

        /// <summary>The middle of the press's T-bar, where a hand takes hold of it; it goes down with the screw.</summary>
        public Vector2 HandleWorld => PressWorld(BarPx.x, BarPx.y - PressTravelPx * _pressed);
        public Vector2 FlaskMouthWorld => _flask != null ? FlaskLocalToWorld(ShopArt.FlaskCX, 3f) : (Vector2)transform.position;

        /// <summary>Where the cork is now, and where it sits when it is home in the neck.</summary>
        public Vector2 CorkWorld => _cork != null ? _cork.position : Vector2.zero;
        public Vector2 CorkSeatWorld => _flask != null ? FlaskLocalToWorld(ShopArt.FlaskCX, CorkSeatRow) : Vector2.zero;
        public bool CorkSeated { get; private set; }

        public event Action Changed;

        /// <summary>
        /// The order on the bench — being bottled, or sealed and still showing until the
        /// next one waiting at Bottling is taken up (see <see cref="CraftingManager"/>).
        /// </summary>
        private ActiveOrder _working;
        public ActiveOrder Working
        {
            get
            {
                if (_working != null && CraftingManager.Instance != null && !CraftingManager.Instance.Holds(_working)) _working = null;   // replaced order
                return _working;
            }
            private set => _working = value;
        }

        /// <summary>The order the bench can still act on: <see cref="Working"/>, while it is at Bottling.</summary>
        private ActiveOrder Order => Working != null && Working.stage == BrewStage.Bottling ? Working : null;
        private float _lingerUntil;
        private Vector2 _flaskHome;
        private bool _sliding;
        private const float LingerSeconds = 2f;

        /// <summary>Take up the next brewed order: a clean flask, the press back down, the cork on its rest.</summary>
        private void BindNext()
        {
            var cm = CraftingManager.Instance;
            if (cm == null || Order != null || Time.time < _lingerUntil) return;
            ActiveOrder next = cm.Waiting(BrewStage.Bottling);
            if (next == null || next == Working) return;
            Working = next;
            ResetBench();
            DressFlask(next.FighterId);
        }

        /// <summary>The fighter's own flask and cork on the bench, closed and empty.</summary>
        private void DressFlask(string fighterId)
        {
            if (_bottle == null) return;
            _bottle.Show(fighterId);
            _bottle.Graduate(RowAtFill, TargetLow, TargetHigh);
            Sprite cork = ShopArt.Cork(FlaskStyles.Owner(fighterId));
            if (_corkArt != null && cork != null) MaltShared.SetArt(_corkArt, cork);
        }

        /// <summary>How the flask on the bench is drawn (the playtest checks it is closed when nothing pours).</summary>
        public BottleView Bottle => _bottle;

        private void Awake()
        {
            Instance = this;
            _insideGlass = InsideGlass;
            _underSurface = InsideGlass;   // the flask is solid: what is in it is drawn by its view
            _onBench = p => p.y < _benchY && Mathf.Abs(p.x - BulbCentre.x) > BulbRadius + 0.1f;
            _comingDownNeck = (p, v) => v.y < 0f && InNeck(p) && p.y < _surfaceY + 0.1f;
            _overLip = (p, v) =>
            {
                float side = (_overSide++ & 1) == 0 ? 1f : -1f;
                float outside = ((ShopArt.NeckX1 + 1f - ShopArt.NeckX0) * 0.5f + 1.8f) / ShopArt.PPU * FlaskScale;
                Vector2 mouth = FlaskMouthWorld;
                return (new Vector2(mouth.x + side * outside, mouth.y + 0.08f * K), new Vector2(side * 0.5f, 0.2f));
            };
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ build

        public void Build(Camera cam)
        {
            _cam = cam;

            var plank = new GameObject("Plank");
            plank.transform.SetParent(transform, false);
            plank.transform.localPosition = new Vector3(0f, BenchTopY, 0f);
            PixelArt.AddSprite(plank, ShopArt.Bench("bench_wood"), 2, Look.On ? 12.4f : 11.4f);
            var top = plank.AddComponent<EdgeCollider2D>();
            top.points = new[] { new Vector2(-6f, 0f), new Vector2(6f, 0f) };
            top.sharedMaterial = PhysicsMaterials.Wood;
            GameLayers.Assign(plank, GameLayers.ShopStatic);

            BuildPress();
            BuildFlask(PressLocal(FlaskOnLedgePx.x, FlaskOnLedgePx.y));
            BuildCork();
            BuildTags();

            var streamGo = new GameObject("Stream");
            streamGo.transform.SetParent(transform, false);
            _stream = streamGo.AddComponent<PourStream2D>();
            _stream.Build(150, DropletRadius, DropletDraw, OrderDroplets);

            var dregsGo = new GameObject("Dregs");
            dregsGo.transform.SetParent(transform, false);
            _dregs = dregsGo.AddComponent<PourStream2D>();
            _dregs.Build(40, 0.02f, 0.07f, OrderDroplets);
            _dregs.SetColor(new Color(0.25f, 0.17f, 0.11f));

            // What "full to the line" is: the bulb's area over what one droplet stands for.
            float bulbR = (ShopArt.FlaskBodyR - 1f) / ShopArt.PPU * FlaskScale;
            _capacity = Mathf.RoundToInt(Mathf.PI * bulbR * bulbR
                                         / (Mathf.PI * DropletVolumeRadius * DropletVolumeRadius / 0.82f));
        }

        private Vector2 FlaskLocalToWorld(float px, float py) =>
            (Vector2)_flask.position + new Vector2((px - ShopArt.FlaskW * 0.5f) / ShopArt.PPU, (ShopArt.FlaskH - py) / ShopArt.PPU) * FlaskScale;

        /// <summary>The flask art row the drawn brew reaches at a fill of <paramref name="fill01"/>.</summary>
        private static int RowAtFill(float fill01) => ShopArt.FlaskLevelRow(fill01 * ShopArt.FlaskBulbVolumePx);

        private void BuildFlask(Vector2 local)
        {
            var go = new GameObject("Flask");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            _flask = go.transform;
            _flaskHome = local;

            ShopArt.AddShadow(go.transform, new Vector2(0.05f, 0.05f) * K, 1.9f * K, OrderPress + 10, 0.18f);
            _bottle = BottleView.Create(go.transform, FlaskScale, OrderGlass);
            // The label, once one is stuck on: a tag pressed flat on the bulb.
            _flaskLabel = AddArt(go.transform, ShopArt.LabelTag(ElementType.Fire), OrderGlass + 6, "Label", TagScale);
            _flaskLabel.enabled = false;

            // The inside of the glass, lip to lip: down the neck, round the bulb, up the neck.
            var pts = new List<Vector2>();
            Vector2 P(float px, float py) => new Vector2((px - ShopArt.FlaskW * 0.5f) / ShopArt.PPU, (ShopArt.FlaskH - py) / ShopArt.PPU) * FlaskScale;
            float nl = ShopArt.NeckX0, nr = ShopArt.NeckX1 + 1f;
            pts.Add(P(nl - 1.5f, 1f)); pts.Add(P(nl, 3f)); pts.Add(P(nl, 14f));
            float r = ShopArt.FlaskBodyR;
            float a0 = Mathf.Atan2(14f - ShopArt.FlaskBodyCY, nl - ShopArt.FlaskCX);
            float a1 = Mathf.Atan2(14f - ShopArt.FlaskBodyCY, nr - ShopArt.FlaskCX);
            if (a0 < 0f) a0 += Mathf.PI * 2f;
            for (int i = 0; i <= 28; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / 28f);
                pts.Add(P(ShopArt.FlaskCX + Mathf.Cos(a) * r, ShopArt.FlaskBodyCY + Mathf.Sin(a) * r));
            }
            pts.Add(P(nr, 14f)); pts.Add(P(nr, 3f)); pts.Add(P(nr + 1.5f, 1f));
            var edge = go.AddComponent<EdgeCollider2D>();
            edge.points = pts.ToArray();
            edge.edgeRadius = 0.04f * K;
            edge.sharedMaterial = PhysicsMaterials.Glass;
            GameLayers.Assign(go, GameLayers.ShopStatic);
        }

        // ---------------------------------------------------------------- the press

        // The big wall screw press, on its own shelf at the left of the bench. Turn its T-bar and the screw drives the
        // platen down on the pulp: the brew runs across the base board and out of the short spout at its right, dripping off its tip
        // into the flask on the ledge; the pressed-out dregs go down the chute into the dregs pan. Steady fills to the
        // line; turned too fast the pulp tears and dregs come through the spout. All its parts share one picture frame,
        // its pivot at the spout's tip; places on it are given in its texture pixels from there (x right, y up).
        private const float PressScale = 0.95f;           // 1.58 m of press and shelf, as tall as the bench view allows
        private static readonly Vector2 PressAt = new Vector2(-0.1f, BenchTopY + 1.62f);   // the shelf's feet just clear the bench
        private static readonly Vector2 FlaskOnLedgePx = new Vector2(7f, -115f);   // a little right of the tip: the drip runs off sideways
        private static readonly Vector2 BarPx = new Vector2(-289f, 536f);         // the middle of the T-bar
        private const float BarHalfPx = 180f;
        private const float PressTravelPx = 53f;          // platen and screw, down over a full flask
        private const float PulpFootPx = 31f, PulpTallPx = 124f;
        private static readonly Vector2 ChuteEndPx = new Vector2(-552f, -18f);   // where the dregs drop off the chute
        private const int OrderPress = 5;                 // the shelf; the press's other layers go up from it, all under the flask
        /// <summary>Degrees a second: the pace that runs the brew at full flow, and the pace past which the pulp tears.</summary>
        public const float FullTurn = 240f, DregsTurn = 340f;
        private const float TurnPerDrag = 110f;           // degrees for a unit of the bar dragged sideways: a heavy screw, more arm for each turn
        // Drops a second at the full pace: the flask brims after six full turns of the screw, so the gold band sits at about five.
        private float DropsPerTurnSecond => Mathf.Max(1, _capacity) / (6f * 360f) * FullTurn;

        private Transform _press, _screw, _platen, _pulp;
        private SpriteRenderer _screwArt;
        private PourStream2D _dregs;
        private Rigidbody2D _screwBody;
        private HingeJoint2D _screwHinge;
        private float _screwAngle, _screwRot, _turnSpeed, _dragDegrees, _grabX, _pressed, _dregsDebt;

        // The screw is a body on a hinge. Its damping is the old gather-and-lose rate of the heavy screw (12 a second),
        // so a torque held for a pace settles at that pace; a weak motor held at zero is the thread's friction.
        private const float ScrewInertia = 0.05f, ScrewDamping = 12f, FrictionPace = 2f;
        private static float ScrewTorque(float degreesPerSecond) => ScrewInertia * ScrewDamping * degreesPerSecond * Mathf.Deg2Rad;

        /// <summary>The press's screw: an unseen body pinned to the world at its axis by a hinge, turned by torque.</summary>
        public static (Rigidbody2D body, HingeJoint2D hinge) BuildScrewBody(Transform parent, Vector2 local)
        {
            var go = new GameObject("ScrewBody");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.useAutoMass = false;
            rb.mass = 1f;
            rb.inertia = ScrewInertia;
            rb.angularDamping = ScrewDamping;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            var hinge = go.AddComponent<HingeJoint2D>();
            hinge.useMotor = true;
            TurnScrew(rb, hinge, 0f, false);
            return (rb, hinge);
        }

        /// <summary>
        /// One physics step of drive: a hand's torque for <paramref name="handPace"/> degrees a second, or the
        /// self-turning screw's motor. Either way round reads as down: the speed is taken unsigned.
        /// </summary>
        public static void TurnScrew(Rigidbody2D body, HingeJoint2D hinge, float handPace, bool selfTurning)
        {
            hinge.motor = selfTurning
                ? new JointMotor2D { motorSpeed = FullTurn * 0.85f, maxMotorTorque = ScrewTorque(FullTurn * 1.5f) }
                : new JointMotor2D { motorSpeed = 0f, maxMotorTorque = ScrewTorque(FrictionPace) };
            if (handPace > 0f) body.AddTorque(ScrewTorque(handPace));
        }
        private bool _turning;

        /// <summary>Drops that came through as dregs: the screw turned faster than the pulp can hold.</summary>
        public int Dregs { get; private set; }

        private Vector2 SpoutWorld => _press != null ? (Vector2)_press.position : (Vector2)transform.position;

        /// <summary>A place on the press, in its texture pixels from the spout's tip, in the bench's own space.</summary>
        private static Vector2 PressLocal(float px, float py) => PressAt + new Vector2(px, py) * (PressScale / ShopArt.PressPpu);

        /// <summary>What the pour's camera must keep in view, in the bench's space: both ends of the T-bar (raised and fully pressed), the flask's foot and its neck.</summary>
        public static Vector2[] PourWorkLocal => new[]
        {
            PressLocal(BarPx.x - BarHalfPx, BarPx.y), PressLocal(BarPx.x + BarHalfPx, BarPx.y - PressTravelPx),
            PressLocal(FlaskOnLedgePx.x, FlaskOnLedgePx.y), PressLocal(FlaskOnLedgePx.x, FlaskOnLedgePx.y) + new Vector2(0f, ShopArt.FlaskH / ShopArt.PPU * FlaskScale),
        };
        private Vector2 PressWorld(float px, float py) => (Vector2)transform.position + PressLocal(px, py);

        private void BuildPress()
        {
            var go = new GameObject("Press");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = PressAt;
            _press = go.transform;
            Sprite[] parts = ShopArt.Press(SelfTurning);
            for (int i = 0; i < parts.Length; i++)
            {
                Transform under = _press;
                if (i == ShopArt.PressPulpLayer)
                {
                    // The pulp squashes from its foot as the platen comes down on it.
                    _pulp = new GameObject("PulpFoot").transform;
                    _pulp.SetParent(_press, false);
                    _pulp.localPosition = new Vector3(0f, PulpFootPx * PressScale / ShopArt.PressPpu, 0f);
                    under = _pulp;
                }
                SpriteRenderer sr = AddArt(under, parts[i], OrderPress + i, ShopArt.PressLayers[i], PressScale);
                if (under == _pulp) sr.transform.localPosition = new Vector3(0f, -PulpFootPx * PressScale / ShopArt.PressPpu, 0f);
                if (i == ShopArt.PressScrewLayer) _screwArt = sr;
                if (i == ShopArt.PressPlatenLayer) _platen = sr.transform;
            }
            _screw = _screwArt.transform;
            (_screwBody, _screwHinge) = BuildScrewBody(transform, PressLocal(BarPx.x, BarPx.y));
            _screwRot = _screwBody.rotation;

            // What stops a drop: the flask's ledge, and the dregs pan's floor and walls.
            var catches = new GameObject("PressCatches");
            catches.transform.SetParent(transform, false);
            EdgeCollider2D Edge(params Vector2[] px)
            {
                var e = catches.AddComponent<EdgeCollider2D>();
                var pts = new Vector2[px.Length];
                for (int i = 0; i < px.Length; i++) pts[i] = PressLocal(px[i].x, px[i].y);
                e.points = pts;
                e.sharedMaterial = PhysicsMaterials.Wood;
                return e;
            }
            Edge(new Vector2(-61f, -115f), new Vector2(63f, -115f));
            Edge(new Vector2(-626f, -95f), new Vector2(-622f, -130f), new Vector2(-536f, -130f), new Vector2(-532f, -95f));
            GameLayers.Assign(catches, GameLayers.ShopStatic);

            // Two clean flasks wait on the bench at the right, under the labels.
            for (int i = 0; i < 2; i++)
            {
                var spare = new GameObject("SpareFlask");
                spare.transform.SetParent(transform, false);
                spare.transform.localPosition = new Vector3(3.7f + i * 0.75f, BenchTopY, 0f);
                AddArt(spare.transform, MaltArt.Filed("bottle_" + FlaskStyles.Fighters[i + 1], new Vector2(0.5f, 0f)), 6, "Art", FlaskScale);
            }
        }

        /// <summary>Each physics step: read how far and fast the screw body turned, then drive it by a hand's drag, the playtest's steady hand, or the self-turning screw's motor.</summary>
        private void DriveScrew(float dt)
        {
            if (_screwBody == null) return;
            _screwAngle += Mathf.Abs(Mathf.DeltaAngle(_screwRot, _screwBody.rotation));
            _screwRot = _screwBody.rotation;
            _turnSpeed = Mathf.Abs(_screwBody.angularVelocity);
            bool dosing = Dosing;
            float hand = dosing ? 0f
                       : PourHeld && Attended && Current == Step.Pour && Order != null ? FullTurn * 0.85f
                       : _dragDegrees / dt;
            _dragDegrees = 0f;
            TurnScrew(_screwBody, _screwHinge, hand, dosing);
        }

        /// <summary>
        /// The T-bar turned to its frame, and the screw, platen and pulp as far down as the brew pressed out says.
        /// Once the flask has gone the screw is wound back up, never jumping.
        /// </summary>
        private void DrawPress(float dt)
        {
            if (_press == null) return;
            _screwArt.sprite = ShopArt.PressScrew(Mathf.FloorToInt(_screwAngle / 22.5f));
            float pressed = _stream != null ? Mathf.Clamp01(_stream.Emitted / (float)Mathf.Max(1, _capacity)) : 0f;
            _pressed = Mathf.MoveTowards(_pressed, pressed, dt * (pressed < _pressed ? 0.6f : 3f));
            float down = -PressTravelPx * _pressed * PressScale / ShopArt.PressPpu;
            _screw.localPosition = new Vector3(0f, down, 0f);
            if (_platen != null) _platen.localPosition = new Vector3(0f, down, 0f);
            if (_pulp != null) _pulp.localScale = new Vector3(1f, 1f - PressTravelPx * _pressed / PulpTallPx, 1f);
        }

        /// <summary>The flask stands in the green of its gauge (the playtest holds the self-turning screw to it).</summary>
        public bool FillInGreen
        {
            get
            {
                float mid = (TargetLow + TargetHigh) * 0.5f, half = (TargetHigh - TargetLow) * 0.5f;
                return QualityBudget.InGreen(Mathf.Abs(Fill01 - mid) / half);
            }
        }

        /// <summary>Droplets for a flask of <paramref name="capacity"/> filled to the middle of the gold lines.</summary>
        public static int DoseFor(int capacity) => Mathf.RoundToInt(capacity * (TargetLow + TargetHigh) * 0.5f);

        /// <summary>The self-turning screw is pressing: a dose still to give.</summary>
        private bool Dosing => SelfTurning && _press != null && Current == Step.Pour && Order != null && _stream != null
                               && _stream.Emitted < DoseFor(_capacity);

        /// <summary>The colour the pour's droplets are drawn in.</summary>
        public Color StreamColor => _stream != null ? _stream.CurrentColor : Color.clear;

        private Vector2 CorkRestWorld => FlaskMouthWorld + new Vector2(0f, CorkRestAbove);

        private void BuildCork()
        {
            Vector2 rest = CorkRestWorld;
            var go = new GameObject("Cork");
            go.transform.SetParent(transform, false);
            go.transform.position = rest;
            // Each flask has its own cork, cut to its mouth; the near lip is drawn over it as it goes in.
            _corkArt = AddArt(go.transform, ShopArt.Cork(), OrderCork, "Art", FlaskScale);

            _cork = go.AddComponent<Rigidbody2D>();
            _cork.gravityScale = 0f;
            _cork.mass = 0.3f;
            _cork.freezeRotation = true;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 0.55f) * K;
            col.sharedMaterial = PhysicsMaterials.Cork;

            // The slider only keeps the cork on the neck's axis; the drive is a
            // world-space force (DriveCork), so nothing
            // depends on the joint's sign conventions. A slider auto-configures its
            // angle by default, which overrode the 90 degrees set here and ran the
            // cork off sideways, up and to the right of the flask, on every seal.
            _slider = go.AddComponent<SliderJoint2D>();
            _slider.autoConfigureAngle = false;
            _slider.angle = 90f;
            _slider.autoConfigureConnectedAnchor = false;
            _slider.connectedAnchor = rest;
            _slider.useLimits = false;
            _slider.useMotor = false;
            GameLayers.Assign(go, GameLayers.ShopProp);
            col.excludeLayers |= GameLayers.LiquidMask;   // the brew never holds the cork up
            go.SetActive(false);   // appears once the pour is done
        }

        /// <summary>The label tags on their rail on the wall over the bench, and the dish the cork waits in.</summary>
        private void BuildTags()
        {
            var dish = new GameObject("CorkDish");
            dish.transform.SetParent(transform, false);
            dish.transform.position = CorkDishWorld + new Vector2(0f, -0.28f * K);
            SpriteRenderer dishArt = AddArt(dish.transform, ShopArt.CorkDish(), 3, "Art", FlaskScale * DishGrow);
            if (dishArt.sprite != null) _corkDishArt = dishArt;
            if (dishArt.sprite != null)
            {
                // A static bowl matching the picture: a floor and two sloping walls up to the rim.
                Bounds b = dishArt.sprite.bounds;
                float hw = b.extents.x * FlaskScale * DishGrow, h = b.size.y * FlaskScale * DishGrow;
                var bowl = dish.AddComponent<EdgeCollider2D>();
                bowl.points = new[] { new Vector2(-hw, 0.85f * h), new Vector2(-0.8f * hw, 0.2f * h), new Vector2(0.8f * hw, 0.2f * h), new Vector2(hw, 0.85f * h) };
                bowl.sharedMaterial = PhysicsMaterials.Wood;
                GameLayers.Assign(dish, GameLayers.ShopStatic);
            }

            var rail = new GameObject("TagRail");
            rail.transform.SetParent(transform, false);
            rail.transform.localPosition = new Vector3(3.2f, 0.9f, 0f);
            AddArt(rail.transform, ShopArt.TagRail(), 4, "Art", RailScale);
            _tagRail = rail.transform;

            var order = new[] { ElementType.Nature, ElementType.Fire, ElementType.Water, ElementType.Poison, ElementType.Arcane };
            for (int i = 0; i < order.Length; i++)
            {
                var tag = new GameObject("Tag_" + order[i]);
                tag.transform.SetParent(rail.transform, false);
                Vector2 home = (Vector2)rail.transform.position + new Vector2((-22f + i * 11f) / ShopArt.PPU * RailScale, -0.08f);
                tag.transform.position = home;
                Sprite paper = ShopArt.LabelTag(order[i]);
                SpriteRenderer shadow = AddArt(tag.transform, paper, 19, "Shadow", TagScale);
                shadow.color = new Color(0f, 0f, 0f, 0.3f);
                _tags.Add((order[i], tag.transform, home));
                _tagLook.Add(new TagLook { art = AddArt(tag.transform, paper, 20 + i, "Art", TagScale), shadow = shadow, shown = 1f });
            }
        }

        // ---------------------------------------------------------------- the paper tags

        private const float RailScale = 0.8f;
        private const float DishGrow = 2f;   // the cork dish at twice its old diameter
        /// <summary>A tag's size, on the rail and stuck on the flask alike.</summary>
        private const float TagScale = 0.42f;
        /// <summary>Where a hand takes a tag: the middle of the card, below the hole it hangs by.</summary>
        private static readonly Vector2 TagGrip = new Vector2(0f, -0.15f);
        private const float TagGripRadius = 0.25f;

        /// <summary>How one tag on the rail is drawn: lifted under the pointer, tilted in the hand, its shadow under it.</summary>
        private class TagLook { public SpriteRenderer art, shadow; public float lift, tilt, shown; }
        private readonly List<TagLook> _tagLook = new List<TagLook>();
        private Vector2 _pointerAt;
        private float _labelSettle = 1f, _labelFromAngle;
        private bool _labelByHand;
        private Vector2 _labelFrom, _labelRest;

        /// <summary>
        /// Each frame: a tag under the pointer lifts off the wall (bigger, softer shadow), one in the
        /// hand tilts and casts its shadow far, the rest hang still; a tag let go glides back to its
        /// peg, and one used up is replaced by a fresh one fading in on the peg.
        /// </summary>
        private void AnimateTags(float dt)
        {
            bool choosing = Attended && Current == Step.Label && Order != null && _tagCarried < 0;
            for (int i = 0; i < _tags.Count && i < _tagLook.Count; i++)
            {
                var (_, t, home) = _tags[i];
                TagLook look = _tagLook[i];
                if (t == null) continue;
                bool carried = _tagCarried == i;
                bool hover = choosing && Vector2.Distance(_pointerAt, (Vector2)t.position + TagGrip) < TagGripRadius;
                look.lift = Mathf.MoveTowards(look.lift, carried ? 1f : hover ? 0.5f : 0f, dt * 6f);
                look.tilt = Mathf.MoveTowards(look.tilt, carried ? 1f : 0f, dt * 5f);
                look.shown = Mathf.MoveTowards(look.shown, 1f, dt * 1.5f);
                if (!carried) t.position = Vector2.MoveTowards(t.position, home, dt * 9f);

                float ease = Mathf.SmoothStep(0f, 1f, look.lift);
                look.art.transform.localPosition = new Vector3(0f, 0.05f * ease, 0f);
                look.art.transform.localRotation = Quaternion.Euler(0f, 0f, -12f * Mathf.SmoothStep(0f, 1f, look.tilt));
                look.art.transform.localScale = Vector3.one * TagScale * (1f + 0.07f * ease);
                look.art.sortingOrder = carried ? OrderCork + 10 : 20 + i;
                look.art.color = new Color(1f, 1f, 1f, look.shown);
                look.shadow.transform.localPosition = new Vector3(0.02f + 0.05f * ease, -0.025f - 0.07f * ease, 0f);
                look.shadow.transform.localRotation = look.art.transform.localRotation;
                look.shadow.transform.localScale = look.art.transform.localScale * (1f + 0.04f * ease);
                look.shadow.sortingOrder = carried ? OrderCork + 9 : 19;
                look.shadow.color = new Color(0f, 0f, 0f, (0.3f - 0.1f * ease) * look.shown);
            }

            // The label on the flask settles flat from where it was let go.
            if (_flaskLabel != null && _flaskLabel.enabled && _labelSettle < 1f)
            {
                _labelSettle = Mathf.MoveTowards(_labelSettle, 1f, dt * 4f);
                float k = 1f - (1f - _labelSettle) * (1f - _labelSettle);   // eases out
                Transform lt = _flaskLabel.transform;
                lt.localPosition = Vector2.Lerp(_labelFrom, _labelRest, k);
                lt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(_labelFromAngle, 0f, k));
                lt.localScale = Vector3.one * TagScale * Mathf.Lerp(1.07f, 1f, k);
            }
        }

        private static SpriteRenderer AddArt(Transform parent, Sprite s, int order, string name, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = SpriteMaterials.For(s);
            sr.sortingOrder = order;
            return sr;
        }

        // ------------------------------------------------------------------- day

        public void NewDay()
        {
            Working = null;
            ResetBench();
        }

        /// <summary>
        /// Sealed and labelled, the flask does not sit on the bench or vanish: for the
        /// second half of the linger it slides off the end of the bench, toward the
        /// Delivery bench where it turns up on the tray, its cork going with it.
        /// </summary>
        private void SlideSealedFlaskAway()
        {
            if (_flask == null) return;
            float slide = SlideProgress01;
            if (slide <= 0f) return;
            if (!_sliding) { _sliding = true; if (_stream != null) _stream.ResetAll(); }   // the brew goes with the glass
            // Down off the ledge onto the bench, and along it toward Delivery.
            float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(slide * 3f));
            _flask.localPosition = _flaskHome + new Vector2(6.5f * slide, (BenchTopY - _flaskHome.y) * down);
            if (_cork != null && _cork.gameObject.activeSelf) _cork.position = _cork.transform.position = CorkSeatWorld;   // both: the body alone trails the flask by a physics step
        }

        private float _shown = 1f;

        /// <summary>The wider view of the new looks still sees the far end of the bench, so the flask fades as it goes.</summary>
        private void Fade(float shown)
        {
            if (shown >= 1f && _shown >= 1f) return;
            _shown = shown;
            void Tint(Transform under)
            {
                foreach (SpriteRenderer sr in under.GetComponentsInChildren<SpriteRenderer>(true))
                { Color c = sr.color; c.a = shown; sr.color = c; }
            }
            Tint(_flask);
            if (_cork != null) Tint(_cork.transform);
        }

        /// <summary>0..1 through the slide off the bench; 0 until the sealed flask starts to go.</summary>
        public float SlideProgress01
        {
            get
            {
                if (Working == null || Current != Step.Done) return 0f;
                float k = Mathf.Clamp01((LingerSeconds - (_lingerUntil - Time.time)) / LingerSeconds);
                return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.5f) * 2f));
            }
        }

        /// <summary>A clean flask for the next order.</summary>
        private void ResetBench()
        {
            if (_flask != null) _flask.localPosition = _flaskHome;
            _sliding = false;
            Current = Step.Pour;
            SealsLeft = QualityBudget.SealAttempts;
            SealHalfWidth = 0.09f;
            Fill01 = 0f;
            Spilled = 0;
            _pourScored = false;
            PourHeld = false;
            _turning = false;
            _turnSpeed = _dragDegrees = 0f;
            if (_screwBody != null) _screwBody.angularVelocity = 0f;
            Dregs = 0;
            _corkCarried = false;
            _tagCarried = -1;
            if (_flaskLabel != null) _flaskLabel.enabled = false;
            if (_tagRail != null) _tagRail.gameObject.SetActive(Complexity.LabelsOn(Complexity.Level()));
            if (_stream != null) _stream.ResetAll();
            if (_dregs != null) _dregs.ResetAll();   // the last flask's dregs lie out of sight in the pan
            _dregsDebt = 0f;
            ResetCork(active: false);
            SetLevel(ShopArt.FlaskH);
            Changed?.Invoke();
        }

        /// <summary>The cork back in its dish, unseated, waiting to be picked up.</summary>
        private void ResetCork(bool active)
        {
            if (_cork == null) return;
            CorkSeated = false;
            _corkTarget = CorkTarget.Rest;
            _corkDip = 0f;
            _corkCarried = false;
            _cork.gameObject.SetActive(active);
            ParkCork(CorkDishWorld);
        }

        /// <summary>Hold the cork still at <paramref name="at"/>, off its slider (in the dish, or in a hand).</summary>
        private void ParkCork(Vector2 at)
        {
            _corkFree = true;
            _slider.enabled = false;
            _cork.bodyType = RigidbodyType2D.Kinematic;
            _cork.linearVelocity = Vector2.zero;
            _cork.position = at;
            _cork.transform.position = at;
        }

        /// <summary>Stand the cork on its rest over the neck, back on the slider, for the drive to take it home.</summary>
        private void CorkOverNeck()
        {
            _corkFree = false;
            _corkCarried = false;
            Vector2 rest = CorkRestWorld;
            _cork.bodyType = RigidbodyType2D.Dynamic;
            _slider.connectedAnchor = rest;
            _slider.enabled = true;
            _cork.position = rest;
            _cork.transform.position = rest;
            _cork.linearVelocity = Vector2.zero;
        }

        // ----------------------------------------------------------------- input

        private void Update()
        {
            if (AlchemistsArsenal.Core.TimeControl.Paused) return;   // the pause menu: nothing here moves or reads the pointer
            BindNext();
            SlideSealedFlaskAway();
            var order = Order;
            if (Working != null)
            {
                _brewColor = PixelArt.Element(Working.element);
                if (_stream != null) _stream.SetColor(_brewColor);
            }

            if (Attended && order != null && !(SelfTurning && Current == Step.Pour)) Hands(order);
            else { _turning = false; DropCarried(); }

            DrawBrew();
            DrawPress(Time.deltaTime);
            DrawFillGauge();
            AnimateTags(Time.deltaTime);
        }

        /// <summary>
        /// Beside the flask during the pour: how full it is, against the band to stop
        /// in. Built on first use, from the flask's own position.
        /// </summary>
        private void DrawFillGauge()
        {
            bool show = Current == Step.Pour && Order != null && _flask != null;
            if (_fillGauge == null)
            {
                if (!show) return;
                // Taller than the small flask, so it reads from across the bench.
                Rect glass = FlaskWorldRect;
                _fillGauge = BenchGauge.Create(transform, new Vector2(glass.xMax + 0.4f, glass.yMin + 1.1f),
                    2f, true, OrderGlass + 4, fillMode: true, name: "FillGauge");
                _fillGauge.SetBand(TargetLow, TargetHigh);
            }
            _fillGauge.SetVisible(show);
            if (!show) return;
            float mid = (TargetLow + TargetHigh) * 0.5f, green = (TargetHigh - TargetLow) * 0.5f * QualityBudget.GreenShare();
            _fillGauge.SetPerfect(mid - green, mid + green);
            float f = Fill01;
            Color c = f > TargetHigh ? new Color(0.84f, 0.27f, 0.31f)
                    : f >= TargetLow ? new Color(0.31f, 0.78f, 0.38f) : PixelArt.Element(Working != null ? Working.element : ElementType.Fire);
            _fillGauge.SetValue(f, c);
            _fillGauge.SetText(f >= TargetLow && f <= TargetHigh ? "stop!" : $"{Mathf.RoundToInt(f * 100f)}%");
        }

        /// <summary>
        /// Everything the player does here, done with the pointer on the bench:
        /// drag the press's bar sideways to turn its screw (faster, faster flow), carry the cork to
        /// the neck, carry a label tag onto the glass.
        /// </summary>
        private void Hands(ActiveOrder order)
        {
            Vector2 p = Pointer.World(_cam);
            _pointerAt = p;
            bool press = Pointer.PressedThisFrame && !Pointer.OverUI;
            bool held = Pointer.Held;

            if (Current == Step.Pour)
            {
                Vector2 bar = HandleWorld;
                bool onBar = Mathf.Abs(p.x - bar.x) < BarHalfPx * PressScale / ShopArt.PressPpu + 0.2f && Mathf.Abs(p.y - bar.y) < 0.35f;
                if (press && onBar) { _turning = true; _grabX = p.x; }
                if (_turning && held)
                {
                    // Pushed round either way, the bar turns the screw on down: a ratchet, so it never backs off.
                    _dragDegrees += Mathf.Abs(p.x - _grabX) * TurnPerDrag;
                    _grabX = p.x;
                }
                if (!held) _turning = false;
                return;
            }

            if (Current == Step.Seal && !CorkSeated && _cork != null && _cork.gameObject.activeInHierarchy)
            {
                if (press && Vector2.Distance(p, _cork.position) < 0.5f)
                {
                    _corkCarried = true;
                    ParkCork(_cork.position);
                }
                if (_corkCarried && held) _corkCarryTo = p;
                if (_corkCarried && !held) DropCork(p);
                return;
            }

            if (Current == Step.Label && Complexity.LabelsOn(Complexity.Level()))
            {
                if (press)
                    for (int i = 0; i < _tags.Count; i++)
                        if (_tags[i].t != null && Vector2.Distance(p, (Vector2)_tags[i].t.position + TagGrip) < TagGripRadius)
                        { _tagCarried = i; break; }
                if (_tagCarried >= 0 && held) _tags[_tagCarried].t.position = p - TagGrip;
                if (_tagCarried >= 0 && !held)
                {
                    int i = _tagCarried;
                    var tag = _tags[i];
                    _tagCarried = -1;
                    if (Vector2.Distance(p, BulbCentre) < BulbRadius + 0.55f)
                    {
                        // The tag in the hand becomes the label: it settles onto the glass from where it was let go,
                        // and a fresh one fades in on the peg.
                        _labelFrom = _flask.InverseTransformPoint(tag.t.position);
                        _labelByHand = true;
                        ApplyLabel(tag.element);
                        if (Labelled)
                        {
                            tag.t.position = tag.home;
                            _tagLook[i].shown = 0f;
                            _tagLook[i].lift = _tagLook[i].tilt = 0f;
                        }
                    }
                    else AudioManager.Play(Sfx.Deny);   // it glides back to its peg
                }
            }
        }

        /// <summary>Let go of whatever the hand was carrying: it goes back where it came from.</summary>
        private void DropCarried()
        {
            if (_corkCarried && _cork != null) { _corkCarried = false; ParkCork(CorkDishWorld); }
            _tagCarried = -1;   // a tag in the hand glides back to its peg
        }

        /// <summary>
        /// The cork let go at <paramref name="at"/>. Over the neck, it is a seal: how true
        /// to the neck's middle it was dropped is how well it seats. Anywhere else it
        /// goes back in its dish, no harm done.
        /// </summary>
        private void DropCork(Vector2 at)
        {
            _corkCarried = false;
            Vector2 mouth = FlaskMouthWorld;
            float dx = Mathf.Abs(at.x - mouth.x);
            bool overNeck = dx < 0.6f && at.y > mouth.y - 0.25f && at.y < mouth.y + 2.6f;
            if (!overNeck) { ParkCork(CorkDishWorld); return; }
            SealWith(dx / 0.6f * 0.25f);
        }

        /// <summary>A pour from the bench: held (the playtest) or the screw being turned by hand.</summary>
        private bool Pouring => Attended && Current == Step.Pour && Order != null && (PourHeld || _turning);

        /// <summary>
        /// The brew in the glass: a level that stands for the droplets in it, in the
        /// element's colour. A droplet is drawn only until it goes under that surface.
        /// It used to be the droplets alone, and with their colliders shrunk to a fifth
        /// of their size (see <see cref="PourStream2D"/>) a full flask was a thin film.
        /// </summary>
        private float FlaskMouthLocalX => _flaskHome.x;

        private void DrawBrew()
        {
            if (_bottle == null || _flask == null) return;
            SetLevel(RowAtFill(Fill01));
            bool running = Current == Step.Pour && _stream != null && _stream.Emitted > 0 && _sinceLastDrop < 0.5f;
            bool engaged = Current == Step.Pour && Order != null && (Pouring || Dosing || (_stream != null && _stream.Emitted > 0));
            _bottle.LipOverCork = _cork != null && _cork.gameObject.activeSelf && !_corkFree;   // in a hand it passes in front
            _bottle.Draw(_level, _brewColor, engaged, running, Time.deltaTime);
            if (Look.On)
            {
                // After the view, which sets its own colours: solid until it is nearly off, and the next clean
                // flask fades in on the ledge rather than popping up there.
                float shown = Mathf.InverseLerp(1f, 0.85f, SlideProgress01);
                Fade(shown > _shown ? Mathf.MoveTowards(_shown, shown, Time.deltaTime * 2.5f) : shown);
            }
            _surfaceY = FlaskLocalToWorld(ShopArt.FlaskCX, _level).y;
            if (_stream != null) _stream.SetHidden(_underSurface);
        }

        private void SetLevel(int level)
        {
            _level = level;
        }

        private Vector2 BulbCentre => FlaskLocalToWorld(ShopArt.FlaskCX, ShopArt.FlaskBodyCY);
        private float BulbRadius => (ShopArt.FlaskBodyR - 0.5f) / ShopArt.PPU * FlaskScale;

        private bool InBulb(Vector2 p) => (p - BulbCentre).sqrMagnitude <= BulbRadius * BulbRadius;

        private bool InNeck(Vector2 p)
        {
            Vector2 lo = FlaskLocalToWorld(ShopArt.NeckX0, 15f), hi = FlaskLocalToWorld(ShopArt.NeckX1 + 1f, 2f);
            return p.x >= lo.x && p.x <= hi.x && p.y >= lo.y && p.y <= hi.y;
        }

        private bool InsideGlass(Vector2 p) => InBulb(p) || InNeck(p);

        // --------------------------------------------------------------- physics

        private readonly ImpulseQueue _impulses = new ImpulseQueue();

        private void FixedUpdate()
        {
            _impulses.Flush();
            float dt = Time.fixedDeltaTime;
            DriveScrew(dt);

            // The pressed brew runs down the spout as fast as the screw is turned. Past the pace the pulp
            // can hold it tears, and what comes through is dregs.
            bool dosing = Dosing;
            if (Current == Step.Pour && Order != null && _press != null && _turnSpeed > 20f)
            {
                _emitDebt += dt * DropsPerTurnSecond * Mathf.Min(_turnSpeed / FullTurn, 1.6f);
                bool tearing = _turnSpeed > DregsTurn;
                while (_emitDebt >= 1f && (!dosing || Dosing))
                {
                    _emitDebt -= 1f;
                    float j = ((_stream.Emitted * 37) % 11) / 11f - 0.5f;   // deterministic scatter
                    // Off the spout's tip still running sideways, then down into the neck.
                    if (_stream.Emit(SpoutWorld + new Vector2(0.01f + j * 0.01f, -0.015f), new Vector2(0.25f + j * 0.08f, -0.1f), tearing ? 0.35f : 1f) && tearing) Dregs++;
                }
                // The pressed-out solids leave the pan by the chute and drop into the dregs pan.
                _dregsDebt += dt * 1.5f * Mathf.Min(_turnSpeed / FullTurn, 1.6f);
                if (_dregsDebt >= 1f && _dregs != null)
                {
                    _dregsDebt -= 1f;
                    float j = ((_dregs.Emitted * 29) % 7) / 7f - 0.5f;
                    _dregs.Emit(PressWorld(ChuteEndPx.x, ChuteEndPx.y), new Vector2(-0.3f + j * 0.1f, -0.2f));
                }
                _sinceLastDrop = 0f;
            }
            else _sinceLastDrop += dt;

            MeasureFill();
            if (Current == Step.Pour) Overtop();

            // Scored once the screw has stopped and the flask has stopped moving, or
            // at the latest a few seconds after the last drop: a brimful flask keeps
            // sending drops over the lip, and a drop that misses the bench falls for
            // ever, and either used to keep the pour open for good (the send stayed
            // locked with no way on).
            if (Current == Step.Pour && !_pourScored && !Pouring && _stream != null && _stream.Emitted > 0
                && _turnSpeed < 15f && _sinceLastDrop > 0.6f && (_stream.Settled(0.6f) || _sinceLastDrop > 2.5f))
                ScorePour();

            if (_corkCarried && _cork != null) _cork.MovePosition(_corkCarryTo);
            DriveCork(dt);
        }

        private void MeasureFill()
        {
            // Only while pouring: once the pour is scored the droplets are cleared with the
            // slide, and counting them again read an empty flask for one that was full.
            if (_stream == null || _flask == null || Current != Step.Pour) return;
            Fill01 = _stream.Count(_insideGlass) / (float)Mathf.Max(1, _capacity);
            _benchY = FlaskLocalToWorld(ShopArt.FlaskCX, ShopArt.FlaskH).y + 0.05f;   // off the ledge or below it
            Spilled = _stream.Count(_onBench);
        }

        /// <summary>
        /// Brimful: the neck has no room left, so whatever still comes down it goes
        /// over the lip instead, alternately either side, and runs down the glass.
        /// </summary>
        private void Overtop()
        {
            if (_stream == null || _level > ShopArt.FlaskBrimRow) return;
            _surfaceY = FlaskLocalToWorld(ShopArt.FlaskCX, _level).y;
            _stream.Redirect(_comingDownNeck, _overLip);
        }

        /// <summary>A few dark drops pass for sediment; more than this and the measure is spoiled.</summary>
        public const int DregsAllowed = 4;

        private void ScorePour()
        {
            _pourScored = true;
            var order = Order;
            if (order == null) return;
            float fill = Fill01;
            int pct = Mathf.RoundToInt(fill * 100f);

            if (fill > 1f || Spilled > 8)
            {
                order.ApplyDeduction(QualityBudget.PourOverflow, "Bottling", "Overfilled — brew all over the bench");
                AudioManager.Play(Sfx.Deny);
            }
            else if (Dregs >= DregsAllowed)
            {
                order.ApplyDeduction(QualityBudget.PourDregs, "Bottling", $"Pressed too fast: dregs in the flask ({Dregs} drops)");
                AudioManager.Play(Sfx.Deny);
            }
            else if (fill >= TargetLow && fill <= TargetHigh)
            {
                float centre = (TargetLow + TargetHigh) * 0.5f;
                float off = Mathf.Abs(fill - centre) / ((TargetHigh - TargetLow) * 0.5f);
                bool perfect = QualityBudget.InGreen(off);
                int gain = perfect ? QualityBudget.PourMax : QualityBudget.PourMin;
                order.ApplyBonus(gain, "Bottling", perfect ? $"Poured dead on the line ({pct}%)" : $"Poured to the line ({pct}%)");
                AudioManager.Play(Sfx.Confirm);
            }
            else if (fill < TargetLow)
            {
                order.ApplyDeduction(QualityBudget.PourShort, "Bottling", $"Short measure ({pct}%) — the flask is half air");
                AudioManager.Play(Sfx.Deny);
            }

            Current = Step.Seal;
            ResetCork(active: true);   // into its dish, for a hand to carry to the neck
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ seal

        private enum CorkTarget { Rest, Seat }
        private CorkTarget _corkTarget = CorkTarget.Rest;
        private float _corkDip;

        /// <summary>The beat needle, 0..1 (the HUD draws it; the seal is judged on it).</summary>
        public static float SealNeedle01() => Mathf.PingPong(Time.unscaledTime * 0.75f, 1f);

        /// <summary>The playtest's seal: stand the cork over the neck and drive it down, judged on the beat needle.</summary>
        public void Seal()
        {
            if (Order == null || Current != Step.Seal || SealsLeft <= 0) return;
            SealWith(Mathf.Abs(SealNeedle01() - 0.5f));
        }

        /// <summary>
        /// Drive the cork down, <paramref name="dist"/> off true (0 is dead centre, the
        /// same scale as the old beat needle). Within <see cref="SealHalfWidth"/> it seats;
        /// beyond it glances off the lip and waits over the neck for another try.
        /// </summary>
        private void SealWith(float dist)
        {
            var order = Order;
            if (order == null || Current != Step.Seal || SealsLeft <= 0) return;
            CorkOverNeck();
            bool hit = dist <= SealHalfWidth;
            SealsLeft--;

            if (hit)
            {
                bool perfect = QualityBudget.InGreen(dist / Mathf.Max(0.001f, SealHalfWidth));
                int gain = perfect ? QualityBudget.SealMax : QualityBudget.SealMin;
                order.ApplyBonus(gain, "Bottling", perfect ? $"Sealed dead centre (+{gain})" : $"Sealed clean (+{gain})");
                Current = Step.Label;
                _corkTarget = CorkTarget.Seat;
            }
            else
            {
                order.ApplyDeduction(QualityBudget.SealMiss, "Bottling", "Wax set off-centre");
                AudioManager.Play(Sfx.Deny);
                SealHalfWidth = Mathf.Max(0.05f, SealHalfWidth - 0.02f);
                // Glances off the lip: knocked down onto it, then straight back up.
                _corkDip = 0.14f;
                CameraRig.Shake(0.06f);
                if (SealsLeft <= 0)
                {
                    Current = Step.Label;   // out of attempts: it goes in anyway, the damage is done
                    _corkTarget = CorkTarget.Seat;
                }
            }
            // Before the road teaches labelling, the flask is labelled for you.
            if (Current == Step.Label && !Data.Complexity.LabelsOn(Data.Complexity.Level()))
                ApplyLabel(order.element);
            Changed?.Invoke();
        }

        /// <summary>
        /// A critically damped world-space drive along the neck's axis toward the
        /// cork's target: the rest above the neck, the lip for a glancing miss, or the
        /// seat. Home, it is fixed exactly in place (kinematic), the way a pressed cork
        /// stays put.
        /// </summary>
        private void DriveCork(float dt)
        {
            if (_cork == null || !_cork.gameObject.activeInHierarchy || CorkSeated || _corkFree) return;

            Vector2 seat = CorkSeatWorld;
            float targetY;
            if (_corkTarget == CorkTarget.Seat) targetY = seat.y;
            else if (_corkDip > 0f) { targetY = FlaskMouthWorld.y + 0.34f * K; _corkDip -= dt; }
            else targetY = CorkRestWorld.y;

            const float kp = 420f;
            float kd = 2f * Mathf.Sqrt(kp);
            float err = targetY - _cork.position.y;
            float accel = Mathf.Clamp(kp * err - kd * _cork.linearVelocity.y, -160f, 160f);
            _cork.AddForce(new Vector2(0f, accel * _cork.mass), ForceMode2D.Force);

            if (_corkTarget == CorkTarget.Seat && Mathf.Abs(err) < 0.012f && Mathf.Abs(_cork.linearVelocity.y) < 0.25f)
            {
                CorkSeated = true;
                _cork.linearVelocity = Vector2.zero;
                _cork.bodyType = RigidbodyType2D.Kinematic;
                _cork.position = seat;
                _cork.transform.position = seat;
                AudioManager.Play(Sfx.Seal);
                if (VfxWorld.Active != null) VfxWorld.Active.Burst(FlaskMouthWorld, new Color(0.8f, 0.65f, 0.45f), 6, 1.2f);
                Changed?.Invoke();
            }
        }

        // ----------------------------------------------------------------- label

        public void ApplyLabel(ElementType element)
        {
            var order = Order;
            if (order == null || Current != Step.Label) return;

            if (element == order.element)
            {
                order.ApplyBonus(QualityBudget.LabelRight, "Bottling", $"Labelled {element} — correct");
                AudioManager.Play(Sfx.Chime);
            }
            else
            {
                order.ApplyDeduction(QualityBudget.LabelWrong, "Bottling",
                    $"Labelled {element} on a {order.element} flask — the party will grab the wrong one");
                AudioManager.Play(Sfx.Deny);
            }

            if (_flaskLabel != null)
            {
                _flaskLabel.sprite = ShopArt.LabelTag(element);
                _flaskLabel.sharedMaterial = SpriteMaterials.For(_flaskLabel.sprite);
                _labelRest = _flask.InverseTransformPoint(BulbCentre + new Vector2(0f, 0.2f));
                _labelFromAngle = _labelByHand ? -12f : 0f;   // the tilt it had in the hand
                if (!_labelByHand) _labelFrom = _labelRest + new Vector2(0f, 0.1f);   // put on without a hand: a short drop
                _labelByHand = false;
                _labelSettle = 0f;
                _flaskLabel.transform.localPosition = _labelFrom;
                _flaskLabel.transform.localRotation = Quaternion.Euler(0f, 0f, _labelFromAngle);
                _flaskLabel.enabled = true;
            }
            if (_bottle != null) _bottle.Band(PixelArt.Element(element));
            Current = Step.Done;
            if (CraftingManager.Instance != null) CraftingManager.Instance.Advance(order);
            _lingerUntil = Time.time + LingerSeconds;   // the sealed flask stays up for a moment
            Changed?.Invoke();
        }
    }
}
