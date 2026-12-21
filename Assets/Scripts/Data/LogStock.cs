using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.Data
{
    /// <summary>
    /// The firewood. Both fires burn it: the kiln a log at a time as it is fed, the
    /// hearth one for every pot put on. The woodcutter leaves enough at the door each
    /// morning for the day's flasks, what is left over keeps, and more is bought by the
    /// bundle at the kiln. With no log and no gold for any, Nell splits an old crate: slow,
    /// but never stuck.
    /// The count itself lives in <see cref="RunState.logs"/>.
    /// </summary>
    public static class LogStock
    {
        /// <summary>The most that fits by the door, and what a new shop starts with.</summary>
        public const int Max = 24, Start = 4;
        /// <summary>What one flask takes: logs to dry its leaves, and one under the pot.</summary>
        public const int PerDrying = 6, PerBrew = 1;
        /// <summary>What the woodcutter sells at the kiln: a bundle, for this much gold.</summary>
        public const int Bundle = 6, BundleCost = 12;
        /// <summary>How long it takes to split an old crate when there is no log left, and what comes out of it.
        /// Two: the kiln never reaches its drying heat on one log at a time.</summary>
        public const float SplitSeconds = 5f;
        public const int PerCrate = 2;

        /// <summary>What the woodcutter leaves for a day with this many flasks to brew.</summary>
        public static int Delivery(int flasks, bool drying) =>
            System.Math.Max(1, flasks) * (PerBrew + (drying ? PerDrying : 0)) + 1;

        /// <summary>
        /// This morning's delivery, once a day. A day left half way starts again with its orders
        /// undone, so the logs burned on them come back too.
        /// </summary>
        public static void Morning(RunState s, int flasks, bool drying)
        {
            if (s == null) return;
            if (s.logsDay == s.day) { s.logs = System.Math.Max(s.logs, s.logsAtDawn); return; }
            s.logsDay = s.day;
            s.logs = s.logsAtDawn = System.Math.Min(Max, s.logs + Delivery(flasks, drying));
        }

        /// <summary>Takes one log; false when there is none. No run at all (the bench sims) never runs out.</summary>
        public static bool Take(RunState s)
        {
            if (s == null) return true;
            if (s.logs <= 0) return false;
            s.logs--;
            return true;
        }

        /// <summary>An old crate split for firewood.</summary>
        public static void Split(RunState s) => s.logs += PerCrate;

        /// <summary>How many whole bundles still fit by the door.</summary>
        public static int Room(RunState s) => s == null ? 0 : System.Math.Max(0, (Max - s.logs) / Bundle);

        public static bool CanBuy(RunState s, int bundles = 1) =>
            s != null && bundles > 0 && bundles <= Room(s) && s.gold >= bundles * BundleCost;

        /// <summary>Pays for <paramref name="bundles"/> and stacks them; a morning started again keeps them.</summary>
        public static bool Buy(RunState s, int bundles = 1)
        {
            if (!CanBuy(s, bundles)) return false;
            s.AddGold(-bundles * BundleCost);
            s.logs += bundles * Bundle;
            s.logsAtDawn = System.Math.Min(Max, s.logsAtDawn + bundles * Bundle);
            return true;
        }
    }
}
