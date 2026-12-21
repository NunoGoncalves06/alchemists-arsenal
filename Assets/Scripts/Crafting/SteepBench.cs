using System;
using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Audio;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Data;
using AlchemistsArsenal.PhysicsKit;
using AlchemistsArsenal.Systems;
using AlchemistsArsenal.Vfx;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// The Steep bench, first after the Counter: the grain a potion is built on is woken
    /// here the way a brewer wakes barley, then sent on to the Kiln bench to be dried.
    /// Every step only follows the one before (<see cref="SteepStep"/>).
    /// <list type="number">
    /// <item><b>Steep.</b> Hold on the sack: it swings over the jar and barley trickles
    /// down the neck. The water is a <see cref="BuoyancyEffector2D"/>: sound grain sinks,
    /// empty husks float; skim them off (click them) before the soak ends. Pour to the
    /// line, set the lid on, and the soak runs by itself.</item>
    /// <item><b>Germinate.</b> The water drains and the grain sprouts on the clock.
    /// Halfway the bed starts to mat: turn it once (click the jar).</item>
    /// <item><b>Scoop.</b> Sprouted, drag the fresh leaves from the jar into the sack for
    /// the kiln: the order leaves this bench for the Kiln bench.</item>
    /// </list>
    /// This bench holds one order at a time and scores only what happens at it (station
    /// "Steep"). The Steeping Vat runs the steep itself: it seals at the line,
    /// skims the husks and turns the bed, and the player only pours the grain in and
    /// takes the malt out into its basket.
    /// </summary>
    public class SteepBench : MonoBehaviour
    {
        public static SteepBench Instance { get; private set; }

        public const string Station = "Steep";
        public const float BenchTopY = -1.9f;
        public const float JarScale = 1.3f;
        private const float SackPegScale = 1.1f;
        /// <summary>The handful in the hand bunches round the pointer (<see cref="Bunch"/>): 0.12 a step out, and a seed lies as long as its swollen body.</summary>
        private const float BunchStep = 0.12f;
        public static float HandWidth => 2f * (BunchStep * Mathf.Sqrt(QualityBudget.GrainTarget - 1) + 0.5f * MaltShared.SeedSize(Combat.ElementType.Nature).x * MaltShared.ArtScale * MaltShared.SwellMax);
        /// <summary>The basket is drawn so a whole handful lies inside it with 15% to spare.</summary>
        public static float KilnSackScale => BasketView.ScaleToHold(HandWidth * 1.15f);
        private static readonly Vector2 JarLocal = new Vector2(-1.2f, BenchTopY);
        private static readonly Vector2 SackHookLocal = new Vector2(-4.2f, 3.0f);
        private static readonly Vector2 KilnSackLocal = new Vector2(3.3f, BenchTopY);   // clear of the bench's far end

        /// <summary>The steep's water line, in jar art rows.</summary>
        public const int WaterRow = 12;
        private const float PourRate = 7f;
        private const float SoakSeconds = 6f;
        /// <summary>How long the grain sprouts, in seconds: the bed can be turned from <see cref="TurnFrom"/> and mats at <see cref="TurnBy"/> of it.</summary>
        public const float GerminateSeconds = 10f;
        public const float TurnFrom = 0.40f, TurnBy = 0.85f;
        private const float TurnMid = (TurnFrom + TurnBy) * 0.5f, TurnHalf = (TurnBy - TurnFrom) * 0.5f;
        private const float GreenGrace = 10f, OverModifiedEvery = 4f;
        private const int OrderBack = 9, OrderWater = 12, OrderFront = 16;

        private readonly List<Grain> _tub = new List<Grain>();

        private Camera _cam;
        private Transform _jar, _kilnSack;
        private SeedSack _sack;
        private BasketView _basket;
        private const float BasketStays = 3.4f, BasketExit = 1.1f;
        // It slides all the way to the kiln's rack, where the kiln's own basket takes over (KilnBench hides that one till then).
        private static float BasketExitX => Core.ShopWorld.BenchCentres[2].x - Core.ShopWorld.BenchCentres[1].x + KilnBench.RackSlotX(0, 1) - KilnSackLocal.x;

        /// <summary>The planted basket has not reached the kiln's rack yet (still on this bench, or sliding there).</summary>
        public bool BasketOnItsWay => !_basketTaken && _basketKinds.Count > 0;
        private Vector3 _basketHome;
        private float _plantedFor;
        private bool _basketTaken = true;   // the basket starts empty, and is empty again for the next jar
        private SpriteRenderer _water;
        private Collider2D _steepCollider;
        private int _waterLevel = WaterRow, _poured;
        private float _pourDebt, _drainT = -1f, _greenFor, _overCharged;
        private int _overCharges;
        private bool _turned, _pointerPour;
        private Vector2 _sackGrab;        // where on the rope the sack was taken, from the pointer
        private Vector2 _sackPressed;
        private bool _sackDragged;

        // Hands on the bench: the lid, or a scoop of fresh leaves.
        private enum Carry { None, Lid, Malt }
        private Carry _carry;
        /// <summary>The lid or the malt is in the hand.</summary>
        public bool Carrying => _carry != Carry.None;
        private Transform _lid;
        // Seeds out of the jar: in the hand, or on their way back down the neck.
        private readonly List<Grain> _hand = new List<Grain>();
        private readonly List<Grain> _back = new List<Grain>();
        private sealed class BinTrip { public Grain G; public Vector2 From; public float T; }
        private readonly List<BinTrip> _toBin = new List<BinTrip>();   // skimmed husks on their way into the bin
        private int _binned;   // husks skimmed today
        private readonly List<Combat.ElementType> _basketKinds = new List<Combat.ElementType>();   // what the basket shows: outlives the jar's reset while it is carried off
        private readonly List<Combat.ElementType> _plantedKinds = new List<Combat.ElementType>();   // their plants, in the order planted
        private int _planted;           // sound seeds already in the basket, of the batch being moved
        private float _backWait;
        private BenchGauge _jarGauge;

        /// <summary>Where the lid waits beside the jar, and where it sits when the jar is steeping.</summary>
        public Vector2 LidHomeWorld => (Vector2)transform.position + new Vector2(-3.65f, BenchTopY + 0.02f);
        public Vector2 JarMouthWorld => _jar != null ? JP(MaltArt.JarW * 0.5f, 1f) : (Vector2)transform.position;
        public Vector2 LidWorld => _lid != null ? (Vector2)_lid.position : LidHomeWorld;
        /// <summary>The sack the fresh leaves are scooped into, for the kiln.</summary>
        public Vector2 KilnSackWorld => _kilnSack != null ? (Vector2)KilnSackBounds.center
                                                          : (Vector2)transform.position + KilnSackLocal + new Vector2(0f, SackHeight * KilnSackScale * 0.5f);

        /// <summary>The sack art's height at scale 1, below its hook.</summary>
        private const float SackHeight = 25f / MaltArt.PPU;

        /// <summary>A short line about what the bench wants next, for the station's caption.</summary>
        public string Hint
        {
            get
            {
                ActiveOrder tub = TubOrder;
                SteepStep step = tub != null ? tub.steepStep : SteepStep.Waiting;
                if (TurnDue && !Vat) return "The roots are tangling. Click the jar to shake them loose.";
                if (CanScoop && _planted > 0) return $"{GoodInJar + SoundIn(_hand) + SoundIn(_back)} seeds still to go into the basket.";
                if (CanScoop) return Vat ? "Sprouted. Drag the seeds from the vat into the basket."
                                         : "Sprouted. Drag the seeds from the jar into the basket.";
                if (Vat && tub != null && step == SteepStep.Filling) return "Hold on the sack to pour. The vat seals itself at the line.";
                if (Vat && tub != null && step == SteepStep.Soaking) return "The vat is skimming off the empty husks.";
                if (tub != null && step == SteepStep.Germinating)
                    return SproutingHint(Vat, TurnPending && Data.Complexity.TurningOn(Data.Complexity.Level()));
                if (tub != null && step == SteepStep.Filling)
                    return LineReached
                        ? "That's the line. Drag the lid onto the jar."
                        : "Hold on the sack to pour seeds into the jar.";
                if (tub != null && step == SteepStep.Soaking)
                    return HusksInJar > 0 ? "Click the floating husks to skim them." : "Soaking.";
                return "";
            }
        }

        /// <summary>What the bench says while the grain sprouts. It never sends the player away from the jar.</summary>
        public static string SproutingHint(bool vat, bool turning) =>
            vat ? "Sprouting. The vat turns the seeds itself."
            : turning ? "Sprouting. Stay close: the seeds will need turning."
            : "Sprouting.";

        /// <summary>
        /// The pour gauge's range and its green box, as fractions of the bar. A bare jar reads
        /// 0 to 1.6 targets with the good band in the middle; the vat's bar runs 0 to exactly
        /// the grains the machine needs, with a small box at the very end: fill the bar.
        /// </summary>
        public static (float full, float bandMin01, float bandMax01) FillGauge(bool vat)
        {
            float target = QualityBudget.GrainTarget, slack = QualityBudget.GrainSlack;
            if (vat) return (target, (target - 2f) / target, 1f);
            float full = target * 1.6f;
            return (full, (target - slack) / full, (target + slack * 2f) / full);
        }

        /// <summary>Where the green box is on the jar's gauge now (the playtest reads it).</summary>
        public Vector2 JarGaugeBand => _jarGauge != null ? new Vector2(_jarGauge.BandMin, _jarGauge.BandMax) : Vector2.zero;

        /// <summary>The jar has taken all its grain: the line the lid lesson is for.</summary>
        public static bool AtTheLine(SteepStep step, int goodInJar) =>
            step == SteepStep.Filling && goodInJar >= QualityBudget.GrainTarget;

        public bool LineReached => TubOrder != null && AtTheLine(TubOrder.steepStep, GoodInJar);

        // What the tutorial's spotlight is centred on: the art you can see.
        public Bounds SackBounds => MaltShared.FirstArtBounds(_sack != null ? _sack.transform : null);
        public Bounds LidBounds => MaltShared.FirstArtBounds(_lid);
        public Bounds JarBounds => MaltShared.FirstArtBounds(_jar);
        public Bounds KilnSackBounds => MaltShared.FirstArtBounds(_kilnSack);

        public bool Attended { get; set; }
        public bool PourHeld { get; set; }

        /// <summary>The order steeping, sprouting or green in the jar: always one at the Steep stage.</summary>
        private ActiveOrder _tubOrder;
        public ActiveOrder TubOrder
        {
            get
            {
                if (_tubOrder != null && CraftingManager.Instance != null && !CraftingManager.Instance.Holds(_tubOrder)) _tubOrder = null;   // replaced order
                return _tubOrder;
            }
            private set => _tubOrder = value;
        }

        public float SoakProgress01 { get; private set; }
        public float GerminateProgress01 { get; private set; }

        /// <summary>Sound grain in the jar (what "poured to the line" counts).</summary>
        public int GoodInJar { get; private set; }

        /// <summary>Husks still in the jar's water.</summary>
        public int HusksInJar { get; private set; }

        public bool TurnDue => TubOrder != null && TubOrder.steepStep == SteepStep.Germinating
                               && !_turned && GerminateProgress01 >= TurnFrom;

        /// <summary>The bed is sprouting and has not been turned yet (it will be due, or is).</summary>
        public bool TurnPending => TubOrder != null && TubOrder.steepStep == SteepStep.Germinating && !_turned;

        /// <summary>The jar and the gauge over it, in world space (what the turn lesson keeps lit).</summary>
        public Rect JarArea
        {
            get
            {
                if (_jar == null) return default;
                var jar = Rect.MinMaxRect(JarWorld.x - 1.5f, JP(0f, MaltArt.JarH).y, JarWorld.x + 1.5f, JP(0f, 1f).y);
                if (_jarGauge == null) return jar;
                Rect g = _jarGauge.WorldRect;
                return Rect.MinMaxRect(Mathf.Min(jar.xMin, g.xMin), Mathf.Min(jar.yMin, g.yMin),
                                       Mathf.Max(jar.xMax, g.xMax), Mathf.Max(jar.yMax, g.yMax));
            }
        }
        public bool CanSteep => TubOrder != null && TubOrder.steepStep == SteepStep.Filling && GoodInJar >= 4;
        /// <summary>The malt is sprouted and can be scooped for the kiln.</summary>
        public bool CanScoop => TubOrder != null && TubOrder.steepStep == SteepStep.Green;

        /// <summary>The steeping vat: seals at the line, skims and turns the bed by itself.</summary>
        public bool Vat => MaltShared.HasUpgrade(UpgradeCatalog.SteepingVat);

        /// <summary>How often the vat's strainer flicks a husk out.</summary>
        /// <summary>The skimmer arm's whole sweep, one husk from the water to over the rim: its crank turns once.</summary>
        private const float VatSkimEvery = 1.4f;   // one sweep of the sieve takes every floating husk
        private float _vatSkimT = -1f;   // seconds into the sweep, -1 at rest
        private Transform _vatGear, _vatPaddle;
        private Transform _armRoot, _armCrank;
        private SpriteRenderer _armArt;
        private float _stirT;
        private const float ArmScale = 0.5f;
        private Transform[] _armGears;
        private Vector2 _armHub, _armTip, _armFrom;
        private Grain _armHusk;   // the husk that started the sweep (kept out of the HUD's own skim)
        private readonly List<Grain> _armLoad = new List<Grain>();   // what the sieve has scooped this sweep
        private bool _sieveSwept;   // this soak's one sweep is done
        private int _sieveTries;   // sweeps this soak: a straggler gets two more at most, never an endless retry
        private bool _armCarrying;
        private float _armCrankDeg;
        public const int BinBackOrder = OrderBack, BinHuskOrder = OrderBack + 1, BinFrontOrder = OrderBack + 2, CarryOrder = 20, ArmOrder = OrderFront - 1;

        public Vector2 SackWorld => (Vector2)transform.position + SackHookLocal + new Vector2(0f, -1.2f);

        /// <summary>Where the grain leaves the sack while it is held over the jar: well above the rim, centred: the seeds fall in.</summary>
        private Vector2 SpoutWorld => JP(MaltArt.JarW * 0.5f, -10f);

        /// <summary>Where the skimmer arm lets a husk go: over the rim, beside the jar.</summary>
        private Vector2 ArmDrop => (Vector2)transform.position + new Vector2(1.3f, BenchTopY + 1.0f);

        // The husk bin stands bottom right of the bench's view, low enough that the morning HUD's bottom bar hides most of it (bar top is 12.5% up the screen).
        private static readonly Vector2 BinLocal = new Vector2(4.6f, -4.5f);
        private const float BinScale = 0.5f, BinMouthUp = 0.485f, BinFlight = 0.6f, BinDrop = 0.25f;
        public Vector2 BinMouthWorld => (Vector2)transform.position + BinLocal + new Vector2(0f, BinMouthUp);

        public Vector2 JarWorld => _jar != null ? JP(MaltArt.JarW * 0.5f, 20f) : (Vector2)transform.position;
        public IReadOnlyList<Grain> TubGrains => _tub;

        public event Action Changed;

        private void Awake() => Instance = this;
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

            _sack = SeedSack.Create(transform, SackHookLocal, BenchTopY);
            var peg = new GameObject("SackPeg");   // stays on the wall when the sack is lifted off to pour
            peg.transform.SetParent(transform, false);
            peg.transform.localPosition = SackHookLocal;
            MaltShared.AddArt(peg.transform, MaltArt.SackPeg(), 9, SackPegScale);

            BuildJar();
            BuildBin();

            // The basket the sprouted seeds are planted in, on the bench beside the jar. Empty until they are.
            var kilnSack = new GameObject("KilnSack");
            kilnSack.transform.SetParent(transform, false);
            kilnSack.transform.localPosition = KilnSackLocal + new Vector2(0f, SackHeight * 0.75f + 0.02f + 30f / MaltArt.PPU * (KilnSackScale - 0.75f));   // hangs from its hook: stand it on the bench
            _basket = BasketView.Create(kilnSack.transform, 10, KilnSackScale);
            _basket.Crossfade = true;
            _basketHome = kilnSack.transform.localPosition;
            ShopArt.AddShadow(transform, KilnSackLocal, 2.5f, 9, 0.14f);
            _kilnSack = kilnSack.transform;

            var lid = new GameObject("JarLid");
            lid.transform.SetParent(transform, false);
            lid.transform.position = LidHomeWorld;
            MaltShared.AddArt(lid.transform, MaltArt.JarLid(), OrderFront + 1, JarScale);
            _lid = lid.transform;

            // The instrument: grain against the line above the jar.
            _jarGauge = BenchGauge.Create(transform, JP(MaltArt.JarW * 0.5f, 1f) + new Vector2(0f, 0.75f), 2.2f, false, 30, name: "JarGauge");
        }

        /// <summary>Jar art pixel (x right, y down from its top) to world.</summary>
        private Vector2 JP(float px, float py) => (Vector2)_jar.position + JarOffset(px, py);

        /// <summary>Jar art pixel (x right, y down from its top) as an offset from the jar's pivot (bottom middle), in world units.</summary>
        public static Vector2 JarOffset(float px, float py) =>
            new Vector2((px - MaltArt.JarW * 0.5f) / MaltArt.PPU, (MaltArt.JarH - py) / MaltArt.PPU) * JarScale;

        // The hollow of the jar in art pixels: the inner wall, the top of its thick base, the round of its corners.
        private const float GlassLeft = 3f, GlassFloor = 31.6f, GlassBend = 6.5f;

        /// <summary>
        /// Where the root (stages 1-3) and the first leaves (stage 3) of a seed's picture reach, in sixteenths of a unit,
        /// each with a body under it. The seed's own ends come from its body, which is each plant's own size.
        /// </summary>
        private static readonly Vector2[][] SproutTips =
        {
            new Vector2[0],
            new[] { new Vector2(-5.2f, -1f) },
        };

        /// <summary>
        /// How far a seed's picture must move to lie wholly inside the glass, in world units.
        /// <paramref name="at"/> is the seed from the jar's pivot (bottom middle), <paramref name="scale"/> its picture's size,
        /// <paramref name="body"/> its unswollen body (<see cref="MaltShared.Grain.Size"/>).
        /// Zero when the bodies under the picture keep it in: what the tests and the playtest check.
        /// </summary>
        public static Vector2 IntoGlass(Vector2 at, float degrees, float scale, int sprout, Vector2 body)
        {
            const float px = JarScale / MaltArt.PPU;
            float side = (MaltArt.JarW * 0.5f - GlassLeft) * px, floor = (MaltArt.JarH - GlassFloor) * px, bend = GlassBend * px;
            if (at.y > (MaltArt.JarH - 9f) * px) return Vector2.zero;   // still in the neck
            Quaternion turn = Quaternion.Euler(0f, 0f, degrees);
            Vector2 shift = Vector2.zero;
            Vector2[] sprouts = SproutTips[Mathf.Clamp(sprout, 0, 1)];
            for (int pass = 0; pass < 4; pass++)
                for (int k = 0; k < 4 + sprouts.Length; k++)
                {
                    Vector2 tip = k switch
                    {
                        0 => new Vector2(body.x * 0.5f, 0f), 1 => new Vector2(-body.x * 0.5f, 0f),
                        2 => new Vector2(0f, body.y * 0.5f), 3 => new Vector2(0f, -body.y * 0.5f),
                        _ => sprouts[k - 4] / MaltArt.PPU,
                    } * scale;
                    Vector2 p = at + shift + (Vector2)(turn * tip);
                    shift.x += Mathf.Min(0f, side - p.x) + Mathf.Max(0f, -side - p.x);
                    shift.y += Mathf.Max(0f, floor - p.y);
                    p = at + shift + (Vector2)(turn * tip);
                    var corner = new Vector2(Mathf.Sign(p.x) * (side - bend), floor + bend);
                    Vector2 d = p - corner;
                    if (d.y < 0f && d.x * Mathf.Sign(p.x) > 0f && d.magnitude > bend) shift -= d.normalized * (d.magnitude - bend);
                }
            return shift;
        }

        /// <summary>Whether every end of a seed's picture is inside the hollow, give or take half a pixel (the tests and the playtest).</summary>
        public static bool InGlass(Vector2 at, float degrees, float scale, int sprout, Vector2 body) =>
            IntoGlass(at, degrees, scale, sprout, body).magnitude < 0.5f * JarScale / MaltArt.PPU;


        /// <summary>Whether every seed in the jar is drawn inside its glass now.</summary>
        public bool SeedsInGlass => SeedOutsideGlass == null;

        /// <summary>The first seed drawn through the glass, said in words for the playtest, or null when none is.</summary>
        public string SeedOutsideGlass
        {
            get
            {
                foreach (var g in _tub)
                {
                    if (g.Body == null || g.Skimmed || g.Art == null || !g.Body.simulated) continue;
                    Vector2 at = g.Art.transform.position - _jar.position;
                    Vector2 off = IntoGlass(at, g.Body.transform.eulerAngles.z, g.Art.transform.localScale.x, g.Stage, g.Size);
                    if (off.magnitude >= 0.5f * JarScale / MaltArt.PPU)
                        return $"{g.Kind} {g.Body.name} at {at} (stage {g.Stage} of {g.StageGoal}, turned {g.Body.rotation:0}, moving {g.Body.linearVelocity}) is {off.magnitude:0.000} out";
                }
                return null;
            }
        }

        private void BuildJar()
        {
            var go = new GameObject("SteepingJar");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = JarLocal;
            _jar = go.transform;

            MaltShared.AddArt(_jar, MaltArt.JarBack(), OrderBack, JarScale);
            _water = MaltShared.AddArt(_jar, MaltArt.JarWater(WaterRow), OrderWater, JarScale);
            MaltShared.AddArt(_jar, MaltArt.JarFront(Vat), OrderFront, JarScale);
            if (Vat)
            {
                var paddle = new GameObject("VatPaddle");
                paddle.transform.SetParent(_jar, false);
                paddle.transform.position = JP(MaltArt.JarW * 0.5f, -1f);
                MaltShared.AddArt(paddle.transform, ShopArt.Paddle(), OrderFront - 1, JarScale * 0.8f);
                _vatPaddle = paddle.transform;
                var gear = new GameObject("VatGear");
                gear.transform.SetParent(_jar, false);
                gear.transform.position = JP(MaltArt.JarW * 0.5f, -2f);
                MaltShared.AddArt(gear.transform, ShopArt.Gear(), OrderFront + 2, JarScale);
                _vatGear = gear.transform;
                var wear = MaltShared.AddArt(_jar, MaltArt.VatDetail(), OrderFront, JarScale);   // hoops, staves and rim over the front picture
                wear.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                BuildSkimmer();
            }

            _steepCollider = BuildGlass(_jar);
        }

        /// <summary>
        /// The skimmer: the cauldron stirrer's bracket, gear train and crank (<see cref="CauldronView"/>) on a beam over the vat,
        /// and an arm hung from the last gear's hub. Each turn of the crank the arm reaches down to a floating husk,
        /// sweeps it across the water, lifts it up the neck and lets it go over the rim (<see cref="SkimArm"/>).
        /// </summary>
        private void BuildSkimmer()
        {
            const float scale = 0.6f, u = scale / 128f;
            Vector2[] at = CauldronView.GearAt;
            _armHub = JP(MaltArt.JarW * 0.5f + 2f, 1f) + new Vector2(0f, 1.75f);
            Vector2 plate = _armHub - at[at.Length - 1] * u;
            Transform Put(string name, Sprite art, Vector2 pos, float size, int order)
            {
                var go = new GameObject(name);
                go.transform.SetParent(_jar, false);
                go.transform.position = pos;
                if (art != null) MaltShared.AddArt(go.transform, art, order, size);
                return go.transform;
            }
            Put("SkimBracket", ShopArt.ClockBracket(), plate, scale, OrderFront + 2);
            _armGears = new Transform[at.Length];
            for (int i = 0; i < at.Length; i++)
                _armGears[i] = Put("SkimGear" + i, ShopArt.Gear(), plate + at[i] * u, CauldronView.GearScale[i] * scale, OrderFront + 3);
            _armCrank = Put("SkimCrank", ShopArt.ClockCrank(), _armHub, scale, OrderFront + 4);
            _armRoot = Put("SkimArm", null, _armHub, 1f, 0);
            // The stirrer's own paddle, 9-sliced as on the cauldron: knob and blade keep their size, the shaft stretches to the tip.
            Sprite p = ShopArt.SieveArm() ?? ShopArt.Paddle();
            float hpx = p.rect.height;
            Sprite sliced = Sprite.Create(p.texture, p.rect, new Vector2(0.5f, 1f), p.pixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(0f, hpx * 86f / 288f, 0f, hpx * 16f / 288f));
            _armArt = MaltShared.AddArt(_armRoot, sliced, ArmOrder, ArmScale);
            _armArt.drawMode = SpriteDrawMode.Sliced;
            _armTip = _armFrom = ArmRest;
            DrawArm();
        }

        /// <summary>Where the arm waits: up the neck, clear of the rim.</summary>
        private Vector2 ArmRest => JP(MaltArt.JarW * 0.5f + 7f, 1f) + new Vector2(0f, 0.5f);

        /// <summary>
        /// How far a seed or husk centre <paramref name="at"/> (from the jar's pivot, bottom middle) must move to lie inside the
        /// vat's walls, floor and neck, its <paramref name="r"/> clear of them. Zero when it already does.
        /// </summary>
        public static Vector2 InVat(Vector2 at, float r)
        {
            const float px = JarScale / MaltArt.PPU;
            float side = (MaltArt.JarW * 0.5f - GlassLeft) * px, neck = (MaltArt.JarW * 0.5f - 6f) * px - r;
            float floor = (MaltArt.JarH - GlassFloor) * px, bend = GlassBend * px, shoulder = (MaltArt.JarH - 9f) * px;
            Vector2 p = at;
            p.y = Mathf.Clamp(p.y, floor + r, (MaltArt.JarH - 1.5f) * px - r);
            if (p.y > shoulder) p.x = Mathf.Clamp(p.x, -neck, neck);
            else
            {
                p.x = Mathf.Clamp(p.x, -(side - r), side - r);
                if (Mathf.Abs(p.x) > neck) p.y = Mathf.Min(p.y, shoulder - r);
                var corner = new Vector2(Mathf.Sign(p.x) * (side - bend), floor + bend);
                Vector2 d = p - corner;
                if (d.y < 0f && d.x * Mathf.Sign(p.x) > 0f && d.magnitude > bend - r) p = corner + d.normalized * (bend - r);
            }
            return p - at;
        }

        /// <summary>
        /// The safety net under the churn: a seed or husk seen inside the vat that is found outside its walls is put back at the
        /// wall and loses the speed it had outward. True when it had to be. <paramref name="jar"/> is the jar's pivot in the world.
        /// </summary>
        public static bool KeepInVat(Grain g, Vector2 jar)
        {
            if (g.Body == null || !g.Body.simulated || g.Skimmed || g.Flying) { if (g != null) g.InVat = false; return false; }
            float r = MaltShared.GrainRadius * 0.8f;   // less than a seed's half thickness: the glass itself does the work
            Vector2 at = g.Body.position - jar, fix = InVat(at, r);
            if (!g.InVat)
            {
                g.InVat = fix.sqrMagnitude < 1e-8f && at.y < (MaltArt.JarH - 4.5f) * JarScale / MaltArt.PPU;   // poured in from above: not yet
                return false;
            }
            if (fix.sqrMagnitude < 1e-8f) return false;
            g.Body.position = jar + at + fix;
            g.Body.transform.position = g.Body.position;
            Vector2 outward = -fix.normalized;
            float v = Vector2.Dot(g.Body.linearVelocity, outward);
            if (v > 0f) g.Body.linearVelocity -= outward * v;
            return true;
        }

        /// <summary>
        /// The soak's churn, one physics step of it: a small steady force on every sound seed, its swirl slowly alternating
        /// with <paramref name="t"/> (seconds into the soak) instead of flipping. <paramref name="ease"/> (0 to 1) fades it in and out. Husks are left to float.
        /// </summary>
        public static void Stir(IList<Grain> seeds, float t, float ease = 1f)
        {
            float swirl = Mathf.Sin(t * 0.9f) * ease;
            for (int i = 0; i < seeds.Count; i++)
            {
                Grain g = seeds[i];
                if (g.Husk || g.Skimmed || g.Body == null || !g.Body.simulated || g.Sinking) continue;
                float frac = ((i * 37) % 13) / 13f;
                g.Body.AddForce(new Vector2(swirl * (0.3f + 0.4f * frac), (1.4f + 0.6f * frac) * ease) * g.Body.mass, ForceMode2D.Force);
                g.Body.AddTorque(swirl * 0.012f * (0.5f + frac), ForceMode2D.Force);
            }
        }

        /// <summary>The turn's shove on one seed, <paramref name="k"/> from -0.5 to 0.5: the churn is 2.5 times what it was, enough to tumble the bed.</summary>
        public static void Churn(Rigidbody2D body, float k, float boost = 2.5f)
        {
            body.AddForce(new Vector2(k * 0.9f, 0.9f + Mathf.Abs(k) * 0.6f) * (boost * body.mass), ForceMode2D.Impulse);
            body.AddTorque(k * 0.02f * boost, ForceMode2D.Impulse);
        }

        /// <summary>A small wooden tub, halves drawn either side of the husk's fall (see <see cref="StepBin"/>).</summary>
        private void BuildBin()
        {
            var go = new GameObject("HuskBin");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = BinLocal;
            MaltShared.AddArt(go.transform, ShopArt.Tub(true), BinBackOrder, BinScale);
            MaltShared.AddArt(go.transform, ShopArt.Tub(false), BinFrontOrder, BinScale);
        }

        private static Vector2 At(Transform jar, float px, float py) => (Vector2)jar.position + JarOffset(px, py);

        /// <summary>The jar's glass (an edge, lip to lip) and its water (buoyancy) on <paramref name="jar"/>; returns the water. The bench and the seed-pile test both build it.</summary>
        public static BoxCollider2D BuildGlass(Transform jar)
        {
            // The inside of the glass, lip to lip: down the neck, under the shoulder,
            // down the wall, round the bottom and back up the other side.
            var pts = new List<Vector2> { At(jar, 4f, 1f), At(jar, 6f, 3.5f), At(jar, 6f, 9f), At(jar, GlassLeft, 9f) };
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI + i / 6f * Mathf.PI * 0.5f;
                pts.Add(At(jar, GlassLeft + GlassBend + Mathf.Cos(a) * GlassBend, GlassFloor - GlassBend - Mathf.Sin(a) * GlassBend));
            }
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI * 1.5f + i / 6f * Mathf.PI * 0.5f;
                pts.Add(At(jar, MaltArt.JarW - GlassLeft - GlassBend + Mathf.Cos(a) * GlassBend, GlassFloor - GlassBend - Mathf.Sin(a) * GlassBend));
            }
            pts.Add(At(jar, MaltArt.JarW - GlassLeft, 9f)); pts.Add(At(jar, 30f, 9f)); pts.Add(At(jar, 30f, 3.5f)); pts.Add(At(jar, 32f, 1f));
            var edge = jar.gameObject.AddComponent<EdgeCollider2D>();
            edge.points = MaltShared.ToLocal(jar, pts);
            edge.edgeRadius = 0.03f;
            edge.sharedMaterial = PhysicsMaterials.Glass;
            // Solid glass behind that line, walls and floor: a sprout's root pressed by the pile above can sink into a
            // thin edge and come out the far side, but not through this.
            const float thick = 0.3f;
            Vector2 inner = JarOffset(GlassLeft, GlassFloor), shoulder = JarOffset(GlassLeft, 9f);
            foreach (var (centre, size) in new[]
            {
                (new Vector2(0f, inner.y - thick * 0.5f), new Vector2(-inner.x * 2f + thick * 2f, thick)),
                (new Vector2(inner.x - thick * 0.5f, (inner.y + shoulder.y) * 0.5f), new Vector2(thick, shoulder.y - inner.y)),
                (new Vector2(-inner.x + thick * 0.5f, (inner.y + shoulder.y) * 0.5f), new Vector2(thick, shoulder.y - inner.y)),
            })
            {
                var slab = jar.gameObject.AddComponent<BoxCollider2D>();
                slab.offset = centre;
                slab.size = size;
                slab.sharedMaterial = PhysicsMaterials.Glass;
            }
            GameLayers.Assign(jar.gameObject, GameLayers.ShopStatic);

            // The steep: water, as buoyancy. Its surface is the effector's local y = 0.
            var steep = new GameObject("Steep");
            steep.transform.SetParent(jar, false);
            steep.transform.position = At(jar, MaltArt.JarW * 0.5f, WaterRow);
            var box = steep.AddComponent<BoxCollider2D>();
            float w = (MaltArt.JarW - GlassLeft * 2f) / MaltArt.PPU * JarScale, depth = (33f - WaterRow) / MaltArt.PPU * JarScale;
            box.size = new Vector2(w, depth);
            box.offset = new Vector2(0f, -depth * 0.5f);
            box.isTrigger = true;
            box.usedByEffector = true;
            var buoy = steep.AddComponent<BuoyancyEffector2D>();
            buoy.surfaceLevel = 0f;
            buoy.density = 1f;
            buoy.linearDamping = 3f;
            buoy.angularDamping = 1.5f;
            buoy.useColliderMask = true;
            buoy.colliderMask = GameLayers.ShopPropMask;
            GameLayers.Assign(steep, GameLayers.ShopStatic);
            return box;
        }

        // -------------------------------------------------------------- the day

        public void NewDay()
        {
            EmptyJar();
            MaltShared.ClearSinkers();
            TubOrder = null;
            _basketTaken = true;
            ResetJar();
            Changed?.Invoke();
        }

        private void ResetJar()
        {
            _poured = 0;
            _pourDebt = 0f;
            _drainT = -1f;
            _turned = false;
            _greenFor = 0f;
            _overCharged = 0f;
            _overCharges = 0;
            _planted = 0;
            _plantedKinds.Clear();
            SoakProgress01 = GerminateProgress01 = 0f;
            SetWater(WaterRow);
            if (_steepCollider != null) _steepCollider.enabled = true;
            LidOn(false);
        }

        /// <summary>
        /// Every seed gone: from the jar, the hand, and the way back. Husks still on their way into the bin
        /// (<paramref name="keepBin"/>) finish the trip; nothing else is kept.
        /// </summary>
        private void EmptyJar(bool keepBin = false)
        {
            foreach (var g in _tub)
            {
                if (g.Body == null) continue;
                if (keepBin && g.Husk && g.Skimmed && _toBin.Exists(b => b.G == g)) continue;
                Destroy(g.Body.gameObject);
            }
            if (!keepBin)
            {
                foreach (var b in _toBin) if (b.G.Body != null) Destroy(b.G.Body.gameObject);
                _toBin.Clear();
                _binned = 0;
                _basketKinds.Clear();
                _armHusk = null;
                _armLoad.Clear();
                _vatSkimT = -1f;
                _armCarrying = false;
            }
            _tub.Clear();
            _hand.Clear();
            _back.Clear();
            if (_carry == Carry.Malt) _carry = Carry.None;
        }

        /// <summary>The lid on the jar (steeping) or back beside it.</summary>
        private void LidOn(bool on)
        {
            if (_lid == null) return;
            _lid.position = on ? JarMouthWorld : LidHomeWorld;
            _lid.gameObject.SetActive(!Vat || on);
            if (_carry == Carry.Lid) _carry = Carry.None;
        }

        private void SetWater(int level)
        {
            if (_water == null || (level == _waterLevel && _water.sprite != null)) return;
            _waterLevel = level;
            _water.sprite = MaltArt.JarWater(level);
            _water.sharedMaterial = SpriteMaterials.For(_water.sprite);
        }

        /// <summary>The jar takes the oldest order still waiting to be malted.</summary>
        private void BindTub()
        {
            if (TubOrder != null) return;
            var cm = CraftingManager.Instance;
            if (cm == null) return;
            // Waiting orders first; an order left mid-step (bench rebuilt, new day) starts its jar again rather than stay orphaned.
            ActiveOrder pick = null;
            foreach (ActiveOrder o in cm.Orders)
            {
                if (o.stage != BrewStage.Steep) continue;
                if (o.steepStep == SteepStep.Waiting) { pick = o; break; }
                if (pick == null) pick = o;
            }
            if (pick != null)
            {
                ActiveOrder o = pick;
                TubOrder = o;
                o.steepStep = SteepStep.Filling;
                ResetJar();
                Changed?.Invoke();
                return;
            }
        }

        // ---------------------------------------------------------------- input

        private void Update()
        {
            if (AlchemistsArsenal.Core.TimeControl.Paused) return;   // the pause menu: nothing here moves or reads the pointer
            BindTub();
            float dt = Time.deltaTime;

            if (Attended)
            {
                Vector2 p = Pointer.World(_cam);
                if (Pointer.PressedThisFrame && !Pointer.OverUI) Click(p);
                if (_carry != Carry.None)
                {
                    if (Pointer.Held) MoveCarried(p);
                    else Drop(p);
                }
                if (!Pointer.Held) _pointerPour = false;
            }
            else { _pointerPour = false; CancelCarry(); }

            if (_sack != null)
            {
                // A press brings the sack over the jar by itself; pulled about, it follows the hand and tips when its mouth is near the neck.
                Vector2? hand = null;
                bool pour = Pouring;
                if (_pointerPour && Attended)
                {
                    Vector2 p = Pointer.World(_cam);
                    if (Vector2.Distance(p, _sackPressed) > 0.45f) _sackDragged = true;
                    if (_sackDragged)
                    {
                        hand = p + _sackGrab;
                        pour = PourHeld || (Pouring && Mathf.Abs(p.x - JarWorld.x) < 1.7f && p.y > JP(0f, 12f).y);
                    }
                }
                _sack.Tick(dt, hand, pour, SpoutWorld);
            }
            FollowHand(dt);
            SweepStrays(dt);
            if (_planted > 0 && CanScoop) _plantedFor = 0f;   // it waits for the rest of the batch
            _plantedFor += dt;
            // Full for a while, then carried out of view to the right, towards the kiln, and an empty one is in its place.
            float leaving = _basketTaken || _plantedFor <= BasketStays ? 0f : Mathf.Clamp01((_plantedFor - BasketStays) / BasketExit);
            if (leaving >= 1f) { _basketTaken = true; _basketKinds.Clear(); }
            if (_kilnSack != null) _kilnSack.localPosition = _basketHome + new Vector3(_basketTaken ? 0f : leaving * leaving * BasketExitX, 0f, 0f);
            _basket.Show(_basketKinds, BasketGrowth(_plantedFor, _basketTaken), false, BasketSprout(_plantedFor, _basketTaken));   // fresh leaves: the kiln dries them

            StepBin(dt);
            UpdateJar(dt);
            if (Vat) SkimArm(dt);
            DrawGauge();
        }

        /// <summary>
        /// What the basket shows, <paramref name="planted"/> seconds after the sprouted seeds went in:
        /// seeds, shoots, full leaf. Empty before any go in and once it has gone to the kiln.
        /// </summary>
        // The sprouts went into the jar's rooted-leaf stage already: the basket shows them as fresh leaves at once, so the
        // picture only moves forward (seed, sprout, fresh leaf, then the kiln's dried leaf) and never swaps back to a seed.
        public static int BasketGrowth(float planted, bool taken) => taken ? 0 : 3;

        public const float SproutSeconds = 2f;

        /// <summary>The leaves growing out of the seeds in the basket: 1 small, 2 medium, 3 big over <see cref="SproutSeconds"/>, then 0 (the full leaf).</summary>
        public static int BasketSprout(float planted, bool taken) =>
            taken || planted >= SproutSeconds ? 0 : 1 + Mathf.Min(2, (int)(planted / (SproutSeconds / 3f)));

        /// <summary>What the basket on this bench shows now (see <see cref="BasketGrowth"/>).</summary>
        public int BasketShows => BasketGrowth(_plantedFor, _basketTaken);

        private void MoveCarried(Vector2 p)
        {
            if (_carry == Carry.Lid && _lid != null) _lid.position = p;
        }

        /// <summary>Let go of what the hand carries: where it lands decides what happens.</summary>
        private void Drop(Vector2 p)
        {
            Carry what = _carry;
            _carry = Carry.None;
            switch (what)
            {
                case Carry.Lid:
                    if (Vector2.Distance(p, JarMouthWorld) < 1.1f && CanSteep) Steep();
                    else LidOn(false);
                    break;
                case Carry.Malt:
                    if (Vector2.Distance(p, KilnSackWorld) < 1.3f) Plant();
                    else PutBack();
                    break;
            }
        }

        private void CancelCarry()
        {
            if (_carry == Carry.Lid) LidOn(TubOrder != null && TubOrder.steepStep == SteepStep.Soaking);
            if (_carry == Carry.Malt) PutBack();
            _carry = Carry.None;
        }

        // ------------------------------------------------------- seeds in the hand

        /// <summary>How far round the pointer a grab reaches: the middle of the jar takes the whole batch, a corner leaves the far side.</summary>
        public const float GrabReach = 1.55f;

        public int InHand => _hand.Count;
        /// <summary>Every seed there is: in the jar, in the hand and on its way back.</summary>
        public int Seeds => _tub.Count;
        /// <summary>Seeds the hand let go of, on their way back into the jar.</summary>
        public int GoingBack => _back.Count;

        /// <summary>The plants of <paramref name="count"/> sound seeds: those already planted, then the ones still in the jar, in order.</summary>
        public static List<Combat.ElementType> LeafKinds(List<Combat.ElementType> planted, List<Grain> jar, int count)
        {
            var kinds = new List<Combat.ElementType>(planted);
            foreach (var g in jar) if (kinds.Count < count && !g.Husk && !g.Skimmed) kinds.Add(g.Kind);
            if (kinds.Count > count) kinds.RemoveRange(count, kinds.Count - count);
            return kinds;
        }

        private static int SoundIn(List<Grain> seeds)
        {
            int n = 0;
            foreach (var g in seeds) if (!g.Husk) n++;
            return n;
        }

        /// <summary>
        /// Takes the seeds within reach of <paramref name="p"/> out of the jar. They are the same seeds, lifted:
        /// nothing is drawn in the hand that is still in the glass.
        /// </summary>
        public void Grab(Vector2 p, bool looseOnly = false)
        {
            float top = JP(0f, 4f).y, bottom = JP(0f, MaltArt.JarH).y;
            foreach (var g in _tub)
            {
                if (g.Body == null || g.Skimmed || !g.Body.simulated || _hand.Contains(g) || _back.Contains(g)) continue;
                if (looseOnly && (g.Husk || !OutOfJar(g.Body.position, JarWorld.x, top, bottom, 1.45f))) continue;   // a seed that bounced out is grabbed where it lies
                if (Vector2.Distance(p, g.Body.position) > (looseOnly ? 0.6f : GrabReach)) continue;
                g.Body.linearVelocity = Vector2.zero;
                g.Body.angularVelocity = 0f;
                g.Body.simulated = false;
                g.Art.sortingOrder = 30;
                _hand.Add(g);
            }
            if (_hand.Count == 0) return;
            _carry = Carry.Malt;
            CountJar();
            AudioManager.Play(Sfx.Tab);
        }

        /// <summary>The handful bunches up round the hand and trails it, the outer seeds a little later than the inner ones.</summary>
        private void FollowHand(float dt)
        {
            Bunch(_hand, Pointer.World(_cam), dt);
            Bunch(_back, SpoutWorld + new Vector2(0f, 0.35f), dt);
        }

        private static void Bunch(List<Grain> seeds, Vector2 at, float dt)
        {
            for (int i = 0; i < seeds.Count; i++)
            {
                Transform t = seeds[i].Body.transform;
                float a = i * 2.4f, r = 0.12f * Mathf.Sqrt(i);
                Vector2 to = at + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f);
                t.position = Vector2.Lerp(t.position, to, 1f - Mathf.Exp(-(26f - 12f * i / seeds.Count) * dt));
            }
        }

        /// <summary>The handful goes into the basket; with the last of the batch the order moves on to the kiln.</summary>
        private void Plant()
        {
            if (_planted == 0) _basketKinds.Clear();   // a new batch: the last basket is gone or going
            _planted += SoundIn(_hand);
            foreach (var g in _hand) if (!g.Husk) { _plantedKinds.Add(g.Kind); _basketKinds.Add(g.Kind); }
            foreach (var g in _hand)
            {
                if (g.Husk) ToBin(g);   // a husk lifted with the seeds goes to the bin, not away
                else { _tub.Remove(g); Destroy(g.Body.gameObject); }
            }
            _hand.Clear();
            _plantedFor = 0f;
            _basketTaken = false;
            CountJar();
            if (SoundLeft() == 0) { Scoop(); return; }
            AudioManager.Play(Sfx.Tab);
            Changed?.Invoke();
        }

        /// <summary>Let go of anywhere else, the seeds go back to the jar, down the neck one after another.</summary>
        private void PutBack()
        {
            foreach (var g in _hand) g.Art.sortingOrder = OrderBack + 1;   // behind the glass again
            _back.AddRange(_hand);
            _hand.Clear();
        }

        private void Return(float dt)
        {
            if (_back.Count == 0) return;
            _backWait -= dt;
            if (_backWait > 0f) return;
            Vector2 spout = SpoutWorld;
            Grain g = _back[_back.Count - 1];
            if (Vector2.Distance(g.Body.transform.position, spout) > 1.2f
                || Physics2D.OverlapCircle(spout, MaltShared.GrainRadius * 1.3f, GameLayers.ShopPropMask) != null) return;
            _back.RemoveAt(_back.Count - 1);
            _backWait = 0.05f;
            float j = ((_back.Count * 37) % 11) / 11f - 0.5f;
            g.Body.transform.position = spout + new Vector2(j * 0.9f, 0f);
            g.Body.position = g.Body.transform.position;
            g.Art.sortingOrder = MaltShared.OrderGrain;
            g.Body.simulated = true;
            g.Wet = false;
            if (!g.Husk) MaltShared.Sink(g, _tub, ((_back.Count * 5) % 7) / 10f + 0.15f);
            g.Body.linearVelocity = new Vector2(j * 0.4f, -2.2f);
        }

        /// <summary>The jar's instrument: the grain against the line, then the soak and the sprouting.</summary>
        private void DrawGauge()
        {
            ActiveOrder tub = TubOrder;
            SteepStep step = tub != null ? tub.steepStep : SteepStep.Waiting;
            if (_jarGauge == null) return;
            _jarGauge.SetVisible(tub != null);
            if (tub != null && step == SteepStep.Filling)
            {
                float target = QualityBudget.GrainTarget, slack = QualityBudget.GrainSlack;
                var (full, lo, hi) = FillGauge(Vat);
                _jarGauge.SetBand(lo, hi);
                // Dead on the line, give or take a grain; the vat's whole box is its line.
                if (Vat) _jarGauge.SetPerfect(lo, hi); else _jarGauge.SetPerfect((target - 1f) / full, (target + 1f) / full);
                // The vat is done at the end of its bar; a bare jar is right anywhere in its band.
                bool inBand = Vat ? GoodInJar >= target : GoodInJar >= target - slack && GoodInJar <= target + slack * 2f;
                _jarGauge.SetValue(Mathf.Clamp01(GoodInJar / full), inBand ? new Color(0.45f, 0.85f, 0.45f) : new Color(0.96f, 0.85f, 0.45f));
                _jarGauge.SetText($"{GoodInJar} / {QualityBudget.GrainTarget}");
            }
            else if (tub != null)
            {
                float t = step == SteepStep.Soaking ? SoakProgress01 : GerminateProgress01;
                // Sprouting: the green box is when to turn the bed (while it still needs a hand).
                bool window = step == SteepStep.Germinating && TurnPending && !Vat && Data.Complexity.TurningOn(Data.Complexity.Level());
                if (window) _jarGauge.SetBand(TurnFrom, TurnBy); else _jarGauge.SetBand(0f, 0f);
                float turnGreen = window ? TurnHalf * QualityBudget.GreenShare() : 0f;
                _jarGauge.SetPerfect(TurnMid - turnGreen, TurnMid + turnGreen);
                _jarGauge.SetValue(t, window && t >= TurnFrom && t <= TurnBy ? new Color(0.45f, 0.85f, 0.45f) : new Color(0.96f, 0.85f, 0.45f));
                _jarGauge.SetText(step == SteepStep.Soaking ? "soaking" : step == SteepStep.Germinating ? "sprouting" : "sprouted");
            }
        }

        private void Click(Vector2 p)
        {
            if (_lid != null && CanSteep && !Vat && Vector2.Distance(p, (Vector2)_lid.position + new Vector2(0f, 0.15f)) < 0.9f)
            {
                _carry = Carry.Lid;
                return;
            }
            if (Vector2.Distance(p, SackWorld) < 1.0f && TubOrder != null && TubOrder.steepStep == SteepStep.Filling)
            {
                _pointerPour = true;
                _sackPressed = p;
                _sackDragged = false;
                _sackGrab = (Vector2)transform.position + SackHookLocal - p;
                return;
            }

            // A husk under the pointer: skim it.
            foreach (var g in _tub)
                if (g.Husk && !g.Skimmed && g.Body != null && Vector2.Distance(p, g.Body.position) < 0.3f)
                {
                    Skim(g);
                    return;
                }

            bool onJar = Mathf.Abs(p.x - JarWorld.x) < 1.4f && p.y < JP(0f, 1f).y && p.y > JP(0f, MaltArt.JarH).y;
            if (!onJar) { if (CanScoop) Grab(p, true); return; }
            if (TurnDue) Turn();
            else if (CanScoop) Grab(p);
        }

        private bool Pouring => TubOrder != null && TubOrder.steepStep == SteepStep.Filling && (PourHeld || _pointerPour);

        // ------------------------------------------------------------ the jar

        private void UpdateJar(float dt)
        {
            CountJar();
            ActiveOrder o = TubOrder;
            if (o == null) return;
            if (Vat) RunVat(o, dt);

            switch (o.steepStep)
            {
                case SteepStep.Soaking:
                    SoakProgress01 = Mathf.Min(1f, SoakProgress01 + dt / SoakSeconds);
                    foreach (var g in _tub)
                        MaltShared.SetSwell(g, 1f + (MaltShared.SwellMax - 1f) * SoakProgress01);
                    if (SoakProgress01 >= 1f) EndSoak(o);
                    break;

                case SteepStep.Germinating:
                    if (_drainT >= 0f)
                    {
                        _drainT += dt;
                        SetWater(Mathf.RoundToInt(Mathf.Lerp(WaterRow, MaltArt.JarH, Mathf.Clamp01(_drainT / 1.2f))));
                        if (_drainT >= 1.2f) _drainT = -1f;
                    }
                    GerminateProgress01 = Mathf.Min(1f, GerminateProgress01 + dt / GerminateSeconds);
                    int sprout = GerminateProgress01 < 0.25f ? 0 : 1;   // the vat holds seeds only: a root tip at most
                    foreach (var g in _tub) MaltShared.SetGrainArt(g, sprout);

                    // Before the road teaches turning, the bed turns itself (and earns its share).
                    if (!_turned && GerminateProgress01 >= TurnFrom && !Data.Complexity.TurningOn(Data.Complexity.Level()))
                    {
                        _turned = true;
                        Pay(o, QualityBudget.MaltTurn, "The seeds turned themselves");
                    }

                    if (!_turned && GerminateProgress01 >= TurnBy)
                    {
                        _turned = true;
                        Charge(o, QualityBudget.MaltMatted, "The roots tangled: the seeds were never turned");
                    }
                    if (GerminateProgress01 >= 1f)
                    {
                        o.steepStep = SteepStep.Green;
                        _greenFor = 0f;
                        Changed?.Invoke();
                    }
                    break;

                case SteepStep.Green:
                    // Leaves that sit waiting for the kiln begin to wilt.
                    _greenFor += dt;
                    if (_greenFor > GreenGrace && _overCharges < QualityBudget.MaltOverCap)
                    {
                        _overCharged += dt;
                        if (_overCharged >= OverModifiedEvery)
                        {
                            _overCharged = 0f;
                            _overCharges++;
                            Charge(o, QualityBudget.MaltOverModified, "The sprouts sat too long in the jar");
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// The vat's part: seal once the good grain is at the line, skim the husks out
        /// with one sieve sweep as the soak begins (<see cref="SkimArm"/>), turn the bed as soon as it is due. The paddle and gear show it working.
        /// </summary>
        private void RunVat(ActiveOrder o, float dt)
        {
            if (o.steepStep == SteepStep.Filling && GoodInJar >= QualityBudget.GrainTarget)
            {
                PourHeld = false;
                _pointerPour = false;
                Steep();
            }
            if (TurnDue) Turn();
            bool working = o.steepStep == SteepStep.Soaking || o.steepStep == SteepStep.Germinating;
            if (_vatGear != null && working) _vatGear.Rotate(0f, 0f, -90f * dt);
            if (_vatPaddle != null)
                _vatPaddle.localRotation = Quaternion.Euler(0f, 0f, working ? Mathf.Sin(Time.time * 2.2f) * 14f : 0f);
        }

        private Grain TopHusk(Grain not = null)
        {
            Grain best = null;
            foreach (var g in _tub)
                if (g != not && g.Husk && !g.Skimmed && g.Body != null && (best == null || g.Body.position.y > best.Body.position.y)) best = g;
            return best;
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static Vector2 Curve(Vector2 a, Vector2 ctrl, Vector2 b, float t) =>
            (1f - t) * (1f - t) * a + 2f * (1f - t) * t * ctrl + t * t * b;

        /// <summary>
        /// The sieve's one sweep (<see cref="VatSkimEvery"/> long) when the vat is sealed and the soak begins, if a husk floats: the sieve dips in at the far wall (0 to 0.25 of the turn), sweeps along the waterline to the neck and up,
        /// scooping every floating husk it passes (to 0.65), carries the lot over the rim (to 0.95) and tips them into the bin.
        /// </summary>
        private void SkimArm(float dt)
        {
            if (_armRoot == null) return;
            ActiveOrder o = TubOrder;
            float water = JP(0f, WaterRow).y;
            Vector2 far = new Vector2(JP(-MaltArt.JarW * 0.5f + GlassLeft + 4f, 0f).x, water);
            if (_vatSkimT < 0f)
            {
                _armFrom = Vector2.Lerp(_armFrom, ArmRest, 1f - Mathf.Exp(-6f * dt));   // back to its rest while nothing floats
                _armTip = _armFrom;
                // One sweep, as the vat is sealed and the soak begins; armed again for the next fill.
                bool soaking = o != null && o.steepStep == SteepStep.Soaking;
                if (!soaking) { _sieveSwept = false; _sieveTries = 0; }
                else if (_sieveSwept && _sieveTries < 3 && HusksInJar > 0 && _armTip == _armFrom && (_armFrom - ArmRest).sqrMagnitude < 0.01f) _sieveSwept = false;   // a straggler bobbed up after the pass: once more
                else if (!_sieveSwept && HusksInJar > 0 && (_armHusk = TopHusk()) != null) { _sieveSwept = true; _sieveTries++; _vatSkimT = 0f; _armCarrying = false; _armLoad.Clear(); }
            }
            else
            {
                _vatSkimT += dt;
                float p = _vatSkimT / VatSkimEvery;
                Vector2 rest = ArmRest, drop = ArmDrop;
                if (p < 0.25f) _armTip = Curve(_armFrom, new Vector2(far.x, _armFrom.y), far, Smooth(p / 0.25f));
                else
                {
                    _armTip = p < 0.65f ? Curve(far, new Vector2(rest.x, water), rest, Smooth((p - 0.25f) / 0.4f))
                            : p < 0.95f ? Vector2.Lerp(rest, drop, Smooth((p - 0.65f) / 0.3f)) + Vector2.up * 0.3f * Mathf.Sin(Mathf.PI * Smooth((p - 0.65f) / 0.3f))
                            : drop;
                    if (p < 0.65f) Scoop(water);
                    for (int i = 0; i < _armLoad.Count; i++)
                    {
                        Grain g = _armLoad[i];
                        if (g.Body == null) continue;
                        g.Body.transform.position = _armTip + new Vector2(((i * 7) % 5 - 2) * 0.06f, ((i * 3) % 3 - 1) * 0.04f);   // a little heap in the mesh
                        g.Body.transform.rotation = Quaternion.Euler(0f, 0f, 20f * Mathf.Sin(p * 12f + i));
                    }
                    if (p >= 0.95f) { ReleaseLoad(); _armFrom = _armTip; _vatSkimT = -1f; }
                }
            }
            _armCrankDeg = _vatSkimT < 0f ? _armCrankDeg : _vatSkimT / VatSkimEvery * 360f;
            DrawArm();
        }

        /// <summary>The sieve takes every floating husk it has reached on its way along the water: out of the water, riding the sieve.</summary>
        private void Scoop(float water)
        {
            foreach (var g in _tub)
            {
                if (!g.Husk || g.Skimmed || g.Body == null || !g.Body.simulated || g.Flying) continue;
                Vector2 at = g.Body.position;
                if (at.y < water - 0.8f || at.x > _armTip.x + 0.3f) continue;   // sunk deep, or the sieve has not got there yet
                g.Skimmed = true;
                g.Body.linearVelocity = Vector2.zero;
                g.Body.angularVelocity = 0f;
                g.Body.simulated = false;
                g.Art.sortingOrder = CarryOrder;
                _armLoad.Add(g);
                _armCarrying = true;
                if (VfxWorld.Active != null) VfxWorld.Active.Burst(at, new Color(0.8f, 0.9f, 1f, 0.8f), 4, 1.2f, 0.06f, 0.3f);
                if (_armLoad.Count == 1) AudioManager.Play(Sfx.Tab);
                Changed?.Invoke();
            }
        }

        /// <summary>Over the rim the sieve tips out: everything on it goes to the bin.</summary>
        private void ReleaseLoad()
        {
            foreach (var g in _armLoad) if (g.Body != null) ToBin(g);
            _armLoad.Clear();
            _armHusk = null;
            _armCarrying = false;
            Changed?.Invoke();
        }

        /// <summary>Puts the arm and its gears where the turn of the crank says.</summary>
        private void DrawArm()
        {
            for (int i = 0; i < _armGears.Length; i++) _armGears[i].rotation = Quaternion.Euler(0f, 0f, CauldronView.GearDeg(i, _armCrankDeg));
            _armCrank.rotation = Quaternion.Euler(0f, 0f, _armCrankDeg);
            Vector2 d = _armTip - _armHub;
            Sprite art = _armArt.sprite;
            float min = art.rect.height * (102f / 288f) / art.pixelsPerUnit;   // knob and blade
            _armRoot.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg);
            _armArt.size = new Vector2(art.rect.width / art.pixelsPerUnit, Mathf.Max(min, d.magnitude / ArmScale));
        }

        /// <summary>Every sound seed still to be planted, wherever it rests (in the jar, outside the box, on its way back).</summary>
        private int SoundLeft()
        {
            int n = 0;
            foreach (var g in _tub) if (g.Body != null && !g.Skimmed && !g.Husk) n++;
            return n;
        }

        /// <summary>True when a seed at <paramref name="p"/> lies outside the jar's box (it bounced over the rim).</summary>
        public static bool OutOfJar(Vector2 p, float jarX, float top, float bottom, float half)
            => p.y > top || p.y < bottom || Mathf.Abs(p.x - jarX) > half;

        private float _strayT;

        /// <summary>When planting is under way and a sound seed lies outside the jar for a while, it is carried back to the jar's neck, visibly.</summary>
        private void SweepStrays(float dt)
        {
            bool any = false;
            if (CanScoop && _planted > 0 && _hand.Count == 0 && _jar != null)
            {
                float top = JP(0f, 4f).y, bottom = JP(0f, MaltArt.JarH).y;
                foreach (var g in _tub)
                    if (g.Body != null && g.Body.simulated && !g.Husk && !g.Skimmed && !g.Flying && OutOfJar(g.Body.position, JarWorld.x, top, bottom, 1.45f))
                    {
                        any = true;
                        if (_strayT > 3f) { g.Body.linearVelocity = Vector2.zero; g.Body.angularVelocity = 0f; g.Body.simulated = false; g.Art.sortingOrder = OrderBack + 1; _back.Add(g); }
                    }
            }
            _strayT = any ? _strayT + dt : 0f;
        }

        private void CountJar()
        {
            int good = 0, husks = 0;
            if (_jar == null) return;
            float top = JP(0f, 4f).y, bottom = JP(0f, MaltArt.JarH).y, half = 1.45f;
            foreach (var g in _tub)
            {
                if (g.Body == null || g.Skimmed || !g.Body.simulated) continue;
                Vector2 p = g.Body.position;
                if (OutOfJar(p, JarWorld.x, top, bottom, half)) continue;
                if (g.Husk) husks++; else good++;
            }
            GoodInJar = good;
            HusksInJar = husks;
        }

        /// <summary>Stop pouring and start the soak. Scored on how close to the line the good grain came.</summary>
        public void Steep()
        {
            ActiveOrder o = TubOrder;
            if (!CanSteep) return;
            o.steepStep = SteepStep.Soaking;
            SoakProgress01 = 0f;
            int good = GoodInJar, target = QualityBudget.GrainTarget, slack = QualityBudget.GrainSlack;
            if (good < target - slack)
                Charge(o, QualityBudget.MaltShort, $"Too few seeds in the jar ({good} of {target})");
            else if (good > target + slack * 2)
                Charge(o, QualityBudget.MaltOver, $"Too many seeds in the jar ({good} for {target})");
            else
            {
                bool perfect = Vat || Mathf.Abs(good - target) <= 1;   // the vat seals at the line itself
                Pay(o, perfect ? QualityBudget.MaltFill : QualityBudget.MaltFill / 2,
                    perfect ? $"Filled the jar dead on the line ({good} seeds)" : $"Filled the jar near the line ({good} seeds)");
            }
            LidOn(true);
            AudioManager.Play(Sfx.Confirm);
            Changed?.Invoke();
        }

        private void EndSoak(ActiveOrder o)
        {
            int left = HusksInJar;
            int husksPoured = 0;
            foreach (var g in _tub) if (g.Husk) husksPoured++;
            if (left > 0)
                Charge(o, Mathf.Min(QualityBudget.MaltHuskCap, left * QualityBudget.MaltHuskLeft),
                    $"{left} husk{(left == 1 ? "" : "s")} left in the jar");
            else if (husksPoured > 0)
                Pay(o, QualityBudget.MaltSkim, "Skimmed the jar clean");
            else if (!Data.Complexity.HusksOn(Data.Complexity.Level()))
                Pay(o, QualityBudget.MaltSkim, "Clean water");   // before the road teaches skimming

            // Drain it: the water goes, and the grain is left to sprout.
            LidOn(false);
            if (_steepCollider != null) _steepCollider.enabled = false;
            _drainT = 0f;
            o.steepStep = SteepStep.Germinating;
            GerminateProgress01 = 0f;
            AudioManager.Play(Sfx.Tab);
            Changed?.Invoke();
        }

        /// <summary>Flick a floating husk up and out over the rim.</summary>
        public void Skim(Grain g)
        {
            if (g == null || !g.Husk || g.Skimmed || g.Body == null || TubOrder == null) return;
            if (TubOrder.steepStep != SteepStep.Filling && TubOrder.steepStep != SteepStep.Soaking) return;
            ToBin(g);
            if (VfxWorld.Active != null) VfxWorld.Active.Burst(g.Body.position, new Color(0.8f, 0.9f, 1f, 0.8f), 5, 1.2f, 0.06f, 0.3f);
            AudioManager.Play(Sfx.Tab);
            Changed?.Invoke();
        }

        /// <summary>How many husks have been skimmed off today: each is in the bin or on its way.</summary>
        public int HusksSkimmed => _binned;

        /// <summary>Husks still travelling to the bin.</summary>
        public int HusksOnTheWay => _toBin.Count;

        /// <summary>A skimmed husk leaves the water for the bin: carried over by hand-made motion, no physics, then dropped in and gone.</summary>
        private void ToBin(Grain g)
        {
            g.Skimmed = true;
            g.Body.linearVelocity = Vector2.zero;
            g.Body.angularVelocity = 0f;
            g.Body.simulated = false;
            g.Art.sortingOrder = CarryOrder;
            _binned++;
            _toBin.Add(new BinTrip { G = g, From = g.Body.transform.position });
        }

        /// <summary>Where a husk is <paramref name="t"/> seconds into its trip: an arc to over the bin's mouth, then straight down inside it.</summary>
        public static Vector2 BinPath(Vector2 from, Vector2 mouth, float t)
        {
            Vector2 over = mouth + new Vector2(0f, 0.3f);
            if (t < BinFlight)
                return Curve(from, new Vector2((from.x + over.x) * 0.5f, Mathf.Max(from.y, over.y) + 1f), over, Smooth(t / BinFlight));
            return Vector2.Lerp(over, mouth + new Vector2(0f, -0.25f), Mathf.Clamp01((t - BinFlight) / BinDrop));
        }

        public const float BinTripSeconds = BinFlight + BinDrop;

        private void StepBin(float dt)
        {
            for (int i = _toBin.Count - 1; i >= 0; i--)
            {
                BinTrip b = _toBin[i];
                if (b.G.Body == null) { _toBin.RemoveAt(i); continue; }
                b.T += dt;
                if (b.T >= BinTripSeconds)
                {
                    _toBin.RemoveAt(i);
                    _tub.Remove(b.G);
                    Destroy(b.G.Body.gameObject);
                    continue;
                }
                if (b.T >= BinFlight) b.G.Art.sortingOrder = BinHuskOrder;   // between the bin's back and front: it goes in
                b.G.Body.transform.position = BinPath(b.From, BinMouthWorld, b.T);
                b.G.Body.transform.rotation = Quaternion.Euler(0f, 0f, b.T * 400f);
            }
        }

        /// <summary>Skim the husk nearest the surface (the HUD's button, and the playtest): it goes to the bin.</summary>
        public bool SkimNext()
        {
            Grain best = TopHusk(_armHusk);   // not the one the arm is reaching for
            if (best == null) return false;
            Skim(best);
            return true;
        }

        /// <summary>Turn the germinating bed: a real shove to every grain in it.</summary>
        public void Turn()
        {
            ActiveOrder o = TubOrder;
            if (!TurnDue) return;
            _turned = true;
            int i = 0;
            foreach (var g in _tub)
            {
                if (g.Body == null || g.Skimmed || !g.Body.simulated) continue;
                float k = ((i++ * 37) % 11) / 11f - 0.5f;
                // A turn of the bed: each grain lifts and tumbles. The pile is far below the neck, and
                // KeepInVat is there should one still find a way out.
                Churn(g.Body, k);
            }
            bool turnPerfect = QualityBudget.InGreen(Mathf.Abs(GerminateProgress01 - TurnMid) / TurnHalf);
            Pay(o, turnPerfect ? QualityBudget.MaltTurn : QualityBudget.MaltTurn / 2,
                turnPerfect ? "Turned the seeds right on time" : "Turned the seeds before the roots tangled");
            CameraRig.Shake(0.05f);
            AudioManager.Play(Sfx.Tab);
            Changed?.Invoke();
        }

        /// <summary>
        /// Scoop the fresh leaves into the kiln's sack: the order leaves this bench for the
        /// Kiln bench, carrying how much sound grain it is. Any husk still in the jar was
        /// already charged for and is chaff; it does not go to the kiln.
        /// </summary>
        public void Scoop()
        {
            if (!CanScoop) return;
            ActiveOrder o = TubOrder;
            CountJar();
            int good = GoodInJar + SoundIn(_hand) + SoundIn(_back) + _planted;   // only what was in the jar goes to the kiln
            o.leafKinds = LeafKinds(_plantedKinds, _tub, good);
            _basketKinds.Clear();
            _basketKinds.AddRange(o.leafKinds);   // the basket keeps its plants while it is carried off, whatever the jar resets
            EmptyJar(keepBin: true);
            o.steepedGrains = good;
            o.kilnStep = KilnStep.Waiting;
            TubOrder = null;
            _plantedFor = 0f;
            _basketTaken = false;
            if (CraftingManager.Instance != null) CraftingManager.Instance.Advance(o);   // on to the Kiln
            AudioManager.Play(Sfx.Confirm);
            ResetJar();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ physics

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Return(dt);
            float waterY = JP(0f, WaterRow).y;
            if (Vat && TubOrder != null && TubOrder.steepStep == SteepStep.Soaking)   // the seeds roll all through the soak
            {
                _stirT += dt;
                Stir(_tub, _stirT, Mathf.Min(1f, _stirT, (1f - SoakProgress01) * SoakSeconds));   // eased in and out, so nothing lurches at either end
            }
            else _stirT = 0f;
            Vector2 jarAt = _jar != null ? (Vector2)_jar.position : Vector2.zero;
            foreach (var g in _tub)
            {
                if (g.Body == null) continue;
                if (_jar != null) KeepInVat(g, jarAt);
                MaltShared.SinkStep(g, dt);
                MaltShared.FlightStep(g, JarWorld.x + 1.55f);
                if (!g.Wet && !g.Skimmed && g.Body.simulated && _waterLevel == WaterRow && g.Body.position.y < waterY && g.Body.linearVelocity.y < 0f)
                {
                    g.Wet = true;
                    if (VfxWorld.Active != null)
                        VfxWorld.Active.Splash(new Vector2(g.Body.position.x, waterY), new Color(0.75f, 0.88f, 1f, 0.85f), 5, 1.7f, 0.05f, 0.4f);
                }
            }

            // The pour: a trickle off the sack's mouth, straight down the neck. A grain only
            // leaves the sack into clear air, so it never appears inside another one (the
            // overlap the solver used to fling out over the rim), and a jar filled to the
            // neck simply stops taking grain, the way a real one does.
            if (Pouring && _sack != null && _sack.Pours)
            {
                _pourDebt = Mathf.Min(1f, _pourDebt + dt * PourRate);
                Vector2 spout = SpoutWorld;
                if (_pourDebt >= 1f && Physics2D.OverlapCircle(spout, MaltShared.GrainRadius * 1.6f, GameLayers.ShopPropMask) == null)
                {
                    _pourDebt -= 1f;
                    int n = _poured++;
                    int day = SaveSystem.Instance != null && SaveSystem.Instance.State != null ? SaveSystem.Instance.State.day : 1;
                    // Husks only turn up once the road is far enough along to teach skimming.
                    bool husk = Data.Complexity.HusksOn(Data.Complexity.Level()) && (n * 7 + day * 3) % 9 < 2;
                    float j = ((n * 37) % 11) / 11f - 0.5f;
                    Grain g = MaltShared.SpawnGrain(transform, spout + new Vector2(j * 0.16f, 0f), husk, MaltShared.KindOf(TubOrder, n));
                    g.Body.linearVelocity = new Vector2(j * 0.5f, -0.8f);
                    if (!husk) MaltShared.Sink(g, _tub, 0.15f + 0.65f * (((n * 5) % 7) / 6f));
                    // Husks and seeds pass through each other: no seed can hold a husk under, so husks always float up to the
                    // top. Husks still bump each other (they stay apart) and the glass.
                    foreach (var o in _tub)
                        if (o.Husk != husk && o.Collider != null) Physics2D.IgnoreCollision(g.Collider, o.Collider, true);
                    _tub.Add(g);
                }
            }
        }

        private static void Pay(ActiveOrder o, int points, string reason) => MaltShared.Pay(o, points, Station, reason);
        private static void Charge(ActiveOrder o, int points, string reason) => MaltShared.Charge(o, points, Station, reason);
    }
}
