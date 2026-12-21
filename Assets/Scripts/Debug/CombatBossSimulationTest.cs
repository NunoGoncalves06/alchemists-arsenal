using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Data;
using AlchemistsArsenal.Vfx;

namespace AlchemistsArsenal.DebugTools
{
    /// <summary>
    /// The rules behind the boss's attack motions and the tips on a lost road. Pure
    /// functions only; the live fight is checked and photographed by the playtest.
    /// </summary>
    public class CombatBossSimulationTest : MonoBehaviour, ISimulationSuite
    {
        public bool Done { get; private set; }

        private int _pass, _fail;

        private void Start()
        {
            Debug.Log("<color=cyan><b>=== COMBAT AND BOSS SIMULATION ===</b></color>");
            TestMotions();
            TestGuardianAttackArt();
            TestDefeatTips();
            TestRoadTips();
            TestDefeatMusic();
            Done = true;
            Debug.Log($"<color=cyan><b>=== DONE — {_pass} pass, {_fail} fail ===</b></color>");
        }

        private void Check(bool ok, string what)
        {
            if (ok) { _pass++; Debug.Log($"<color=green>✔</color> {what}"); }
            else { _fail++; Debug.LogError($"❌ {what}"); }
        }

        private void TestMotions()
        {
            Check(BossVisual.MotionOf(BossAttackShape.Strike, 3.8f) == BossVisual.Motion.Strike, "motion: a strike lunges");
            Check(BossVisual.MotionOf(BossAttackShape.Volley, 1.1f) == BossVisual.Motion.Volley, "motion: a volley is thrown");
            Check(BossVisual.MotionOf(BossAttackShape.Shockwave, 4.4f) == BossVisual.Motion.Slam, "motion: Root Slam slams the ground");
            Check(BossVisual.MotionOf(BossAttackShape.Shockwave, 5.0f) == BossVisual.Motion.Slam, "motion: Sundering Ring slams the ground");
            Check(BossVisual.MotionOf(BossAttackShape.Shockwave, 3.0f) == BossVisual.Motion.Spin, "motion: Briar Pulse is a spin");
            Check(BossVisual.MotionOf(BossAttackShape.Shockwave, 3.4f) == BossVisual.Motion.Spin, "motion: Ward Pulse is a spin");
        }

        private void TestGuardianAttackArt()
        {
            var defs = new[] { DefaultExpeditionData.Woodwose(0), DefaultExpeditionData.Woodwose(1), DefaultExpeditionData.Woodwose(2), DefaultExpeditionData.Matriarch() };
            for (int i = 0; i < defs.Length; i++)
                Check(BossVisual.GuardianOf(defs[i]) == Art.BossArt.Guardians[i], $"attack art: {defs[i].DisplayName} uses the {Art.BossArt.Guardians[i]} set");
            foreach (var d in defs) Destroy(d);

            foreach (string g in Art.BossArt.Guardians)
            {
                var keys = new (string what, Sprite s)[]
                {
                    ("strike", Art.BossArt.StrikeArt(g)), ("burst", Art.BossArt.ImpactArt(g)), ("missile", Art.BossArt.Missile(g)),
                    ("warning", Art.BossArt.Mark(Art.BossArt.WarnMark(g))), ("shockwave", Art.BossArt.Mark(Art.BossArt.ShockMark(g))),
                };
                foreach (var (what, sp) in keys) Check(sp != null, $"attack art: {g} has its own {what}");
                Check(Art.BossArt.Mark(Art.BossArt.ShockMark(g) + "_glow") != null, $"attack art: {g}'s split ground glows");
            }
            Check(Art.BossArt.Mark(Art.BossArt.WarnMark("hex") + "_glow") != null, "attack art: the Matriarch's rune circle glows");
            Check(Art.BossArt.OrbTrail() != null, "attack art: the hex orb has its trail");
            Check(new System.Collections.Generic.HashSet<string>(System.Array.ConvertAll(Art.BossArt.Guardians, Art.BossArt.WarnMark)).Count == 4,
                "attack art: every guardian warns with its own mark");
        }

        private void TestDefeatMusic()
        {
            Check(Audio.AudioManager.AfternoonTrack(3, ExpeditionPhase.Lost, false, true, resultShown: false) != "defeat",
                "music: while the party is still walking off, the road music carries on (no defeat cue yet)");
            Check(Audio.AudioManager.AfternoonTrack(3, ExpeditionPhase.Lost, defeatHeard: false, hasDefeat: true) == "defeat",
                "music: a lost road turns to the defeat track at once");
            Check(Audio.AudioManager.AfternoonTrack(0, ExpeditionPhase.BossFight, false, true) == "boss_guardian",
                "music: the first guardian keeps its own track");
            Check(Audio.AudioManager.AfternoonTrack(4, ExpeditionPhase.BossFight, false, true) == "boss_final",
                "music: the last guardian keeps its own track");
            Check(Audio.AudioManager.AfternoonTrack(1, ExpeditionPhase.Waves, false, true) != "defeat",
                "music: no defeat track while the road is still being fought");
            Check(Audio.AudioManager.AfternoonTrack(1, ExpeditionPhase.Won, false, true) != "defeat",
                "music: no defeat track on a win");
            Check(Audio.AudioManager.AfternoonTrack(1, ExpeditionPhase.Lost, defeatHeard: true, hasDefeat: true) != "defeat",
                "music: the defeat cue plays once, not again");
            Check(Audio.AudioManager.AfternoonTrack(1, ExpeditionPhase.Lost, false, hasDefeat: false) != "defeat",
                "music: with no defeat file the road music carries on");
        }

        private static DefeatTips.Facts Facts(PotionGrade grade = PotionGrade.Great, int fighters = 3, int needed = 3,
            int tier = 2, int tierNeeded = 2, ElementType flask = ElementType.Fire, ElementType counter = ElementType.Fire,
            int withdrew = 0, bool vials = true, bool bandolier = true, int lowestLevel = HeroCatalog.MaxLevel, int levelNeeded = 1)
            => new DefeatTips.Facts(grade, fighters, needed, tier, tierNeeded, flask, counter, withdrew, vials, bandolier, lowestLevel, levelNeeded);

        /// <summary>A run that cleared every road before <paramref name="road"/>: its heroes' levels, its road tier, its gold.</summary>
        private static Core.RunState Run(int road, int[] levels, int tier, int gold)
        {
            var s = new Core.RunState { day = 6, gold = gold, bestGrades = new int[BiomeLibrary.Count] };
            for (int b = 0; b < road; b++) s.bestGrades[b] = 1;
            s.roster = new List<HeroRecord>();
            for (int n = 0; n < levels.Length; n++) { var h = HeroCatalog.NewHire("F" + n, n); h.level = levels[n]; h.deployed = true; s.roster.Add(h); }
            foreach (var up in UpgradeCatalog.All)
                if (!up.IsBench && (up.Requires.Length > 0 ? 2 : 1) <= tier) s.ownedUpgrades.Add(up.Id);
            return s;
        }

        /// <summary>
        /// The tip a player reads after losing a road names what is missing against the road's
        /// needs (BiomeLibrary), first the most decisive, each with its price, and the gold still to earn.
        /// </summary>
        private void TestRoadTips()
        {
            const int peak = BiomeLibrary.Count - 1, caverns = 2;
            ElementType Ctr(int road) => ContractBoard.Counter(ContractBoard.Dominant(ContractBoard.ThreatCounts(BiomeLibrary.Get(road))));
            (List<DefeatTips.Tip> tips, string text) Read(Core.RunState s, int road, int sent, PotionGrade grade = PotionGrade.Great,
                ElementType? flask = null, int downed = 0)
            {
                var f = DefeatTips.Facts.Of(s, road, grade, flask ?? Ctr(road), Ctr(road), sent, 0, downed);
                var tips = DefeatTips.For(f);
                var lines = new List<string>();
                foreach (DefeatTips.Tip t in tips) lines.Add(DefeatTips.Text(t, f));
                Debug.Log($"tips ({BiomeLibrary.Name(road)}): {string.Join(" | ", lines)}");
                return (tips, string.Join(" | ", lines));
            }
            int hire3 = HeroCatalog.HireCost(2), tier2 = UpgradeCatalog.RoadTierCost(2) - UpgradeCatalog.RoadTierCost(1), lv2 = HeroCatalog.LevelUpCost(1);

            // The Peak straight after the Swamp: two level-1 fighters, the first tier, little gold.
            var (rush, rushText) = Read(Run(peak, new[] { 1, 1 }, 1, 100), peak, 2, downed: 2);
            Check(rush.Count == 4 && rush[0] == DefeatTips.Tip.Hire && rush[1] == DefeatTips.Tip.RoadUpgrades
                  && rush[2] == DefeatTips.Tip.LevelUp && rush[3] == DefeatTips.Tip.Earn,
                $"tips (Peak): two fighters, first tier, level 1 -> hire, road upgrades, levels, then the gold to earn, all at once ({string.Join(",", rush)})");
            int total = hire3 + tier2 + 3 * lv2;
            Check(rushText.Contains("Matriarch") && rushText.Contains("fewer than 3 fighters") && rushText.Contains($"({hire3} g)")
                  && rushText.Contains("Tempered Glass, Bandolier and Hardened Leathers") && rushText.Contains($"({tier2} g)")
                  && rushText.Contains($"3 level-ups") && rushText.Contains($"({3 * lv2} g)")
                  && rushText.Contains($"{total} g and you have 100 g") && rushText.Contains($"other {total - 100} g"),
                $"tips (Peak): the Matriarch's 3-fighter gate is named, with every price and the sum ({total} g): {rushText}");
            Check(rushText.Contains("replay " + BiomeLibrary.Name(1)),
                $"tips (Peak): after a rout only one fighter is fit tomorrow, so the road to replay is one a lone fighter holds: {rushText}");
            var (_, freshText) = Read(Run(peak, new[] { 1, 1 }, 1, 100), peak, 2, downed: 0);
            Check(freshText.Contains("replay " + BiomeLibrary.Name(peak - 1)), $"tips (Peak): with everyone fit, the Swamp is the road to replay: {freshText}");
            var (rich, _) = Read(Run(peak, new[] { 1, 1 }, 1, 5000), peak, 2);
            Check(!rich.Contains(DefeatTips.Tip.Earn), $"tips (Peak): no gold tip when the fix is affordable ({string.Join(",", rich)})");

            // Three owned but two sent: send them, do not hire.
            var (sent2, sentText) = Read(Run(peak, new[] { 2, 2, 2 }, 2, 0), peak, 2);
            Check(sent2[0] == DefeatTips.Tip.Send && !sent2.Contains(DefeatTips.Tip.Hire) && sentText.Contains("2 of your 3"),
                $"tips (Peak): three on the roster, two sent -> send them all ({string.Join(",", sent2)})");

            // Two fighters at level 2: the new hire still needs a level, said now, not after another defeat.
            var (twoL2, twoText) = Read(Run(peak, new[] { 2, 2 }, 2, 0), peak, 2);
            Check(twoL2[0] == DefeatTips.Tip.Hire && twoL2.Contains(DefeatTips.Tip.LevelUp) && twoText.Contains("the new hire too"),
                $"tips (Peak): hiring the third fighter also names their level-up ({string.Join(",", twoL2)})");

            var (kit, kitText) = Read(Run(peak, new[] { 2, 2, 2 }, 1, 0), peak, 3);
            Check(kit[0] == DefeatTips.Tip.RoadUpgrades && kitText.Contains($"({tier2} g)"), $"tips (Peak): three at level 2, first tier -> the second tier first ({string.Join(",", kit)})");

            var (lv, _) = Read(Run(peak, new[] { 1, 1, 2 }, 2, 0), peak, 3);
            Check(lv[0] == DefeatTips.Tip.LevelUp, $"tips (Peak): every upgrade, two at level 1 -> level up first ({string.Join(",", lv)})");

            var (poor, poorText) = Read(Run(peak, new[] { 2, 2, 2 }, 2, 0), peak, 3, PotionGrade.Poor);
            Check(poor[0] == DefeatTips.Tip.Flasks && poorText.Contains("Okay flasks or better"), $"tips (Peak): every need met, Poor flasks -> the grade it needs ({string.Join(",", poor)})");

            ElementType wrong = Ctr(peak) == ElementType.Water ? ElementType.Fire : ElementType.Water;
            var (elem, _) = Read(Run(peak, new[] { 2, 2, 2 }, 2, 0), peak, 3, PotionGrade.Okay, wrong);
            Check(elem[0] == DefeatTips.Tip.Element, $"tips (Peak): every need met, Okay flasks of the wrong element -> the element ({string.Join(",", elem)})");

            // An earlier road: the Caverns alone and bare.
            var (cav, cavText) = Read(Run(caverns, new[] { 1 }, 0, 0), caverns, 1);
            Check(cav[0] == DefeatTips.Tip.Hire && cav[1] == DefeatTips.Tip.RoadUpgrades && cav[2] == DefeatTips.Tip.Earn
                  && cavText.Contains($"({HeroCatalog.HireCost(1)} g)") && cavText.Contains($"({UpgradeCatalog.RoadTierCost(1)} g)")
                  && !cavText.Contains("Tempered Glass") && cavText.Contains("replay " + BiomeLibrary.Name(caverns - 1)),
                $"tips (Caverns): one bare fighter -> hire, the first tier only, then the gold from the Cinder Peaks ({string.Join(",", cav)}): {cavText}");
        }

        private void TestDefeatTips()
        {
            // Solo and bare on the Swamp: the two things that decide that road come first.
            var solo = DefeatTips.For(Facts(fighters: 1, needed: 3, tier: 0, tierNeeded: 2));
            Check(solo.Count >= 2 && solo[0] == DefeatTips.Tip.Hire && solo[1] == DefeatTips.Tip.RoadUpgrades,
                $"tips: solo and bare on the Swamp says hire, then road upgrades ({string.Join(",", solo)})");

            var weak = DefeatTips.For(Facts(grade: PotionGrade.Okay));
            Check(weak.Contains(DefeatTips.Tip.Flasks) && !weak.Contains(DefeatTips.Tip.Hire) && !weak.Contains(DefeatTips.Tip.RoadUpgrades),
                $"tips: a full kit party with Okay flasks is told about the flasks, not hiring or upgrades ({string.Join(",", weak)})");

            var wrong = DefeatTips.For(Facts(flask: ElementType.Water, counter: ElementType.Fire));
            Check(wrong.Count > 0 && wrong[0] == DefeatTips.Tip.Element, $"tips: the wrong element for the road is named ({string.Join(",", wrong)})");

            var dry = DefeatTips.For(Facts(withdrew: 1, vials: false, bandolier: false));
            Check(dry.Contains(DefeatTips.Tip.Ammo), $"tips: a fighter who ran dry without Spare Vials is told about ammo ({string.Join(",", dry)})");
            Check(DefeatTips.Text(DefeatTips.Tip.Ammo, Facts(withdrew: 1, vials: false)).Contains("Spare Vials"),
                "tips: the ammo tip names Spare Vials first");
            Check(DefeatTips.Text(DefeatTips.Tip.Ammo, Facts(withdrew: 1, vials: true, bandolier: false)).Contains("Bandolier"),
                "tips: then the Bandolier");

            bool neverAmmo = true;
            foreach (var g in new[] { PotionGrade.Perfect, PotionGrade.Great, PotionGrade.Okay, PotionGrade.Poor })
                if (DefeatTips.For(Facts(grade: g, vials: false, bandolier: false, fighters: 1, tier: 0)).Contains(DefeatTips.Tip.Ammo)) neverAmmo = false;
            Check(neverAmmo, "tips: no ammo tip when nobody ran out of flasks");

            var met = DefeatTips.For(Facts(grade: PotionGrade.Perfect));
            Check(met.Count >= 1 && !met.Contains(DefeatTips.Tip.Hire) && !met.Contains(DefeatTips.Tip.RoadUpgrades),
                $"tips: a party that meets every need still gets a tip, and nothing it already has ({string.Join(",", met)})");

            var everything = DefeatTips.For(Facts(grade: PotionGrade.Poor, fighters: 1, tier: 0, flask: ElementType.Water,
                withdrew: 1, vials: false, bandolier: false, lowestLevel: 1));
            Check(everything.Count == 3, $"tips: never more than three ({everything.Count})");
            Check(new HashSet<DefeatTips.Tip>(everything).Count == everything.Count, "tips: no tip twice");

            var green = Facts(grade: PotionGrade.Okay, lowestLevel: 1, levelNeeded: 2);
            var levelTips = DefeatTips.For(green);
            Check(levelTips[0] == DefeatTips.Tip.LevelUp && !levelTips.Contains(DefeatTips.Tip.Levels)
                  && DefeatTips.Text(DefeatTips.Tip.LevelUp, green).Contains("level 2"),
                $"tips: a level 1 party on the Peak is told the level it needs, first ({string.Join(",", levelTips)})");
            Check(BiomeLibrary.Needs(BiomeLibrary.Count - 1).Contains("level 2"), "tips: the map names the Peak's level");

            var two = DefeatTips.For(Facts(fighters: 1, needed: 2, lowestLevel: 1));
            Check(two.Count >= 2, $"tips: one real reason still comes with a second useful tip ({string.Join(",", two)})");
            foreach (DefeatTips.Tip t in System.Enum.GetValues(typeof(DefeatTips.Tip)))
                Check(!string.IsNullOrEmpty(DefeatTips.Text(t, Facts(withdrew: 1, vials: false))), $"tips: {t} has words");
        }
    }
}
