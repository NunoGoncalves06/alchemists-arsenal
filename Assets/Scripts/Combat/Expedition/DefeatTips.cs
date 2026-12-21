using System.Collections.Generic;
using AlchemistsArsenal.Data;

namespace AlchemistsArsenal.Combat
{
    /// <summary>
    /// What to do after a lost road, read off the road's needs (<see cref="BiomeLibrary"/>)
    /// against the run: fighters, road upgrades and levels first, each with its price, then
    /// the gold still to earn and where, then the flask's grade and element, then who ran out
    /// of flasks. Every missing need is named at once, so a player who follows the tips comes
    /// back with all of it the next time, never one thing per defeat. Pure, so the HUD, the
    /// evening report and the tests all see the same tips.
    /// </summary>
    public static class DefeatTips
    {
        public enum Tip { Hire, RoadUpgrades, Element, Flasks, Ammo, Levels, Replay, LevelUp, Send, Earn }

        /// <summary>Tips beyond the road's needs stop here; the needs and the gold to earn are never cut.</summary>
        public const int Max = 3;

        public readonly struct Facts
        {
            public readonly PotionGrade Grade, GradeNeeded;
            public readonly int Fighters, FightersNeeded, RoadTier, RoadTierNeeded;
            public readonly ElementType Flask, Counter;
            public readonly int Withdrew;
            public readonly bool SpareVials, Bandolier;
            public readonly int LowestLevel, LevelNeeded;
            /// <summary>The road lost (-1: unknown), the heroes owned, the gold in hand.</summary>
            public readonly int Road, Roster, Gold;
            /// <summary>The price of each missing need: the hires, the road upgrades (named in <see cref="KitMissing"/>), the level-ups.</summary>
            public readonly int HireGold, KitGold, LevelUps, LevelGold;
            public readonly string KitMissing;
            /// <summary>The hardest cleared road the fighters fit tomorrow can hold, to earn the rest (-1: none).</summary>
            public readonly int ReplayRoad;

            public int GoldNeeded => HireGold + KitGold + LevelGold;

            public Facts(PotionGrade grade, int fighters, int fightersNeeded, int roadTier, int roadTierNeeded,
                ElementType flask, ElementType counter, int withdrew, bool spareVials, bool bandolier, int lowestLevel, int levelNeeded = 1,
                PotionGrade gradeNeeded = PotionGrade.Great, int road = -1, int roster = 0, int gold = 0, int hireGold = 0,
                string kitMissing = "", int kitGold = 0, int levelUps = 0, int levelGold = 0, int replayRoad = -1)
            {
                LevelNeeded = levelNeeded;
                Grade = grade; Fighters = fighters; FightersNeeded = fightersNeeded;
                RoadTier = roadTier; RoadTierNeeded = roadTierNeeded;
                Flask = flask; Counter = counter; Withdrew = withdrew;
                SpareVials = spareVials; Bandolier = bandolier; LowestLevel = lowestLevel;
                GradeNeeded = gradeNeeded; Road = road; Roster = System.Math.Max(roster, fighters); Gold = gold;
                HireGold = hireGold; KitMissing = kitMissing ?? ""; KitGold = kitGold; LevelUps = levelUps; LevelGold = levelGold;
                ReplayRoad = replayRoad;
            }

            /// <summary>The facts of the road just lost: <paramref name="biomeIndex"/> is the road played.</summary>
            public static Facts From(ExpeditionReport r, Core.RunState s, int biomeIndex)
            {
                int i = UnityEngine.Mathf.Clamp(biomeIndex, 0, BiomeLibrary.Count - 1);
                ElementType threat = ContractBoard.Dominant(ContractBoard.ThreatCounts(BiomeLibrary.Get(i)));
                // Every fighter's brew counts: the element tip names one that was wrong, the grade is the weakest carried.
                ElementType counter = ContractBoard.Counter(threat), flask = counter;
                PotionGrade grade = r.bombs.Count > 0 ? PotionGrade.Perfect : r.craftedGrade;
                foreach (var b in r.bombs)
                {
                    if (b.element != counter) flask = b.element;
                    if (b.grade > grade) grade = b.grade;
                }
                return Of(s, i, grade, flask, counter, r.partyTotal, r.partyWithdrew, r.downedHeroIds.Count);
            }

            /// <summary>
            /// The facts of a lost road from the run itself: what the road asks against the roster,
            /// the upgrades and the gold. <paramref name="sent"/> fighters went out and
            /// <paramref name="downed"/> of them fell (they sit tomorrow out).
            /// </summary>
            public static Facts Of(Core.RunState s, int road, PotionGrade grade, ElementType flask, ElementType counter,
                int sent, int withdrew, int downed)
            {
                int i = UnityEngine.Mathf.Clamp(road, 0, BiomeLibrary.Count - 1);
                int needed = BiomeLibrary.FightersNeeded[i], levelNeeded = BiomeLibrary.LevelNeeded[i];

                // The party that would go: the best-levelled heroes owned, then new hires at level 1.
                var levels = new List<int>();
                if (s?.roster != null)
                    foreach (HeroRecord h in s.roster) if (h != null) levels.Add(h.level);
                levels.Sort((a, b) => b.CompareTo(a));
                int roster = levels.Count, lowest = HeroCatalog.MaxLevel, hireGold = 0;
                for (int k = 0; k < needed && k < roster; k++) lowest = System.Math.Min(lowest, levels[k]);
                for (int n = roster; n < needed && n < HeroCatalog.MaxRoster; n++) { hireGold += HeroCatalog.HireCost(n); levels.Add(1); }
                int levelUps = 0, levelGold = 0;
                for (int k = 0; k < needed && k < levels.Count; k++)
                    for (int lv = levels[k]; lv < levelNeeded; lv++) { levelUps++; levelGold += HeroCatalog.LevelUpCost(lv); }

                // The road upgrades the road's tier asks for and the run lacks, in shop order.
                var missing = new List<string>();
                int kitGold = 0;
                foreach (var up in UpgradeCatalog.All)
                {
                    if (up.IsBench || (s != null && s.HasUpgrade(up.Id))) continue;
                    if ((up.Requires.Length > 0 ? 2 : 1) > BiomeLibrary.RoadTierNeeded[i]) continue;
                    missing.Add(up.DisplayName);
                    kitGold += up.Cost;
                }
                int roadTier = UpgradeCatalog.RoadTier(s);

                // Where to earn the rest: the hardest cleared road that tomorrow's fit fighters hold with this flask.
                int fit = System.Math.Max(1, roster - downed), replay = -1;
                for (int b = i - 1; b >= 0 && replay < 0; b--)
                    if (s?.bestGrades != null && b < s.bestGrades.Length && s.bestGrades[b] > 0
                        && BiomeLibrary.FightersNeeded[b] <= fit && BiomeLibrary.RoadTierNeeded[b] <= roadTier
                        && BiomeLibrary.LevelNeeded[b] <= lowest && grade <= BiomeLibrary.GradeNeeded[b])
                        replay = b;

                return new Facts(grade, sent, needed, roadTier, BiomeLibrary.RoadTierNeeded[i], flask, counter, withdrew,
                    s != null && s.HasUpgrade(UpgradeCatalog.SpareVials), s != null && s.HasUpgrade(UpgradeCatalog.Bandolier),
                    lowest, levelNeeded, BiomeLibrary.GradeNeeded[i], i, roster, s != null ? s.gold : 0, hireGold,
                    Join(missing), kitGold, levelUps, levelGold, replay);
            }
        }

        /// <summary>The tips, most decisive first: what the road needs and the party lacked, then what would help anyway.</summary>
        public static List<Tip> For(in Facts f)
        {
            var tips = new List<Tip>();
            // The road's needs, in the order to fix them: all of them at once, never cut.
            if (f.Fighters < f.FightersNeeded) tips.Add(f.Roster >= f.FightersNeeded ? Tip.Send : Tip.Hire);
            if (f.RoadTier < f.RoadTierNeeded) tips.Add(Tip.RoadUpgrades);
            if (f.LowestLevel < f.LevelNeeded || f.LevelUps > 0) tips.Add(Tip.LevelUp);
            if (tips.Count > 0 && f.Gold < f.GoldNeeded) tips.Add(Tip.Earn);
            int keep = System.Math.Max(Max, tips.Count);

            if (f.Grade > f.GradeNeeded) tips.Add(Tip.Flasks);
            if (f.Flask != f.Counter) tips.Add(Tip.Element);
            if (f.Grade > PotionGrade.Great && !tips.Contains(Tip.Flasks)) tips.Add(Tip.Flasks);
            if (f.Withdrew > 0) tips.Add(Tip.Ammo);
            // A second tip that is still true of this run, so one reason never stands alone.
            if (tips.Count < 2 && f.Grade > PotionGrade.Perfect && !tips.Contains(Tip.Flasks)) tips.Add(Tip.Flasks);
            if (tips.Count < 2 && f.LowestLevel < HeroCatalog.MaxLevel && !tips.Contains(Tip.LevelUp)) tips.Add(Tip.Levels);
            if (tips.Count < 2) tips.Add(Tip.Replay);
            if (tips.Count > keep) tips.RemoveRange(keep, tips.Count - keep);
            return tips;
        }

        public static string Text(Tip tip, in Facts f) => tip switch
        {
            Tip.Hire => $"{Gate(f)} cannot be held by fewer than {f.FightersNeeded} fighters; you sent {f.Fighters}. "
                      + $"Hire {f.FightersNeeded - f.Roster} more at the Evening's Party tab{Price(f.HireGold)}.",
            Tip.Send => $"{Gate(f)} cannot be held by fewer than {f.FightersNeeded} fighters; you sent {f.Fighters} of your {f.Roster}. "
                      + "Send them all out from the Evening's Party tab.",
            Tip.RoadUpgrades => f.KitMissing.Length > 0
                ? $"Buy the road upgrades it needs: {f.KitMissing}{Price(f.KitGold)}."
                : "Buy the road upgrades in the shop: tougher flasks, boots and leathers.",
            Tip.LevelUp => f.LevelUps > 0
                ? $"Every fighter going needs level {f.LevelNeeded}{(f.HireGold > 0 ? ", the new hire too" : "")}: "
                  + $"{f.LevelUps} level-up{(f.LevelUps > 1 ? "s" : "")} at the Party tab{Price(f.LevelGold)}."
                : $"This road needs every fighter at level {f.LevelNeeded}. Level up at the Evening's Party tab.",
            Tip.Earn => $"All that costs {f.GoldNeeded} g and you have {f.Gold} g: replay "
                      + (f.ReplayRoad >= 0 ? BiomeLibrary.Name(f.ReplayRoad) : "a cleared road")
                      + $" to earn the other {f.GoldNeeded - f.Gold} g, then come back.",
            Tip.Element => $"Brew {f.Counter} for this road: {f.Flask} flasks do little here.",
            Tip.Flasks => f.Grade > f.GradeNeeded
                ? $"This road needs {f.GradeNeeded} flasks or better; yours were {f.Grade}. Brew cleaner ones."
                : "Brew cleaner flasks: a better grade hits harder and fills more vials.",
            Tip.Ammo => !f.SpareVials ? "A fighter ran out of flasks. Spare Vials carry more."
                      : !f.Bandolier ? "A fighter ran out of flasks. The Bandolier carries more."
                      : "A fighter ran out of flasks. Level your heroes: each level carries more.",
            Tip.Levels => "Level your heroes: each level carries more flasks.",
            _ => "Replay a cleared road for gold and levels, then come back.",
        };

        /// <summary>Who holds the road shut: the last road's guardian by name, else the road.</summary>
        private static string Gate(in Facts f)
        {
            if (f.Road < 0) return "This road";
            BiomeData d = BiomeLibrary.Get(f.Road);
            return f.Road == BiomeLibrary.Count - 1 && d.HasBoss ? d.Boss.DisplayName : BiomeLibrary.Name(f.Road);
        }

        private static string Price(int gold) => gold > 0 ? $" ({gold} g)" : "";

        private static string Join(List<string> names) =>
            names.Count <= 1 ? string.Join("", names) : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
    }
}
