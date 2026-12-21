namespace AlchemistsArsenal.Data
{
    /// <summary>Whose flask it is decides its shape and its cork. Every flask is read through the same slit.</summary>
    public static class FlaskStyles
    {
        public static readonly string[] Fighters = { "rookie", "herbalist", "merchant", "envoy" };

        /// <summary>The fighter whose flask art is used for <paramref name="fighterId"/>: anyone unknown carries the Rookie's.</summary>
        public static string Owner(string fighterId)
        {
            string id = (fighterId ?? "").ToLowerInvariant();
            return System.Array.IndexOf(Fighters, id) >= 0 ? id : "rookie";
        }
    }
}
