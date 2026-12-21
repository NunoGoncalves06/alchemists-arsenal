using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Crafting;
using AlchemistsArsenal.PhysicsKit;
using AlchemistsArsenal.Vfx;

namespace AlchemistsArsenal.Core
{
    /// <summary>
    /// The morning shop: its benches side by side along one wall (the Counter, Steep,
    /// Kiln, Prep, the Cauldron, Bottling and Delivery, in rail order) and a camera
    /// that glides to whichever one the player is working at.
    ///
    /// The camera draws into the whole station column: there is no HUD strip under
    /// the benches any more (everything is done on the bench itself), so the world
    /// runs to the bottom of the screen, framed a little low so the bench sits there.
    ///
    /// Everything lives under this loop-owned root; destroying it tears the shop down
    /// (DESIGN.md §11).
    /// </summary>
    public class ShopWorld : MonoBehaviour
    {
        public static ShopWorld Instance { get; private set; }

        /// <summary>Bench centres, in rail order: Counter, Steep, Kiln, Prep, Cauldron, Bottling, Delivery.</summary>
        public static readonly Vector2[] BenchCentres =
        {
            new Vector2(-64f, 0f), new Vector2(-48f, 0f), new Vector2(-32f, 0f), new Vector2(-16f, 0f),
            new Vector2(0f, 0f), new Vector2(16f, 0f), new Vector2(32f, 0f),
        };

        /// <summary>Where the Cauldron sits in <see cref="BenchCentres"/> (it is built by the world, not as a bench).</summary>
        private const int CauldronIndex = 4, BottlingIndex = 5;

        /// <summary>The hearth's floor, from the Cauldron bench's centre (room_4): the trivet's near feet stand on it.</summary>
        public const float HearthFloorY = -3.1f;

        /// <summary>Where a framed bench's work is fitted on the screen: the bench column, clear of the caption under it.</summary>
        public static readonly Rect FrameArea = Rect.MinMaxRect(0.205f, 0.225f, 0.80f, 0.965f);

        /// <summary>The most a bench's camera zooms in: the room behind is painted for zoom 1.</summary>
        public const float MaxZoom = 1.8f;

        /// <summary>
        /// What a bench's camera shows whole, from the bench's centre; the benches without one
        /// are laid out to fill the column at zoom 1 already. Everything is drawn at one real
        /// scale (<see cref="RealSize"/>), so the pot is small in its hearth and is zoomed in on;
        /// at Bottling the pour frames the T-bar, the spout, the flask under it and the fill
        /// gauge (the press's left posts may leave the view; the bar must stay in reach, which
        /// caps it near 1.4x), and sealing and labelling only need the flask, the cork dish,
        /// the tag rail and the spare flasks, so they zoom in further.
        /// </summary>
        public static readonly Rect CauldronFrame = Rect.MinMaxRect(-2.9f, -3.3f, 2.9f, 2.1f);
        public static readonly Rect BottlingCloseFrame = Rect.MinMaxRect(-0.9f, -2.2f, 5.1f, 1.4f);
        public static readonly Rect BottlingPourFrame = Rect.MinMaxRect(-4.0f, -1.25f, 1.6f, 3.85f);

        private int _focused = -1;
        private Rect _frame;

        private const float BenchGap = 16f, RoomPpu = 100f;

        /// <summary>The station column, top bar to the bottom of the screen, as a fraction of the screen.</summary>
        public static readonly Rect WorldViewport = new Rect(0.085f, 0f, 0.615f, 0.935f);

        /// <summary>How far below a bench's centre the camera looks (negative: above, so the bench sits low in the view, just over the caption).</summary>
        public const float ViewDrop = -0.35f;

        public Camera WorldCamera { get; private set; }
        public CameraRig Rig { get; private set; }
        public PhysicsCauldronManager Cauldron { get; private set; }
        public PrepBench Prep { get; private set; }
        public SteepBench Steep { get; private set; }
        public KilnBench Kiln { get; private set; }
        public BottlingBench Bottling { get; private set; }
        public DeliveryBench Delivery { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Build()
        {
            transform.position = Vector3.zero;

            var camGo = new GameObject("ShopCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            WorldCamera = camGo.AddComponent<Camera>();
            WorldCamera.orthographic = true;
            // As wide as before the HUD strip went; the extra height is more of the room.
            WorldCamera.orthographicSize = Look.On ? Look.FullOrtho : 3.4f * 0.935f / 0.70f;
            WorldCamera.clearFlags = CameraClearFlags.SolidColor;
            WorldCamera.backgroundColor = new Color(0.07f, 0.05f, 0.09f);
            WorldCamera.depth = -1;
            WorldCamera.rect = Look.On ? new Rect(0f, 0f, 1f, 1f) : WorldViewport;
            Rig = camGo.AddComponent<CameraRig>();
            Rig.Configure(View(BenchCentres[0]));

            int day = SaveSystem.Instance != null && SaveSystem.Instance.State != null ? SaveSystem.Instance.State.day : 1;
            VfxWorld.Create(transform, seed: 1000 + day);

            BuildRoom();
            BuildCauldron(BenchCentres[CauldronIndex]);

            Steep = NewBench<SteepBench>("SteepBench", BenchCentres[1]);
            Steep.Build(WorldCamera);

            Kiln = NewBench<KilnBench>("KilnBench", BenchCentres[2]);
            Kiln.Build(WorldCamera);

            Prep = NewBench<PrepBench>("PrepBench", BenchCentres[3]);
            Prep.Build(WorldCamera);
            Prep.NewDay(day);

            Bottling = NewBench<BottlingBench>("BottlingBench", BenchCentres[5]);
            Bottling.Build(WorldCamera);

            Delivery = NewBench<DeliveryBench>("DeliveryBench", BenchCentres[6]);
            Delivery.Build(WorldCamera);
        }

        /// <summary>Glide the camera to bench <paramref name="index"/> (rail order). Cuts under the headless playtest.</summary>
        public void Focus(int index, bool instant = false)
        {
            if (Rig == null || index < 0 || index >= BenchCentres.Length) return;
            _focused = index;
            _frame = FrameOf(index);
            Glide(instant || Application.isBatchMode ? 0f : 0.45f);
        }

        /// <summary>What bench <paramref name="index"/>'s camera frames now (an empty rect: the whole column).</summary>
        public Rect FrameOf(int index) => index switch
        {
            CauldronIndex => CauldronFrame,
            BottlingIndex when Bottling != null => Bottling.Current == BottlingBench.Step.Pour ? BottlingPourFrame : BottlingCloseFrame,
            _ => default,
        };

        /// <summary>How far the camera zooms in to fit <paramref name="frame"/> into <see cref="FrameArea"/>.</summary>
        public static float ZoomFor(Rect frame) => Mathf.Clamp(Mathf.Min(
            FrameArea.width * 2f * Look.FullOrtho * Look.Aspect / frame.width,
            FrameArea.height * 2f * Look.FullOrtho / frame.height), 1f, MaxZoom);

        /// <summary>The camera's place that puts the middle of <paramref name="frame"/> (from <paramref name="bench"/>) in the middle of <see cref="FrameArea"/>.</summary>
        public static Vector3 FramedView(Vector2 bench, Rect frame, float size)
        {
            Vector2 c = bench + frame.center + Look.ShiftFor(FrameArea.center, size);
            return new Vector3(c.x, c.y, -10f);
        }

        private void Glide(float seconds)
        {
            Vector2 c = BenchCentres[_focused];
            if (Look.On && _frame.width > 0f)
            {
                float size = Look.FullOrtho / ZoomFor(_frame);
                Rig.PanTo(FramedView(c, _frame, size), size, seconds);
            }
            else Rig.PanTo(View(c), Look.On ? Look.FullOrtho : 0f, seconds);
        }

        private void Update()
        {
            if (Rig == null || _focused < 0) return;
            Rect f = FrameOf(_focused);
            if (f == _frame) return;
            _frame = f;   // a step that works on small things zooms in on them, and back out after
            Glide(Application.isBatchMode ? 0f : 0.6f);
        }

        private static Vector3 View(Vector2 bench) =>
            new Vector3(bench.x + Look.CameraShift.x, bench.y - ViewDrop + Look.CameraShift.y, -10f);

        private T NewBench<T>(string name, Vector2 centre) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = centre;
            return go.AddComponent<T>();
        }

        /// <summary>A stone wall behind everything and a boarded floor under the pot.</summary>
        private void BuildRoom()
        {
            if (Look.On)
            {
                // One long room, a section of it behind each bench, so walking from one bench
                // to the next walks past the wall between them. The two end sections are
                // longer on the outside, for windows wider than 16:9.
                for (int i = 0; i < BenchCentres.Length; i++)
                {
                    string key = "room_" + i;
                    if (!PixelCanvas.TryGet(key, out Sprite part))   // kept: the shop is built again every day
                    {
                        Texture2D tex = NewArt.Texture(key);
                        tex.Apply(false, true);
                        part = PixelCanvas.Keep(key, Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), RoomPpu, 0, SpriteMeshType.FullRect));
                    }
                    float over = part.rect.width / RoomPpu - BenchGap;
                    var room = new GameObject("Room_" + i);
                    room.transform.SetParent(transform, false);
                    room.transform.position = new Vector3(BenchCentres[i].x + (i == 0 ? -over : over) * 0.5f, -ViewDrop + Look.CameraShift.y, 2f);
                    var sr = room.AddComponent<SpriteRenderer>();
                    sr.sprite = part;
                    sr.sharedMaterial = SpriteMaterials.For(sr.sprite);
                    sr.sortingOrder = -20;
                }
                return;
            }
            Sprite wall = ShopArt.Wall();
            float tileW = wall.bounds.size.x * 1.5f, tileH = wall.bounds.size.y * 1.5f;
            for (float x = BenchCentres[0].x - 8f; x <= BenchCentres[BenchCentres.Length - 1].x + 8f; x += tileW)
                for (int row = 0; row < 2; row++)
                {
                    var t = new GameObject("Wall");
                    t.transform.SetParent(transform, false);
                    t.transform.position = new Vector3(x, 1.2f - row * tileH, 2f);
                    t.transform.localScale = Vector3.one * 1.5f;
                    var sr = t.AddComponent<SpriteRenderer>();
                    sr.sprite = wall;
                    sr.sharedMaterial = SpriteMaterials.For(wall);
                    sr.sortingOrder = -20;
                }

            // The shop behind each bench: shelves of jars and a candle at the end of each
            // shelf. Herbs hung to dry are the Drying Rack's, on the Prep bench alone
            // (see PrepBench.BuildRack), not every bench's.
            for (int i = 1; i < BenchCentres.Length; i++)
            {
                Vector2 c = BenchCentres[i];
                foreach (float side in new[] { -1f, 1f })
                {
                    int v = i + (side > 0f ? 1 : 0);
                    // Beside the bench's work, below the banner line at the top of the view.
                    Vector2 shelfAt = new Vector2(c.x + side * 4.9f, 0.55f);
                    Prop("Shelf", ShopProps.Shelf(v), shelfAt, -15);
                    Vector2 candleAt = shelfAt + new Vector2(1.8f, 1f / ShopProps.PPU);
                    Prop("Candle", ShopProps.Candle(), candleAt, -14);
                    var glow = Prop("CandleGlow", ShopProps.CandleGlow(), candleAt + new Vector2(0f, 0.7f), -13, additive: true);
                    glow.transform.localScale = Vector3.one * 1.1f;
                    glow.color = new Color(1f, 1f, 1f, 0.4f);
                    Vfx.CandleFlicker.Attach(glow, i * 7 + v);
                }
            }

            // Floorboards under the cauldron, where there is no bench.
            var floor = new GameObject("Floor");
            floor.transform.SetParent(transform, false);
            floor.transform.position = new Vector3(BenchCentres[CauldronIndex].x, -2.7f, 1f);
            PixelArt.AddSprite(floor, ShopArt.Plank(), -5, 12f).color = new Color(0.62f, 0.55f, 0.52f);
        }

        private SpriteRenderer Prop(string name, Sprite sprite, Vector2 at, int order, bool additive = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(at.x, at.y, 1.5f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = additive
                ? SpriteMaterials.Particle(SpriteMaterials.ParticleBlend.Additive, sprite.texture)
                : SpriteMaterials.For(sprite);
            sr.sortingOrder = order;
            return sr;
        }

        private void BuildCauldron(Vector2 centre)
        {
            var potGo = new GameObject("Cauldron");
            potGo.transform.SetParent(transform, false);
            potGo.transform.position = centre + new Vector2(0f, HearthFloorY + CauldronView.TrivetFeet * CauldronView.PotScale);   // the trivet's feet on the hearth
            potGo.transform.localScale = Vector3.one * CauldronView.PotScale;
            Cauldron = potGo.AddComponent<PhysicsCauldronManager>();
            var view = potGo.AddComponent<CauldronView>();

            // The surface simulation sits well below the room, out of every camera.
            var surfGo = new GameObject("CauldronSurface");
            surfGo.transform.SetParent(transform, false);
            surfGo.transform.position = centre + new Vector2(0f, -60f);
            var liquid = surfGo.AddComponent<LiquidBody2D>();
            liquid.Build(1.86f);

            // The view knows where the mouth is; the pot needs that to map the pointer.
            Vector2 mouth = (Vector2)potGo.transform.position + CauldronView.MouthFromOrigin;   // the pot sits down in the trivet's ring
            float rx = ShopArt.LiquidRX / ShopArt.PPU * CauldronView.PotScale;
            float ry = ShopArt.LiquidRY / ShopArt.PPU * CauldronView.PotScale;
            Cauldron.ConfigureSurface(WorldCamera, mouth, rx, ry, liquid);
            view.Build(Cauldron, WorldCamera);
        }
    }
}
