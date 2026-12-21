using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.UI;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.PhysicsKit;
using AlchemistsArsenal.Systems;
using AlchemistsArsenal.Vfx;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// Everything you see of the cauldron, layered back to front:
    /// the far wall and upper rim, the brew's surface, a swirl that turns with the
    /// spoon, the floating herbs (projected from the surface simulation), then the
    /// lower rim and belly, which hide the part of each herb that is below the lip.
    /// Under it: the fire it sits over. Above it: steam and bubbles while it brews.
    ///
    /// What the stir is doing to it is all here to see: stirred too slowly the brew
    /// darkens and smokes as it catches on the bottom, and stirred too fast the
    /// surface heaves and then throws itself over the rim.
    ///
    /// Presentation only: it reads the pot and the liquid, it never changes them.
    /// </summary>
    public class CauldronView : MonoBehaviour
    {
        /// <summary>True size: the pot art is 456 px (3.56 units) across its handles, a 0.98 m pot.</summary>
        public static readonly float PotScale = RealSize.ScaleFor(456f / 128f, RealSize.Pot);

        /// <summary>How far under the pot's origin the trivet's feet stand, at scale 1 (art rows 208 to 560).</summary>
        public const float TrivetFeet = 352f / 128f;

        /// <summary>
        /// How far the pot sits below the trivet's frame so its belly rests in the ring, at scale 1. Measured on the
        /// baked art (128 px a unit): the ring's inner edge is 108 px out from the middle at row 351; the iron belly is
        /// that wide at row 341, the copper one (same legless shape, one row lower in its frame) at row 342.
        /// </summary>
        public static float PotDrop => (PhysicsCauldronManager.AutoStir ? 9f : 10f) / 128f;

        /// <summary>The brew's surface centre from the pot's origin, in world units, with the pot sat down in its ring.</summary>
        public static Vector2 MouthFromOrigin => (ShopArt.MouthOffset + Vector2.down * PotDrop) * PotScale;

        /// <summary>A herb in the brew, across: a real leaf (the brew is not held in the hand, so not enlarged).</summary>
        private static readonly float HerbWu = RealSize.Wu(RealSize.Leaf);

        /// <summary>Where the clockwork frame's crown hangs, from the pot's origin: over the mouth. The shop card is drawn from the same place.</summary>
        public static Vector2 CrownOffset => (ShopArt.MouthOffset + new Vector2(0f, 1.31f)) * PotScale;

        private const int OrderBack = 10, OrderLiquid = 11, OrderSwirl = 12, OrderHerbs = 13,
            OrderFire = 19, OrderFront = 20, OrderSpoon = 26;

        private PhysicsCauldronManager _pot;
        private Camera _cam;
        private SpriteRenderer _liquid, _swirl, _spoon;
        private HearthFire _fire;
        private Transform _surface, _swirlT, _spoonT;
        private ElementType _liquidElement = (ElementType)(-1);
        private float _swirlAngle, _steamClock, _bubbleClock, _smokeClock, _sprayClock, _spoonTilt;
        private readonly Dictionary<LiquidBody2D.Floater, SpriteRenderer> _herbs = new Dictionary<LiquidBody2D.Floater, SpriteRenderer>();
        private readonly List<LiquidBody2D.Floater> _gone = new List<LiquidBody2D.Floater>();

        public Vector2 MouthCentre { get; private set; }
        public float SurfaceRX { get; private set; }
        public float SurfaceRY { get; private set; }

        /// <summary>Build the pot's art under this object and wire it to <paramref name="pot"/>.</summary>
        public void Build(PhysicsCauldronManager pot, Camera cam)
        {
            _pot = pot;
            _cam = cam;
            Vector2 root = transform.position;
            _drop = PotDrop;
            MouthCentre = root + MouthFromOrigin;
            SurfaceRX = ShopArt.LiquidRX / ShopArt.PPU * PotScale;
            SurfaceRY = ShopArt.LiquidRY / ShopArt.PPU * PotScale;

            // The clockwork stirrer rebuilds the pot in copper, with its frame over it.
            // The trivet stays on the root; the pot and its brew sit _drop lower, down in its ring.
            bool clockwork = PhysicsCauldronManager.AutoStir;
            Sprite(ShopArt.Trivet(true), OrderBack - 1, "TrivetBack");
            Seat(Sprite(ShopArt.PotBack(clockwork), OrderBack, "PotBack"));
            _liquid = Seat(Sprite(ShopArt.Liquid(ElementType.Nature), OrderLiquid, "Liquid"));
            Seat(Sprite(ShopArt.PotFront(clockwork), OrderFront, "PotFront"));
            Sprite(ShopArt.Trivet(false), OrderFront + 1, "TrivetFront");   // the ring crosses the belly
            if (clockwork) BuildClockwork();

            // The swirl lives in "surface space": a unit disc squashed onto the mouth's
            // ellipse, so turning it in its own plane reads as the liquid turning.
            _surface = new GameObject("Surface").transform;
            _surface.SetParent(transform, false);
            _surface.position = MouthCentre;
            _surface.localScale = new Vector3(SurfaceRX / PotScale, SurfaceRY / PotScale, 1f);   // parent is scaled already
            _swirlT = new GameObject("Swirl").transform;
            _swirlT.SetParent(_surface, false);
            _swirl = _swirlT.gameObject.AddComponent<SpriteRenderer>();
            _swirl.sprite = ShopArt.Swirl();
            _swirl.sharedMaterial = SpriteMaterials.For(_swirl.sprite);
            _swirl.sortingOrder = OrderSwirl;
            _swirl.color = new Color(1f, 1f, 1f, 0f);

            // Fire on the floor under the trivet's ring; a warm glow on the floor.
            _fire = HearthFire.Create(transform, new Vector2(0f, -TrivetFeet), 3.1f, 2.1f, OrderFire, OrderSpoon - 2);
            _fire.Level = 1f;
            _fire.Logs = 4;

            // The spoon you hold; a clockwork pot has none, the paddle does the stirring.
            if (!clockwork)
            {
                _spoonT = new GameObject("SpoonArt").transform;
                _spoonT.SetParent(transform.parent, false);
                Sprite handle = ShopArt.PaddleHandle();
                if (handle != null)
                {
                    // The long paddle: the handle over the rim, the blade (same frame) under the lip, in the brew.
                    _spoon = _spoonT.gameObject.AddComponent<SpriteRenderer>();
                    _spoon.sprite = handle;
                    _spoon.sharedMaterial = SpriteMaterials.For(handle);
                    _spoon.sortingOrder = OrderSpoon;
                    _spoonT.localScale = Vector3.one * PotScale;
                    var blade = new GameObject("Blade").transform;
                    blade.SetParent(_spoonT, false);
                    _blade = blade.gameObject.AddComponent<SpriteRenderer>();
                    _blade.sprite = ShopArt.PaddleBlade();
                    _blade.sharedMaterial = SpriteMaterials.For(_blade.sprite);
                    _blade.sortingOrder = OrderFire - 1;
                }
                else _spoon = PixelArt.AddSprite(_spoonT.gameObject, PixelSprites.Spoon(), OrderSpoon, 0.95f);
                _spoonT.position = RestSpoon();
            }

            // The wrong-way notice: red letters and nothing else, over the pot.
            var wrongGo = new GameObject("WrongWay");
            wrongGo.transform.SetParent(transform.parent, false);
            wrongGo.transform.position = MouthCentre + new Vector2(0f, 1.7f);
            _wrongText = wrongGo.AddComponent<TextMeshPro>();
            _wrongText.font = UITheme.Display;
            _wrongText.fontStyle = FontStyles.Bold;
            _wrongText.fontSize = 6f;
            _wrongText.alignment = TextAlignmentOptions.Center;
            _wrongText.textWrappingMode = TextWrappingModes.NoWrap;
            _wrongText.rectTransform.sizeDelta = new Vector2(6f, 1.2f);
            _wrongText.text = WrongWayWarning.Text;
            _wrongText.sortingOrder = 45;
            _wrongText.enabled = false;
            _wrongPlate = WorldToast.Plate(_wrongText);

            pot.Landed += OnLanded;
            pot.OnSplash += OnSplash;
            pot.Spilled += OnSpilled;
            FallingIngredient.OnSpawned += OnFalling;
        }

        /// <summary>
        /// Whether the fire under the pot burns: while there is something to brew, and it goes out
        /// once the recipe has been stirred and no other waits (it lights again when one does).
        /// </summary>
        public static bool FireBurns(bool brewFinished, bool anotherWaiting) => !brewFinished || anotherWaiting;

        /// <summary>The fire is meant to be burning (the flame itself fades in and out over a second).</summary>
        public bool FireLit { get; private set; } = true;

        private float _fireLevel = 1f;

        /// <summary>The pot is showing a working brew (heavy steam, bubbles): what a stirred pot looks like over a fire.</summary>
        public bool LooksBrewing { get; private set; }

        private void UpdateFire(float dt)
        {
            ActiveOrder w = _pot.Working;
            bool finished = w != null && (_pot.IsBrewComplete || w.stage > BrewStage.Cauldron);
            bool waiting = false;
            var cm = CraftingManager.Instance;
            if (cm != null)
                foreach (ActiveOrder o in cm.Orders)
                    if (o != w && o.stage == BrewStage.Cauldron) waiting = true;
            FireLit = FireBurns(finished, waiting);
            _fireLevel = Mathf.MoveTowards(_fireLevel, FireLit ? 1f : 0f, dt);
        }

        private TextMeshPro _wrongText;
        private SpriteRenderer _wrongPlate;
        private readonly WrongWayWarning _wrong = new WrongWayWarning();

        /// <summary>The "wrong way" notice is up over the pot right now.</summary>
        public bool WrongWayShown => _wrongText != null && _wrongText.enabled;

        /// <summary>How lit the notice's letters are right now (the blink): 0 when it is not up.</summary>
        public float WrongWayAlpha => WrongWayShown ? _wrongText.color.a : 0f;

        private void DrawWrongWay(float dt)
        {
            _wrong.Tick(_pot.StirringBackwards, dt);
            _wrongText.enabled = _wrong.Visible;
            if (_wrongPlate != null && _wrongPlate.enabled != _wrong.Visible)
            {
                _wrongPlate.enabled = _wrong.Visible;
                if (_wrong.Visible) WorldToast.Fit(_wrongPlate, _wrongText);   // a hidden text has no size
            }
            if (_wrong.Visible) _wrongText.color = Art.Look.On ? UITheme.Alpha(UITheme.Danger, _wrong.Blink01) : new Color(1f, 0.13f, 0.1f, _wrong.Blink01);
        }

        private void OnDestroy()
        {
            if (_pot != null) { _pot.Landed -= OnLanded; _pot.OnSplash -= OnSplash; _pot.Spilled -= OnSpilled; }
            FallingIngredient.OnSpawned -= OnFalling;
        }

        private SpriteRenderer Sprite(Sprite s, int order, string name)
        {
            if (s == null) return null;   // a look without this piece
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = SpriteMaterials.For(s);
            sr.sortingOrder = order;
            return sr;
        }

        private float _drop;

        private SpriteRenderer Seat(SpriteRenderer sr)
        {
            if (sr != null) sr.transform.localPosition = new Vector3(0f, -_drop, 0f);
            return sr;
        }

        private Transform _paddle, _crank;
        private Transform[] _gears;
        private SpriteRenderer _blade, _paddleArt;
        private float _crankDeg, _bladeHalf;
        private Vector2 _eye, _hub, _tip;
        private bool _tipSet;

        // Clockwork art sizes, in pixels of the 128 px/unit files (the pot's own scale applies on top).
        public static readonly Vector2[] GearAt = { new Vector2(-9, -16), new Vector2(81, 12), new Vector2(159, 11), new Vector2(237, 12), new Vector2(323, 11) };
        public static readonly float[] GearScale = { 1.05f, 0.77f, 0.77f, 0.77f, 0.91f };
        public static readonly Vector2 GuideEyeAt = new Vector2(350, -140);
        public const float CrankPinPx = 39f;

        /// <summary>
        /// Turn of clockwork gear <paramref name="i"/> when the last gear (the crank's) is at <paramref name="crankDeg"/>:
        /// meshed neighbours turn opposite ways and their rims move at the same speed.
        /// </summary>
        public static float GearDeg(int i, float crankDeg)
        {
            float deg = crankDeg;
            for (int k = GearScale.Length - 1; k > i; k--) deg *= -GearScale[k] / GearScale[k - 1];
            return deg;
        }

        /// <summary>Gears' centres sit one radius sum apart (the teeth mesh): true when gear <paramref name="i"/> meets <paramref name="i"/>+1.</summary>
        public static bool GearsMesh(int i) =>
            Mathf.Abs((GearAt[i + 1] - GearAt[i]).magnitude - 51f * (GearScale[i] + GearScale[i + 1])) < 2f;

        /// <summary>A plate and arm on the fireplace jamb, a row of gears with a crank, and a rod down into the brew.</summary>
        private void BuildClockwork()
        {
            float u = PotScale / 128f;   // world units per art pixel
            _eye = MouthCentre + new Vector2(0f, 0.55f * PotScale);   // the guide eye: the rod passes through it, so its blade stays in the brew
            Vector2 plate = _eye - GuideEyeAt * u;
            Transform At(string name, Sprite s, Vector2 pos, float scale, int order)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform.parent, false);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.sharedMaterial = SpriteMaterials.For(s);
                sr.sortingOrder = order;
                return go.transform;
            }

            At("ClockBracket", ShopArt.ClockBracket(), plate, PotScale, OrderFront + 2);
            _gears = new Transform[GearAt.Length];
            for (int i = 0; i < GearAt.Length; i++)
                _gears[i] = At("Gear" + i, ShopArt.Gear(), plate + GearAt[i] * u, GearScale[i] * PotScale, OrderFront + 3);
            _hub = plate + GearAt[GearAt.Length - 1] * u;
            _crank = At("Crank", ShopArt.ClockCrank(), _hub, PotScale, OrderFront + 4);
            // Behind the pot's front rim: the blade dips into the brew. Drawn 9-sliced so the knob and the
            // blade keep their size and only the shaft stretches from the crank pin down to the brew.
            Sprite p = ShopArt.Paddle();
            float hpx = p.rect.height;
            // Only the thin neck reaches the brew: the spoon's round bowl (the art's last rows) is cut off, it is under the surface.
            float cut = hpx * PaddleBowlRows;
            Rect r = new Rect(p.rect.x, p.rect.y + cut, p.rect.width, hpx - cut);
            Sprite sliced = UnityEngine.Sprite.Create(p.texture, r, new Vector2(0.5f, 1f), p.pixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(0f, hpx * PaddleBladeRows - cut, 0f, hpx * PaddleKnobRows));
            _knob = hpx * PaddlePinRow / p.pixelsPerUnit;
            _paddle = At("Paddle", sliced, _hub, PotScale, OrderFire - 1);
            _paddleArt = _paddle.GetComponent<SpriteRenderer>();
            _paddleArt.drawMode = SpriteDrawMode.Sliced;
            _bladeHalf = sliced.bounds.size.x * PaddleBladeHalf * PotScale;
            _tipSet = false;
        }

        // The clock_paddle art (56 x 288 px): knob rows 0-15 with the pin at row 8, shaft to row 201, collar and blade 202-287, blade 42 px wide.
        private const float PaddleKnobRows = 16f / 288f, PaddlePinRow = 8f / 288f, PaddleBladeRows = 86f / 288f, PaddleBladeHalf = 21f / 56f,
            PaddleBowlRows = 58f / 288f;   // rows 230-287: the round bowl of the spoon
        private float _knob;

        /// <summary>The brew's depth from the mouth to the bottom of the bowl, at scale 1 (mouth row 119 to about row 350 of the 128 px art).</summary>
        public const float BowlDepth = 230f / 128f;

        /// <summary>The surface's centre for a brew filled to <paramref name="fill01"/> of the bowl's depth: it sinks from the mouth.</summary>
        public static Vector2 SurfaceCentre(Vector2 mouth, float fill01) =>
            mouth + Vector2.down * (BowlDepth * PotScale * (1f - Mathf.Clamp01(fill01)));

        /// <summary>
        /// The half-width the paddle's blade end may reach across a brew filled to <paramref name="fill01"/>: the bowl is a
        /// half-ellipsoid, so a lower surface is narrower (rx * sqrt(1 - h^2), h the depth below the mouth as a fraction),
        /// less the blade's half-width so the blade never goes through the wall. The fore-and-aft radius is this * ry / rx.
        /// </summary>
        public static float TipRadius(float rx, float fill01, float bladeHalf)
        {
            float h = 1f - Mathf.Clamp01(fill01);
            return Mathf.Max(0f, rx * Mathf.Sqrt(1f - h * h) - bladeHalf);
        }

        /// <summary>Keep <paramref name="p"/> inside the ellipse (c, a, b), (dx/a)^2 + (dz/b)^2 &lt;= 1: outside it is pulled straight toward the middle onto the edge.</summary>
        public static Vector2 ClampToEllipse(Vector2 p, Vector2 c, float a, float b)
        {
            if (a <= 0f || b <= 0f) return c;
            Vector2 d = p - c;
            float n = (d.x / a) * (d.x / a) + (d.y / b) * (d.y / b);
            return n <= 1f ? p : c + d / Mathf.Sqrt(n);
        }

        /// <summary>
        /// Where the paddle's blade end goes on the brew: on the rod's line from the crank pin through the guide eye,
        /// carried fore and aft by the crank's rise and fall (so the blade stirs round), held inside the surface (c, a, b).
        /// </summary>
        public static Vector2 PaddleTip(Vector2 pin, Vector2 eye, float crankRad, Vector2 c, float a, float b)
        {
            float y = c.y + Mathf.Sin(crankRad) * b * 0.3f;
            float s = (pin.y - y) / Mathf.Max(0.01f, pin.y - eye.y);   // the pin is always above the eye
            return ClampToEllipse(new Vector2(Mathf.LerpUnclamped(pin.x, eye.x, s), y), c, a, b);
        }

        /// <summary>One frame of the blade end: a soft lag toward <see cref="PaddleTip"/>, clamped again so a moving brew never leaves it outside.</summary>
        public static Vector2 StepPaddleTip(Vector2 tip, Vector2 target, Vector2 c, float a, float b, float dt) =>
            ClampToEllipse(Vector2.Lerp(tip, target, 1f - Mathf.Exp(-10f * dt)), c, a, b);

        /// <summary>
        /// The gears turn with the brew's spin; the crank pin carries the paddle's top round, and its blade end rides the
        /// brew's surface (on the rod's line through the guide eye, inside the walls), the shaft stretched to reach it.
        /// </summary>
        private void MoveClockwork(float dt)
        {
            if (_paddle == null) return;
            _crankDeg += _pot.SpinDegPerSec * 0.55f * dt;
            for (int i = 0; i < _gears.Length; i++) _gears[i].rotation = Quaternion.Euler(0f, 0f, GearDeg(i, _crankDeg));
            _crank.rotation = Quaternion.Euler(0f, 0f, _crankDeg);
            float a = _crankDeg * Mathf.Deg2Rad;
            Vector2 pin = _hub + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (CrankPinPx * PotScale / 128f);

            // shortcut: the brew is always drawn brimming (fill 1); feed the pot's level here if it ever gets one.
            const float fill = 1f;
            Vector2 c = SurfaceCentre(MouthCentre + new Vector2(0f, _bob), fill);
            float ta = TipRadius(SurfaceRX, fill, _bladeHalf), tb = ta * SurfaceRY / SurfaceRX;
            Vector2 target = PaddleTip(pin, _eye, a, c, ta, tb);
            _tip = _tipSet ? StepPaddleTip(_tip, target, c, ta, tb, dt) : target;
            _tipSet = true;

            // The sprite hangs from its top (pivot 0.5, 1): the knob's pin row sits on the pin, its bottom edge on the tip.
            // The rod is held by the guide eye: it always points from the pin through the eye (the wall clamp and lag only set its reach).
            Vector2 through = _eye - pin;
            float len = Mathf.Max(0.01f, (_tip - pin).magnitude);
            Vector2 d = through.sqrMagnitude > 1e-6f ? through.normalized * len : _tip - pin;
            Sprite art = _paddleArt.sprite;
            float knob = _knob;   // pivot to pin, in the sprite's own units
            _paddle.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg);
            _paddle.position = pin - d / len * (knob * PotScale);
            _paddleArt.size = new Vector2(art.bounds.size.x, knob + len / PotScale);
            if (_pot.ClockworkTurning && VfxWorld.Active != null && Time.time >= _nextPushRipple)
            {
                _nextPushRipple = Time.time + 0.18f;   // a ripple off the blade
                VfxWorld.Active.Flash(_tip, new Color(1f, 1f, 1f, 0.3f), 0.35f, 0.2f);
            }
        }

        private Vector3 RestSpoon() => (Vector3)(MouthCentre + new Vector2(SurfaceRX * 0.7f, SurfaceRY * 0.2f));

        // ----------------------------------------------------------------- events

        /// <summary>A herb in the brew: the dried leaf of its plant (the old pixel herb in a look without it).</summary>
        private static Sprite HerbArt(ElementType e) => MaltArt.Leaf(e, true) ?? PixelSprites.Herb(e);

        private void OnFalling(FallingIngredient f)
        {
            if (f == null || f.transform.parent != transform.parent) return;
            var art = new GameObject("Art");
            art.transform.SetParent(f.transform, false);
            PixelArt.AddSprite(art, HerbArt(f.Element), OrderSpoon - 1, HerbWu);
        }

        private void OnLanded(ElementType e, Vector2 at)
        {
            var vfx = VfxWorld.Active;
            if (vfx == null) return;
            Color c = PixelArt.Element(BrewElement());
            vfx.Splash(at + Vector2.up * 0.05f, BrewLit(), 12, 2.4f, 0.11f, 0.5f);
            vfx.Flash(at, new Color(c.r, c.g, c.b, 0.6f), 0.7f, 0.18f);
        }

        /// <summary>The pot slopped over: brew goes over both sides of the rim, runs down the belly, and the shop shakes.</summary>
        private void OnSpilled()
        {
            var vfx = VfxWorld.Active;
            Color c = PixelArt.Element(BrewElement());
            if (vfx != null)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 lip = MouthCentre + new Vector2(SurfaceRX * 0.92f * s, 0.05f);
                    vfx.Splash(lip, BrewLit(), 44, 5.4f, 0.2f, 0.95f, s);
                    // and a little of it dribbling over the edge, down the outside of the pot
                    vfx.Splash(lip + new Vector2(0.12f * s, -0.05f), BrewLit(), 12, 1.2f, 0.16f, 0.8f, 2f * s);
                    vfx.Flash(lip, new Color(c.r, c.g, c.b, 0.55f), 0.7f, 0.22f);
                }
            CameraRig.Shake(0.12f);
        }

        /// <summary>A herb over the lip: it flies out of the pot as a real body and lands on the floor.</summary>
        private void OnSplash(LiquidBody2D.Floater f)
        {
            if (!_herbs.TryGetValue(f, out SpriteRenderer sr) || sr == null) return;
            Vector2 from = sr.transform.position;
            Vector2 dir = (from - MouthCentre).x >= 0f ? new Vector2(1f, 1.4f) : new Vector2(-1f, 1.4f);

            var go = new GameObject("Slopped");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = from;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.4f;
            rb.linearVelocity = dir * 2.6f;
            rb.angularVelocity = dir.x * 600f;
            var art = new GameObject("Art");
            art.transform.SetParent(go.transform, false);
            PixelArt.AddSprite(art, sr.sprite, OrderSpoon - 1, HerbWu);
            Destroy(go, 1.6f);

            var vfx = VfxWorld.Active;
            if (vfx != null)
                vfx.Splash(from, BrewLit(), 20, 3.6f, 0.13f, 0.7f, Mathf.Sign(dir.x));
            CameraRig.Shake(0.12f);

            Destroy(sr.gameObject);
            _herbs.Remove(f);
        }

        // ------------------------------------------------------------------ frame

        /// <summary>The brew where the light is on it, as the surface is painted: what is thrown out of the pot is this colour.</summary>
        private Color BrewLit() => BrewElement() switch
        {
            ElementType.Fire => new Color32(238, 130, 54, 255),
            ElementType.Water => new Color32(81, 155, 222, 255),
            ElementType.Poison => new Color32(187, 199, 65, 255),
            ElementType.Arcane => new Color32(198, 99, 195, 255),
            _ => new Color32(111, 185, 74, 255),
        };

        private ElementType BrewElement() => _pot != null ? _pot.BrewElement : ElementType.Nature;

        private BenchGauge _stirGauge;
        /// <summary>The stir gauge stands on the hearth just right of the pot.</summary>
        private Vector2 StirGaugeAt => MouthCentre + new Vector2(SurfaceRX + 0.75f, -1.0f);
        private SpriteRenderer _turnArrow;

        /// <summary>
        /// The stir gauge on the bench beside the pot: the band of good stir speeds
        /// (it drifts), the needle at the stir, green when it is in the band and the
        /// right way round, red when it is backwards. The brew's progress in chalk.
        /// </summary>
        private void DrawStirGauge()
        {
            if (_stirGauge == null)
                _stirGauge = BenchGauge.Create(transform.parent, StirGaugeAt, 2.4f, true, 40, name: "StirGauge");   // unscaled: the same size as every bench's gauge
            bool show = _pot.Working != null && _pot.MixtureReady && !_pot.IsBrewComplete;
            _stirGauge.SetVisible(show);
            if (_turnArrow != null) _turnArrow.enabled = show;
            if (!show) return;
            _stirGauge.SetBand(_pot.MinOptimalStir, _pot.MaxOptimalStir);
            _stirGauge.SetPerfect(_pot.MinPerfectStir, _pot.MaxPerfectStir);
            Color c = _pot.StirringBackwards ? new Color(0.84f, 0.27f, 0.31f)
                : _pot.InGreen ? new Color(0.45f, 0.85f, 0.45f)
                : _pot.InBand ? new Color(0.98f, 0.82f, 0.30f) : new Color(0.95f, 0.91f, 0.81f);
            _stirGauge.SetValue(_pot.StirPower01, c);
            // Warn before it goes wrong: the swirl running down toward the bottom catching,
            // or heaving toward the rim. Otherwise the brew's progress.
            bool hand = !_pot.ClockworkTurning;
            string chalk = hand && (_pot.Slosh01 > 0.15f || _pot.TooFast) ? "ease off!"
                : hand && _pot.EverStirred && _pot.StirRate < _pot.MinOptimalStir + 0.06f ? "push!"
                : $"brew {Mathf.RoundToInt(_pot.BrewProgress01 * 100f)}%";
            _stirGauge.SetText(chalk);
            DrawTurnArrow(c);
        }

        /// <summary>A ring-arrow over the gauge: the way this recipe turns. It pulses while the brew wants a push.</summary>
        private void DrawTurnArrow(Color c)
        {
            if (_turnArrow == null)
            {
                var go = new GameObject("TurnArrow");
                go.transform.SetParent(transform.parent, false);
                go.transform.position = StirGaugeAt + new Vector2(0.75f, 0.5f);   // beside the gauge's top, clear of its chalk
                _turnArrow = PixelArt.AddSprite(go, ShopArt.TurnArrow(), 41, 0.6f);
            }
            _turnArrow.flipX = _pot.RequiredClockwise;
            bool wantsPush = !_pot.ClockworkTurning && _pot.EverStirred && _pot.TooSlow;
            float pulse = wantsPush ? 0.75f + 0.25f * Mathf.Sin(Time.time * 10f) : 1f;
            _turnArrow.color = new Color(c.r, c.g, c.b, pulse);
        }

        private void LateUpdate()
        {
            if (_pot == null) return;
            DrawStirGauge();
            float dt = Time.deltaTime;
            DrawWrongWay(dt);
            float power = _pot.StirPower01;
            float scorch = _pot.Scorch01, slosh = _pot.Slosh01;
            bool brewing = _pot.InBand && _pot.StirringCorrectly;

            ElementType e = BrewElement();
            if (e != _liquidElement)
            {
                _liquidElement = e;
                _liquid.sprite = ShopArt.Liquid(e);
                _liquid.sharedMaterial = SpriteMaterials.For(_liquid.sprite);
            }
            // Catching on the bottom drags the whole brew dark and brown.
            _liquid.color = Color.Lerp(Color.white, new Color(0.42f, 0.33f, 0.28f), scorch);

            // A surface stirred past the band heaves up and down; over the top of that
            // it throws itself over the rim (see OnSpilled).
            _bob = Mathf.Sin(Time.time * 13f) * 0.05f * slosh;
            _liquid.transform.localPosition = new Vector3(0f, _bob / PotScale - _drop, 0f);
            _surface.position = MouthCentre + new Vector2(0f, _bob);

            // The swirl turns with the liquid (which lags the spoon).
            _swirlAngle += _pot.SpinDegPerSec * 0.55f * dt;
            _swirlT.localRotation = Quaternion.Euler(0f, 0f, _swirlAngle);
            Color sc = PixelArt.Element(e);
            _swirl.color = new Color(Mathf.Lerp(sc.r, 1f, 0.5f), Mathf.Lerp(sc.g, 1f, 0.5f), Mathf.Lerp(sc.b, 1f, 0.5f),
                0.06f + 0.34f * power);

            // The fire is just the fire now: the pot sits over it all morning.
            UpdateFire(dt);
            _fire.Level = _pot.OnEmbers ? _fireLevel * 0.45f : _fireLevel;
            _fire.Logs = _pot.OnEmbers ? 0 : 4;

            SyncHerbs();
            LooksBrewing = brewing || _pot.ClockworkTurning;
            Emit(dt, e, LooksBrewing, scorch, slosh);
            MoveSpoon(dt);
            MoveClockwork(dt);
        }

        private float _bob;

        private void SyncHerbs()
        {
            LiquidBody2D liquid = _pot.Liquid;
            if (liquid == null) return;
            float R = liquid.Radius;

            foreach (var f in liquid.Floaters)
            {
                if (f.Splashed) continue;
                if (!_herbs.TryGetValue(f, out SpriteRenderer sr))
                {
                    if (f.Body == null) continue;
                    var go = new GameObject("Herb");
                    go.transform.SetParent(transform.parent, false);
                    sr = PixelArt.AddSprite(go, HerbArt(f.Tag is ElementType te ? te : ElementType.Nature),
                        OrderHerbs, HerbWu);
                    _herbs[f] = sr;
                }

                if (f.Body == null)
                {
                    // Dissolved: a little bloom of its colour, then it is part of the brew.
                    if (f.Dissolved && VfxWorld.Active != null)
                        VfxWorld.Active.Flash(sr.transform.position,
                            (Color)PixelArt.Element(f.Tag is ElementType de ? de : ElementType.Nature) * new Color(1, 1, 1, 0.55f), 0.5f, 0.3f);
                    _gone.Add(f);
                    continue;
                }

                Vector2 s = f.Local;
                sr.transform.position = _pot.ToWorld(s) + Vector2.up * _bob;   // ride the heaving surface
                sr.transform.rotation = Quaternion.Euler(0f, 0f, f.Spin);
                float k = 1f - 0.65f * f.Dissolve01;
                sr.transform.localScale = Vector3.one * (HerbWu / sr.sprite.bounds.size.x) * k;
                sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.35f, f.Dissolve01));
                // Further back on the surface draws behind nearer herbs.
                sr.sortingOrder = OrderHerbs + Mathf.Clamp(Mathf.RoundToInt((1f - s.y / R) * 2f), 0, 4);
            }

            foreach (var f in _gone)
            {
                if (_herbs.TryGetValue(f, out SpriteRenderer sr) && sr != null) Destroy(sr.gameObject);
                _herbs.Remove(f);
            }
            _gone.Clear();
        }

        private void Emit(float dt, ElementType e, bool brewing, float scorch, float slosh)
        {
            var vfx = VfxWorld.Active;
            if (vfx == null) return;

            // Steam off the surface: more of it while the brew is actually working.
            _steamClock += dt * (1.6f + (brewing ? 4.5f : 0f));
            while (_steamClock >= 1f)
            {
                _steamClock -= 1f;
                Vector2 p = MouthCentre + new Vector2((vfx.Random01() * 2f - 1f) * SurfaceRX * 0.8f, 0.1f + _bob);
                vfx.Mote(p, new Vector2((vfx.Random01() - 0.5f) * 0.3f, 0.6f + (brewing ? 0.5f : 0f)),
                    new Color(0.85f, 0.82f, 0.9f, brewing ? 0.2f : 0.12f), 0.12f, 1.6f, glow: false);
            }

            // Bubbles popping on the surface while it brews.
            _bubbleClock += dt * (brewing ? 9f : 1.5f);
            Color c = PixelArt.Element(e);
            while (_bubbleClock >= 1f)
            {
                _bubbleClock -= 1f;
                float a = vfx.Random01() * Mathf.PI * 2f, r = Mathf.Sqrt(vfx.Random01()) * 0.85f;
                Vector2 p = MouthCentre + new Vector2(Mathf.Cos(a) * r * SurfaceRX, Mathf.Sin(a) * r * SurfaceRY + _bob);
                vfx.Flash(p, new Color(Mathf.Lerp(c.r, 1f, 0.6f), Mathf.Lerp(c.g, 1f, 0.6f), Mathf.Lerp(c.b, 1f, 0.6f), 0.7f),
                    0.1f + vfx.Random01() * 0.08f, 0.22f);
            }

            // Catching on the bottom: dirty smoke off the surface, thicker as it burns.
            // It is a pale ash grey on purpose — real soot-black is invisible against
            // the shop's dark wall, which is where this has to read from.
            _smokeClock += dt * scorch * 11f;
            while (_smokeClock >= 1f)
            {
                _smokeClock -= 1f;
                Vector2 p = MouthCentre + new Vector2((vfx.Random01() * 2f - 1f) * SurfaceRX * 0.7f, 0.05f + _bob);
                vfx.Puff(p, new Color(0.42f, 0.37f, 0.34f, 0.35f + 0.35f * scorch), 1, 0.3f, 0.7f + 0.6f * scorch);
            }

            // A surface close to going over throws spray off the rim.
            _sprayClock += dt * Mathf.Max(0f, slosh - 0.45f) * 14f;
            while (_sprayClock >= 1f)
            {
                _sprayClock -= 1f;
                float side = vfx.Random01() < 0.5f ? -1f : 1f;
                Vector2 p = MouthCentre + new Vector2(side * SurfaceRX * 0.9f, _bob);
                vfx.Splash(p, BrewLit(), 1, 2.4f, 0.11f, 0.5f, side);
            }
        }

        private float _nextPushRipple;

        private void MoveSpoon(float dt)
        {
            if (_spoonT == null) return;
            if (_spoon != null)
            {
                Bounds b = _spoon.bounds;
                if (_blade != null) b.Encapsulate(_blade.bounds);
                b.Expand(new Vector3(0.25f, 0.1f, 0f));   // a forgiving grip round a thin handle
                _pot.SpoonBounds = b;
            }
            bool over = _pot.MouseOverCauldron;
            Vector3 target = over
                ? (Vector3)_pot.ToWorld(Vector2.ClampMagnitude(_pot.ToSurface(Pointer.World(_cam)), (_pot.Liquid != null ? _pot.Liquid.Radius : 1f) * 0.95f)) + new Vector3(0f, _blade != null ? 0f : 0.35f, 0f)
                : RestSpoon();
            _spoonT.position = Vector3.Lerp(_spoonT.position, target, 1f - Mathf.Exp(-18f * dt));
            float wanted = over ? -_pot.Spin01 * 28f - (_pot.SpoonPushing ? Mathf.Sign(_pot.Spin01) * 14f : 0f) : -18f;
            _spoonTilt = Mathf.Lerp(_spoonTilt, wanted, 1f - Mathf.Exp(-10f * dt));
            _spoonT.rotation = Quaternion.Euler(0f, 0f, _spoonTilt);
            _spoon.color = new Color(1f, 1f, 1f, over ? 1f : 0.85f);
            if (_blade != null) _blade.color = _spoon.color;
            // a ripple follows the blade while it shoves the brew round, and a stronger one when it pushes
            bool stirring = over && Mathf.Abs(_pot.Spin01) > 0.2f;
            if ((_pot.SpoonPushing || stirring) && VfxWorld.Active != null && Time.time >= _nextPushRipple)
            {
                _nextPushRipple = Time.time + 0.18f;   // a ripple off the spoon while it shoves the brew round
                VfxWorld.Active.Flash(_spoonT.position + new Vector3(0f, _blade != null ? 0f : -0.35f, 0f), new Color(1f, 1f, 1f, _pot.SpoonPushing ? 0.35f : 0.2f), 0.35f, 0.2f);
            }
        }
    }
}
