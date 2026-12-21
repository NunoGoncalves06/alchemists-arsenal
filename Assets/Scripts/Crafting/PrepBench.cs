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
    /// The Prep bench as a physical bench. The day's six leaves lie on the plank as
    /// real bodies. You get them into the mortar by dragging them there (a
    /// <see cref="TargetJoint2D"/> hold, so a flick throws them) or, as a one-click
    /// alternative, by clicking one, which tosses it along a ballistic arc into the
    /// bowl. A leaf counts once it has actually settled in the bowl.
    ///
    /// Then the grind. The pestle is a body too: hold the pointer on the mortar and
    /// the pestle rises over the bowl; let go and it falls under gravity. What scores
    /// a strike is how fast the pestle is going when it
    /// hits the bowl, measured at the contact: too soft bruises nothing, too hard
    /// smashes the mix out of the bowl. Three clean strikes, each asking a little
    /// more precision, settle the mix, and the mash is tipped into the pot.
    ///
    /// The recipe logic and every point are unchanged from the button version
    /// (<see cref="QualityBudget"/>): what changed is that each is earned with a
    /// physical action rather than a click on a timing bar.
    /// </summary>
    public class PrepBench : MonoBehaviour
    {
        public static PrepBench Instance { get; private set; }

        public sealed class Leaf
        {
            public HerbData Data;
            public LeafBody Soft;
            /// <summary>The end with the stem: what a hand takes hold of.</summary>
            public Rigidbody2D Body;
            public Grabbable2D Grab;
            /// <summary>The blade's own handle: clicking anywhere on the drawn leaf takes this leaf.</summary>
            public Grabbable2D TipGrab;
            /// <summary>The player threw or carried it; a leaf that was only knocked into the bowl does not count.</summary>
            public bool Own;
            public bool Owns(Grabbable2D g) => g != null && (g == Grab || g == TipGrab);
            public Vector2 Home;
            public bool InBowl;
            /// <summary>Out of the kiln basket and in its own bowl; until then it is parked in the basket (no body in play).</summary>
            public bool Arrived = true;
            /// <summary>Its picture in the basket (see <see cref="PrepBench"/>), shown until it arrives.</summary>
            public int BasketIndex = -1;
            /// <summary>Until when a thrown leaf flies free of the air (its arc is worked out without any).</summary>
            public float ThrownUntil, RisingUntil;
            public float StillFor;
        }

        // Layout, local to the bench root.
        public const float BenchTopY = -1.9f;
        public static readonly Vector2 MortarLocal = new Vector2(2.3f, BenchTopY);
        /// <summary>The stone mortar at the hand scale of the leaves and bowls (<see cref="RealSize.Mortar"/>).</summary>
        public static readonly float MortarScale = RealSize.ScaleFor(ShopArt.MortarW / ShopArt.PPU, RealSize.Mortar * RealSize.HandMagnify);
        /// <summary>
        /// The mortar, pestle and crusher were tuned at scale 1.45: every length of theirs is that
        /// times this. Strike speeds go with its square root (v = sqrt(2 g h)), so the same hold
        /// on the bowl lands the same grade.
        /// </summary>
        public static readonly float Shrink = MortarScale / 1.45f;
        private static readonly float SpeedShrink = Mathf.Sqrt(Shrink);
        /// <summary>
        /// How far the pestle rises from resting on the mix. A full lift lands at
        /// sqrt(2 g MaxLift), about 8.9 m/s: past the top of the widest clean band (the
        /// brass mortar's first strike, 6.5 + 2.1), so every stroke rises through the
        /// green and out of it rather than stopping inside it.
        /// </summary>
        public static readonly float MaxLift = 4.0f * Shrink;
        private static readonly float LiftRate = 1.6f * Shrink;
        /// <summary>The brass mortar widens every clean band by a third.</summary>
        private const float MachineBandScale = 1.33f;
        /// <summary>The widest clean band any strike gets (the first one, in the brass mortar).</summary>
        public static float WidestBand => Bands[0] * MachineBandScale;
        /// <summary>
        /// How high above the bowl's floor the crusher's ram hangs (with <see cref="ParkAbove"/>).
        /// The hand pestle's hold over the bowl is <see cref="HoldY"/>, hung from the rim.
        /// </summary>
        private static readonly float HangAbove = 3.4f * Shrink;

        /// <summary>Pestle speed at impact (m/s) that scores best, and how far off still counts, per strike.</summary>
        public static readonly float IdealStrike = 6.5f * SpeedShrink;
        private static readonly float[] Bands = { 1.6f * SpeedShrink, 1.3f * SpeedShrink, 1.0f * SpeedShrink };
        public static readonly float MinStrikeSpeed = 1.4f * SpeedShrink;

        private readonly List<Leaf> _leaves = new List<Leaf>();
        private Rigidbody2D _pestle;
        private Collider2D _pestleCol;
        private Grabbable2D _pestleGrab;
        private PointerGrabber _grabber;
        private Camera _cam;
        private TargetJoint2D _lift;
        private float _liftHeight;
        private float _strikeCooldown;
        /// <summary>
        /// One strike per blow: a lift arms the pestle and the first blow it lands in
        /// the bowl spends it. Without this a soft blow that first met a leaf, then
        /// settled onto the bowl a moment later, counted as two strikes.
        /// </summary>
        private bool _strikeArmed;
        private int _rolledForDay = -1;
        private Grabbable2D _pressed;
        private float _pressTime;
        private Vector2 _pressAt;

        public bool Attended { get; set; }
        public IReadOnlyList<Leaf> Leaves => _leaves;
        public int StrikesLeft { get; private set; } = QualityBudget.GrindStrikes;
        public float LastStrikeSpeed { get; private set; } = -1f;
        /// <summary>What the last strike landed on, and where (for the playtest's log).</summary>
        public string LastStrikeWith { get; private set; } = "";
        public float CurrentBand => Bands[Mathf.Clamp(QualityBudget.GrindStrikes - StrikesLeft, 0, Bands.Length - 1)]
                                    * (Crusher ? MachineBandScale : 1f);

        private static bool HasUpgrade(string id) =>
            SaveSystem.Instance != null && SaveSystem.Instance.State != null && SaveSystem.Instance.State.HasUpgrade(id);

        /// <summary>The drying rack: no wilted leaves, and every one sound.</summary>
        public static bool Rack => HasUpgrade(UpgradeCatalog.DryingRack);

        /// <summary>
        /// The mechanical pestle (an upgrade): the stone pestle on an iron rod, on a frame over the
        /// mortar, that lifts and drops itself, three strikes, with no hand on it, and a wider clean band.
        /// </summary>
        public static bool Crusher => HasUpgrade(UpgradeCatalog.MechanicalPestle);

        /// <summary>The height the crusher lets its ram fall from: v = sqrt(2gh) is the ideal strike.</summary>
        public static float CrusherDrop => IdealStrike * IdealStrike / (2f * Mathf.Abs(Physics2D.gravity.y));

        /// <summary>Where the crusher parks its ram between strikes: high enough that a tossed leaf passes under it.</summary>
        private static readonly float ParkAbove = 1.6f * Shrink;
        private bool _parked;
        private float _crusherWait;
        public string Reaction { get; private set; } = "";

        /// <summary>Where the pestle stands beside the mortar, from the mortar's foot.</summary>
        private static readonly Vector2 PestleRest = new Vector2(1.95f, 1.32f) * Shrink;

        private readonly Transform[] _bowlArt = new Transform[2];
        private Transform _pestleArt;
        private SpriteRenderer _mash;      // the leaves once they have been struck: chopped, then fine
        private float _recoil;             // 1 at a blow, gone in a third of a second: the bowl jolts, the pestle twists

        private BenchGauge _strikeDial;
        private static readonly float DialMax = 9.5f * SpeedShrink;   // m/s at the top of the dial, just over a full lift

        private void DrawStrikeDial()
        {
            if (_strikeDial == null) return;
            BrewMixture mix = Mix;
            bool show = Order != null && mix != null && mix.AllLeavesIn && !mix.Ground;
            _strikeDial.SetVisible(show);
            if (!show) return;
            float band = CurrentBand;
            _strikeDial.SetBand((IdealStrike - band) / DialMax, (IdealStrike + band) / DialMax);
            float green = band * QualityBudget.GreenShare();
            _strikeDial.SetPerfect((IdealStrike - green) / DialMax, (IdealStrike + green) / DialMax);
            // Empty, at the bottom, until the pestle is resting on the mix and rising:
            // every stroke reads up from nothing. The last blow is told in words.
            float v = LiftReady ? PredictedStrikeSpeed : 0f;
            bool clean = Mathf.Abs(v - IdealStrike) <= band;
            _strikeDial.SetValue(v / DialMax, LiftReady ? (clean ? new Color(0.45f, 0.85f, 0.45f) : new Color(0.96f, 0.85f, 0.45f)) : new Color(0.95f, 0.91f, 0.81f));
            _strikeDial.SetText(LiftReady ? Mps(v) : LastStrikeSpeed >= 0f ? $"last {Mps(LastStrikeSpeed)}" : $"{StrikesLeft} strikes");
        }

        /// <summary>A short line about what the bench wants next, for the station's caption.</summary>
        public string Hint
        {
            get
            {
                BrewMixture mix = Mix;
                if (Order == null || mix == null) return "";
                if (!mix.AllLeavesIn) return $"Drag or click a {mix.NextStep} leaf into the mortar. {mix.Remaining} to go.";
                if (mix.Ground) return "Ground. It goes to the cauldron.";
                if (Crusher) return "The crusher is working the leaves.";
                if (LiftReady) return "Let go when the needle is in the green.";
                if (Lifting) return _overBowl ? "Hold. The pestle is settling into the bowl." : "Hold. The pestle is coming over the bowl.";
                return "Press and hold on the bowl, then let go to smash the leaves.";
            }
        }
        public Color ReactionColor { get; private set; } = Color.white;
        public Leaf Hovered { get; private set; }

        /// <summary>0..1: how high the pestle is being lifted by a held press on the mortar.</summary>
        public float Lift01 => _lift != null ? _liftHeight / MaxLift : 0f;

        /// <summary>True while a held press on the mortar is lifting the pestle.</summary>
        public bool Lifting => _lift != null;

        /// <summary>
        /// How fast the pestle will be going when it lands if you let go now: a fall
        /// from the current lift under gravity, v = sqrt(2gh). The HUD shows it live,
        /// which is what turns "let go at the right moment" into something you can read.
        /// </summary>
        public float PredictedStrikeSpeed
        {
            get
            {
                if (_lift == null || _pestle == null || !LiftReady) return 0f;
                return FallSpeed(FirstContactDrop(), _pestle.linearVelocity.y, _pestle.linearDamping, Time.fixedDeltaTime);
            }
        }

        /// <summary>
        /// How fast a body that is let go <paramref name="drop"/> metres above what it will
        /// meet, moving up at <paramref name="vyUp"/> (negative: already falling), is going
        /// when it touches. The physics step done by hand (gravity, then drag, then the move)
        /// so the dial and the measured blow are the same number; a plain sqrt(2 g h) missed
        /// the drag and the last of the rise, and read soft.
        /// </summary>
        public static float FallSpeed(float drop, float vyUp, float linearDamping, float dt)
        {
            float g = Mathf.Abs(Physics2D.gravity.y);
            float v = -vyUp;          // downward is positive from here
            float fallen = 0f;
            // The engine starts a contact a hair before the two touch (its speculative
            // margin), measured against dropped bodies: 0.01 to 0.02 m all fit.
            const float ContactMargin = 0.015f;
            for (int i = 0; i < 4000 && fallen < drop - ContactMargin; i++)
            {
                v += g * dt;
                v /= 1f + linearDamping * dt;
                fallen += v * dt;
            }
            return Mathf.Max(0f, v);
        }

        private readonly RaycastHit2D[] _castHits = new RaycastHit2D[8];

        /// <summary>
        /// How far the pestle can fall straight down before something stops it: its own
        /// shape cast onto the leaves and the bowl, which is what the blow really lands on
        /// (the head is rounded and a leaf is a disc). The crusher uses the same cast.
        /// </summary>
        private float FirstContactDrop()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(GameLayers.ShopPropMask | GameLayers.ShopStaticMask);
            int n = _pestle.Cast(Vector2.down, filter, _castHits, MaxLift + 2f);
            float d = float.MaxValue;
            for (int i = 0; i < n; i++) d = Mathf.Min(d, _castHits[i].distance);
            return n == 0 ? Mathf.Max(0f, _pestle.position.y - PestleHalfLength - LandingY) : d;
        }

        /// <summary>One way to write a strike speed: the dial, the reaction line and the ledger all use it.</summary>
        public static string Mps(float v) => $"{v:0.0} m/s";

        /// <summary>
        /// Where the pestle's head will land: the top of the highest leaf under it, or
        /// the bowl's floor if none is. Measuring to the floor alone read every blow
        /// fast, and a leaf that settled on top of the others (so the blow met it
        /// half a hand early) landed soft while the gauge still showed it clean.
        /// </summary>
        private float LandingY
        {
            get
            {
                float y = BowlFloorY;
                float px = _pestle != null ? _pestle.position.x : MortarWorld.x;
                foreach (var l in _leaves)
                {
                    if (!l.InBowl || l.Body == null) continue;
                    var col = l.Body.GetComponent<Collider2D>();
                    if (col == null) continue;
                    Bounds b = col.bounds;
                    if (b.max.x < px - PestleHeadHalfWidth || b.min.x > px + PestleHeadHalfWidth) continue;
                    y = Mathf.Max(y, b.max.y);
                }
                return y;
            }
        }

        private static readonly float PestleHeadHalfWidth = 0.3f * Shrink;

        public static readonly float PestleHalfLength = 1.3f * Shrink;
        /// <summary>The bowl's floor, in the mortar's own units (the pestle's travel and the crush zone hang from it).</summary>
        private const float FloorLocalY = 0.28f;
        private float RimTopY => transform.position.y + MortarLocal.y + 1.08f * MortarScale;
        private float BowlFloorY => transform.position.y + MortarLocal.y + FloorLocalY * MortarScale;
        /// <summary>
        /// The lift joint's target while the pestle comes over the bowl: its head a hand's width over the rim.
        /// Hung from the rim, not the floor: hung from the floor, the deeper bowl left the head under the
        /// "clear" line in <see cref="StepLift"/> and the pestle never left the crock's side.
        /// </summary>
        private float HoldY => RimTopY + 0.25f + PestleHalfLength + PestleAnchor;

        public Vector2 MortarWorld => (Vector2)transform.position + MortarLocal + new Vector2(0f, FloorLocalY * MortarScale);
        public Vector2 PestleWorld => _pestle != null ? _pestle.position : MortarWorld;

        /// <summary>Anything that moved quality or the bench's state (the HUD redraws).</summary>
        public event Action Changed;

        /// <summary>
        /// The order this bench is working — its leaves, its strikes — or showing, once
        /// finished, until the next one waiting at Prep is taken up. The bench works
        /// the oldest order waiting at its stage (see <see cref="CraftingManager"/>).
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

        /// <summary>The order the bench can still act on: <see cref="Working"/>, while it is at Prep.</summary>
        private ActiveOrder Order => Working != null && Working.stage == BrewStage.Prep ? Working : null;
        private BrewMixture Mix => Order?.Mixture;
        private float _lingerUntil;

        /// <summary>
        /// Take up the next order waiting at Prep once the last one is done (and has
        /// been seen done for a moment): fresh strikes, and its leaves on the bench.
        /// </summary>
        private void BindNext()
        {
            var cm = CraftingManager.Instance;
            if (cm == null || Order != null || Time.time < _lingerUntil) return;
            ActiveOrder next = cm.Waiting(BrewStage.Prep);
            if (next == null || next == Working) return;

            Working = next;
            if (_mash != null) _mash.enabled = false;
            StrikesLeft = QualityBudget.GrindStrikes;
            LastStrikeSpeed = -1f;
            _strikeArmed = false;
            if (next.Mixture != null)
            {
                EnsureRecipeStock(next.Mixture);
                SetReaction($"{next.heroName}'s {next.Mixture.Recipe.Name} — {next.Mixture.Recipe.Shorthand}.", UI.UITheme.TextMid);
            }
            Changed?.Invoke();
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ----------------------------------------------------------------- build

        public void Build(Camera cam)
        {
            _cam = cam;
            Vector2 root = transform.position;

            // The plank the leaves lie on, and the bench's two ends.
            var plank = new GameObject("Plank");
            plank.transform.SetParent(transform, false);
            plank.transform.localPosition = new Vector3(0f, BenchTopY, 0f);
            PixelArt.AddSprite(plank, ShopArt.Bench("bench_wood"), 2, Look.On ? 12.4f : 11.4f);
            var top = plank.AddComponent<EdgeCollider2D>();
            top.points = new[] { new Vector2(-6f, 0f), new Vector2(6f, 0f) };
            top.sharedMaterial = PhysicsMaterials.Wood;
            AddWall(new Vector2(-5.55f, 0f), new Vector2(0.4f, 12f));
            AddWall(new Vector2(5.55f, 0f), new Vector2(0.4f, 12f));
            GameLayers.Assign(plank, GameLayers.ShopStatic);

            BuildMortar();
            BuildPestle();

            _grabber = gameObject.AddComponent<PointerGrabber>();
            _grabber.Configure(cam, GameLayers.ShopPropMask, 0.34f);
            _grabber.Enabled = () => Attended;
            _grabber.OnPicked += g => { _pressed = g; _pressTime = Time.time; _pressAt = Pointer.World(_cam); };
        }

        private void AddWall(Vector2 local, Vector2 size)
        {
            var w = new GameObject("BenchEnd");
            w.transform.SetParent(transform, false);
            w.transform.localPosition = local;
            w.AddComponent<BoxCollider2D>().size = size;
            GameLayers.Assign(w, GameLayers.ShopStatic);
        }

        private void BuildMortar()
        {
            var m = new GameObject("Mortar");
            m.transform.SetParent(transform, false);
            m.transform.localPosition = MortarLocal;
            m.transform.localScale = Vector3.one * MortarScale;
            ShopArt.AddShadow(m.transform, new Vector2(0.05f, 0.05f), 1.7f, 7, 0.2f);
            _bowlArt[0] = AddArt(m.transform, ShopArt.MortarBack(), 8, "Back").transform;
            _bowlArt[1] = AddArt(m.transform, ShopArt.MortarFront(), 14, "Front").transform;
            _mash = AddArt(m.transform, ShopArt.Mash(ElementType.Fire), 10, "Mash");
            _mash.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            _mash.enabled = false;
            if (!Crusher)
            {
                // The crock the pestle stands in until it is needed.
                var crock = new GameObject("PestleCrock");
                crock.transform.SetParent(transform, false);
                crock.transform.localPosition = MortarLocal + new Vector2(PestleRest.x, 0f);
                crock.transform.localScale = Vector3.one * MortarScale;
                ShopArt.AddShadow(crock.transform, new Vector2(0.03f, 0.04f), 0.8f, 7, 0.14f);
                AddArt(crock.transform, ShopArt.PestleCrock(back: true), 9, "Back");
                AddArt(crock.transform, ShopArt.PestleCrock(back: false), 13, "Front");
            }
            // On the open wall under the recipe card, above the leaves: hung any higher, the card
            // covered it and the upgrade could not be seen at all.
            if (Rack) _rack = HerbRack.Create(transform, new Vector2(-2.6f, 0.2f), 1.1f, -13);
            // The strike dial, on the bench beside the mortar: the clean band around the
            // ideal speed; while the pestle is lifted the needle shows where it would land.
            _strikeDial = BenchGauge.Create(transform, (Vector2)transform.position + new Vector2(0.55f, -0.75f), 2.1f, true, 30, name: "StrikeDial");

            // The bowl, as one solid lip-to-lip line (in the sprite's local units).
            var edge = m.AddComponent<EdgeCollider2D>();
            // The stone bowl: a foot, a belly swelling out to the lip (outside, as drawn), then the hollow,
            // a half-ellipse from lip to lip whose floor sits at FloorLocalY. Three leaves have to sit in it side by
            // side and on top of each other without the last one sliding back out over the rim.
            var pts = new List<Vector2>
            {
                new Vector2(-0.62f, 0.02f), new Vector2(-0.88f, 0.3f), new Vector2(-1.05f, 0.72f),
                new Vector2(-1.1f, 1.05f), new Vector2(-0.97f, 1.08f)
            };
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.PI + i / 12f * Mathf.PI;          // the inside of the bowl: near-vertical walls, a flat floor
                float c = Mathf.Cos(a);
                pts.Add(new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.5f) * 0.95f, 1.06f + Mathf.Sin(a) * (1.06f - FloorLocalY)));
            }
            pts.Add(new Vector2(0.97f, 1.08f)); pts.Add(new Vector2(1.1f, 1.05f)); pts.Add(new Vector2(1.05f, 0.72f));
            pts.Add(new Vector2(0.88f, 0.3f)); pts.Add(new Vector2(0.62f, 0.02f));
            edge.points = pts.ToArray();
            edge.edgeRadius = 0.03f;
            edge.sharedMaterial = PhysicsMaterials.Stone;
            GameLayers.Assign(m, GameLayers.ShopStatic);
        }

        private HerbRack _rack;

        /// <summary>
        /// The leaves are in and the pestle is waiting to be used. Nothing is drawn on
        /// the bowl for it any more: the tutorial's spotlight shows where to press.
        /// </summary>
        public bool PressHintShowing { get; private set; }

        private void UpdatePressHint()
        {
            BrewMixture mix = Mix;
            PressHintShowing = !Crusher && Attended && mix != null && mix.AllLeavesIn && !mix.Ground
                               && StrikesLeft > 0 && _lift == null && Order != null;
        }

        /// <summary>How far above the ram's centre its arm is clamped (10 ram pixels, at the ram's scale).</summary>
        private static readonly float ArmAbove = 10f * MortarScale / ShopArt.PPU;

        /// <summary>The crusher's arm, or null without the machine (the harness checks it rides the post).</summary>
        public Transform CrusherArm => _pestle != null ? _pestle.transform.Find("CrusherArm") : null;

        /// <summary>Where the crusher's right-hand post stands, in the world (x only matters).</summary>
        public float CrusherPostX => MortarWorld.x + ShopArt.CrusherArmReachPx * MortarScale / ShopArt.PPU;

        private void BuildPestle()
        {
            var p = new GameObject("Pestle");
            p.transform.SetParent(transform, false);
            p.transform.localPosition = MortarLocal + PestleRest;
            if (Crusher)
            {
                p.transform.localPosition = MortarLocal + new Vector2(0f, FloorLocalY * MortarScale + HangAbove + ParkAbove - PestleAnchor);
                var frame = new GameObject("CrusherFrame");
                frame.transform.SetParent(transform, false);
                frame.transform.localPosition = MortarLocal;   // standing on the bench, astride the mortar
                AddArt(frame.transform, ShopArt.CrusherFrame(), 7, "Art").transform.localScale = Vector3.one * MortarScale;
            }
            _pestleArt = AddArt(p.transform, Crusher ? ShopArt.CrusherRam() : ShopArt.Pestle(), 12, "Art").transform;
            _pestleArt.localScale = Vector3.one * MortarScale;
            if (Crusher)
            {
                // The arm that holds the ram to the frame, riding the right-hand post: a child of
                // the ram, so it goes wherever the ram goes.
                var arm = AddArt(p.transform, ShopArt.CrusherArm(), 13, "CrusherArm");   // its band clamps round the front of the shaft
                arm.transform.localScale = Vector3.one * MortarScale;
                arm.transform.localPosition = new Vector3(0f, ArmAbove, 0f);
            }
            _pestle = p.AddComponent<Rigidbody2D>();
            _pestle.mass = 2f;
            _pestle.linearDamping = 0.05f;
            _pestle.freezeRotation = true;   // a pestle comes down head first
            if (Crusher) _pestle.constraints |= RigidbodyConstraints2D.FreezePositionX;   // the posts guide the ram: leaves cannot knock it sideways
            var cap = p.AddComponent<CapsuleCollider2D>();
            cap.size = PestleSize;
            cap.sharedMaterial = PhysicsMaterials.Wood;
            _pestleCol = cap;
            // Worked only by holding on the mortar (one clear control), never dragged:
            // with the pestle lying in the bowl under the pointer, a press used to pick
            // it up instead of lifting it.
            _pestleGrab = p.AddComponent<Grabbable2D>();
            _pestleGrab.CanGrab = false;
            GameLayers.Assign(p, GameLayers.ShopProp);

            // The sensor rides on the pestle: whatever its head meets inside the bowl
            // (the bowl itself, or the leaves lying in it) is the strike.
            var sensor = p.AddComponent<ImpactSensor2D>();
            sensor.Configure(GameLayers.ShopPropMask | GameLayers.ShopStaticMask, MinStrikeSpeed);
            sensor.OnImpact += OnBowlImpact;
        }

        /// <summary>The pestle's collider (the strike sim drops one of this shape).</summary>
        public static Vector2 PestleSize => new Vector2(0.5f, 2.6f) * Shrink;

        private static SpriteRenderer AddArt(Transform parent, Sprite s, int order, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = SpriteMaterials.For(s);
            sr.sortingOrder = order;
            return sr;
        }

        // --------------------------------------------------------------- the day

        /// <summary>Roll the day's six leaves and lay them out; reset the mortar.</summary>
        public void NewDay(int day)
        {
            _rolledForDay = day;
            Working = null;
            foreach (var l in _leaves) if (l.Body != null) Destroy(l.Body.gameObject);
            _leaves.Clear();
            if (_mash != null) _mash.enabled = false;
            StrikesLeft = QualityBudget.GrindStrikes;
            LastStrikeSpeed = -1f;
            _strikeArmed = false;
            SetReaction("", Color.white);

            var rng = new System.Random(day * 7717 + 31);
            var stock = new List<HerbData>();
            foreach (ElementType e in new[]
                     { ElementType.Nature, ElementType.Fire, ElementType.Water, ElementType.Poison, ElementType.Arcane })
                stock.Add(Roll(e, rng, Rack));
            stock.Add(Roll((ElementType)rng.Next(0, 5), rng, Rack));
            for (int i = stock.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (stock[i], stock[j]) = (stock[j], stock[i]);
            }

            ResetBasket();
            foreach (HerbData h in stock) _leaves.Add(SpawnLeaf(h, FreeSlotLocal(h.Element)));
            ShowBasket();
            _toppedUpFor = null;

            if (_pestle != null)
            {
                _pestle.position = (Vector2)transform.position + MortarLocal
                                   + (Crusher ? new Vector2(0f, FloorLocalY * MortarScale + HangAbove + ParkAbove - PestleAnchor) : PestleRest);
                _pestle.rotation = 0f;
                _pestle.linearVelocity = Vector2.zero;
                _pestle.angularVelocity = 0f;
            }
            Changed?.Invoke();
        }

        public bool RolledFor(int day) => _rolledForDay == day;

        /// <summary>Where each kind's bowl stands on the counter (local x), left to right in the element order.</summary>
        public static float BowlX(ElementType e) => -3.85f + (int)e * 0.88f;
        /// <summary>Half a bowl's width: <see cref="RealSize.Bowl"/> at hand scale, a hair under half the gap between bowls.</summary>
        private static readonly float BowlHalfWidth = RealSize.Wu(RealSize.Bowl * RealSize.HandMagnify) * 0.5f;

        /// <summary>Where the <paramref name="k"/>th leaf of a kind lies in its bowl: the first in the middle, the rest to either side, a little higher so they stack.</summary>
        public static Vector2 BowlSlotLocal(ElementType e, int k)
        {
            float[] across = { 0f, 0.2f, -0.2f, 0.1f, -0.1f };
            return new Vector2(BowlX(e) + across[k % across.Length], BenchTopY + 0.32f + 0.3f * (k / across.Length) + 0.05f * (k % across.Length));
        }

        private BrewMixture _toppedUpFor;

        /// <summary>
        /// Make sure today's recipe can actually be made from the bench.
        ///
        /// Every recipe doubles its base element (Fireblood is 2 x Fire + 1 x Nature),
        /// but the daily stock is one leaf of each element plus one wildcard, rolled
        /// before the customer has even ordered. So a clean mix was only possible on
        /// days the wildcard happened to match, and nothing ever said so. Once the order
        /// is known the bench adds whatever the recipe is short of (deterministically,
        /// from the day), in the free slot at the end of the row.
        /// </summary>
        public void EnsureRecipeStock(BrewMixture mix)
        {
            if (mix == null || mix == _toppedUpFor) return;
            _toppedUpFor = mix;

            var have = new Dictionary<ElementType, int>();
            foreach (var l in _leaves)
                if (l.Body != null && !l.InBowl) have[l.Data.Element] = (have.TryGetValue(l.Data.Element, out int n) ? n : 0) + 1;
            var need = new Dictionary<ElementType, int>();
            foreach (ElementType e in mix.Recipe.Steps) need[e] = (need.TryGetValue(e, out int n) ? n : 0) + 1;

            var rng = new System.Random(_rolledForDay * 131 + (int)mix.Recipe.Result + 17 * _leaves.Count);
            foreach (var kv in need)
            {
                int short_ = kv.Value - (have.TryGetValue(kv.Key, out int h) ? h : 0);
                for (int i = 0; i < short_; i++)
                    _leaves.Add(SpawnLeaf(Roll(kv.Key, rng, Rack), FreeSlotLocal(kv.Key)));
            }
            ShowBasket();
            Changed?.Invoke();
        }

        /// <summary>
        /// The first place on the plank no leaf is lying in. Several orders' leaves
        /// pass over the bench in a day, so slots are reused rather than counted up
        /// (counting up walked the extras along the plank and into the mortar).
        /// </summary>
        private Vector2 FreeSlotLocal(ElementType e)
        {
            const int Slots = 8;
            for (int i = 0; i < Slots; i++)
            {
                Vector2 home = (Vector2)transform.position + BowlSlotLocal(e, i);
                bool taken = false;
                foreach (var l in _leaves)
                    if (l.Body != null && !l.InBowl && (l.Home - home).sqrMagnitude < 0.01f) { taken = true; break; }
                if (!taken) return BowlSlotLocal(e, i);
            }
            return BowlSlotLocal(e, Slots - 1);
        }

        /// <summary>
        /// One leaf off the shelf. Hung on the drying rack, herbs keep: none wilts and
        /// every one is sound (potency 2-3). Left in a heap they don't: two in five come
        /// wilted and none is better than middling (potency 1-2).
        /// </summary>
        public static HerbData Roll(ElementType element, System.Random rng, bool rack)
        {
            string name = HerbData.NameFor(element, rng.Next(0, 2));
            int potency = rack ? rng.Next(2, 4) : rng.Next(1, 3);
            bool wilted = !rack && rng.Next(0, 100) < 40;
            return HerbData.Create(name, element, potency, wilted);
        }

        /// <summary>The plant's own leaf, as the kiln dried it, stem down.</summary>
        private static Sprite LeafArt(ElementType e) => MaltArt.Leaf(e, true, upright: true);

        private Leaf SpawnLeaf(HerbData data, Vector2 local)
        {
            Vector2 home = (Vector2)transform.position + local;
            EnsureBowl(data.Element);
            LeafBody soft = BuildLeaf(transform, data, home, _leaves.Count, OnLeafReleased, out Grabbable2D grab, out Grabbable2D tipGrab);
            soft.View = ToView;
            // It starts in the kiln basket and is tipped out into its bowl (see ArriveNext).
            _basketKinds.Add(data.Element);
            return new Leaf { Data = data, Soft = soft, Body = soft.Stem, Grab = grab, TipGrab = tipGrab, Home = home,
                              Arrived = false, BasketIndex = _basketKinds.Count - 1 };
        }

        // ------------------------------------------------------------ basket and bowls

        private BasketView _basket;
        private bool _waitedForKiln;   // the basket was hidden while the kiln's one was on its way
        private readonly List<ElementType> _basketKinds = new List<ElementType>();
        private readonly Dictionary<ElementType, Transform> _bowls = new Dictionary<ElementType, Transform>();
        private float _arriveIn;
        private const float ArriveEvery = 0.22f;
        private static readonly Vector2 BasketLocal = new Vector2(-4.78f, BenchTopY + 1.3f);

        /// <summary>The bowl for a kind of leaf, set on the counter the first time a leaf of that kind is on the bench.</summary>
        private void EnsureBowl(ElementType e)
        {
            if (_bowls.ContainsKey(e)) return;
            var bowl = new GameObject("Bowl_" + e);
            bowl.transform.SetParent(transform, false);
            bowl.transform.localPosition = new Vector3(BowlX(e), BenchTopY + 0.06f, 0f);
            Sprite back = ShopArt.Bowl(back: true);
            bowl.transform.localScale = Vector3.one * (back != null ? BowlHalfWidth * 2f / back.bounds.size.x : 0.68f);
            ShopArt.AddShadow(bowl.transform, new Vector2(0.03f, 0.03f), 1.0f, 7, 0.16f);
            AddArt(bowl.transform, back, 9, "Back");
            AddArt(bowl.transform, ShopArt.Bowl(back: false), 12, "Front");   // over the leaves (11)
            // Its walls, on a child left at scale 1 so the points are in bench units. Without them
            // a leaf tipped in from the basket slid on along the counter, into the next bowl or
            // against the mortar's belly. The floor is the counter: a leaf lies where it always did.
            var walls = new GameObject("Walls");
            walls.transform.SetParent(transform, false);
            walls.transform.localPosition = new Vector3(BowlX(e), BenchTopY, 0f);
            float w = BowlHalfWidth;
            var dish = walls.AddComponent<EdgeCollider2D>();
            dish.points = new[] { new Vector2(-w, 0.24f), new Vector2(-w + 0.06f, 0f), new Vector2(w - 0.06f, 0f), new Vector2(w, 0.24f) };
            dish.sharedMaterial = PhysicsMaterials.Wood;
            GameLayers.Assign(walls, GameLayers.ShopStatic);
            _bowls[e] = bowl.transform;
            var baked = new GameObject("Baked").AddComponent<SpriteRenderer>();
            baked.transform.SetParent(bowl.transform, false);
            baked.sortingOrder = 12;
            baked.enabled = false;
            _baked[e] = baked;
        }

        private readonly Dictionary<ElementType, SpriteRenderer> _baked = new Dictionary<ElementType, SpriteRenderer>();

        /// <summary>A dish shows the picture with its leaves baked in (the loose leaf pictures hide) while leaves rest in it: up to 2 half, more full.</summary>
        private void DrawBowls()
        {
            var resting = new Dictionary<ElementType, int>();
            foreach (var l in _leaves)
            {
                var art = l.Body != null ? l.Soft.transform.Find("Art") : null;
                if (art == null) continue;
                bool rests = l.Arrived && !l.InBowl && Time.time >= l.ThrownUntil && !l.Grab.IsHeld && !l.TipGrab.IsHeld
                             && Mathf.Abs(l.Body.position.x - (transform.position.x + BowlX(l.Data.Element))) < BowlHalfWidth
                             && l.Body.position.y < transform.position.y + BenchTopY + 1f;
                var mr = art.GetComponent<MeshRenderer>();
                bool baked = rests && ShopArt.PrepBowl(l.Data.Element, 1) != null;
                if (mr != null) mr.enabled = !baked;
                if (rests) resting[l.Data.Element] = (resting.TryGetValue(l.Data.Element, out int n) ? n : 0) + 1;
            }
            foreach (var kv in _bowls)
            {
                resting.TryGetValue(kv.Key, out int count);
                Sprite pic = count > 0 ? ShopArt.PrepBowl(kv.Key, count > 2 ? 2 : 1) : null;
                _baked[kv.Key].sprite = pic;
                _baked[kv.Key].enabled = pic != null;
                if (pic != null) _baked[kv.Key].sharedMaterial = SpriteMaterials.For(pic);
                foreach (Transform part in kv.Value) if (part.name == "Back" || part.name == "Front") part.GetComponent<SpriteRenderer>().enabled = pic == null;
            }
        }

        /// <summary>A leaf lying on the counter is drawn down in its bowl: lifted a little, smoothly, so one pulled out slides up over the rim.</summary>
        private float BowlLift(Vector2 world)
        {
            float fy = Mathf.Clamp01((transform.position.y + BenchTopY + 0.9f - world.y) / 0.4f);
            if (fy <= 0f) return 0f;
            float best = 0f;
            foreach (var kv in _bowls)
            {
                float dx = Mathf.Abs(world.x - (transform.position.x + BowlX(kv.Key)));
                best = Mathf.Max(best, Mathf.Clamp01((BowlHalfWidth + 0.25f - dx) / 0.25f));
            }
            return 0.2f * best * fy;
        }

        /// <summary>Leaves are still being tipped out of the basket or are in the air (the playtest waits before it throws one).</summary>
        public bool LeavesLanding
        {
            get
            {
                foreach (var l in _leaves)
                    if (l.Body != null && !l.InBowl && (!l.Arrived || Time.time < l.ThrownUntil)) return true;
                return false;
            }
        }

        private void ResetBasket()
        {
            _basketKinds.Clear();
            if (_basket == null)
            {
                _basket = BasketView.Create(transform, 10, BasketView.TrueScale);
                _basket.Root.localPosition = BasketLocal;
            }
            _basket.Show(null, 0);
            _basket.SetVisible(false);   // it is only there while a kiln basket's leaves are still in it
        }

        /// <summary>Draw the kiln basket with a dried leaf for every leaf still in it; leaves just added are parked in it.</summary>
        private void ShowBasket()
        {
            if (_basket == null) return;
            _basket.SetVisible(true);
            _basket.Show(_basketKinds, 3, dried: true);
            foreach (var l in _leaves)
            {
                if (l.Body == null || l.BasketIndex < 0) continue;
                SpriteRenderer item = _basket.Items[l.BasketIndex];
                item.enabled = !l.Arrived;
                if (l.Arrived) continue;
                // Drawn exactly as the body will be (its size, width and tint), so tipping it out changes nothing.
                float len = LeafLength(l.Data);
                item.color = l.Soft.Tint;
                item.transform.localScale = new Vector3(len * l.Soft.DrawScale / item.sprite.bounds.size.x,
                                                        len * l.Soft.DrawScale / item.sprite.bounds.size.x * 0.92f, 1f) / _basket.Root.localScale.x;
                Park(l);
            }
        }

        /// <summary>Prep leaves are drawn smaller than the kiln's so one lies inside a bowl's rim (the kiln keeps its own size).</summary>
        public const float LeafScale = 0.7f;
        private static float LeafLength(HerbData d) => (0.62f + 0.08f * d.Potency) * LeafScale;   // as BuildLeaf makes it

        /// <summary>Held in the basket: no body in play, no picture of its own (the basket's leaf stands for it).</summary>
        private static void Park(Leaf l) => SetInPlay(l, false);

        private static void SetInPlay(Leaf l, bool on)
        {
            l.Soft.Stem.simulated = l.Soft.Tip.simulated = on;
            Transform art = l.Soft.transform.Find("Art");
            if (art != null) art.gameObject.SetActive(on);
        }

        /// <summary>Tips the next parked leaf out of the basket on an arc into its own bowl.</summary>
        private void ArriveNext(float dt)
        {
            _arriveIn -= dt;
            if (_arriveIn > 0f || _basket == null) return;
            Leaf next = null;
            foreach (var l in _leaves) if (l.Body != null && !l.Arrived && (next == null || l.BasketIndex < next.BasketIndex)) next = l;
            if (next == null) { if (_basket.Back.enabled) _basket.SetVisible(false); return; }
            _arriveIn = ArriveEvery;
            Vector2 from = _basket.Items[next.BasketIndex].transform.position;
            _basket.Items[next.BasketIndex].enabled = false;
            next.Arrived = true;
            // Starts where, and as turned as, the basket's picture of it, then falls and turns on its own.
            float lean = _basket.Items[next.BasketIndex].transform.eulerAngles.z;
            Vector2 axis = new Vector2(Mathf.Cos(lean * Mathf.Deg2Rad), Mathf.Sin(lean * Mathf.Deg2Rad)) * (LeafLength(next.Data) * 0.25f);
            next.Soft.Stem.position = from - axis;
            next.Soft.Tip.position = from + axis;
            next.Soft.Stem.rotation = next.Soft.Tip.rotation = lean;
            next.Soft.SetVelocity(Vector2.zero);
            SetInPlay(next, true);
            Launch(next, next.Home + Vector2.up * 0.35f, high: true, ghost: true);   // from above: a low arc skimmed in and slid on
        }

        private static PhysicsMaterial2D _leafSlip;
        private static PhysicsMaterial2D LeafSlip => _leafSlip != null ? _leafSlip : (_leafSlip = new PhysicsMaterial2D("PrepLeaf") { friction = 0.1f, bounciness = 0.04f });

        /// <summary>The leaf body exactly as the bench lays it on a slot (the sims build theirs through here).</summary>
        public static LeafBody BuildLeaf(Transform parent, HerbData data, Vector2 home, int seed,
                                         System.Action<Grabbable2D> onReleased, out Grabbable2D grab, out Grabbable2D tipGrab)
        {
            float size = LeafLength(data);                    // potent leaves are plumper
            LeafBody soft = LeafBody.Create(parent, "Leaf_" + data.DisplayName, home, LeafArt(data.Element),
                                            size, 0.14f, data.Mass, 11, upright: true, seed: seed);
            // Slick against each other and the stone: a leaf slides down into the hollow instead of hanging on its neighbours.
            soft.Stem.GetComponent<Collider2D>().sharedMaterial = soft.Tip.GetComponent<Collider2D>().sharedMaterial = LeafSlip;
            // A thin leaf is a little pale and yellowed, a potent one deep in colour; a wilted one browned and limp.
            soft.Tint = data.Wilted ? new Color(0.58f, 0.52f, 0.42f)
                      : data.Potency <= 1 ? new Color(0.9f, 0.92f, 0.74f)
                      : data.Potency >= 3 ? Color.white : new Color(0.96f, 0.97f, 0.9f);
            if (data.Wilted) { soft.DrawScale = 0.86f; soft.Curl = -0.08f; }

            grab = soft.gameObject.AddComponent<Grabbable2D>();
            tipGrab = soft.Tip.gameObject.AddComponent<Grabbable2D>();
            if (onReleased != null) { grab.OnReleased += onReleased; tipGrab.OnReleased += onReleased; }
            return soft;
        }

        // ------------------------------------------------------------------ input

        private void Update()
        {
            if (AlchemistsArsenal.Core.TimeControl.Paused) return;   // the pause menu: nothing here moves or reads the pointer
            float dt = Time.deltaTime;
            _strikeCooldown -= dt;
            BindNext();
            // The kiln's basket is still on its way: this bench shows its basket only once that animation is over.
            var kiln = ShopWorld.Instance != null ? ShopWorld.Instance.Kiln : null;
            if (kiln != null && kiln.BasketLeaving)
            {
                if (_basket != null && _basket.Back.enabled) _basket.SetVisible(false);
                _waitedForKiln = true;
            }
            else
            {
                if (_waitedForKiln) { _waitedForKiln = false; ShowBasket(); }
                ArriveNext(dt);
            }
            UpdatePressHint();
            DrawStrikeDial();
            if (_rack != null) _rack.Tick(dt, Attended ? Pointer.World(_cam) : (Vector2?)null);
            if (Crusher) DriveCrusher(dt);
            if (!Attended) { if (!Crusher) EndLift(); Hovered = null; return; }

            Vector2 p = Pointer.World(_cam);
            Grabbable2D under = _grabber != null ? _grabber.Pick(p) : null;
            Hovered = null;
            foreach (var l in _leaves) if (l.Owns(under)) Hovered = l;

            // Hold on the mortar (not on something grabbable) to lift the pestle.
            bool onMortar = Vector2.Distance(p, MortarWorld) < 1.35f * Shrink;
            if (Crusher) return;   // the machine's ram, not a hand's pestle
            if (Pointer.PressedThisFrame && onMortar && under == null && _grabber.Held == null) BeginLift();
            if (_lift != null)
            {
                if (!Pointer.Held) EndLift();
                else StepLift(dt);
            }
        }

        /// <summary>
        /// The crusher's cycle, the hand's press done by the machine: bring the ram over
        /// the bowl, set it on the mix, raise it until it would land at the ideal speed,
        /// drop it, wait for the blow; three times. Between orders it hangs parked.
        /// </summary>
        private void DriveCrusher(float dt)
        {
            BrewMixture mix = Mix;
            bool work = Order != null && mix != null && mix.AllLeavesIn && !mix.Ground && StrikesLeft > 0;
            if (_crusherWait > 0f)
            {
                _crusherWait -= dt;
                // The blow has landed (it spent the arming): let the leaves settle, then go again.
                if (!_strikeArmed && _crusherWait > 0.8f) _crusherWait = 0.8f;
                return;
            }
            if (!work) { Park(); return; }
            if (_lift == null || _parked) { if (_lift != null) Destroy(_lift); _lift = null; BeginLift(); return; }
            if (LiftReady && PredictedStrikeSpeed >= IdealStrike) { EndLift(); _crusherWait = 1.5f; return; }
            StepLift(dt);
        }

        /// <summary>Hang the ram above the bowl, clear of the leaves going in.</summary>
        private void Park()
        {
            if (_pestle == null) return;
            if (_lift == null) { BeginLift(); _strikeArmed = false; }
            if (_lift == null) return;
            _parked = true;
            _lift.target = new Vector2(MortarWorld.x, MortarWorld.y + HangAbove + ParkAbove);
        }

        /// <summary>One frame of a held lift: over the bowl, down onto the mix, then up.</summary>
        private void StepLift(float dt)
        {
                {
                    // First bring the pestle over the bowl and let it steady; only then
                    // does the held press start raising it. Lifting while it was still
                    // swinging in from the side put that sideways speed into the strike.
                    float hold = HoldY;
                    bool steady = Mathf.Abs(_pestle.position.x - MortarWorld.x) < 0.12f * Shrink
                                  && _pestle.linearVelocity.sqrMagnitude < 0.3f * 0.3f;
                    if (!_overBowl)
                    {
                        // Up first, then across: pulled diagonally, the pestle dragged
                        // along the mortar's rim and friction pinned it there.
                        float head = _pestle.position.y - PestleHalfLength;
                        bool clear = head > RimTopY + 0.1f;
                        _lift.target = new Vector2(clear ? MortarWorld.x : _pestle.position.x, hold);
                        _steadyFor = steady ? _steadyFor + dt : 0f;
                        if (_steadyFor > 0.15f)
                        {
                            _overBowl = true;
                            _steadyFor = 0f;
                            _restY = RestOnMixY;
                        }
                    }
                    else if (!LiftReady)
                    {
                        // Then down onto the mix, the way a hand sets a pestle in the bowl
                        // before raising it: the stroke starts from rest, at no speed at all.
                        // The rest point follows leaves that settle lower, never ones the
                        // head nudges up, so it cannot chase them or stop short of them.
                        _restY = Mathf.Min(_restY, RestOnMixY);
                        _lift.target = new Vector2(MortarWorld.x, _restY);
                        bool resting = Mathf.Abs(_pestle.position.y + PestleAnchor - _restY) < 0.06f;
                        _steadyFor = steady && resting ? _steadyFor + dt : 0f;
                        if (_steadyFor > 0.1f) LiftReady = true;
                    }
                    else
                    {
                        _liftHeight = Mathf.Min(MaxLift, _liftHeight + LiftRate * dt);
                        _lift.target = new Vector2(MortarWorld.x, _restY + _liftHeight);
                    }
                }
        }

        private float _steadyFor, _restY;
        /// <summary>The held pestle has come over the bowl and is being set down onto the mix.</summary>
        private bool _overBowl;
        /// <summary>The lift joint's anchor, above the pestle's centre.</summary>
        private static readonly float PestleAnchor = 0.9f * Shrink;
        /// <summary>
        /// The lift joint's target that rests the pestle's head just on top of the mix: down
        /// by however far the head can still fall (the same cast the dial reads), so a stroke
        /// starts from nothing on the needle.
        /// </summary>
        private float RestOnMixY => _pestle.position.y + PestleAnchor - Mathf.Max(0f, FirstContactDrop() - 0.02f);

        /// <summary>True once a held press has the pestle steady over the bowl and rising.</summary>
        public bool LiftReady { get; private set; }

        private void BeginLift()
        {
            if (_pestle == null || _pestleGrab.IsHeld) return;
            _pestle.rotation = 0f;
            _pestle.angularVelocity = 0f;
            _lift = _pestle.gameObject.AddComponent<TargetJoint2D>();
            _lift.autoConfigureTarget = false;
            _lift.anchor = new Vector2(0f, PestleAnchor);
            _lift.frequency = 5f;
            _lift.dampingRatio = 1f;
            _lift.maxForce = 250f;
            _liftHeight = 0f;
            _steadyFor = 0f;
            _overBowl = false;
            LiftReady = false;
            _strikeArmed = true;
            _parked = false;
            _lift.target = new Vector2(_pestle.position.x, HoldY);
        }

        /// <summary>Let go: the joint goes and gravity takes the pestle down into the bowl.</summary>
        /// <summary>What the dial read the moment the pestle was let go (0 if it was not rising yet).</summary>
        public float ReleasePrediction { get; private set; }

        /// <summary>How far the dial expected the pestle to fall from where it was let go (m).</summary>
        public float ReleaseDrop { get; private set; }

        /// <summary>How far the pestle really fell before the last strike (m); differs from <see cref="ReleaseDrop"/> when a leaf moved under it. NaN for a strike that did not follow a lift.</summary>
        public float LastStrikeFall { get; private set; }

        private float _releaseY = float.NaN;

        private void EndLift()
        {
            if (_lift == null) return;
            ReleasePrediction = LiftReady ? PredictedStrikeSpeed : 0f;
            ReleaseDrop = LiftReady ? FirstContactDrop() : 0f;
            _releaseY = _pestle.position.y;
            Destroy(_lift);
            _lift = null;
            LiftReady = false;
            _overBowl = false;
            _liftHeight = 0f;
            _pestle.angularVelocity = 0f;
        }

        private void OnLeafReleased(Grabbable2D g)
        {
            // Let go anywhere (even high above the bowl): it is still the player's leaf while it falls in.
            foreach (var l in _leaves)
                if (l.Owns(g) && !l.InBowl) { l.Own = true; l.ThrownUntil = Mathf.Max(l.ThrownUntil, Time.time + 1.5f); }
            // A quick click with no drag tosses the leaf into the mortar instead: the
            // one-click way to play, and exactly the same physics as a throw.
            foreach (var l in _leaves)
                if (l.Owns(g) && l.Body.linearVelocity.sqrMagnitude > 9f) Throw(l);   // flicked
            if (g != _pressed) return;
            _pressed = null;
            bool click = Time.time - _pressTime < 0.3f && Vector2.Distance(Pointer.World(_cam), _pressAt) < 0.2f;
            if (!click) return;
            foreach (var l in _leaves)
                if (l.Owns(g) && !l.InBowl) Toss(l);
        }

        /// <summary>Throw <paramref name="leaf"/> on a ballistic arc that lands in the bowl.</summary>
        public void Toss(Leaf leaf)
        {
            if (leaf == null || leaf.Body == null || leaf.InBowl) return;
            if (!leaf.Arrived) return;
            // Aim at a different part of the bowl for each leaf so they sit side by
            // side instead of landing on each other.
            int inBowl = 0;
            foreach (var l in _leaves) if (l.InBowl) inBowl++;
            float[] spread = { -0.45f, 0.45f, 0f, -0.2f, 0.2f };
            Launch(leaf, MortarWorld + new Vector2(spread[inBowl % spread.Length], 0.1f) * Shrink, high: true);
        }

        /// <param name="ghost">Passes through what it meets until just before it lands (a leaf tipped from the basket must not knock one the player has thrown).</param>
        private void Launch(Leaf leaf, Vector2 to, bool high, bool ghost = false)
        {
            Vector2 from = leaf.Body.position;
            Vector2 g = Physics2D.gravity * leaf.Body.gravityScale;
            // Fast enough to reach from anywhere on the bench: the slowest throw that
            // carries a distance d is sqrt(g d) at 45 degrees; a margin over that lets
            // the solver pick the high arc, which drops into the bowl from above.
            float d = Vector2.Distance(from, to);
            float speed = Mathf.Max(ghost ? 3.5f : 7.2f, Mathf.Sqrt(g.magnitude * d) * 1.2f);
            Vector2 v = BallisticSolver.TrySolveArc(from, to, speed, g, high, out Vector2 arc)
                ? arc : BallisticSolver.SolveLob(from, to, speed, g);
            // Thrown on the next physics step, not from the click's frame.
            float fall = Mathf.Abs(g.y);
            float flight = (v.y + Mathf.Sqrt(Mathf.Max(0f, v.y * v.y + 2f * fall * (from.y - to.y)))) / Mathf.Max(0.01f, fall);   // up and down again to the target
            Throw(leaf, flight + 0.3f);
            leaf.Soft.Loose = true;   // the leaves lying on it would take the speed it needs to arrive
            leaf.RisingUntil = Time.time + (ghost ? Mathf.Max(0.2f, flight - 0.02f) : 0.2f);
            _impulses.Add(leaf.Body, v * leaf.Body.mass, resetVelocity: true);
            _impulses.Add(leaf.Soft.Tip, v * leaf.Soft.Tip.mass, resetVelocity: true);
            AudioManager.Play(Sfx.Tab);
        }

        /// <summary>It flies as thrown, clear of the air, until it comes down or <paramref name="seconds"/> have passed.</summary>
        private static void Throw(Leaf leaf, float seconds = 1.6f)
        {
            leaf.Own = true;
            leaf.ThrownUntil = Time.time + seconds;
            leaf.Soft.InAir = false;
        }

        // --------------------------------------------------------------- physics

        private readonly ImpulseQueue _impulses = new ImpulseQueue();

        private void FixedUpdate()
        {
            _impulses.Flush();
            float dt = Time.fixedDeltaTime;
            Vector2 bowl = MortarWorld;
            foreach (var l in _leaves)
            {
                if (l.Body == null || !l.Arrived) continue;
                Vector2 p = l.Body.position;

                // Off the bench entirely: it goes back where it was.
                if (p.y < transform.position.y + BenchTopY - 2.5f)
                {
                    l.Soft.Place(l.Home);
                    continue;
                }
                if (l.InBowl) continue;

                // Anywhere inside the bowl up to its rim counts, including resting on
                // top of the leaves already in it (the third leaf never touches the floor).
                bool inside = Mathf.Abs(p.x - bowl.x) < 0.95f * MortarScale && p.y > bowl.y - 0.6f * Shrink && p.y < RimTopY + 0.3f * Shrink;
                // The bowl's grit stops a round leaf rocking back and forth in it like
                // a pendulum (it never counted as settled otherwise).
                l.Soft.SetDamping(inside ? 3.5f : 0.02f, inside ? 4f : 1.2f);
                if (inside || Time.time > l.ThrownUntil) l.Soft.InAir = true;
                if (l.RisingUntil > 0f && Time.time > l.RisingUntil) { l.RisingUntil = 0f; l.Soft.Loose = false; }
                bool held = l.Grab.IsHeld || l.TipGrab.IsHeld;
                if (held) l.Own = true;
                else if (!inside && Time.time > l.ThrownUntil) l.Own = false;
                bool still = l.Body.linearVelocity.sqrMagnitude < 0.45f * 0.45f && !held;
                l.StillFor = inside && still ? l.StillFor + dt : 0f;
                if (l.StillFor < 0.25f) continue;
                // Knocked in by another leaf's toss: it is not added to the mix. It hops out of the bowl, back toward the bench.
                if (l.Own) Settle(l);
                else
                {
                    l.StillFor = 0f;
                    Vector2 back = new Vector2(Mathf.Sign(l.Home.x - p.x) * 0.6f, 1f).normalized;
                    l.Body.AddForce(back * 5f * l.Body.mass, ForceMode2D.Impulse);
                }
            }
        }

        // ------------------------------------------------------------------ view

        /// <summary>
        /// How much of the bowl's physical depth shows through its mouth. The mortar is
        /// drawn in three-quarter view, so its inside is foreshortened: a leaf lying on
        /// the floor of the (side-on, physical) bowl is seen just inside the mouth,
        /// its lower half behind the near lip. Drawn where the body really was, it hung
        /// in the middle of the belly, painted over the bowl's front.
        /// </summary>
        private const float DepthShown = 0.45f;   // deep enough that a resting leaf lies at the bottom, not mid-bowl

        /// <summary>Where something at physical point <paramref name="world"/> is drawn (the bowl's inside is foreshortened).</summary>
        public Vector2 ToView(Vector2 world)
        {
            float rim = RimTopY;
            float bowlX = transform.position.x + MortarLocal.x;
            if (world.y >= rim || Mathf.Abs(world.x - bowlX) > 1.1f * MortarScale) return world + Vector2.up * BowlLift(world);
            return new Vector2(world.x, rim - (rim - world.y) * DepthShown);
        }

        /// <summary>True when <paramref name="leaf"/> is drawn inside the bowl's mouth (the playtest checks it).</summary>
        public bool ShowsInBowl(Leaf leaf)
        {
            if (leaf == null || leaf.Soft == null) return false;
            Vector2 at = leaf.Soft.DrawnAt;
            float baseY = transform.position.y + MortarLocal.y;
            float lip = baseY + ShopArt.MortarLipLocalY * MortarScale;
            float halfMouth = 13.5f / ShopArt.PPU * MortarScale;
            return at.y > lip - 0.35f && at.y < lip + 0.9f && Mathf.Abs(at.x - (transform.position.x + MortarLocal.x)) < halfMouth;
        }

        private void LateUpdate()
        {
            DrawStrike();
            DrawBowls();
        }

        /// <summary>A blow has weight: the bowl gives and comes back, the pestle grinds a little into the leaves.</summary>
        private void DrawStrike()
        {
            _recoil = SettingsService.ReduceMotion ? 0f : Mathf.MoveTowards(_recoil, 0f, Time.deltaTime * 3f);
            float k = _recoil * _recoil;
            foreach (Transform part in _bowlArt)
            {
                if (part == null) continue;
                part.localPosition = new Vector3(0.02f * k * Mathf.Sin(Time.time * 60f), 0f, 0f);
                part.localScale = new Vector3(1f + 0.03f * k, 1f - 0.05f * k, 1f);
            }
            if (_pestleArt != null)
            {
                _pestleArt.localRotation = Quaternion.Euler(0f, 0f, Crusher ? 0f : 7f * k * Mathf.Sin(Time.time * 24f));
                _pestleArt.localScale = new Vector3(MortarScale * (1f + 0.05f * k), MortarScale * (1f - 0.06f * k), 1f);
            }
        }

        /// <summary>The struck leaves break up: bits fly, the whole leaves go, the mash takes their place.</summary>
        private void Crush(Vector2 at, float force)
        {
            _recoil = Mathf.Clamp01(0.45f + force);
            float done = 1f - StrikesLeft / (float)QualityBudget.GrindStrikes;
            if (_mash != null && Mix != null)
            {
                MaltShared.SetArt(_mash, ShopArt.Mash(Mix.Recipe.Result));
                _mash.enabled = true;
                _mash.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.6f, 1f, done));
                _mash.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 0.92f, done);
            }
            if (SettingsService.ReduceMotion || VfxWorld.Active == null) return;
            foreach (var l in _leaves)
            {
                if (!l.InBowl || l.Body == null) continue;
                for (int i = 0; i < 3; i++)
                {
                    float side = VfxWorld.Active.Random01() - 0.5f;
                    var bit = DebrisPiece.Spawn(transform, LeafArt(l.Data.Element), ToView(at) + new Vector2(side * 0.9f * Shrink, 0.15f), 15,
                        new Vector2(side * 3.4f, 2.2f + 2.4f * force * VfxWorld.Active.Random01()), side * 3f, 0.7f);
                    if (bit != null) bit.transform.localScale *= 0.16f / Mathf.Max(0.01f, LeafArt(l.Data.Element).bounds.size.y);
                }
            }
        }

        /// <summary>A leaf came to rest in the bowl: it is in the mix now, for better or worse.</summary>
        private void Settle(Leaf leaf)
        {
            leaf.InBowl = true;
            leaf.Grab.Release();
            leaf.TipGrab.Release();
            leaf.Grab.CanGrab = leaf.TipGrab.CanGrab = false;

            var order = Order;
            BrewMixture mix = Mix;
            if (order == null || mix == null || mix.AllLeavesIn)
            {
                SetReaction(order == null ? "No order is waiting at this bench yet — take a job at the Counter." : "The mortar is full already.",
                    UI.UITheme.TextMid);
                Changed?.Invoke();
                return;
            }

            HerbData ing = leaf.Data;
            bool onCue = mix.IsNextStep(ing.Element);
            bool inRecipe = Array.IndexOf(mix.Recipe.Steps, ing.Element) >= 0;
            mix.Added.Add(ing.Element);

            if (onCue)
            {
                int gain = QualityBudget.LeafOnCue(ing.Potency, ing.Wilted);
                order.ApplyBonus(gain, "Prep", $"{ing.DisplayName} in on cue (+{gain})");
                SetReaction($"{ing.DisplayName} goes in cleanly.", UI.UITheme.Ok);
            }
            else if (inRecipe)
            {
                int gain = QualityBudget.LeafOutOfOrder(ing.Potency, ing.Wilted);
                order.ApplyBonus(gain, "Prep", $"{ing.DisplayName} — right leaf, out of order (+{gain})");
                SetReaction($"{ing.DisplayName} belongs here, just not yet.", UI.UITheme.Candle);
            }
            else
            {
                int loss = QualityBudget.WrongLeaf(ing.Potency);
                string reaction = RecipeBook.Reaction(mix.Recipe.Result, ing.Element);
                order.ApplyDeduction(loss, "Prep", $"{ing.DisplayName} — {reaction}");
                SetReaction($"{ing.DisplayName}: {reaction}", UI.UITheme.Danger);
            }

            if (VfxWorld.Active != null)
                VfxWorld.Active.Burst(ToView(leaf.Body.position), PixelArt.Element(ing.Element), 8, 1.6f, 0.08f, 0.4f);
            AudioManager.Play(onCue || inRecipe ? Sfx.Confirm : Sfx.Deny);

            // The last leaf in: say what comes next, loudly, on the bench itself.
            if (mix.AllLeavesIn)
            {
                SetReaction("All the leaves are in. Now PRESS AND HOLD on the bowl to lift the pestle — let go to smash them.",
                    UI.UITheme.CandleHot);
                if (VfxWorld.Active != null)
                    VfxWorld.Active.Flash(MortarWorld + Vector2.up * 0.9f, new Color(1f, 0.85f, 0.45f, 0.6f), 1.6f, 0.35f);
                AudioManager.Play(Sfx.Chime);
            }
            Changed?.Invoke();
        }

        /// <summary>The pestle (or anything) hit the bowl. Only the pestle's hits are strikes.</summary>
        private void OnBowlImpact(ImpactSensor2D sensor, Impact hit)
        {
            if (_strikeCooldown > 0f) return;
            // Only a blow landed in the bowl counts, not the pestle knocking the bench.
            bool inBowl = Mathf.Abs(hit.Point.x - MortarWorld.x) < 1.3f * Shrink && hit.Point.y < RimTopY + 0.15f
                          && hit.Point.y > transform.position.y + MortarLocal.y;
            if (!inBowl) return;
            // Knocks while the held press is still lifting it are not strikes: a
            // pestle let go of (or swung down by hand) is.
            if (_lift != null) return;
            var order = Order;
            BrewMixture mix = Mix;
            if (order == null || mix == null || mix.Ground) return;
            if (!mix.AllLeavesIn)
            {
                SetReaction("Add every leaf before you start grinding.", UI.UITheme.TextMid);
                Changed?.Invoke();
                return;
            }
            if (StrikesLeft <= 0 || !_strikeArmed) return;

            _strikeArmed = false;     // the next strike needs the next lift
            _strikeCooldown = 0.4f;
            LastStrikeWith = $"{(hit.Other != null ? hit.Other.name : "?")} at ({hit.Point.x:0.00}, {hit.Point.y:0.00}), " +
                             $"pestle v {_pestle.linearVelocity.y:0.00}, {CountInBowl()} leaves in the bowl";
            float band = CurrentBand;
            float speed = hit.Vertical;   // how fast the pestle was falling when it touched: the one number
            // A blow is only known to the nearest physics step, so the dial and the ledger can land on
            // either side of one. Within a step of each other they are the same blow: it reads as the dial did.
            if (Mathf.Abs(speed - ReleasePrediction) <= Mathf.Abs(Physics2D.gravity.y) * Time.fixedDeltaTime + 0.01f) speed = ReleasePrediction;
            LastStrikeSpeed = speed;
            LastStrikeFall = _releaseY - _pestle.position.y;   // NaN unless this strike follows a lift
            _releaseY = float.NaN;
            StrikesLeft--;
            float off = Mathf.Abs(speed - IdealStrike);
            bool clean = off <= band;

            if (clean)
            {
                bool perfect = QualityBudget.InGreen(off / band);
                int gain = perfect ? QualityBudget.StrikeMax : QualityBudget.StrikeMin;
                order.ApplyBonus(gain, "Prep", $"{(perfect ? "Perfect" : "Clean")} strike at {Mps(speed)} (+{gain})");
                SetReaction(perfect ? $"Perfect strike — {Mps(speed)}." : $"Clean strike — {Mps(speed)}. Dead on the green pays more.", UI.UITheme.Ok);
                AudioManager.Play(Sfx.Seal);
                CrushBurst(hit.Point, 12);
                CameraRig.Shake(0.08f);
            }
            else if (speed < IdealStrike)
            {
                order.ApplyDeduction(QualityBudget.StrikeMiss, "Prep", $"Too soft ({Mps(speed)}) — barely bruised it");
                SetReaction($"Too soft — {Mps(speed)}. Lift it higher before you let go.", UI.UITheme.Danger);
                AudioManager.Play(Sfx.Deny);
                CrushBurst(hit.Point, 4);
            }
            else
            {
                order.ApplyDeduction(QualityBudget.StrikeMiss, "Prep", $"Too hard ({Mps(speed)}) — the mix jumped out");
                SetReaction($"Too hard — {Mps(speed)}. Some of it jumped the bowl.", UI.UITheme.Danger);
                AudioManager.Play(Sfx.Deny);
                PopOut();
                CameraRig.Shake(0.18f);
            }

            foreach (var l in _leaves)
                if (l.InBowl && l.Soft != null)
                {
                    l.Soft.DrawScale *= 0.72f;   // broken up a little more; the mash is what is left of it
                    Color c = l.Soft.Tint; c.a *= 0.75f; l.Soft.Tint = c;
                }
            Crush(hit.Point, Mathf.Clamp01(speed / DialMax));

            if (StrikesLeft <= 0) FinishMix(order, mix);
            Changed?.Invoke();
        }

        private int CountInBowl()
        {
            int n = 0;
            foreach (var l in _leaves) if (l.InBowl && l.Body != null) n++;
            return n;
        }

        private void CrushBurst(Vector2 at, int n)
        {
            if (_rack != null) _rack.Shake(n * 0.08f);
            if (VfxWorld.Active == null || Mix == null) return;
            Color c = PixelArt.Element(Mix.Recipe.Result);
            VfxWorld.Active.Burst(ToView(at) + Vector2.up * 0.2f, c, n, 2.4f, 0.08f, 0.45f);
        }

        /// <summary>A too-hard strike throws a crushed leaf clean out of the bowl.</summary>
        private void PopOut()
        {
            foreach (var l in _leaves)
            {
                if (!l.InBowl || l.Body == null) continue;
                Throw(l);
                foreach (Rigidbody2D half in new[] { l.Body, l.Soft.Tip }) _impulses.Add(half, new Vector2(-1.2f, 4.6f) * half.mass);
                break;
            }
        }

        /// <summary>
        /// Settle the mixture: score it and send the order on to the Cauldron. The mash
        /// waits for the pot there: the cauldron takes it up (the band width it earned,
        /// the leaves falling in) when it takes up this order, which may be after
        /// someone else's brew is done with it.
        /// </summary>
        private void FinishMix(ActiveOrder order, BrewMixture mix)
        {
            mix.Ground = true;
            MixOutcome outcome = mix.Evaluate();
            int delta = RecipeBook.QualityDelta(outcome);
            if (delta > 0) order.ApplyBonus(delta, "Prep", $"{outcome} mix — {mix.Recipe.Name}");
            else if (delta < 0) order.ApplyDeduction(-delta, "Prep", $"{outcome} mix — {mix.Recipe.Name}");

            foreach (var l in _leaves)
            {
                if (!l.InBowl || l.Body == null) continue;
                if (VfxWorld.Active != null) VfxWorld.Active.Puff(ToView(l.Body.position), new Color(0.7f, 0.65f, 0.6f, 0.35f), 3, 0.2f, 0.3f);
                Destroy(l.Body.gameObject);
                l.Body = null;
            }
            _leaves.RemoveAll(l => l.Body == null);

            if (CraftingManager.Instance != null) CraftingManager.Instance.Advance(order);
            _lingerUntil = Time.time + 1.5f;

            SetReaction(RecipeBook.Describe(outcome),
                outcome == MixOutcome.Perfect ? UI.UITheme.Ok
                : outcome == MixOutcome.Close ? UI.UITheme.Candle : UI.UITheme.Danger);
            AudioManager.Play(outcome >= MixOutcome.Close ? Sfx.Chime : Sfx.Deny);
        }

        private void SetReaction(string text, Color color)
        {
            Reaction = text;
            ReactionColor = color;
        }

        /// <summary>The best leaf on the bench for <paramref name="element"/> (for hints and the playtest).</summary>
        public Leaf BestLeafFor(ElementType element)
        {
            Leaf best = null;
            foreach (var l in _leaves)
            {
                if (l.Body == null || l.InBowl || !l.Arrived || l.Data.Element != element) continue;
                if (best == null || Score(l) > Score(best)) best = l;
            }
            return best;
            int Score(Leaf x) => x.Data.Potency * 2 - (x.Data.Wilted ? 3 : 0);
        }
    }
}
