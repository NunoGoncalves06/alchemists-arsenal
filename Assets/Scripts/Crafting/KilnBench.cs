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
    /// The Kiln bench, after the Steep bench: the leaves the sprouted seeds grew into are
    /// dried here. Each order arrives in its own basket on the rack
    /// (<see cref="KilnStep.Waiting"/>); drag the leaves of the oldest onto the tray and they dry
    /// (<see cref="KilnStep.Drying"/>). The heat is fuel: every log thrown into the
    /// firebox burns for a while and the heat is what is burning. Hold it in the band;
    /// too hot scorches the leaves, too cool and they wilt instead of drying. Hot air rises through
    /// the tray (an <see cref="AreaEffector2D"/>): the hotter the kiln, the more the
    /// leaves dance on it.
    ///
    /// <para>This bench holds one order at a time and scores only what happens at it
    /// (station "Kiln"). Dried, the order goes on to Prep with its malt quality worked
    /// out from both benches' points. The Draught Kiln tends its own fire here.</para>
    /// </summary>
    public class KilnBench : MonoBehaviour
    {
        public static KilnBench Instance { get; private set; }

        public const string Station = "Kiln";
        public const float BenchTopY = -1.9f;
        private const float KilnScale = 1.2f;
        private static readonly Vector2 KilnLocal = new Vector2(0.6f, BenchTopY);
        private static readonly Vector2 PileLocal = new Vector2(4.6f, BenchTopY);
        private static readonly Vector2 RackLocal = new Vector2(-2.37f, BenchTopY);   // big baskets, between the view's edge and the kiln
        private static float RackScale => BasketView.TrueScale;

        public static float RackSpacing => RealSize.Wu(RealSize.Basket) + 0.2f;   // a basket's width and a gap: they stand apart, not touching

        /// <summary>
        /// Where basket <paramref name="slot"/> stands (bench-local x) when <paramref name="count"/> are
        /// waiting: the group is centred on the rack, so it never runs off the bench's left and the
        /// first basket (the one a hand takes) is wherever the group puts it.
        /// </summary>
        // The last basket stands where a single one does, clear of the kiln; the others line up to its left along the slab.
        public static float RackSlotX(int slot, int count) => RackLocal.x - (count - 1 - slot) * RackSpacing;

        public const float KilnSeconds = 12f;
        public const float HeatLow = 0.42f, HeatHigh = 0.72f;
        private const float HeatMid = (HeatLow + HeatHigh) * 0.5f, HeatHalf = (HeatHigh - HeatLow) * 0.5f;
        public const float LogBurnSeconds = 8f;
        private const int OrderKiln = 14, OrderFire = 15;

        private readonly List<LeafBody> _kiln = new List<LeafBody>();
        private readonly List<float> _logs = new List<float>();
        private readonly List<Rigidbody2D> _flyingLogs = new List<Rigidbody2D>();
        private LogFeeder _feeder;   // the draught kiln's own

        /// <summary>The draught kiln's log feeder is built (the harness checks it).</summary>
        public bool HasConveyor => _feeder != null;
        /// <summary>Logs the feeder is bringing to the fire right now.</summary>
        public int BeltLogCount => _feeder != null ? _feeder.Riding : 0;
        /// <summary>Logs thrown through the air right now (a hand's, or the old stoker's).</summary>
        public int FlyingLogCount => _flyingLogs.Count;
        private readonly List<SpriteRenderer> _rackSacks = new List<SpriteRenderer>();   // each basket's back
        private readonly List<BasketView> _rackBaskets = new List<BasketView>();
        private readonly List<UnityEngine.Rendering.SortingGroup> _rackGroups = new List<UnityEngine.Rendering.SortingGroup>();
        private readonly Dictionary<ActiveOrder, int> _viewOf = new Dictionary<ActiveOrder, int>();   // which basket of the pool holds each order's leaves
        private readonly List<ActiveOrder> _lay = new List<ActiveOrder>();
        private float _rackY;
        // The order's basket stands on the bench while its leaves dry, takes the dried leaves back, then goes off to Prep.
        private ActiveOrder _benchOrder, _leavingOrder;
        private bool _leaveMoving;

        /// <summary>A basket of dried leaves is still here or gliding off to Prep (Prep shows its basket once this is over).</summary>
        public bool BasketLeaving => _leavingOrder != null;
        private readonly List<ActiveOrder> _waiting = new List<ActiveOrder>();
        private readonly Dictionary<ActiveOrder, float> _arrived = new Dictionary<ActiveOrder, float>();   // when each basket reached the rack: the seeds in it grow from then
        private BasketView _carryBasket;
        private BasketView BenchView => _benchOrder != null ? ViewFor(_benchOrder) : null;

        private Camera _cam;
        private Transform _kilnT;
        private HearthFire _fire;
        private Woodpile _pile;
        private float _splitting;   // how long a log has been coming out of an old crate
        private AreaEffector2D _hotAir;
        private int _toDrop;
        private float _launchDebt, _nextKilnCharge, _hotFor, _coolFor, _kilnFor;
        private float _autoStokeAt;
        /// <summary>The kiln has been in the band at least once for this order: only then can it "go cool".</summary>
        private bool _reachedBand;

        /// <summary>
        /// Whether a kiln below the band costs a point: only once it has been warm (a kiln still
        /// heating up from cold has not "gone cool"), after 4 s of drying and 2 s below the band.
        /// </summary>
        public static bool CoolChargeDue(bool reachedBand, float kilnFor, float coolFor) =>
            reachedBand && kilnFor > 4f && coolFor > 2f;
        private int _kilnChunksPaid, _kilnSpotSkip;

        // The shake: halfway through drying the tray wants turning once, side to side.
        private bool _shaken, _stroke;
        private float _strokeStart, _strokeFar, _shakeCueFor;
        /// <summary>Drag this far one way, then back this far, to shake the tray (world units).</summary>
        public const float ShakeReach = 1.0f, ShakeBack = 0.8f;
        /// <summary>The leaves have dried halfway and the tray has not been shaken yet.</summary>
        public bool ShakeDue => KilnOrder != null && !_shaken && KilnProgress01 >= 0.5f;
        /// <summary>The tray was shaken for the order drying now.</summary>
        public bool Shaken => _shaken;

        /// <summary>A hand that went <paramref name="far"/> from where it pressed and is now <paramref name="now"/> has made one side-to-side stroke.</summary>
        public static bool ShakeStroke(float far, float now) => Mathf.Abs(far) >= ShakeReach && Mathf.Abs(far - now) >= ShakeBack;

        /// <summary>The points an order loses for a tray never shaken: the leaves toast unevenly.</summary>
        public static int UnevenCharge(bool shaken) => shaken ? 0 : QualityBudget.KilnUneven;

        /// <summary>Throws the leaves up and over, toward <paramref name="dir"/> (1 right, -1 left), so each lands on its other side.</summary>
        public static void ShakeLeaves(IReadOnlyList<LeafBody> leaves, float dir)
        {
            for (int i = 0; i < leaves.Count; i++)
            {
                LeafBody leaf = leaves[i];
                if (leaf == null) continue;
                // The whole leaf turns about its middle, both plates together, so the soft vein has nothing to fight.
                // Slow enough that even its low end still rises: no end is rammed into the tray it lies on.
                var lift = new Vector2(dir * (0.9f + 0.1f * (i % 4)), 3f + 0.15f * (i % 3));
                float spin = (i % 2 == 0 ? 1f : -1f) * 330f;
                Vector2 c = leaf.Centre;
                foreach (Rigidbody2D plate in new[] { leaf.Stem, leaf.Tip })
                {
                    Vector2 r = plate.worldCenterOfMass - c;
                    plate.WakeUp();
                    plate.linearVelocity += lift + spin * Mathf.Deg2Rad * new Vector2(-r.y, r.x);
                    plate.angularVelocity += spin;
                }
            }
        }

        /// <summary>Shakes the tray: the leaves are turned over by impulses, and they toast evenly.</summary>
        public void Shake(float dir = 1f)
        {
            if (KilnOrder == null || _shaken) return;
            _shaken = true;
            ShakeLeaves(_kiln, dir);
            AudioManager.Play(Sfx.Tab);
            if (VfxWorld.Active != null) VfxWorld.Active.Puff(KP(22f, MaltArt.KilnTrayY - 2f), new Color(0.9f, 0.8f, 0.6f, 0.3f), 4, 0.6f, 0.4f);
            Changed?.Invoke();
        }

        private void TrackShake(Vector2 p)
        {
            if (Pointer.PressedThisFrame) { _stroke = ShakeDue && !Draught && _carry == Carry.None && Vector2.Distance(p, KilnTrayWorld) < 2.2f; _strokeStart = p.x; _strokeFar = 0f; }
            if (!_stroke) return;
            if (!Pointer.Held || _fingers.Held != null || !ShakeDue) { _stroke = false; return; }   // let go, or took a leaf instead
            float d = p.x - _strokeStart;
            if (Mathf.Abs(d) > Mathf.Abs(_strokeFar)) _strokeFar = d;
            if (ShakeStroke(_strokeFar, d)) { _stroke = false; Shake(-Mathf.Sign(_strokeFar)); }
        }
        private float _kilnCredit;   // yellow chunks pay half: the fraction carried to the next
        /// <summary>The last batch, dried and cooling on the tray until it is swept off.</summary>
        private readonly List<LeafBody> _dried = new List<LeafBody>();
        private PointerGrabber _fingers;   // picks up single leaves off the tray

        // Glides in motion: dried leaves into their basket, and that basket off to Prep.
        private sealed class Move
        {
            public Transform T; public LeafBody Leaf; public Vector2 From, To; public float Age, Dur, Arc; public bool Fade; public Action Done;
        }
        private readonly List<Move> _moves = new List<Move>();
        private List<Combat.ElementType> _driedKinds;
        private readonly List<LeafBody> _gathering = new List<LeafBody>();
        private Vector2 _hand, _handSpeed;

        /// <summary>The leaves on the tray (the playtest counts and watches them).</summary>
        public IReadOnlyList<LeafBody> TrayLeaves => _kiln.Count > 0 ? _kiln : _dried;
        private const float LeafLength = 0.82f, LeafThickness = 0.07f, LeafMass = 0.07f;

        // Hands on the bench: a sack of fresh leaves, or a log.
        private enum Carry { None, Malt, Log }
        private Carry _carry;
        /// <summary>A sack of malt or a log is in the hand.</summary>
        public bool Carrying => _carry != Carry.None;
        private SpriteRenderer _carryArt;
        private BenchGauge _thermo;

        public Vector2 KilnTrayWorld => _kilnT != null ? KP(22f, MaltArt.KilnTrayY - 1f) : (Vector2)transform.position;
        public Vector2 FireboxWorld => _kilnT != null ? ArchCentre : (Vector2)transform.position;
        /// <summary>The rack of sacks of fresh leaves waiting for the kiln.</summary>
        public Vector2 RackWorld => (Vector2)transform.position + RackLocal + new Vector2(0f, SackHeight * 0.5f);

        /// <summary>The basket a hand takes next: the first on the rack (the oldest order waiting).</summary>
        public Bounds NextBasketBounds
        {
            get
            {
                ActiveOrder o = NextWaiting;
                return o != null && _viewOf.TryGetValue(o, out int j) && _rackSacks[j].enabled ? _rackSacks[j].bounds : new Bounds(RackWorld, Vector3.zero);
            }
        }

        /// <summary>The baskets standing on the bench, left to right (the playtest checks they are all in view).</summary>
        public List<Bounds> StandingBaskets()
        {
            var r = new List<Bounds>();
            foreach (ActiveOrder o in _lay) if (_viewOf.TryGetValue(o, out int j) && _rackSacks[j].enabled) r.Add(_rackSacks[j].bounds);
            r.Sort((a, b) => a.center.x.CompareTo(b.center.x));
            return r;
        }

        /// <summary>The sack art's height at scale 1, below its hook.</summary>
        private const float SackHeight = 25f / MaltArt.PPU;

        /// <summary>A short line about what the bench wants next, for the station's caption.</summary>
        public string Hint
        {
            get
            {
                ActiveOrder kiln = KilnOrder;
                if (Splitting && _logs.Count == 0) return "No logs, and no gold for any. Splitting an old crate...";
                if (OutOfLogs && _logs.Count < 2) return "Out of logs. Buy more beside the pile.";
                if (kiln != null && Heat01 > HeatHigh) return "Too hot. Let the fire burn down.";
                if (kiln != null && Heat01 < HeatLow && !Draught) return "The kiln is cooling. Drag a log into the fire.";
                if (CanLoadKiln) return "Fresh leaves are waiting. Drag the leaves from the basket onto the kiln tray.";
                if (kiln != null && ShakeDue && !Draught) return "Halfway. Drag across the tray to shake the leaves over.";
                if (kiln != null) return "The leaves are drying. Keep the heat in the green.";
                return "";
            }
        }

        public bool Attended { get; set; }

        /// <summary>The order drying on the tray: always one at the Kiln stage.</summary>
        private ActiveOrder _kilnOrder;
        public ActiveOrder KilnOrder
        {
            get
            {
                if (_kilnOrder != null && CraftingManager.Instance != null && !CraftingManager.Instance.Holds(_kilnOrder)) _kilnOrder = null;   // replaced order
                return _kilnOrder;
            }
            private set => _kilnOrder = value;
        }

        public float KilnProgress01 { get; private set; }
        public float Heat01 { get; private set; } = 0.12f;
        public int LogsBurning => _logs.Count;

        /// <summary>The oldest order whose fresh leaves are waiting on the rack, or null.</summary>
        public ActiveOrder NextWaiting
        {
            get
            {
                var cm = CraftingManager.Instance;
                if (cm == null) return null;
                foreach (ActiveOrder o in cm.Orders)
                    if (o.stage == BrewStage.Kiln && o.kilnStep == KilnStep.Waiting && o != KilnOrder) return o;
                return null;
            }
        }

        public bool CanLoadKiln => KilnOrder == null && NextWaiting != null && !Coming(NextWaiting);

        /// <summary>The newest basket while the Steep bench's basket is still bringing it here: not shown, not taken yet.</summary>
        private bool Coming(ActiveOrder o) => _waiting.Count > 0 && o == _waiting[_waiting.Count - 1] && ShopWorld.Instance != null
            && ShopWorld.Instance.Steep != null && ShopWorld.Instance.Steep.BasketOnItsWay;
        public bool CanStoke => KilnOrder != null && Wood > 0 && _logs.Count + _flyingLogs.Count + BeltLogCount < 4;

        private static RunState Run => SaveSystem.Instance != null ? SaveSystem.Instance.State : null;

        /// <summary>Logs left to burn (no run at all, as in the bench sims, never runs out).</summary>
        public static int Wood => Run != null ? Run.logs : LogStock.Max;

        /// <summary>No wood left with leaves on the tray.</summary>
        public bool OutOfLogs => KilnOrder != null && Wood <= 0;

        /// <summary>No wood, and no gold to buy a bundle with: an old crate is being split for some.</summary>
        public bool Splitting => OutOfLogs && !LogStock.CanBuy(Run);

        /// <summary>Buys <paramref name="bundles"/> of logs; they are stacked on the pile at once.</summary>
        public bool BuyLogs(int bundles)
        {
            if (!LogStock.Buy(Run, bundles)) return false;
            SaveSystem.Instance.MarkDirty();
            AudioManager.Play(Sfx.Coin);
            Changed?.Invoke();
            return true;
        }

        /// <summary>The draught kiln tends its own fire.</summary>
        public bool Draught => MaltShared.HasUpgrade(UpgradeCatalog.DraughtKiln);

        public Vector2 PileWorld => (Vector2)transform.position + PileLocal + new Vector2(0f, Draught ? 1.0f : 0.5f);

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
            PixelArt.AddSprite(plank, ShopArt.Bench("bench_stone"), 2, Look.On ? 12.4f : 11.4f);
            AddBenchTop(plank);

            BuildKiln();

            if (Draught)
            {
                Vector2 arch = KP((MaltArt.ArchX0 + MaltArt.ArchX1 + 1) * 0.5f, MaltArt.ArchBottom + 0.3f);
                _feeder = LogFeeder.Create(transform, new Vector2(KP(MaltArt.KilnW - 1.5f, 0f).x - transform.position.x, BenchTopY),
                    new Vector2(KP(MaltArt.ArchX1 - 2f, 0f).x, arch.y), arch + Vector2.right * 0.1f, Catch);
            }
            else _pile = Woodpile.Create(transform, PileLocal, 10, counted: false);   // the note over it counts them

            _fingers = gameObject.AddComponent<PointerGrabber>();
            _fingers.Configure(cam, GameLayers.ShopPropMask, 0.2f);
            _fingers.Enabled = () => Attended && !Carrying;

            // The rack: one crate of sprouted malt per order waiting for the kiln.
            for (int i = 0; i < RunState.MaxParty; i++)   // one per fighter at most
            {
                var s = new GameObject("RackSack" + i);
                s.transform.SetParent(transform, false);
                // The art hangs from its pivot: raise it by its own height to stand on the bench.
                // (the canvas is 30 px tall, 5 more than SackHeight: the bottom stays where it was at the old 0.6 scale)
                _rackY = RackLocal.y + SackHeight * 0.6f + 0.02f + 30f / MaltArt.PPU * (RackScale - 0.6f);
                s.transform.localPosition = new Vector2(RackSlotX(i, 1), _rackY);
                var view = BasketView.Create(s.transform, 10 + RunState.MaxParty - i, RackScale);   // the one a hand takes is in front
                view.SetVisible(false);
                _rackBaskets.Add(view);
                _rackGroups.Add(view.Root.GetComponent<UnityEngine.Rendering.SortingGroup>());
                _rackSacks.Add(view.Back);
            }

            var carry = new GameObject("Carried");
            carry.transform.SetParent(transform, false);
            _carryArt = MaltShared.AddArt(carry.transform, MaltArt.Log(), 30, 1.2f);   // a log in the hand
            _carryArt.enabled = false;
            _carryBasket = BasketView.Create(carry.transform, 30, BasketView.TrueScale);   // or a basket, held by its middle
            _carryBasket.Root.localPosition = new Vector3(0f, _carryBasket.Back.bounds.size.y * 0.5f, 0f);
            _carryBasket.Back.color = _carryBasket.Rim.color = new Color(1f, 1f, 1f, 0f);   // only its leaves are in the hand; the drawn-but-clear basket keeps the hand's size
            _carryBasket.SetVisible(false);

            // The instrument: a thermometer by the kiln.
            _thermo = BenchGauge.Create(transform, KP(MaltArt.KilnW + 5f, MaltArt.KilnH * (Draught ? 0.28f : 0.45f)), 2.2f, true, 30, fillMode: true, name: "Thermometer");
            _thermo.SetBand(HeatLow, HeatHigh);
            _thermo.SetPerfect(HeatMid - HeatHalf * QualityBudget.GreenShare(), HeatMid + HeatHalf * QualityBudget.GreenShare());
        }

        /// <summary>Kiln art pixel to world.</summary>
        private Vector2 KP(float px, float py) => KilnPoint(_kilnT.position, px, py);

        public static Vector2 KilnPoint(Vector2 origin, float px, float py) =>
            origin + new Vector2((px - MaltArt.KilnW * 0.5f) / MaltArt.PPU, (MaltArt.KilnH - py) / MaltArt.PPU) * KilnScale;

        /// <summary>The bench top, with a low stop at each end so nothing slides off the sides.</summary>
        public static void AddBenchTop(GameObject plank)
        {
            var top = plank.AddComponent<EdgeCollider2D>();
            top.points = new[] { new Vector2(-6f, 0.45f), new Vector2(-6f, 0f), new Vector2(6f, 0f), new Vector2(6f, 0.45f) };
            top.sharedMaterial = PhysicsMaterials.Wood;
            GameLayers.Assign(plank, GameLayers.ShopStatic);
        }

        /// <summary>The drying tray: a floor with a tall lip at each end, so leaves stay on it.</summary>
        public static GameObject BuildTray(Transform parent, Vector2 kilnOrigin)
        {
            var tray = new GameObject("Tray");
            tray.transform.SetParent(parent, false);
            var edge = tray.AddComponent<EdgeCollider2D>();
            const float lip = 8f;   // art pixels
            edge.points = MaltShared.ToLocal(tray.transform, new List<Vector2>
            {
                KilnPoint(kilnOrigin, 2.5f, MaltArt.KilnTrayY - lip), KilnPoint(kilnOrigin, 2.5f, MaltArt.KilnTrayY),
                KilnPoint(kilnOrigin, 41.5f, MaltArt.KilnTrayY), KilnPoint(kilnOrigin, 41.5f, MaltArt.KilnTrayY - lip),
            });
            edge.edgeRadius = 0.03f;
            edge.sharedMaterial = PhysicsMaterials.Iron;
            GameLayers.Assign(tray, GameLayers.ShopStatic);
            return tray;
        }

        private void BuildKiln()
        {
            var go = new GameObject("Kiln");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = KilnLocal;
            _kilnT = go.transform;
            MaltShared.AddArt(_kilnT, MaltArt.Kiln(Draught), OrderKiln, KilnScale);

            // The drying tray and its two lips.
            BuildTray(_kilnT, _kilnT.position);

            // Hot air up through the perforated tray.
            var air = new GameObject("HotAir");
            air.transform.SetParent(_kilnT, false);
            Vector2 a = KP(2.5f, MaltArt.KilnTrayY), b = KP(41.5f, MaltArt.KilnTrayY - 9f);
            air.transform.position = (a + b) * 0.5f;
            var abox = air.AddComponent<BoxCollider2D>();
            abox.size = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
            abox.isTrigger = true;
            abox.usedByEffector = true;
            _hotAir = air.AddComponent<AreaEffector2D>();
            _hotAir.useGlobalAngle = true;
            _hotAir.forceAngle = 90f;
            _hotAir.forceMagnitude = 0f;
            _hotAir.useColliderMask = true;
            _hotAir.colliderMask = GameLayers.ShopPropMask;
            GameLayers.Assign(air, GameLayers.ShopStatic);

            // The fire in the arch.
            Vector2 foot = KP((MaltArt.ArchX0 + MaltArt.ArchX1 + 1) * 0.5f, MaltArt.ArchBottom + 0.3f);
            _fire = HearthFire.Create(transform, foot - (Vector2)transform.position, 1.35f, 1.02f, OrderFire, 28);
        }

        // -------------------------------------------------------------- the day

        public void NewDay()
        {
            Sweep(_kiln);
            Sweep(_dried);
            Sweep(_gathering);
            _moves.Clear();
            _benchOrder = _leavingOrder = null; _leaveMoving = false;
            _viewOf.Clear();
            foreach (var l in _flyingLogs) if (l != null) Destroy(l.gameObject);
            _logs.Clear(); _flyingLogs.Clear();
            if (_feeder != null) _feeder.Clear();
            _toDrop = 0;
            KilnOrder = null;
            Heat01 = 0.12f;
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- input

        private void Update()
        {
            if (AlchemistsArsenal.Core.TimeControl.Paused) return;   // the pause menu: nothing here moves or reads the pointer
            float dt = Time.deltaTime;

            if (Attended)
            {
                Vector2 p = Pointer.World(_cam);
                if (dt > 0f) _handSpeed = Vector2.Lerp(_handSpeed, (p - _hand) / dt, 1f - Mathf.Exp(-20f * dt));
                _hand = p;
                if (Pointer.PressedThisFrame && !Pointer.OverUI) Click(p);
                TrackShake(p);
                if (_carry != Carry.None)
                {
                    if (Pointer.Held) MoveCarried(p);
                    else Drop(p);
                }
            }
            else { CancelCarry(); _handSpeed = Vector2.zero; }

            StepMoves(dt);
            DrawRack();
            UpdateKiln(dt);
            if (_feeder != null) { _feeder.Stock(Wood); _feeder.Tick(dt); }
            DrawKiln(dt);
            DrawGauge();
        }

        /// <summary>One basket on the bench per order at the kiln, holding that order's plants: sprouts that grow into leaves there.</summary>
        private void DrawRack()
        {
            _waiting.Clear();
            var cm = CraftingManager.Instance;
            if (cm != null)
                foreach (ActiveOrder o in cm.Orders)
                    if (o.stage == BrewStage.Kiln && o.kilnStep == KilnStep.Waiting) _waiting.Add(o);
            if (_benchOrder != null && KilnOrder != _benchOrder) _benchOrder = null;   // the order was replaced
            if (_arrived.Count > _waiting.Count)
            {
                var gone = new List<ActiveOrder>();
                foreach (ActiveOrder o in _arrived.Keys) if (!_waiting.Contains(o)) gone.Add(o);
                foreach (ActiveOrder o in gone) _arrived.Remove(o);
            }
            // Left to right: a basket still taking its dried leaves, the one drying, then those waiting.
            _lay.Clear();
            if (_leavingOrder != null && !_leaveMoving) _lay.Add(_leavingOrder);
            if (_benchOrder != null) _lay.Add(_benchOrder);
            _lay.AddRange(_waiting);
            var stale = new List<ActiveOrder>();
            foreach (ActiveOrder o in _viewOf.Keys) if (o != _leavingOrder && !_lay.Contains(o)) stale.Add(o);
            foreach (ActiveOrder o in stale) _viewOf.Remove(o);
            foreach (ActiveOrder o in _lay) ViewFor(o);
            for (int j = 0; j < _rackBaskets.Count; j++)
                if (!_viewOf.ContainsValue(j)) _rackBaskets[j].SetVisible(false);
            ActiveOrder next = NextWaiting;
            for (int i = 0; i < _lay.Count; i++)
            {
                ActiveOrder o = _lay[i];
                int j = _viewOf[o];
                BasketView view = _rackBaskets[j];
                if (Coming(o)) { if (view.Back.enabled) view.SetVisible(false); continue; }   // the steep bench's basket is still sliding in: that one is it
                if (!view.Back.enabled) view.SetVisible(true);   // (it would bring back leaves already taken out)
                if (o != _benchOrder && o != _leavingOrder)
                {
                    view.Show(Kinds(o), RackStage(o));
                    if (o == next && _carry == Carry.Malt)   // its leaves are in the hand: the basket stays, empty
                        for (int k = 0; k < view.Items.Count; k++) view.Items[k].enabled = false;
                }
                _rackGroups[j].sortingOrder = 10 + RunState.MaxParty - j;
                _rackSacks[j].transform.parent.parent.localPosition = new Vector3(RackSlotX(i, _lay.Count), _rackY, 0f);
            }
            if (_leavingOrder != null && _leaveMoving) _rackGroups[_viewOf[_leavingOrder]].sortingOrder = 30;   // crosses in front of the kiln
        }

        /// <summary>The basket of the pool that holds <paramref name="o"/>'s leaves (one is given the first time).</summary>
        private BasketView ViewFor(ActiveOrder o)
        {
            if (!_viewOf.TryGetValue(o, out int j))
            {
                j = 0;
                while (j < _rackBaskets.Count - 1 && _viewOf.ContainsValue(j)) j++;
                _viewOf[o] = j;
            }
            return _rackBaskets[j];
        }

        /// <summary>The plants an order's basket holds: the ones planted, or the recipe's when none were recorded.</summary>
        private static List<Combat.ElementType> Kinds(ActiveOrder o)
        {
            int n = o.leafKinds != null && o.leafKinds.Count > 0 ? o.leafKinds.Count : Mathf.Max(1, o.steepedGrains);
            var kinds = new List<Combat.ElementType>(n);
            for (int i = 0; i < n; i++) kinds.Add(MaltShared.LeafKind(o, i));
            return kinds;
        }

        /// <summary>The seeds arrive sprouting and grow in the basket: sprouts, then shoots, then leaves.</summary>
        private int RackStage(ActiveOrder o)
        {
            if (!_arrived.TryGetValue(o, out float t)) _arrived[o] = t = Time.time;
            return SteepBench.BasketGrowth(Time.time - t, false);
        }

        private void MoveCarried(Vector2 p)
        {
            if (_carryArt != null) _carryArt.transform.parent.position = p;
        }

        /// <summary>Let go of what the hand carries: where it lands decides what happens.</summary>
        private void Drop(Vector2 p)
        {
            Carry what = _carry;
            bool onTray = what == Carry.Malt && Vector2.Distance(p, KilnTrayWorld) < 1.8f && CanLoadKiln;
            CancelCarry();
            switch (what)
            {
                case Carry.Malt:
                    if (onTray) LoadKiln();
                    break;
                case Carry.Log:
                    if (Vector2.Distance(p, FireboxWorld) < 1.4f) Stoke(p);
                    break;
            }
        }

        private void CancelCarry()
        {
            // Leaves let go anywhere but the tray fall back into their basket (it never left the rack).
            _carry = Carry.None;
            if (_carryArt != null) _carryArt.enabled = false;
            if (_carryBasket != null) _carryBasket.SetVisible(false);
        }

        private void StartCarry(Carry what, Sprite art, float scale, Vector2 at)
        {
            _carry = what;
            if (_carryArt == null) return;
            _carryArt.sprite = art;
            _carryArt.sharedMaterial = SpriteMaterials.For(art);
            _carryArt.transform.localScale = Vector3.one * scale;
            _carryArt.transform.parent.position = at;
            _carryArt.enabled = true;
        }

        private void DrawGauge()
        {
            if (_thermo == null) return;
            _thermo.SetValue(Heat01, Heat01 > HeatHigh ? new Color(0.84f, 0.27f, 0.31f)
                : Heat01 < HeatLow ? new Color(0.25f, 0.56f, 0.82f) : new Color(0.31f, 0.68f, 0.35f));
            _thermo.SetText(KilnOrder == null ? "" : ShakeDue && !Draught ? "shake the tray" : $"dry {Mathf.RoundToInt(KilnProgress01 * 100f)}%");
        }

        private void Click(Vector2 p)
        {
            if (Vector2.Distance(p, PileWorld) < 1.0f)
            {
                if (CanStoke) StartCarry(Carry.Log, MaltArt.Log(), 1.2f, p);
                return;
            }
            if (Vector2.Distance(p, NextBasketBounds.center) < 1.3f && CanLoadKiln)
            {
                // The leaves come up in the hand, the very plants the basket held; the basket stays on the rack.
                ActiveOrder o = NextWaiting;
                _carry = Carry.Malt;
                _carryArt.enabled = false;
                _carryBasket.SetVisible(true);
                _carryBasket.Show(Kinds(o), RackStage(o));
                _carryArt.transform.parent.position = p;
            }
        }

        /// <summary>Put the leaves of the oldest waiting basket on the tray: the kiln takes that order. The basket stays on the bench.</summary>
        public void LoadKiln()
        {
            if (!CanLoadKiln) return;
            ActiveOrder o = NextWaiting;
            _benchOrder = o;
            BasketView view = ViewFor(o);
            view.Show(Kinds(o), RackStage(o));
            foreach (var item in view.Items) item.enabled = false;   // the hand already took them: the basket stays empty
            o.kilnStep = KilnStep.Drying;
            KilnOrder = o;
            KilnProgress01 = 0f;
            _kilnChunksPaid = 0;
            _kilnCredit = 0f;
            _kilnFor = 0f;
            _shaken = _stroke = false;
            _shakeCueFor = 0f;
            _hotFor = _coolFor = 0f;
            _reachedBand = false;
            _nextKilnCharge = 0f;
            _toDrop = o.leafKinds != null && o.leafKinds.Count > 0 ? o.leafKinds.Count : Mathf.Max(1, o.steepedGrains);
            _launchDebt = 0f;
            _kilnSpotSkip = 0;
            // The hand laid them on the tray: they are there now, no second trip out of the basket.
            for (int k = 0; k < _toDrop; k++) _kiln.Add(TipLeaf(k));
            _toDrop = 0;
            AudioManager.Play(Sfx.Confirm);
            Changed?.Invoke();
        }

        /// <summary>A log let go at <paramref name="from"/> drops into the firebox.</summary>
        public void Stoke(Vector2 from)
        {
            if (!CanStoke || !LogStock.Take(Run)) return;
            var go = new GameObject("Log");
            go.transform.SetParent(transform, false);
            go.transform.position = from;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.mass = 0.6f;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.6f, 0.26f);
            MaltShared.AddArt(go.transform, MaltArt.Log(), OrderFire + 1, 1f);
            GameLayers.Assign(go, GameLayers.ShopProp);
            col.excludeLayers = ~0;   // it flies clean into the arch
            rb.linearVelocity = MaltShared.Launch(from, ArchCentre, Mathf.Clamp(Vector2.Distance(from, ArchCentre) * 0.18f, 0.25f, 0.7f));
            rb.angularVelocity = 360f;
            _flyingLogs.Add(rb);
            AudioManager.Play(Sfx.Tab);
        }

        /// <summary>
        /// A log from the pile into the firebox: the draught kiln's feeder rolls one out of its
        /// crib and carries it in; without one it is thrown (the playtest's stoke).
        /// </summary>
        public void Stoke()
        {
            if (_feeder == null) { Stoke(PileWorld + new Vector2(-0.2f, 0.3f)); return; }
            if (CanStoke && LogStock.Take(Run)) _feeder.Send();
        }

        /// <summary>A log has come to rest in the fire at <paramref name="at"/>, and catches.</summary>
        private void Catch(Vector2 at)
        {
            _logs.Add(LogBurnSeconds);
            if (VfxWorld.Active != null) VfxWorld.Active.Burst(at, new Color(1f, 0.6f, 0.2f), 12, 2.2f, 0.08f, 0.5f);
        }

        private Vector2 ArchCentre => KP((MaltArt.ArchX0 + MaltArt.ArchX1 + 1) * 0.5f, MaltArt.ArchTop + 6f);

        // ------------------------------------------------------------ physics

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            // Fresh leaves tipped from their basket over the tray: one after another, spread
            // along it, each fluttering down onto the ones already there.
            if (_toDrop > 0 && _benchOrder != null)
            {
                _launchDebt = Mathf.Min(1f, _launchDebt + dt * 16f);
                if (_launchDebt >= 1f)
                {
                    _launchDebt -= 1f;
                    _toDrop--;
                    _kiln.Add(TipLeaf(_kiln.Count));
                }
            }
            KeepOnTray(_kiln, _fingers != null ? _fingers.Held : null, dt);
            KeepOnTray(_dried, _fingers != null ? _fingers.Held : null, dt);
            if (Attended && !Pointer.Held) LeafBody.Brush(_hand, _handSpeed, 0.5f);

            // Logs into the firebox.
            Vector2 a0 = KP(MaltArt.ArchX0, MaltArt.ArchTop), a1 = KP(MaltArt.ArchX1 + 1, MaltArt.ArchBottom + 1);
            for (int i = _flyingLogs.Count - 1; i >= 0; i--)
            {
                Rigidbody2D log = _flyingLogs[i];
                if (log == null) { _flyingLogs.RemoveAt(i); continue; }
                Vector2 p = log.position;
                bool inArch = p.x >= Mathf.Min(a0.x, a1.x) && p.x <= Mathf.Max(a0.x, a1.x)
                              && p.y <= Mathf.Max(a0.y, a1.y) && p.y >= Mathf.Min(a0.y, a1.y);
                if (inArch || p.y < transform.position.y + BenchTopY - 1f)
                {
                    if (inArch) Catch(p);
                    Destroy(log.gameObject);
                    _flyingLogs.RemoveAt(i);
                }
            }

            // The hot air through the tray. Half a leaf weighs about 0.34 N: the draught at full
            // heat peaks just under that, so the leaves shiver and shift the hotter it runs, but
            // never lift off the tray.
            if (_hotAir != null)
            {
                _hotAir.forceMagnitude = Heat01 * 0.16f;
                _hotAir.forceVariation = Heat01 * 0.14f;
            }
        }

        /// <summary>The <paramref name="i"/>th leaf on the tray: the plant its seed was, fresh or dried.</summary>
        private Sprite KilnLeafArt(int i, bool dried) =>
            MaltArt.Leaf(MaltShared.LeafKind(KilnOrder, i), dried) ?? MaltArt.Grain(false, 3);

        private LeafBody NewLeaf(Vector2 at, int i)
        {
            LeafBody leaf = LeafBody.Create(transform, "KilnLeaf", at, KilnLeafArt(i, false), LeafLength, LeafThickness, LeafMass, OrderFire + 2, seed: i);
            float lean = ((i * 47) % 60 - 30) * Mathf.Deg2Rad;
            leaf.Push(new Vector2(Mathf.Sin(lean) * 1.2f, -0.4f), (i % 2 == 0 ? 1f : -1f) * 160f);
            leaf.Stem.gameObject.AddComponent<Grabbable2D>();
            leaf.Tip.gameObject.AddComponent<Grabbable2D>();
            return leaf;
        }

        /// <summary>
        /// The warm air rising round the tray turns a drifting leaf back over it, and one that
        /// is let go off to the side drifts back over it. One that still falls lands on the bench
        /// top and stays there to be picked up: it is never moved or lost.
        /// </summary>
        private void KeepOnTray(List<LeafBody> leaves, Grabbable2D held, float dt) =>
            KeepOnTray(leaves, held, dt, KP(7f, 0f).x, KP(37f, 0f).x, KP(0f, MaltArt.KilnTrayY).y);

        /// <summary>The bench's keep-on-tray step, with the tray's edges given (the simulation test runs this very code).</summary>
        public static void KeepOnTray(List<LeafBody> leaves, Grabbable2D held, float dt, float left, float right, float floor)
        {
            foreach (LeafBody leaf in leaves)
            {
                if (held != null && (held.Body == leaf.Stem || held.Body == leaf.Tip)) continue;
                float push = TrayPushX(leaf.Centre, left, right, floor, leaf.Stem.linearVelocity.x);
                if (push != 0f) leaf.Push(new Vector2(push, 0f) * dt);
            }
        }

        /// <summary>Leaf <paramref name="k"/> comes out of the basket's leaves over the tray, lying as it lay, and falls onto it.</summary>
        private LeafBody TipLeaf(int k)
        {
            BasketView view = BenchView;
            float z = 0f;
            if (k < view.Items.Count) { z = view.Items[k].transform.eulerAngles.z; view.Items[k].enabled = false; }   // the picture in the basket becomes the leaf
            Vector2 at = new Vector2(KP(22f, 0f).x + ((k * 0.618f) % 1f - 0.5f) * 1.0f, KP(0f, MaltArt.KilnTrayY).y + 0.25f);   // just over the tray, where the hand let go
            LeafBody leaf = NewLeaf(at, k);
            float q = LeafLength * 0.25f;
            var ax = new Vector2(Mathf.Cos(z * Mathf.Deg2Rad), Mathf.Sin(z * Mathf.Deg2Rad));
            leaf.Stem.rotation = leaf.Tip.rotation = z;
            leaf.Stem.position = at - ax * q;
            leaf.Tip.position = at + ax * q;
            return leaf;
        }

        private void Go(Transform t, LeafBody leaf, Vector2 to, float dur, float arc, bool fade, Action done, float delay = 0f)
        {
            Vector2 from = leaf != null ? leaf.Centre : (Vector2)t.position;
            _moves.Add(new Move { T = t, Leaf = leaf, From = from, To = to, Dur = dur, Arc = arc, Fade = fade, Done = done, Age = -delay });
        }

        /// <summary>Every glide one step: eased, with a little arc.</summary>
        private void StepMoves(float dt)
        {
            for (int i = _moves.Count - 1; i >= 0; i--)
            {
                if (i >= _moves.Count) continue;
                Move m = _moves[i];
                if (m.Leaf == null && m.T == null) { _moves.RemoveAt(i); continue; }
                m.Age += dt;
                if (m.Age < 0f) continue;
                float u = Mathf.Clamp01(m.Age / m.Dur), e = u * u * (3f - 2f * u);
                Vector2 pos = Vector2.Lerp(m.From, m.To, e) + Vector2.up * (m.Arc * 4f * u * (1f - u));
                if (m.Leaf != null) m.Leaf.Place(pos); else m.T.position = pos;
                if (m.Fade && m.T != null)
                    foreach (SpriteRenderer sr in m.T.GetComponentsInChildren<SpriteRenderer>()) sr.color = new Color(1f, 1f, 1f, 1f - u);
                if (u < 1f) continue;
                _moves.RemoveAt(i);
                m.Done?.Invoke();
            }
        }

        /// <summary>
        /// The dried batch goes to Prep, left to right like the benches: every leaf arcs back into the basket it
        /// came from, which stands on the bench, and the basket then slides off to the right (toward Prep) with them.
        /// </summary>
        private void SendDried()
        {
            ActiveOrder owner = _benchOrder;
            _benchOrder = null;
            if (_dried.Count == 0 || owner == null) return;
            _gathering.AddRange(_dried);
            _dried.Clear();
            List<Combat.ElementType> kinds = _driedKinds ?? new List<Combat.ElementType>();
            BasketView view = ViewFor(owner);
            _leavingOrder = owner; _leaveMoving = false;
            int total = _gathering.Count, inCount = 0;
            Vector2 mouth = view.Back.bounds.center + Vector3.up * (view.Back.bounds.size.y * 0.5f);
            for (int i = 0; i < _gathering.Count; i++)
            {
                LeafBody leaf = _gathering[i];
                if (leaf == null) { total--; continue; }
                leaf.Loose = true;   // frozen where it lies, then carried across by hand
                leaf.InAir = false;
                leaf.Stem.bodyType = leaf.Tip.bodyType = RigidbodyType2D.Kinematic;
                leaf.SetVelocity(Vector2.zero);
                Go(null, leaf, mouth, 0.5f, 0.8f, false, () =>
                {
                    if (leaf != null) { _gathering.Remove(leaf); Destroy(leaf.gameObject); }
                    inCount++;
                    if (_leavingOrder != owner) return;   // a new day came first
                    view.Show(kinds.GetRange(0, Mathf.Min(inCount, kinds.Count)), 3, true);
                    if (inCount < total) return;
                    _leaveMoving = true;
                    Transform t = _rackSacks[_viewOf[owner]].transform.parent.parent;
                    Go(t, null, new Vector2(OffRight(t.position.y).x, t.position.y), 1.5f, 0f, false, () => { if (_leavingOrder == owner) { _leavingOrder = null; _leaveMoving = false; } }, 0.3f);
                }, i * 0.06f);
            }
            if (total <= 0) _leavingOrder = null;
        }

        // Just past the edge of this bench's own view, wherever the camera is now (it may already be at the next bench).
        private float ViewHalf => _cam != null ? _cam.orthographicSize * _cam.aspect * 1.1f : 14f;

        private Vector2 OffRight(float y) => new Vector2(transform.position.x + ViewHalf, y);

        private Vector2 OffLeft(float y) => new Vector2(transform.position.x - ViewHalf, y);

        /// <summary>The sideways push that keeps a leaf above the tray from sliding past its ends; 0 below the tray or inside it.</summary>
        public static float TrayPushX(Vector2 at, float left, float right, float floor, float vx)
        {
            if (at.y < floor - 0.12f) return 0f;   // fell past the tray: it rests on the bench
            float off = at.x < left ? left - at.x : at.x > right ? right - at.x : 0f;
            return off != 0f && at.y > floor + 0.1f ? off * 22f - vx * 2f : 0f;
        }

        private static void Sweep(List<LeafBody> leaves)
        {
            foreach (LeafBody leaf in leaves) if (leaf != null) Destroy(leaf.gameObject);
            leaves.Clear();
        }

        // ------------------------------------------------------------- the kiln

        /// <summary>Burns <paramref name="logs"/> down by a step and says what heat they make: each adds its own, fading over its last two seconds.</summary>
        public static float Burn(List<float> logs, float dt)
        {
            float burning = 0f;
            for (int i = logs.Count - 1; i >= 0; i--)
            {
                logs[i] -= dt;
                if (logs[i] <= 0f) { logs.RemoveAt(i); continue; }
                burning += Mathf.Clamp01(logs[i] / 2f);
            }
            return 0.12f + 0.21f * burning;
        }

        /// <summary>The kiln's heat a step later, on its way to <paramref name="target"/>.</summary>
        public static float Warm(float heat, float target, float dt) => Mathf.Lerp(heat, target, 1f - Mathf.Exp(-0.55f * dt));

        private void UpdateKiln(float dt)
        {
            // Out of wood and out of gold: never stuck, only slow.
            _splitting = Splitting ? _splitting + dt : 0f;
            if (_splitting >= LogStock.SplitSeconds)
            {
                _splitting = 0f;
                LogStock.Split(Run);
                AudioManager.Play(Sfx.Tab);
                Changed?.Invoke();
            }

            float target = Burn(_logs, dt);

            // The draught kiln tends itself: a damper that keeps it off the top of the
            // band, and a stoker that keeps two logs burning while there is malt in it.
            if (Draught && KilnOrder != null)
            {
                target = Mathf.Min(target, HeatMid + 0.02f);   // the damper holds it on the green
                // A log in its last two seconds is already fading (see burning, above), and the next
                // takes about as long to arrive: count it as gone in time, or the heat dips.
                int strong = _flyingLogs.Count + BeltLogCount;
                foreach (float left in _logs) if (left > 2.6f) strong++;
                if (strong < 2 && CanStoke && Time.time >= _autoStokeAt)
                {
                    _autoStokeAt = Time.time + 1.2f;
                    Stoke();
                }
            }
            Heat01 = Warm(Heat01, target, dt);

            ActiveOrder o = KilnOrder;
            if (o == null) return;
            if (Draught && ShakeDue && (_shakeCueFor += dt) > 0.6f) Shake();   // the draught kiln shakes its own tray

            _kilnFor += dt;
            float speed = 1f / (KilnSeconds * (Draught ? 0.75f : 1f));
            bool hot = Heat01 > HeatHigh, cool = Heat01 < HeatLow;
            if (!hot && !cool)
            {
                _reachedBand = true;
                _hotFor = _coolFor = 0f;
                KilnProgress01 = Mathf.Min(1f, KilnProgress01 + dt * speed);
                int due = Mathf.FloorToInt(KilnProgress01 * QualityBudget.KilnTotal + 0.0001f);
                while (_kilnChunksPaid < due)
                {
                    _kilnChunksPaid++;
                    bool perfect = Draught || QualityBudget.InGreen(Mathf.Abs(Heat01 - HeatMid) / HeatHalf);   // the damper's promise
                    _kilnCredit += perfect ? 1f : QualityBudget.YellowShare;
                    int pts = Mathf.FloorToInt(_kilnCredit + 0.0001f);
                    _kilnCredit -= pts;
                    Pay(o, pts, perfect ? $"Dried dead on ({Mathf.RoundToInt(Heat01 * 100)}°)" : $"Dried in the band ({Mathf.RoundToInt(Heat01 * 100)}°)");
                }
            }
            else if (hot)
            {
                KilnProgress01 = Mathf.Min(1f, KilnProgress01 + dt * speed * 0.5f);
                _hotFor += dt;
                _coolFor = 0f;
                if (_hotFor > 0.8f && Time.time >= _nextKilnCharge)
                {
                    _nextKilnCharge = Time.time + 1f;
                    Charge(o, QualityBudget.KilnScorch, "Too hot in the kiln: the leaves are scorching");
                }
            }
            else
            {
                _coolFor = OutOfLogs ? 0f : _coolFor + dt;   // nobody is charged while they buy wood
                _hotFor = 0f;
                if (CoolChargeDue(_reachedBand, _kilnFor, _coolFor) && Time.time >= _nextKilnCharge)
                {
                    _nextKilnCharge = Time.time + 2f;
                    Charge(o, QualityBudget.KilnCool, "The kiln has gone cool: the leaves are wilting, not drying");
                }
            }

            // The leaves lose their green one after another, and curl as they go.
            for (int i = 0; i < _kiln.Count; i++)
            {
                LeafBody leaf = _kiln[i];
                float turned = Mathf.Clamp01(KilnProgress01 * 1.6f - (i * 7 % 13) / 13f * 0.6f);
                leaf.SetArt(KilnLeafArt(i, turned >= 0.5f));
                leaf.Tint = turned < 0.5f ? Color.Lerp(Color.white, new Color(0.92f, 0.84f, 0.68f), turned * 2f)
                                          : Color.Lerp(new Color(1f, 0.96f, 0.86f), Color.white, turned * 2f - 1f);
                if (!_shaken && i % 2 == 1) leaf.Tint *= Color.Lerp(Color.white, new Color(0.8f, 0.72f, 0.62f), turned);   // the side left to the heat browns
                leaf.DrawScale = 1f - 0.15f * turned;
                leaf.Curl = (0.10f + 0.05f * (i % 4)) * turned;
            }

            if (KilnProgress01 >= 1f) FinishMalt(o);
        }

        private void FinishMalt(ActiveOrder o)
        {
            o.kilnStep = KilnStep.Dried;
            if (UnevenCharge(_shaken) > 0) Charge(o, UnevenCharge(_shaken), "The tray was never shaken: the leaves toasted unevenly");
            o.MaltQuality01 = Mathf.Clamp01(o.maltPoints / (float)QualityBudget.MaltMax);
            if (VfxWorld.Active != null)
                VfxWorld.Active.Puff(KP(22f, MaltArt.KilnTrayY - 2f), new Color(0.9f, 0.8f, 0.6f, 0.4f), 6, 0.8f, 0.6f);
            AudioManager.Play(Sfx.Chime);
            // The order leaves the bench the moment it is dried (an order is only ever at one
            // bench); its malt stays where it is until the next batch is tipped on (LoadKiln).
            KilnOrder = null;
            _dried.AddRange(_kiln);
            _driedKinds = Kinds(o);
            _kiln.Clear();
            SendDried();   // on its way to Prep at once
            _toDrop = 0;
            if (CraftingManager.Instance != null) CraftingManager.Instance.Advance(o);   // on to Prep
            Changed?.Invoke();
        }

        private void DrawKiln(float dt)
        {
            if (_fire == null) return;
            float h = Mathf.Clamp01((Heat01 - 0.12f) / 0.55f);
            _fire.Logs = _logs.Count;
            _fire.Level = Mathf.MoveTowards(_fire.Level, _logs.Count > 0 ? Mathf.Lerp(0.35f, 1f, h) : 0f, dt * 1.5f);
            if (_pile != null) _pile.Show(Wood);

            // Heat shimmer off the tray while it is hot.
            if (VfxWorld.Active != null && Heat01 > 0.35f && VfxWorld.Active.Random01() < dt * 10f * Heat01)
                VfxWorld.Active.Mote(KP(6f + VfxWorld.Active.Random01() * 32f, MaltArt.KilnTrayY - 1f), new Vector2(0f, 0.8f),
                    new Color(1f, 0.85f, 0.6f, 0.18f), 0.12f, 0.8f, glow: false);
        }

        private static void Pay(ActiveOrder o, int points, string reason) => MaltShared.Pay(o, points, Station, reason);
        private static void Charge(ActiveOrder o, int points, string reason) => MaltShared.Charge(o, points, Station, reason);
    }
}
