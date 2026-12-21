using UnityEngine;
using AlchemistsArsenal.Combat;

namespace AlchemistsArsenal.Art
{
    /// <summary>
    /// The shop's geometric props, drawn with <see cref="PixelCanvas"/>: the new
    /// cauldron (split into the parts behind and in front of its contents), its
    /// liquid, swirl and fire; the mortar and pestle; the glass flask, ladle and
    /// cork; the bench and the wall.
    ///
    /// <para><b>The cauldron.</b> The old one was a 28-px pot whose "opening" was a
    /// 22x2 strip seen edge-on, narrower than the belly and sitting above a band of
    /// rim, so the brew read as a slot in the side of the pot. This one is seen
    /// from above at three-quarters: a flared rim, and a mouth that is an ellipse
    /// about 80% of the belly's width, so the liquid surface — and everything
    /// floating in it — is actually visible. It is drawn once as a whole (so the
    /// outline is continuous) and then split at the rim's centre line: the upper
    /// half and the inside back wall draw behind the herbs, the lower half of the
    /// rim and the body draw in front of them, which is what hides the part of a
    /// floating herb that is "below the lip".</para>
    ///
    /// Every sprite here shares its canvas size and pivot with its siblings, so the
    /// layers line up by construction.
    /// </summary>
    public static class ShopArt
    {
        public const float PPU = 16f;

        // Canvas geometry for the pot family (top-left origin, y down).
        public const int PotW = 60, PotH = 52;
        public const float MouthCX = 30f, MouthCY = 14.3f, MouthRX = 21.5f, MouthRY = 5.0f;
        public const float LiquidCY = 14.9f, LiquidRX = 20.5f, LiquidRY = 4.2f;
        private const float RimRX = 27f, RimRY = 7.4f, RimCY = 14f;
        private const float BodyCX = 30f, BodyCY = 29f, BodyRX = 26f, BodyRY = 19f;

        private static readonly Color32 K = PixelCanvas.Ink;
        private static readonly Color32[] Iron =
        {
            PixelCanvas.Hex(0x2a2233), PixelCanvas.Hex(0x3f354c), PixelCanvas.Hex(0x594b69),
            PixelCanvas.Hex(0x7a6b8c), PixelCanvas.Hex(0x9d8fb0),
        };
        private static readonly Color32[] Stone =
        {
            PixelCanvas.Hex(0x3a3d4a), PixelCanvas.Hex(0x565a69), PixelCanvas.Hex(0x767b8c),
            PixelCanvas.Hex(0x9aa0b1), PixelCanvas.Hex(0xc2c6d4),
        };
        private static readonly Color32[] Wood =
        {
            PixelCanvas.Hex(0x2e1f14), PixelCanvas.Hex(0x3f2c1c), PixelCanvas.Hex(0x5a3f28),
            PixelCanvas.Hex(0x6b4a2f), PixelCanvas.Hex(0x8a6340),
        };
        /// <summary>The upgraded benches: a copper pot, a brass mortar.</summary>
        private static readonly Color32[] Copper =
        {
            PixelCanvas.Hex(0x3a1a10), PixelCanvas.Hex(0x6a2e18), PixelCanvas.Hex(0x9a4e26),
            PixelCanvas.Hex(0xc8743a), PixelCanvas.Hex(0xf0a868),
        };
        private static readonly Color32[] Brass =
        {
            PixelCanvas.Hex(0x3e2e10), PixelCanvas.Hex(0x6a5220), PixelCanvas.Hex(0x9a7c34),
            PixelCanvas.Hex(0xc8a852), PixelCanvas.Hex(0xf0d88a),
        };

        /// <summary>(dark, mid, bright, highlight) for a brew of <paramref name="e"/>.</summary>
        public static Color32[] BrewRamp(ElementType e) => e switch
        {
            ElementType.Fire => new[] { PixelCanvas.Hex(0x7a2418), PixelCanvas.Hex(0xb03c2a), PixelCanvas.Hex(0xe2683a), PixelCanvas.Hex(0xf6c04a) },
            ElementType.Water => new[] { PixelCanvas.Hex(0x173a5a), PixelCanvas.Hex(0x255b86), PixelCanvas.Hex(0x3f8fd0), PixelCanvas.Hex(0x9fd4f0) },
            ElementType.Poison => new[] { PixelCanvas.Hex(0x434a12), PixelCanvas.Hex(0x6b761f), PixelCanvas.Hex(0xb6c33f), PixelCanvas.Hex(0xe0ea7c) },
            ElementType.Arcane => new[] { PixelCanvas.Hex(0x3a1c4c), PixelCanvas.Hex(0x5a2f74), PixelCanvas.Hex(0x9a4a9e), PixelCanvas.Hex(0xe07ad0) },
            _ => new[] { PixelCanvas.Hex(0x234f1c), PixelCanvas.Hex(0x3a7a2e), PixelCanvas.Hex(0x5ea637), PixelCanvas.Hex(0x93d64c) },
        };

        // ------------------------------------------------------------------ cauldron

        private static bool Mouth(int x, int y) => PixelCanvas.InEllipse(x, y, MouthCX, MouthCY, MouthRX, MouthRY);
        private static bool RimOuter(int x, int y) => PixelCanvas.InEllipse(x, y, 30f, RimCY, RimRX, RimRY);
        private static bool Body(int x, int y) => y >= RimCY && PixelCanvas.InEllipse(x, y, BodyCX, BodyCY, BodyRX, BodyRY);

        private static bool HandleRing(int x, int y, out bool top)
        {
            top = false;
            foreach (float cx in new[] { 3.6f, 56.4f })
            {
                bool outer = PixelCanvas.InEllipse(x, y, cx, 18f, 3.6f, 4.2f);
                bool inner = PixelCanvas.InEllipse(x, y, cx, 18.4f, 1.7f, 2.2f);
                if (outer && !inner) { top = y < 17; return true; }
            }
            return false;
        }

        private static PixelCanvas _pot, _copperPot;

        /// <summary>The whole pot, outlined once; split by <see cref="PotBack"/>/<see cref="PotFront"/>.</summary>
        private static PixelCanvas WholePot(bool copper)
        {
            if (!copper && _pot != null) return _pot;
            if (copper && _copperPot != null) return _copperPot;
            Color32[] Iron = copper ? Copper : ShopArt.Iron;   // the same pot, beaten from copper
            var c = new PixelCanvas(PotW, PotH);

            // no legs: the belly rests in the trivet's ring
            // the belly: an iron sphere lit from the upper left, sooty underneath,
            // with two riveted bands that sag toward the viewer
            c.Fill((x, y) => Body(x, y) && !Mouth(x, y), (x, y) =>
            {
                float light = PixelCanvas.SphereLight(x, y, BodyCX, BodyCY, BodyRX, BodyRY, 0.12f);
                if (y > 40) light *= Mathf.Lerp(1f, 0.55f, (y - 40) / 9f);
                float u = (x + 0.5f - BodyCX) / BodyRX;
                float sag = 2.6f * (1f - u * u);
                foreach (float band in new[] { 24f, 37f })
                {
                    float by = band + sag;
                    if (y >= by - 0.5f && y <= by + 1.5f)
                    {
                        bool rivet = y < by + 0.5f && ((x + 3) % 7 == 0) && Mathf.Abs(u) < 0.92f;
                        return rivet ? Iron[4] : PixelCanvas.Shade(Iron, light * 0.55f, x, y);
                    }
                }
                return PixelCanvas.Shade(Iron, light, x, y);
            });

            // the rim: a flat lip lit on top, brightest at the back-left
            c.Fill((x, y) => RimOuter(x, y) && !Mouth(x, y), (x, y) =>
            {
                float light = PixelCanvas.SphereLight(x, y, 30f, RimCY - 3f, RimRX, RimRY * 2.4f, 0.35f);
                bool frontEdge = y >= RimCY && !RimOuter(x, y + 1);
                if (frontEdge) light *= 0.55f;       // the outer face of the lip, facing us
                return PixelCanvas.Shade(Iron, light, x, y);
            });

            c.Fill((x, y) => HandleRing(x, y, out _), (x, y) =>
            {
                HandleRing(x, y, out bool top);
                return top ? Iron[3] : Iron[1];
            });

            c.Outline(K);

            // inside the mouth: the far wall, dark, catching a little light at its lip
            c.Fill((x, y) => Mouth(x, y) && y < LiquidCY, (x, y) =>
            {
                float t = Mathf.InverseLerp(MouthCY - MouthRY, LiquidCY, y);
                return t < 0.18f ? Iron[1] : PixelCanvas.Shade(new[] { K, Iron[0] }, 1f - t, x, y);
            });
            if (copper) _copperPot = c; else _pot = c;
            return c;
        }

        /// <summary>Upper rim and inside back wall: draws BEHIND the liquid and herbs.</summary>
        public static Sprite PotBack(bool copper = false) => Split(copper ? "pot_back_copper" : "pot_back", back: true, copper);

        /// <summary>Lower rim, belly, handles: draws IN FRONT of the herbs.</summary>
        public static Sprite PotFront(bool copper = false) => Split(copper ? "pot_front_copper" : "pot_front", back: false, copper);

        private static Sprite Split(string key, bool back, bool copper)
        {
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            PixelCanvas whole = WholePot(copper);
            var c = new PixelCanvas(PotW, PotH);
            for (int y = 0; y < PotH; y++)
            for (int x = 0; x < PotW; x++)
            {
                bool isFront = y >= RimCY && !Mouth(x, y);
                if (isFront != back) c.Set(x, y, whole.Get(x, y));
            }
            return c.Bake(key, PPU, PotPivot);
        }

        /// <summary>Every pot-family sprite pivots at the canvas centre.</summary>
        public static Vector2 PotPivot => new Vector2(0.5f, 0.5f);

        /// <summary>Mouth centre, relative to the pot pivot, in world units at scale 1.</summary>
        public static Vector2 MouthOffset => new Vector2((MouthCX - PotW * 0.5f) / PPU, (PotH * 0.5f - LiquidCY) / PPU);

        /// <summary>The liquid surface, in the brew's colours.</summary>
        public static Sprite Liquid(ElementType e)
        {
            string key = "liquid_" + e;
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            Color32[] ramp = BrewRamp(e);
            var c = new PixelCanvas(PotW, PotH);
            c.Fill((x, y) => PixelCanvas.InEllipse(x, y, MouthCX, LiquidCY, LiquidRX, LiquidRY), (x, y) =>
            {
                float nx = (x + 0.5f - MouthCX) / LiquidRX, ny = (y + 0.5f - LiquidCY) / LiquidRY;
                float edge = nx * nx + ny * ny;
                // darker toward the rim (shadow of the lip), a sheen at the back-left
                float light = 0.62f - 0.4f * edge;
                if (ny < -0.2f && nx < 0.1f && edge > 0.35f && edge < 0.75f) light += 0.35f;
                return PixelCanvas.Shade(ramp, light, x, y);
            });
            return c.Bake(key, PPU, PotPivot);
        }

        /// <summary>A three-armed spiral, white, drawn in circle space and squashed onto the surface.</summary>
        public static Sprite Swirl()
        {
            const string key = "swirl";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int n = 48;
            var c = new PixelCanvas(n, n);
            c.Fill((x, y) =>
            {
                float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                if (r > 0.96f || r < 0.08f) return false;
                float a = Mathf.Atan2(dy, dx);
                return Mathf.Cos(3f * (a - r * 5.2f)) > 0.72f;
            }, (x, y) =>
            {
                float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                return new Color32(255, 255, 255, (byte)(200 * (1f - r * 0.7f)));
            });
            return c.Bake(key, n / 2f, new Vector2(0.5f, 0.5f));   // 2 world units across at scale 1
        }

        /// <summary>A small wooden door, ajar: the title's Quit.</summary>
        public static Sprite Door()
        {
            const string key = "door_icon";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 12, h = 16;
            var c = new PixelCanvas(w, h);
            var frame = new Color32(74, 52, 38, 255);
            var wood = new Color32(150, 104, 62, 255);
            var dark = new Color32(28, 20, 24, 255);
            var brass = new Color32(232, 190, 92, 255);
            c.Fill((x, y) => true, (x, y) =>
            {
                if (x == 0 || x == w - 1 || y == h - 1) return frame;
                if (x >= 8) return dark;                                   // the gap of the open door
                if (x == 6 && y == 7) return brass;                        // the knob
                return (x == 3 && y > 1 && y < h - 2) ? frame : wood;      // a plank seam
            });
            return c.Bake(key, h, new Vector2(0.5f, 0.5f));
        }

        /// <summary>A white ring-arrow turning anticlockwise (flip it on X for clockwise): the way the recipe stirs.</summary>
        public static Sprite TurnArrow()
        {
            const string key = "turn_arrow";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int n = 20;
            const float headA = 5.2f;   // where the arc ends and the head points on (radians)
            var c = new PixelCanvas(n, n);
            c.Fill((x, y) =>
            {
                float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                float a = Mathf.Atan2(dy, dx);
                if (a < 0f) a += Mathf.PI * 2f;
                if (r > 0.55f && r < 0.8f && a > 0.9f && a < headA) return true;   // the arc
                // The head: a triangle at the arc's end, pointing on round (anticlockwise).
                Vector2 tip = new Vector2(Mathf.Cos(headA + 0.55f), Mathf.Sin(headA + 0.55f)) * 0.68f;
                Vector2 b1 = new Vector2(Mathf.Cos(headA), Mathf.Sin(headA)) * 0.36f;
                Vector2 b2 = new Vector2(Mathf.Cos(headA), Mathf.Sin(headA)) * 1.0f;
                Vector2 p = new Vector2(dx, dy) / (n / 2f);
                return Inside(p, tip, b1, b2);
            }, (x, y) => new Color32(255, 255, 255, 255));
            return c.Bake(key, n / 1.2f, new Vector2(0.5f, 0.5f));   // 1.2 world units across at scale 1
        }

        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>One of three flame frames for under the pot.</summary>
        public static Sprite Fire(int frame)
        {
            frame = Mathf.Abs(frame) % 3;
            string key = "fire_" + frame;
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 30, h = 14;
            var yellow = PixelCanvas.Hex(0xf6c04a); var orange = PixelCanvas.Hex(0xe2683a);
            var red = PixelCanvas.Hex(0xb03c2a); var core = PixelCanvas.Hex(0xfff0b8);
            var c = new PixelCanvas(w, h);
            for (int x = 0; x < w; x++)
            {
                float envelope = 1f - Mathf.Abs(x - w * 0.5f + 0.5f) / (w * 0.5f);
                float flick = Mathf.Abs(Mathf.Sin(x * 0.72f + frame * 2.1f)) * 0.6f
                              + Mathf.Abs(Mathf.Sin(x * 0.31f - frame * 1.3f)) * 0.4f;
                int height = Mathf.RoundToInt((3f + 10f * flick) * Mathf.Sqrt(Mathf.Max(0f, envelope)));
                for (int k = 0; k < height; k++)
                {
                    float t = k / (float)Mathf.Max(1, height);
                    int y = h - 1 - k;
                    Color32 col = t < 0.2f && envelope > 0.4f ? core : t < 0.45f ? yellow : t < 0.78f ? orange : red;
                    c.Set(x, y, col);
                }
            }
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        // ----------------------------------------------------------------- mortar

        public const int MortarW = 36, MortarH = 22;
        private const float MortarRimY = 5f;

        private static bool MortarBody(int x, int y) =>
            y >= MortarRimY && PixelCanvas.InEllipse(x, y, 18f, MortarRimY, 17f, 16.5f);
        private static bool MortarRim(int x, int y) => PixelCanvas.InEllipse(x, y, 18f, MortarRimY, 17f, 3.6f);
        private static bool MortarCavity(int x, int y) => PixelCanvas.InEllipse(x, y, 18f, MortarRimY + 0.4f, 13.5f, 2.6f);

        private static PixelCanvas _mortar, _brassMortar;

        private static PixelCanvas WholeMortar(bool brass)
        {
            if (!brass && _mortar != null) return _mortar;
            if (brass && _brassMortar != null) return _brassMortar;
            Color32[] Stone = brass ? Brass : ShopArt.Stone;
            var c = new PixelCanvas(MortarW, MortarH);
            c.Fill((x, y) => MortarBody(x, y) && y < MortarH - 1, (x, y) =>
                PixelCanvas.Shade(Stone, PixelCanvas.SphereLight(x, y, 18f, MortarRimY + 2f, 17f, 16f, 0.18f), x, y));
            c.Fill((x, y) => MortarRim(x, y) && !MortarCavity(x, y), (x, y) =>
                PixelCanvas.Shade(Stone, PixelCanvas.SphereLight(x, y, 18f, MortarRimY - 2f, 17f, 7f, 0.4f), x, y));
            c.Fill(MortarCavity, (x, y) => y < MortarRimY ? Stone[0] : K);
            c.Outline(K);
            if (brass) _brassMortar = c; else _mortar = c;
            return c;
        }

        /// <summary>The far half of the rim and the hollow: draws behind whatever is in the bowl.</summary>
        public static Sprite MortarBack(bool brass = false) => MortarPart(brass ? "mortar_back_brass" : "mortar_back", back: true, brass);

        /// <summary>An old wooden tub for the prep bench, split at its opening like the mortar: the far side and the inside behind the leaves, the near staves over them. Nothing uses it now; the prep bench works on the stone mortar.</summary>
        public static Sprite Tub(bool back) =>
            MaltArt.Filed(back ? "tub_back" : "tub_front", new Vector2(0.5f, 0f)) ?? (back ? MortarBack() : MortarFront());

        /// <summary>A wooden bowl on the counter, one per kind of leaf: its inside and far rim (behind the leaves), or its near wall (over them). Null without the files.</summary>
        public static Sprite Bowl(bool back) =>
            MaltArt.Filed(back ? "bowl_back" : "bowl_front", new Vector2(0.5f, 0.264f));

        /// <summary>A bowl with its dried leaves baked in, whole (back and front): stage 2 full, 1 half. Null without the files.</summary>
        public static Sprite PrepBowl(ElementType e, int stage) =>
            MaltArt.Filed($"prep_bowl_{e}_{(stage >= 2 ? 4 : 2)}", new Vector2(0.5f, 0.181f));

        /// <summary>The near lip and the whole belly: draws over whatever is in the bowl.</summary>
        public static Sprite MortarFront(bool brass = false) => MortarPart(brass ? "mortar_front_brass" : "mortar_front", back: false, brass);

        /// <summary>
        /// Height of the hollow's middle line above the mortar's base, in its unscaled
        /// local units. What is in the bowl shows above this line; the near lip hides
        /// it below.
        /// </summary>
        public static float MortarLipLocalY => Look.On ? 0.69f : (MortarH - (MortarRimY + 0.4f)) / PPU;

        /// <summary>The leaves once they have been struck, lying in the bowl.</summary>
        public static Sprite Mash(ElementType e) => MaltArt.Filed("mash_" + e, new Vector2(0.5f, 0.5f));

        /// <summary>The crock the pestle stands in: what is behind the pestle, or the front of it.</summary>
        public static Sprite PestleCrock(bool back) => MaltArt.Filed(back ? "pestle_crock_back" : "pestle_crock_front", new Vector2(0.5f, 0.06f));

        private static Sprite MortarPart(string key, bool back, bool brass)
        {
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            PixelCanvas whole = WholeMortar(brass);
            var c = new PixelCanvas(MortarW, MortarH);
            for (int y = 0; y < MortarH; y++)
            for (int x = 0; x < MortarW; x++)
            {
                // A three-quarter bowl: the hollow and the far rim are behind the
                // contents, and everything nearer than the hollow's middle line (the
                // near lip, the belly) is in front of them. A fixed row split used to
                // leave the upper belly behind the leaves, so they were drawn over it.
                bool isFront = !MortarCavity(x, y) && y + 0.5f > MortarRimY + 0.4f;
                if (isFront != back) c.Set(x, y, whole.Get(x, y));
            }
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>A stone-headed, wooden-handled pestle, head down.</summary>
        public static Sprite Pestle(bool brass = false)
        {
            string key = brass ? "pestle_brass" : "pestle";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 9, h = 30;
            var c = new PixelCanvas(w, h);
            Color32[] head = brass ? Brass : Stone;
            c.Fill((x, y) => y >= 18 && PixelCanvas.InEllipse(x, y, 4.5f, 23f, 4.4f, 6.8f), (x, y) =>
                PixelCanvas.Shade(head, PixelCanvas.SphereLight(x, y, 4.5f, 23f, 4.4f, 6.8f, 0.2f), x, y));
            c.Fill((x, y) => y < 19 && y > 1 && x >= 3 && x <= 5, (x, y) => x == 3 ? Wood[4] : x == 4 ? Wood[3] : Wood[1]);
            c.Fill((x, y) => PixelCanvas.InEllipse(x, y, 4.5f, 2f, 2.2f, 2f), (x, y) => y < 2 ? Wood[4] : Wood[2]);
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }

        // -------------------------------------------------------------- bottling

        public const int FlaskW = 30, FlaskH = 38;
        public const float FlaskCX = 15f, FlaskBodyCY = 25f, FlaskBodyR = 11.5f;
        public const int NeckX0 = 11, NeckX1 = 18, NeckY0 = 5, NeckY1 = 15;

        private static bool FlaskInterior(int x, int y) =>
            PixelCanvas.InEllipse(x, y, FlaskCX, FlaskBodyCY, FlaskBodyR, FlaskBodyR)
            || (x >= NeckX0 && x <= NeckX1 && y >= NeckY0 && y <= NeckY1);

        private static bool FlaskLip(int x, int y) => y >= 2 && y <= 4 && x >= 9 && x <= 20;

        /// <summary>The glass's back: a faint tint behind the liquid.</summary>
        public static Sprite FlaskBack()
        {
            const string key = "flask_back";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var c = new PixelCanvas(FlaskW, FlaskH);
            c.Fill(FlaskInterior, (x, y) => new Color32(0x9f, 0xd4, 0xf0, 38));
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>The inside of the glass the brew can fill: the interior less its 1-px glass edge.</summary>
        private static bool FlaskHollow(int x, int y) =>
            FlaskInterior(x, y) && FlaskInterior(x - 1, y) && FlaskInterior(x + 1, y)
            && FlaskInterior(x, y - 1) && FlaskInterior(x, y + 1);

        private static int[] _hollowRow;

        private static int HollowRow(int y)
        {
            if (_hollowRow == null)
            {
                _hollowRow = new int[FlaskH];
                for (int yy = 0; yy < FlaskH; yy++)
                for (int x = 0; x < FlaskW; x++)
                    if (FlaskHollow(x, yy)) _hollowRow[yy]++;
            }
            return y >= 0 && y < FlaskH ? _hollowRow[y] : 0;
        }

        /// <summary>The bulb's volume "to the line" in square art pixels: what a fill of 1 means.</summary>
        public static float FlaskBulbVolumePx => Mathf.PI * (FlaskBodyR - 1f) * (FlaskBodyR - 1f);

        /// <summary>
        /// The top row a volume of brew (square art pixels) reaches, filling the hollow
        /// from the bottom up. <see cref="FlaskH"/> is an empty flask; it stops at the
        /// top of the neck however much is poured.
        /// </summary>
        public static int FlaskLevelRow(float volumePx)
        {
            int level = FlaskH;
            float left = volumePx;
            for (int y = FlaskH - 1; y >= 0; y--)
            {
                int n = HollowRow(y);
                if (n == 0)
                {
                    if (level < FlaskH) break;   // above the neck: brimful
                    continue;                    // below the bulb: nothing to fill yet
                }
                if (left < n * 0.5f) break;
                left -= n;
                level = y;
            }
            return level;
        }

        /// <summary>The top row of the neck the brew can reach (a brimful flask).</summary>
        public static int FlaskBrimRow => FlaskLevelRow(float.MaxValue);

        /// <summary>
        /// The brew in the glass, filled up to row <paramref name="level"/>, in greys to
        /// be tinted with the element colour: a light surface line, darkening with depth.
        /// </summary>
        public static Sprite FlaskLiquid(int level)
        {
            level = Mathf.Clamp(level, 0, FlaskH);
            string key = "flask_liquid_" + level;
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var ramp = new[]
            {
                PixelCanvas.Hex(0x8a8a8a), PixelCanvas.Hex(0xa8a8a8), PixelCanvas.Hex(0xc6c6c6),
                PixelCanvas.Hex(0xe2e2e2), PixelCanvas.Hex(0xffffff),
            };
            var c = new PixelCanvas(FlaskW, FlaskH);
            float depth = Mathf.Max(1f, FlaskH - 1 - level);
            c.Fill((x, y) => y >= level && FlaskHollow(x, y), (x, y) =>
            {
                if (y == level) return ramp[4];
                float light = 0.72f - 0.5f * (y - level) / depth + (x < FlaskCX - 4f ? 0.12f : 0f);
                Color32 k = PixelCanvas.Shade(ramp, light, x, y);
                return new Color32(k.r, k.g, k.b, 235);
            });
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>Two small ticks etched on the glass at rows <paramref name="low"/> and <paramref name="high"/>: the line to pour to.</summary>
        public static Sprite FlaskMarks(int low, int high)
        {
            string key = $"flask_marks_{low}_{high}";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var c = new PixelCanvas(FlaskW, FlaskH);
            // A gold line right across the glass at each edge of the band, drawn over
            // the brew, so the player can see where to stop while it rises.
            foreach (int row in new[] { low, high })
                for (int x = 0; x < FlaskW; x++)
                    if (FlaskHollow(x, row))
                        c.Set(x, row, (x & 1) == 0 ? new Color32(246, 216, 115, 255) : new Color32(246, 216, 115, 170));
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>The glass's front: outline, rim, and the highlights that make it read as glass.</summary>
        public static Sprite FlaskFront()
        {
            const string key = "flask_front";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var shape = new PixelCanvas(FlaskW, FlaskH);
            shape.Fill((x, y) => FlaskInterior(x, y) || FlaskLip(x, y), (x, y) => new Color32(1, 1, 1, 1));
            var c = new PixelCanvas(FlaskW, FlaskH);
            // 1-px glass edge just inside the silhouette
            for (int y = 0; y < FlaskH; y++)
            for (int x = 0; x < FlaskW; x++)
            {
                if (!shape.Opaque(x, y)) continue;
                bool edge = !shape.Opaque(x - 1, y) || !shape.Opaque(x + 1, y) || !shape.Opaque(x, y - 1) || !shape.Opaque(x, y + 1);
                if (FlaskLip(x, y)) c.Set(x, y, y == 2 ? Iron[4] : Iron[3]);
                else if (edge) c.Set(x, y, new Color32(0xc8, 0xe8, 0xf8, 210));
            }
            // a highlight streak down the left of the bulb, and a glint on the neck
            c.Fill((x, y) => PixelCanvas.InEllipse(x, y, FlaskCX, FlaskBodyCY, FlaskBodyR - 2.2f, FlaskBodyR - 2.2f)
                             && !PixelCanvas.InEllipse(x, y, FlaskCX + 1.4f, FlaskBodyCY + 0.4f, FlaskBodyR - 2.6f, FlaskBodyR - 2.2f)
                             && x < FlaskCX - 3 && y < FlaskBodyCY + 4,
                (x, y) => new Color32(255, 255, 255, 170));
            c.Fill((x, y) => x == NeckX0 + 1 && y >= NeckY0 + 2 && y <= NeckY1 - 2, (x, y) => new Color32(255, 255, 255, 150));
            // outline around the whole flask
            for (int y = 0; y < FlaskH; y++)
            for (int x = 0; x < FlaskW; x++)
                if (!shape.Opaque(x, y) && (shape.Opaque(x - 1, y) || shape.Opaque(x + 1, y) || shape.Opaque(x, y - 1) || shape.Opaque(x, y + 1)))
                    c.Set(x, y, K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>The cork of a fighter's flask (see <see cref="Data.FlaskStyles.Owner"/>).</summary>
        public static Sprite Cork(string owner) => MaltArt.Filed("cork_" + owner, new Vector2(0.5f, 0.5f)) ?? Cork();

        public static Sprite Cork()
        {
            const string key = "cork";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var ramp = new[] { PixelCanvas.Hex(0x6b4a2f), PixelCanvas.Hex(0x9a7248), PixelCanvas.Hex(0xc49a64) };
            var c = new PixelCanvas(9, 8);
            c.Fill((x, y) => x >= 1 && x <= 7 && y >= 1 && y <= 6, (x, y) =>
                PixelCanvas.Shade(ramp, 1f - (x - 1) / 7f * 0.8f - (y > 4 ? 0.2f : 0f), x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------ upgrades

        /// <summary>
        /// The clockwork stirrer's frame: a brass arch bolted to the fireplace, with a
        /// gear housing at its crown. Pivot at the crown (where the paddle hangs).
        /// </summary>
        public static Sprite Gantry()
        {
            const string key = "clock_gantry";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 64, h = 34;
            var c = new PixelCanvas(w, h);
            // Two legs down to either side of the pot, a crossbar, and a housing.
            c.Fill((x, y) => ((x >= 2 && x <= 4) || (x >= w - 5 && x <= w - 3)) && y >= 6, (x, y) =>
                PixelCanvas.Shade(Brass, x < w / 2 ? 0.8f : 0.45f, x, y));
            c.Fill((x, y) => y >= 5 && y <= 7 && x >= 2 && x <= w - 3, (x, y) =>
                PixelCanvas.Shade(Brass, y == 5 ? 1f : 0.55f, x, y));
            c.Fill((x, y) => PixelCanvas.InEllipse(x, y, w * 0.5f, 6f, 7f, 5.5f), (x, y) =>
                PixelCanvas.Shade(Copper, PixelCanvas.SphereLight(x, y, w * 0.5f, 5f, 7f, 5.5f, 0.3f), x, y));
            c.Fill((x, y) => (x == w / 2 - 1 || x == w / 2) && y >= 10 && y <= 13, (x, y) => PixelCanvas.Shade(Iron, 0.5f, x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 1f - 12f / h));
        }

        /// <summary>An eight-toothed brass gear, pivot at its hub.</summary>
        public static Sprite Gear()
        {
            const string key = "clock_gear";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int n = 13;
            var c = new PixelCanvas(n, n);
            c.Fill((x, y) =>
            {
                float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                bool tooth = Mathf.Cos(a * 8f) > 0.3f;
                return r <= (tooth ? 6.2f : 4.8f) && r >= 1.4f;
            }, (x, y) => PixelCanvas.Shade(Brass, 0.9f - (x + y) * 0.03f, x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }

        /// <summary>The stirring paddle: a long wooden shaft and a flat blade, pivot at the top of the shaft.</summary>
        public static Sprite Paddle()
        {
            const string key = "clock_paddle";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 7, h = 36;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => x >= 2 && x <= 4 && y <= 26, (x, y) => PixelCanvas.Shade(Wood, x == 2 ? 0.85f : 0.5f, x, y));
            c.Fill((x, y) => y >= 26 && y <= 34 && x >= 0 && x <= 6, (x, y) => PixelCanvas.Shade(Wood, 0.7f - (y - 26) * 0.04f, x, y));
            c.Fill((x, y) => y >= 2 && y <= 4 && x >= 1 && x <= 5, (x, y) => PixelCanvas.Shade(Brass, 0.8f, x, y));   // collar
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 1f - 1f / h));
        }

        // The pot's pieces that are files only (null in a look without them). All share the pot's frame and pivot, except the paddle's.

        /// <summary>The iron ring the pot's base rests in over the fire: its far half (behind the pot) or near half (over the belly).</summary>
        public static Sprite Trivet(bool back) => MaltArt.Filed(back ? "trivet_back" : "trivet_front", new Vector2(0.5f, 0.675f));

        /// <summary>The long stirring paddle above the brew, pivot where it crosses the surface.</summary>
        public static Sprite PaddleHandle() => MaltArt.Filed("paddle_handle", new Vector2(0.5f, 0.311f));

        /// <summary>The paddle's last stretch, the blade, same frame as the handle: it goes into the potion.</summary>
        /// <summary>The vat's skimming sieve on its iron shaft, same frame as <see cref="Paddle"/> (knob, shaft, hoop and mesh at the foot).</summary>
        public static Sprite SieveArm() => MaltArt.Filed("sieve_arm", new Vector2(0.5f, 0.5f));

        public static Sprite PaddleBlade() => MaltArt.Filed("paddle_blade", new Vector2(0.5f, 0.311f));

        /// <summary>The clockwork's wall plate and arm over the pot, pivot at the plate's centre.</summary>
        public static Sprite ClockBracket() => MaltArt.Filed("clock_bracket", new Vector2(0.149f, 0.630f));

        /// <summary>The crank arm on the last gear's hub, pivot at the hub.</summary>
        public static Sprite ClockCrank() => MaltArt.Filed("clock_crank", new Vector2(0.15f, 0.5f));

        /// <summary>The drying rack's pole, in its two brackets, with a hook for each bunch (see <c>HerbRack</c>). Pivot at the middle of the pole.</summary>
        public static Sprite DryingRack() => MaltArt.Filed("drying_rack", new Vector2(0.5f, 0.5f));

        /// <summary>
        /// The mechanical pestle's ram: an iron rod down to the stone pestle's own head.
        /// Same size as the pestle, so it rides the same body. Pivot at its middle.
        /// </summary>
        public static Sprite CrusherRam()
        {
            const string key = "crusher_ram";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 9, h = 30;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => y < 18 && x >= 3 && x <= 5, (x, y) => PixelCanvas.Shade(Iron, x == 3 ? 0.9f : 0.5f, x, y));
            c.Fill((x, y) => y >= 2 && y <= 4 && x >= 2 && x <= 6, (x, y) => PixelCanvas.Shade(Brass, 0.7f, x, y));   // the collar on the chain
            c.Fill((x, y) => y >= 17 && x >= 0 && x <= w - 1, (x, y) =>
                PixelCanvas.Shade(Brass, y == 17 ? 1f : y >= h - 2 ? 0.35f : 0.8f - x * 0.05f, x, y));
            c.Fill((x, y) => y >= 19 && y <= 20 && x >= 1 && x <= w - 2, (x, y) => PixelCanvas.Shade(Copper, 0.6f, x, y));   // a band
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// The arm that holds the mechanical pestle's ram to its frame: a clamp ring round the
        /// ram's shaft, a brass bar, and a sleeve that rides up and down the right-hand post.
        /// It moves with the ram. Pivot at the ram's centre line (the bar runs right of it).
        /// </summary>
        public const int CrusherArmReachPx = 21;   // the ram's centre to the right post's centre, in frame pixels

        public static Sprite CrusherArm()
        {
            const string key = "crusher_arm";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 28, h = 7, ram = 3;
            int post = ram + CrusherArmReachPx;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => x >= ram + 1 && x <= post - 2 && y >= 2 && y <= 4,
                (x, y) => PixelCanvas.Shade(Brass, y == 2 ? 1f : y == 4 ? 0.45f : 0.75f, x, y));                     // the bar
            c.Fill((x, y) => x >= ram - 3 && x <= ram + 3 && y >= 1 && y <= 5,
                (x, y) => PixelCanvas.Shade(Copper, y == 1 ? 1f : y == 5 ? 0.4f : 0.8f - (x - ram + 3) * 0.06f, x, y));   // the clamp band, round the front of the shaft
            c.Fill((x, y) => x >= post - 2 && x <= post + 2 && y >= 0 && y <= h - 1 && x != post,
                (x, y) => PixelCanvas.Shade(Brass, x < post ? 0.9f : 0.5f, x, y));                                    // the sleeve on the post
            c.Fill((x, y) => x == post + 2 && y == 3, (x, y) => PixelCanvas.Shade(Iron, 0.8f, x, y));                 // its set screw
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2((ram + 0.5f) / w, 0.5f));
        }

        /// <summary>
        /// The mechanical pestle's frame: two brass posts standing on the bench either side of
        /// the mortar, a crossbar and a copper pulley housing the ram hangs from.
        /// Pivot at the middle of its foot.
        /// </summary>
        public static Sprite CrusherFrame()
        {
            const string key = "crusher_frame";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 48, h = 72;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => ((x >= 1 && x <= 3) || (x >= w - 4 && x <= w - 2)) && y >= 5, (x, y) =>
                PixelCanvas.Shade(Brass, x < w / 2 ? 0.8f : 0.45f, x, y));
            c.Fill((x, y) => y >= h - 3 && ((x <= 5) || (x >= w - 6)), (x, y) => PixelCanvas.Shade(Iron, 0.5f, x, y));   // the feet
            c.Fill((x, y) => y >= 4 && y <= 6 && x >= 1 && x <= w - 2, (x, y) => PixelCanvas.Shade(Brass, y == 4 ? 1f : 0.55f, x, y));
            c.Fill((x, y) => PixelCanvas.InEllipse(x, y, w * 0.5f, 5f, 5f, 4.5f), (x, y) =>
                PixelCanvas.Shade(Copper, PixelCanvas.SphereLight(x, y, w * 0.5f, 4f, 5f, 4.5f, 0.3f), x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>
        /// The wall screw press, back to front: its wall shelf, the frame, the T-bar screw, the
        /// platen, the basket's far staves, the pulp, the near staves, the "pan" pair (now
        /// empty behind, the short spout in front), the dregs chute and the dregs pan. All share one frame, pivot at the spout's tip.
        /// The self-turning screw is the same press (<paramref name="brass"/> changes nothing drawn).
        /// </summary>
        public static Sprite[] Press(bool brass)
        {
            var parts = new Sprite[PressLayers.Length];
            for (int i = 0; i < parts.Length; i++) parts[i] = i == PressScrewLayer ? PressScrew(0) : MaltArt.Filed("press2_" + PressLayers[i], PressPivot);
            return parts;
        }

        /// <summary>The press's layer keys (after <c>press2_</c>), back to front.</summary>
        public static readonly string[] PressLayers =
            { "shelf", "frame", "basket_back", "screw", "platen", "pulp", "basket_front", "pan_back", "pan_front", "chute", "dregs" };
        public const int PressScrewLayer = 3, PressPlatenLayer = 4, PressPulpLayer = 5;   // screw and platen in front of the barrel's back staves: they press in its middle

        /// <summary>The press's screw turned to one of eight frames (its T-bar comes round every half turn).</summary>
        public static Sprite PressScrew(int frame) => MaltArt.Filed("press2_screw_" + ((frame % 8) + 8) % 8, PressPivot);

        /// <summary>Texture pixels a world unit at scale 1 (the press is drawn at 345.6 px a metre).</summary>
        public const float PressPpu = 128f;
        private static readonly Vector2 PressPivot = new Vector2(659f / 740f, 1f - 604f / 860f);   // the spout's tip in the 740x860 frame

        /// <summary>
        /// A paper label tag for the flask: the drawn tag with a paper grain worked into it and
        /// its bottom corner curled up off the card. Pivot at the hole (it hangs from a peg).
        /// </summary>
        public static Sprite LabelTag(Combat.ElementType element)
        {
            string key = "label_paper_" + element;
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            Sprite plain = PlainTag(element);
            Texture2D tex = NewArt.Texture("label_tag_" + element);   // a fresh, readable copy of the drawn tag
            if (plain == null || tex == null) return plain;
            PaperGrain(tex);
            return PixelCanvas.Keep(key, NewArt.Make(tex, plain.pixelsPerUnit * tex.width / plain.rect.width,
                new Vector2(plain.pivot.x / plain.rect.width, plain.pivot.y / plain.rect.height)));
        }

        /// <summary>Paper fibres across the tag, and its bottom right corner turned up with a crease.</summary>
        private static void PaperGrain(Texture2D tex)
        {
            int w = tex.width, h = tex.height;
            Color32[] px = tex.GetPixels32();
            float curl = w * 0.17f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Color32 c = px[i];
                if (c.a == 0) continue;
                float u = (w - 1 - x) + y;   // 0 at the bottom right corner (rows run bottom up)
                if (u < curl * 0.35f) { px[i] = new Color32(0, 0, 0, 0); continue; }   // the tip lifted off the card
                float fibre = Mathf.Repeat(Mathf.Sin(x * 12.9898f + (y / 2) * 78.233f) * 43758.55f, 1f);
                float k = 0.95f + fibre * 0.07f;
                if (u < curl) k = 1.12f - (curl - u) / curl * 0.18f;   // the back of the paper, lit as it turns up
                else if (u < curl + 1.5f) k = 0.7f;                     // the crease
                px[i] = new Color32((byte)Mathf.Min(255f, c.r * k), (byte)Mathf.Min(255f, c.g * k), (byte)Mathf.Min(255f, c.b * k), c.a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
        }

        /// <summary>The tag as drawn: a parchment card with a punched hole and the element's mark.</summary>
        private static Sprite PlainTag(Combat.ElementType element)
        {
            string key = "label_tag_" + element;
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 11, h = 15;
            var c = new PixelCanvas(w, h);
            Color32 ink = (Color32)Core.PixelArt.Element(element);
            var paper = new[] { PixelCanvas.Hex(0xb8a27a), PixelCanvas.Hex(0xdcc79c), PixelCanvas.Hex(0xf1e3c0) };
            c.Fill((x, y) => x >= 1 && x <= w - 2 && y >= 1 && y <= h - 2 && !(y <= 2 && (x <= 1 || x >= w - 2)), (x, y) =>
                PixelCanvas.Shade(paper, 0.9f - (x - 1) * 0.05f - (y > h - 4 ? 0.15f : 0f), x, y));
            c.Fill((x, y) => x >= 2 && x <= w - 3 && y >= 6 && y <= 11, (x, y) =>
                new Color32((byte)(ink.r * (y == 6 ? 1f : 0.85f)), (byte)(ink.g * (y == 6 ? 1f : 0.85f)), (byte)(ink.b * (y == 6 ? 1f : 0.85f)), 255));
            c.Fill((x, y) => x == w / 2 && y == 3, (x, y) => PixelCanvas.Hex(0x2b1d14));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 1f - 3.5f / h));
        }

        /// <summary>A short wooden rail with five pegs, for the label tags to hang on.</summary>
        public static Sprite TagRail()
        {
            const string key = "tag_rail";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 58, h = 7;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => y >= 1 && y <= 3 && x >= 1 && x <= w - 2, (x, y) =>
                PixelCanvas.Shade(Wood, y == 1 ? 0.9f : 0.5f, x, y));
            for (int i = 0; i < 5; i++)
            {
                int px = 7 + i * 11;
                c.Fill((x, y) => x >= px - 1 && x <= px && y >= 3 && y <= 5, (x, y) => PixelCanvas.Shade(Brass, 0.7f, x, y));
            }
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }

        /// <summary>A little wooden saucer the cork waits in; pivot at its base.</summary>
        public static Sprite CorkDish()
        {
            const string key = "cork_dish";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 16, h = 5;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => y >= 1 && y <= 3 && x >= 1 + (3 - y) / 2 && x <= w - 2 - (3 - y) / 2, (x, y) =>
                PixelCanvas.Shade(Wood, y == 1 ? 0.85f : 0.45f, x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        // ------------------------------------------------------------- the room

        /// <summary>The bench under the work: a whole table standing on the floor ("bench_wood", "bench_stone", "bench_small"). The pivot is where things stand on it.</summary>
        public static Sprite Bench(string key)
        {
            if (!Look.On) return Plank();
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            return PixelCanvas.Keep(key, NewArt.Make(NewArt.Texture(key), 120f, new Vector2(0.5f, 1f - 0.42f / 3.2f)));
        }

        /// <summary>A soft shadow on whatever a thing stands on: without it, it floats.</summary>
        public static Sprite Shadow()
        {
            if (PixelCanvas.TryGet("shop_shadow", out Sprite s)) return s;
            Texture2D tex = NewArt.Texture("boss_shadow");
            return tex == null ? null : PixelCanvas.Keep("shop_shadow", NewArt.Make(tex, tex.width, new Vector2(0.5f, 0.5f)));
        }

        /// <summary>Puts a <see cref="Shadow"/> of <paramref name="width"/> world units under something.</summary>
        public static SpriteRenderer AddShadow(Transform parent, Vector2 at, float width, int order, float flat = 0.5f)
        {
            Sprite s = Look.On ? Shadow() : null;
            if (s == null) return null;
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            SpriteRenderer sr = Core.PixelArt.AddSprite(go, s, order);
            go.transform.localScale = new Vector3(width, width * flat, 1f);
            return sr;
        }

        /// <summary>A long workbench top, grained, lit along its front edge.</summary>
        public static Sprite Plank()
        {
            const string key = "plank";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 176, h = 14;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => true, (x, y) =>
            {
                if (y == 0) return Wood[4];
                if (y == 1) return Wood[3];
                if (y == h - 1) return K;
                float grain = Mathf.Sin(x * 0.09f + y * 1.7f + Mathf.Sin(x * 0.021f) * 3f);
                bool seam = x % 44 == 0;
                return seam ? Wood[0] : PixelCanvas.Shade(Wood, 0.45f + 0.18f * grain - y * 0.02f, x, y);
            });
            return c.Bake(key, PPU, new Vector2(0.5f, 1f));
        }

        /// <summary>Dim sage limewashed wall, a seamless tile.</summary>
        public static Sprite Wall()
        {
            const string key = "wall";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 64, h = 48;
            var ramp = new[] { PixelCanvas.Hex(0x131915), PixelCanvas.Hex(0x1d2720), PixelCanvas.Hex(0x27342a), PixelCanvas.Hex(0x314034) };
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => true, (x, y) =>
            {
                int row = y / 12;
                int off = row % 2 == 0 ? 0 : 16;
                bool mortar = y % 12 == 0 || (x + off) % 32 == 0;
                if (mortar) return ramp[0];
                int stone = ((x + off) / 32) * 7 + row * 13;
                float t = 0.35f + ((stone * 37) % 11) / 30f - (y % 12) * 0.012f;
                return PixelCanvas.Shade(ramp, t, x, y);
            });
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }
    }
}
