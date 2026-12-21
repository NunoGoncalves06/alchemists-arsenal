namespace AlchemistsArsenal.Art
{
    /// <summary>
    /// One scale for the whole shop: what things measure in life, and the world units that
    /// takes. The fighter sets it (1.75 m drawn 4.7 units tall). Props are sized from here;
    /// a bench whose things are small zooms its camera in instead (ShopWorld framing).
    /// Only what is picked up by hand (seeds, leaves) is drawn bigger than life, by
    /// <see cref="HandMagnify"/>, the same on every bench.
    /// </summary>
    public static class RealSize
    {
        public const float WuPerMetre = 2.7f;
        /// <summary>How much bigger than life the things held in the hand are drawn.</summary>
        public const float HandMagnify = 3f;

        // In metres (height for the fighter, flask, kiln, press and rack; width for the rest).
        public const float Fighter = 1.75f;
        public const float Flask = 0.28f;      // with its neck
        public const float Leaf = 0.12f;
        public const float Seed = 0.011f;
        public const float Bowl = 0.105f;     // a small prep dish: five sit on the counter beside the mortar
        public const float Mortar = 0.28f;
        public const float Pot = 0.98f;        // across the handles
        public const float Press = 1.66f;      // the frame with its T-bar
        public const float Kiln = 1.15f;
        public const float Rack = 1.7f;
        public const float Basket = 0.45f;

        /// <summary>World units for <paramref name="metres"/>.</summary>
        public static float Wu(float metres) => metres * WuPerMetre;

        /// <summary>The scale that draws art <paramref name="artWu"/> units across (at scale 1) as <paramref name="metres"/>.</summary>
        public static float ScaleFor(float artWu, float metres) => Wu(metres) / artWu;
    }
}
