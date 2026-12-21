using UnityEngine;

namespace AlchemistsArsenal.Art
{
    /// <summary>
    /// The Malting bench, drawn from shapes in the house style (16 px per unit, ink
    /// outline, light from the upper left): a glass steeping jar in the same
    /// back / brew / front layers as the bottling flask, grain and husks that
    /// sprout, a hanging sack of barley, a brick kiln with a drying tray, and logs.
    /// Canvas rows count down from the top; standing objects pivot at their base.
    /// </summary>
    public static class MaltArt
    {
        public const float PPU = 16f;

        private static readonly Color32 K = PixelCanvas.Ink;
        private static Color32 X(uint v, byte a = 255) => PixelCanvas.Hex(v, a);
        private static Color32 S(Color32[] ramp, float light, int x, int y) => PixelCanvas.Shade(ramp, light, x, y);

        private static readonly Color32[] Wood = { X(0x2a1a12), X(0x3b2517), X(0x54361f), X(0x6e4a2a), X(0x8a5f36) };
        private static readonly Color32[] Iron = { X(0x2b2833), X(0x3d3947), X(0x57515f), X(0x7a7383), X(0xa39cab) };
        private static readonly Color32[] Brick = { X(0x3a1a16), X(0x5a2a20), X(0x7a3a2a), X(0x9a5238), X(0xb86c4a) };
        private static readonly Color32[] Copper = { X(0x5a2a14), X(0x9a5a2a), X(0xd08a4a) };
        private static readonly Color32[] Burlap = { X(0x4a3a24), X(0x6a5434), X(0x8a7048), X(0xa88c5c), X(0xc8aa74) };
        private static readonly Color32[] Barley = { X(0x7a5420), X(0xa8742a), X(0xd9a441), X(0xf0c96a) };
        private static readonly Color32[] Sprout = { X(0x4f7a2e), X(0x7fae48), X(0xa9d46a), X(0xd2eca0) };
        private static readonly Color32[] Chaff = { X(0x8a7c60), X(0xb4a482), X(0xd8caa8), X(0xefe4c8) };

        // ------------------------------------------------------------ the jar

        public const int JarW = 36, JarH = 34;
        public const int JarBodyTop = 9, JarNeckX0 = 6, JarNeckX1 = 29;

        /// <summary>The inside of the glass: a wide, round-bottomed body under a short neck.</summary>
        public static bool JarInterior(int x, int y)
        {
            if (y >= 4 && y < JarBodyTop) return x >= JarNeckX0 && x <= JarNeckX1;
            if (y < JarBodyTop || y > JarH - 2) return false;
            // Rounded bottom corners.
            const float r = 6f;
            float cx = x < 2 + r ? 2 + r : x > 33 - r ? 33 - r : x;
            float cy = y > JarH - 2 - r ? JarH - 2 - r : y;
            return x >= 2 && x <= 33 && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r + 0.5f;
        }

        private static bool JarLip(int x, int y) => y >= 1 && y <= 3 && x >= 4 && x <= 31;

        private static bool JarHollow(int x, int y) =>
            JarInterior(x, y) && JarInterior(x - 1, y) && JarInterior(x + 1, y) && JarInterior(x, y - 1) && JarInterior(x, y + 1);

        /// <summary>The glass's back: a faint tint behind what is in it.</summary>
        public static Sprite JarBack()
        {
            const string key = "malt_jar_back";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var c = new PixelCanvas(JarW, JarH);
            c.Fill(JarInterior, (x, y) => X(0x9fd4f0, 34));
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>The glass's front: edge, rim, the highlights that make it read as glass. The vat's is banded in copper.</summary>
        public static Sprite JarFront(bool upgraded = false)
        {
            string key = upgraded ? "malt_jar_front_vat" : "malt_jar_front";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var shape = new PixelCanvas(JarW, JarH);
            shape.Fill((x, y) => JarInterior(x, y) || JarLip(x, y), (x, y) => new Color32(1, 1, 1, 1));
            var c = new PixelCanvas(JarW, JarH);
            for (int y = 0; y < JarH; y++)
            for (int x = 0; x < JarW; x++)
            {
                if (!shape.Opaque(x, y)) continue;
                bool edge = !shape.Opaque(x - 1, y) || !shape.Opaque(x + 1, y) || !shape.Opaque(x, y - 1) || !shape.Opaque(x, y + 1);
                if (JarLip(x, y)) c.Set(x, y, upgraded ? S(Copper, y == 1 ? 1f : 0.5f, x, y) : (y == 1 ? Iron[4] : Iron[2]));
                else if (upgraded && (y == 14 || y == 26) && JarInterior(x, y)) c.Set(x, y, S(Copper, 0.6f - (x - 2) * 0.012f, x, y));
                else if (edge) c.Set(x, y, X(0xc8e8f8, 210));
            }
            c.Fill((x, y) => x == 5 && y >= JarBodyTop + 3 && y <= JarH - 8 && !(upgraded && (y == 14 || y == 26)), (x, y) => X(0xffffff, 150));
            c.Fill((x, y) => x == 6 && y >= JarBodyTop + 5 && y <= JarBodyTop + 9, (x, y) => X(0xffffff, 110));
            if (upgraded)   // a brass spigot low on the right: the vat drains itself
                c.Fill((x, y) => y >= 28 && y <= 30 && x >= 33 && x <= 35, (x, y) => S(Copper, y == 28 ? 0.9f : 0.5f, x, y));
            for (int y = 0; y < JarH; y++)
            for (int x = 0; x < JarW; x++)
                if (!shape.Opaque(x, y) && !c.Opaque(x, y)
                    && (shape.Opaque(x - 1, y) || shape.Opaque(x + 1, y) || shape.Opaque(x, y - 1) || shape.Opaque(x, y + 1)))
                    c.Set(x, y, K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>
        /// The Steeping Vat's wear, one layer over its front picture and in its frame (eight times finer than the jar's
        /// grid): staves with dark grain, two riveted hoops with a lap plate, a carved band under the rim, verdigris and
        /// soot. It is drawn only where the front picture is, so the vat's outline never changes.
        /// </summary>
        public static Sprite VatDetail()
        {
            const string key = "malt_vat_detail";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int k = 8, W = JarW * k, H = JarH * k;
            Texture2D src = NewArt.Texture("malt_jar_front_vat");
            Color32[] art = src != null && src.width == W && src.height == H ? src.GetPixels32() : null;   // rows from the bottom
            if (src != null) UnityEngine.Object.Destroy(src);
            bool On(int x, int y) => x >= 0 && y >= 0 && x < W && y < H
                && (art != null ? art[(H - 1 - y) * W + x].a > 24 : JarInterior(x / k, y / k) || JarLip(x / k, y / k));
            var c = new PixelCanvas(W, H);
            void Px(int x, int y, Color32 col) { if (On(x, y)) c.Set(x, y, col); }
            void Disc(int cx, int cy, float r, Color32 col)
            {
                for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Px(x, y, col);
            }
            // Brass and verdigris are what the hoops age to; the soot is what the fire leaves.
            var seam = new Color32(44, 28, 18, 105); var seamLit = new Color32(255, 232, 196, 38);
            var grain = new Color32(62, 40, 24, 60); var soot = new Color32(52, 40, 34, 70);
            var green = new Color32(88, 148, 120, 120); var rust = new Color32(120, 62, 30, 90);
            const int hoopA = 106, hoopB = 208, hoopH = 9;
            bool OnHoop(int y) => (y >= hoopA && y < hoopA + hoopH + 1) || (y >= hoopB && y < hoopB + hoopH + 1);

            // Staves: a seam every 24 px, each stave with its own grain.
            for (int y = 36; y < H - 8; y++)
            for (int x = 0; x < W; x++)
            {
                if (!On(x, y) || OnHoop(y)) continue;
                int stave = (x + 6) / 24, local = (x + 6) % 24;
                if (local < 2) c.Set(x, y, seam);
                else if (local == 2) c.Set(x, y, seamLit);
                else if (PixelCanvas.Hash(x / 2, y / 11, stave) > 0.92f) c.Set(x, y, grain);
                else if (PixelCanvas.Hash(x, y / 3, stave + 40) > 0.985f) c.Set(x, y, soot);
            }
            // Water stain low on the wood.
            for (int y = 226; y < H - 8; y++)
            for (int x = 0; x < W; x++)
                if (On(x, y) && !OnHoop(y) && c.Get(x, y).a == 0 && PixelCanvas.Hash(x / 3, y / 3, 7) < (y - 226) / 36f * 0.7f)
                    c.Set(x, y, new Color32(40, 58, 46, (byte)(30 + (y - 226) * 2)));

            // Hoops: edge light and shade, soot and rust wash, a lap plate, rivets, and verdigris running down.
            foreach (int y0 in new[] { hoopA, hoopB })
            {
                for (int x = 18; x <= 270; x++)
                {
                    Px(x, y0, new Color32(255, 214, 170, 120));
                    Px(x, y0 + hoopH - 1, new Color32(70, 32, 18, 140));
                    Px(x, y0 + hoopH, new Color32(36, 20, 14, 170));
                    for (int y = y0 + 1; y < y0 + hoopH - 1; y++)
                    {
                        float n = PixelCanvas.Hash(x / 4, y / 3, y0);
                        if (n > 0.82f) Px(x, y, rust);
                        else if (n < 0.14f) Px(x, y, soot);
                    }
                }
                for (int y = y0 - 2; y <= y0 + hoopH + 1; y++)   // the lap plate over the hoop's join
                for (int x = 214; x <= 246; x++)
                {
                    bool border = y == y0 - 2 || y == y0 + hoopH + 1 || x == 214 || x == 246;
                    Px(x, y, border ? new Color32(48, 28, 20, 255) : new Color32(138, 84, 54, 255));
                }
                for (int x = 30; x <= 258; x += 24)
                {
                    bool lap = x > 200;
                    int cx = lap ? (x < 230 ? 222 : 238) : x;
                    Disc(cx, y0 + 4, 3.6f, new Color32(40, 30, 28, 255));
                    Disc(cx, y0 + 4, 2.7f, new Color32(124, 120, 132, 255));
                    Px(cx - 1, y0 + 3, new Color32(232, 232, 240, 255));
                    if (PixelCanvas.Hash(cx, y0, 3) > 0.35f)
                        for (int d = 0, len = 6 + (int)(PixelCanvas.Hash(cx, y0, 9) * 14); d < len; d++)
                            Px(cx + (d % 5 == 4 ? 1 : 0), y0 + hoopH + 1 + d, new Color32(green.r, green.g, green.b, (byte)(green.a - d * 5)));
                    if (lap && x > 230) break;   // two rivets on the plate, not three
                }
            }

            // The rim: a studded top and a carved band of diamonds under it.
            for (int x = 0; x < W; x++)
            {
                Px(x, 12, new Color32(210, 200, 196, 90));
                Px(x, 35, new Color32(20, 12, 10, 160));
                for (int y = 9; y < 24; y++)
                    if (PixelCanvas.Hash(x / 5, y / 2, 21) > 0.9f) Px(x, y, soot);
            }
            for (int x = 40; x < W - 40; x += 28) { Disc(x, 17, 2.4f, new Color32(36, 30, 32, 255)); Disc(x, 17, 1.6f, new Color32(150, 146, 156, 255)); }
            for (int x = 30; x < W - 24; x += 14)
                for (int y = 25; y <= 33; y++)
                {
                    int d = Mathf.Abs(x - 30) % 28 == 0 ? 0 : 1;   // diamonds and the gaps between
                    int reach = 4 - Mathf.Abs(y - 29);
                    if (d == 0 && reach > 0)
                        for (int dx = -reach + 1; dx < reach; dx++)
                            Px(x + dx, y, dx + (y - 29) < 0 ? new Color32(168, 124, 88, 235) : new Color32(86, 58, 40, 235));
                }
            return c.Bake(key, PPU * k, new Vector2(0.5f, 0f));
        }

        /// <summary>Steeping water in the jar up to row <paramref name="level"/> (<see cref="JarH"/> is empty).</summary>
        public static Sprite JarWater(int level)
        {
            level = Mathf.Clamp(level, 0, JarH);
            string key = "malt_jar_water_" + level;
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var c = new PixelCanvas(JarW, JarH);
            c.Fill((x, y) => y >= level && JarHollow(x, y), (x, y) =>
                y == level ? X(0xcfeaf6, 170) : X(0x5a9ac8, (byte)(80 + Mathf.Min(60, (y - level) * 3))));
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        // ---------------------------------------------------------- grain

        /// <summary>A barleycorn (<paramref name="husk"/>: an empty husk), with a rootlet <paramref name="sprout"/> 0..3 long.</summary>
        public static Sprite Grain(bool husk, int sprout)
        {
            sprout = Mathf.Clamp(sprout, 0, 3);
            string key = $"malt_grain_{(husk ? "h" : "g")}{sprout}";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 11, h = 8;
            var ramp = husk ? Chaff : Barley;
            var c = new PixelCanvas(w, h);
            // The corn itself, in the middle.
            c.Fill((x, y) => PixelCanvas.InEllipse(x, y, 5.5f, 4f, husk ? 2.8f : 2.6f, husk ? 1.2f : 1.7f),
                (x, y) => S(ramp, 0.85f - (y - 2) * 0.18f - (x - 3) * 0.04f, x, y));
            // Rootlets: white hairs from the far end, longer as it germinates.
            if (!husk && sprout > 0)
            {
                var root = X(0xf4f0e2);
                for (int i = 0; i < sprout + 1; i++) c.Set(8 + Mathf.Min(i, 2), 4 + (i > 2 ? 1 : 0), root);
                if (sprout >= 2) { c.Set(8, 5, root); c.Set(9, 6, root); }
                if (sprout >= 3) { c.Set(2, 2, X(0xb8e07a)); c.Set(1, 1, X(0xb8e07a)); }   // the acrospire's green tip
            }
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }

        // ----------------------------------------------------------- the sack

        /// <summary>A burlap sack of barley on a hook, its mouth open and tipped to the right; pivot at the hook.</summary>
        public static Sprite Sack()
        {
            const string key = "malt_sack";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 26, h = 30;
            var c = new PixelCanvas(w, h);
            // Rope from the hook.
            c.Fill((x, y) => x == 12 && y < 5, (x, y) => S(Wood, 0.6f, x, y));
            // The body, fat at the bottom, tied at the top.
            c.Fill((x, y) => y >= 5 && PixelCanvas.InEllipse(x, y, 12f, 18f, 9.5f + (y - 5) * 0.12f, 12f),
                (x, y) =>
                {
                    float light = 0.75f - (x - 4) * 0.035f - (y - 8) * 0.012f;
                    bool weave = (x + y) % 4 == 0 || (x - y + 40) % 5 == 0;
                    return S(Burlap, light - (weave ? 0.12f : 0f), x, y);
                });
            // The open mouth at the lower right, showing the grain.
            c.Fill((x, y) => PixelCanvas.InEllipse(x, y, 20f, 23f, 4f, 3f), (x, y) =>
                PixelCanvas.InEllipse(x, y, 20f, 23f, 2.8f, 2f) ? S(Barley, 0.6f + (x - 18) * 0.06f, x, y) : S(Burlap, 0.95f, x, y));
            c.Fill((x, y) => y >= 5 && y <= 6 && x >= 9 && x <= 15, (x, y) => S(Wood, 0.45f, x, y));   // the tie
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(12.5f / w, 1f));
        }

        /// <summary>The oak batten and iron hook on the wall that the sack's rope hangs from; pivot at the hook.</summary>
        public static Sprite SackPeg()
        {
            const string key = "malt_sack_peg";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 20, h = 8;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => y >= 1 && y <= 4 && x >= 1 && x <= w - 2, (x, y) => S(Wood, y == 1 ? 0.85f : 0.55f, x, y));
            c.Fill((x, y) => y >= 2 && y <= 3 && (x == 3 || x == w - 4), (x, y) => S(Iron, 0.85f, x, y));   // the nails
            c.Fill((x, y) => x >= 9 && x <= 10 && y >= 2 && y <= 6, (x, y) => S(Iron, x == 9 ? 0.8f : 0.45f, x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.25f));
        }

        /// <summary>A picture kept as a file only, at the bench art's scale; null when this look has none.</summary>
        internal static Sprite Filed(string key, Vector2 pivot, float ppu = PPU * 8f)
        {
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            Texture2D tex = NewArt.Texture(key);
            return tex == null ? null : PixelCanvas.Keep(key, NewArt.Make(tex, ppu, pivot));
        }

        /// <summary>
        /// The drawn seeds' pixels to a unit: their bean is 26 of their 128 pixels long, drawn here as long as
        /// its body (<see cref="AlchemistsArsenal.Crafting.MaltShared.SeedSize"/>, 0.45 at art scale 1), so the
        /// picture covers what the hand grabs and the pile packs as it looks.
        /// </summary>
        public const float SeedPpu = 26f / 0.45f;

        /// <summary>The sack upside down in the hand, its mouth where the seeds fall from.</summary>
        public static Sprite SackPouring() => Filed("malt_sack_pour", new Vector2(12.5f / 26f, 1f)) ?? Sack();

        /// <summary>The most logs a pile is drawn with; a bigger stock looks the same and is counted on its tag.</summary>
        public const int PileMax = 10;

        /// <summary>The woodpile with <paramref name="n"/> logs on it, each lying in the hollow of two below; null for none.</summary>
        public static Sprite Pile(int n) => n <= 0 ? null : Filed("malt_logs_" + Mathf.Min(n, PileMax), new Vector2(0.5f, 0.02f)) ?? LogPile();

        /// <summary>One to four logs burning in a grate.</summary>
        public static Sprite BurningLogs(int n) => n <= 0 ? null : Filed("fire_logs_" + Mathf.Min(n, 4), new Vector2(0.5f, 0.05f)) ?? Log();

        /// <summary>A seed of one plant (each element is its own plant), bare (0) or sprouting (1 root, 2 longer root, 3 first leaves).</summary>
        public static Sprite Seed(AlchemistsArsenal.Combat.ElementType kind, int sprout) =>
            Filed($"seed_{kind}_{Mathf.Clamp(sprout, 0, 3)}", new Vector2(0.5f, 0.5f), SeedPpu) ?? Grain(false, sprout);

        /// <summary>A rooted seed with its shoot and two leaves, <paramref name="stage"/> 1 small to 3 big; pivot at the seed's top.</summary>
        public static Sprite Shoot(AlchemistsArsenal.Combat.ElementType kind, int stage) =>
            Filed($"sprout_{kind}_{Mathf.Clamp(stage, 1, 3)}", new Vector2(0.5f, 1f - 150f / 288f), SeedPpu * 2f);

        /// <summary>A leaf of one plant lying along +x, fresh or kiln-dried; <paramref name="upright"/> stands it stem down (the prep bench).</summary>
        public static Sprite Leaf(AlchemistsArsenal.Combat.ElementType kind, bool dried, bool upright = false) =>
            Filed($"leaf_{kind}_{(dried ? "d" : "f")}{(upright ? "_up" : "")}", new Vector2(0.5f, 0.5f));

        // The basket is two pictures with the leaves between them: its back and its front rim. Until the
        // finished pair is drawn, the old empty crate is the back and the rim is cut from its lower half.
        private const string BasketBackKey = "basket_back", BasketRimKey = "basket_front";
        /// <summary>How far up the back picture the front wall reaches (from its foot, 0..1): the floor starts at row 171 of 240.</summary>
        public const float BasketRimHeight = 0.29f;
        private static Sprite _rimCut;

        /// <summary>The basket seen from behind its contents: the whole empty basket, hung from its top.</summary>
        public static Sprite BasketBack() => Filed(BasketBackKey, new Vector2(12.5f / 26f, 1f)) ?? Sack();

        /// <summary>The basket's front wall, drawn over the leaves so they sit inside it.</summary>
        public static Sprite BasketRim()
        {
            if (BasketRimKey != null && Filed(BasketRimKey, new Vector2(12.5f / 26f, 1f)) is Sprite drawn) return drawn;
            Sprite back = BasketBack();
            if (_rimCut != null && _rimCut.texture == back.texture) return _rimCut;
            Rect r = back.textureRect;
            var low = new Rect(r.x, r.y, r.width, r.height * BasketRimHeight);
            return _rimCut = Sprite.Create(back.texture, low, new Vector2(back.pivot.x / r.width, back.pivot.y / low.height), back.pixelsPerUnit);
        }

        // ----------------------------------------------------------- the kiln

        public const int KilnW = 44, KilnH = 40;
        public const int KilnTrayY = 10;
        public const int ArchX0 = 14, ArchX1 = 29, ArchTop = 26, ArchBottom = 37;

        private static bool KilnBody(int x, int y) => x >= 4 && x <= 39 && y >= 12 && y <= KilnH - 1;
        private static bool Arch(int x, int y) =>
            x >= ArchX0 && x <= ArchX1 && y <= ArchBottom
            && (y >= ArchTop + 3 || PixelCanvas.InEllipse(x, y, (ArchX0 + ArchX1 + 1) * 0.5f, ArchTop + 3, (ArchX1 - ArchX0 + 1) * 0.5f, 3.5f));

        /// <summary>
        /// The kiln: a brick firebox under a perforated iron drying tray, with a chimney
        /// at the back. The draught kiln is rebuilt so it reads as a different machine: a
        /// taller copper-clad flue under a wide draught cowl, copper corner posts and a
        /// riveted band round the brickwork, and a heat dial on its face. The tray and
        /// the firebox arch stay where they were: the bench's physics depends on them.
        /// </summary>
        public static Sprite Kiln(bool upgraded = false)
        {
            string key = upgraded ? "malt_kiln_draught" : "malt_kiln";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            var c = new PixelCanvas(KilnW, KilnH);
            int chimTop = upgraded ? 0 : 3;
            c.Fill((x, y) => x >= 33 && x <= 38 && y >= chimTop && y < 12, (x, y) =>
                upgraded ? S(Copper, (y % 4 == 3 ? 0.3f : 0.8f) - (x - 33) * 0.08f, x, y)
                    : S(Brick, 0.55f - (x - 33) * 0.06f + (y % 3 == 0 ? -0.15f : 0f), x, y));
            if (upgraded)   // the draught cowl: a wide copper hat on the flue
                c.Fill((x, y) => y <= 1 && x >= 30 && x <= 41, (x, y) => S(Copper, y == 0 ? 0.95f : 0.45f, x, y));
            // Brickwork: courses of 6 x 3, offset every other course.
            c.Fill(KilnBody, (x, y) =>
            {
                int course = (y - 12) / 3;
                bool mortar = (y - 12) % 3 == 0 || (x + (course % 2) * 3) % 6 == 0;
                float light = 0.7f - (x - 4) * 0.012f - (y - 12) * 0.006f;
                return mortar ? S(Brick, 0.1f, x, y) : S(Brick, light + PixelCanvas.Hash(x / 6, course, 5) * 0.15f, x, y);
            });
            // The firebox arch (dark; the bench draws the fire into it).
            c.Fill(Arch, (x, y) => X(0x140c0a));
            // The tray: an iron plate with holes, and lips at either end.
            c.Fill((x, y) => y >= KilnTrayY && y <= KilnTrayY + 1 && x >= 2 && x <= 41, (x, y) =>
                y == KilnTrayY && x % 3 == 0 ? X(0x140c0a) : S(Iron, y == KilnTrayY ? 0.75f : 0.4f, x, y));
            c.Fill((x, y) => y >= KilnTrayY - 3 && y < KilnTrayY && (x == 2 || x == 41), (x, y) => S(Iron, 0.6f, x, y));
            if (upgraded)
            {
                // Copper corner posts, and a riveted band round the brickwork.
                c.Fill((x, y) => y >= 12 && (x == 4 || x == 5 || x == 38 || x == 39), (x, y) =>
                    S(Copper, x == 5 || x == 39 ? 0.45f : 0.85f, x, y));
                c.Fill((x, y) => x >= 4 && x <= 39 && (y == 22 || y == 23), (x, y) =>
                    y == 22 && x % 4 == 1 ? X(0xf0c080) : S(Copper, y == 22 ? 0.8f : 0.4f, x, y));
                // The heat dial: a copper rim, a cream face, a red needle in the band.
                c.Fill((x, y) => PixelCanvas.InEllipse(x, y, 11.5f, 17.5f, 3.6f, 3.6f), (x, y) =>
                    PixelCanvas.InEllipse(x, y, 11.5f, 17.5f, 2.4f, 2.4f)
                        ? ((x == 12 && y >= 15 && y <= 17) || (x == 11 && y == 17) ? X(0xd64550) : X(0xe8e0d0))
                        : S(Copper, 0.75f, x, y));
            }
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }

        /// <summary>The steeping jar's wooden lid, with a knob; pivot at its underside centre.</summary>
        public static Sprite JarLid()
        {
            const string key = "malt_jar_lid";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 32, h = 7;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => y >= 3 && y <= 5 && x >= 1 && x <= w - 2, (x, y) =>
                S(Wood, y == 3 ? 0.85f : 0.45f - (x - 1) * 0.004f, x, y));
            c.Fill((x, y) => y >= 1 && y <= 2 && x >= w / 2 - 3 && x <= w / 2 + 2, (x, y) => S(Wood, y == 1 ? 0.9f : 0.6f, x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 1f / h));
        }

        /// <summary>A split log: bark along its length, rings at the cut end.</summary>
        public static Sprite Log()
        {
            const string key = "malt_log";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 12, h = 6;
            var c = new PixelCanvas(w, h);
            c.Fill((x, y) => y >= 1 && y <= 4 && x >= 1 && x <= 10, (x, y) =>
                x >= 9 ? (PixelCanvas.InEllipse(x, y, 9.5f, 2.5f, 1.4f, 1.4f) ? X(0xc89a64) : X(0x8a5f36))
                    : S(Wood, 0.55f - (y - 1) * 0.1f + (x % 3 == 0 ? -0.1f : 0f), x, y));
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0.5f));
        }

        /// <summary>A little pyramid of logs for the kiln; pivot at its base.</summary>
        public static Sprite LogPile()
        {
            const string key = "malt_logpile";
            if (PixelCanvas.TryGet(key, out Sprite s)) return s;
            const int w = 26, h = 14;
            var c = new PixelCanvas(w, h);
            void LogAt(int lx, int ly) =>
                c.Fill((x, y) => y >= ly && y <= ly + 3 && x >= lx && x <= lx + 10, (x, y) =>
                    x >= lx + 9 ? (PixelCanvas.InEllipse(x, y, lx + 9.5f, ly + 1.5f, 1.4f, 1.4f) ? X(0xc89a64) : X(0x8a5f36))
                        : S(Wood, 0.55f - (y - ly) * 0.1f, x, y));
            LogAt(1, 9); LogAt(13, 9); LogAt(7, 5);
            c.Outline(K);
            return c.Bake(key, PPU, new Vector2(0.5f, 0f));
        }
    }
}
