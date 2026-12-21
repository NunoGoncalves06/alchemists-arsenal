using System;
using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.Story
{
    /// <summary>
    /// Owns the diary entry set and evaluates unlock conditions against run
    /// milestones (DESIGN.md §7.9.4). Pure static — state lives in
    /// <see cref="RunState.unlockedDiary"/>.
    ///
    /// The diary is Nell's side of <see cref="StoryScript"/>: one entry per clue,
    /// in her words, so the twist can be worked out from the pages before the Peak
    /// says it aloud. The ids diary_00 / diary_ww / diary_perfect are kept from
    /// the first version so old saves keep what they unlocked.
    /// </summary>
    public static class DiaryManager
    {
        public static event Action<DiaryEntryData> OnEntryUnlocked;

        private static List<DiaryEntryData> _entries;

        public static IReadOnlyList<DiaryEntryData> All
        {
            get
            {
                if (_entries != null) return _entries;
                _entries = new List<DiaryEntryData>
                {
                    DiaryEntryData.Create("diary_00", "The Night of the Crooked Charm",
                        "Tam was to leave for the Coven's school at dawn. We fought. I reached for Grandmother's kettle-charm, " +
                        "the little one that calms a room, and said it crooked because I was angry.\n" +
                        "Tam has not woken since. Sister Veil says the Matriarch can undo it, for the right ingredients. " +
                        "Five roads to the Peak. I will arm anyone who walks them.",
                        DiaryUnlock.Manual),

                    DiaryEntryData.Create("diary_rules", "Grandmother's Rules",
                        "One leaf for every road. Kettleleaf takes the fire, the flood, the root, the venom or the violet, " +
                        "whichever seed you start from. The rest is her rules.\n" +
                        "Wake the seed in water, and turn it. Dry the leaf by a fire you feed yourself. Break it in the stone " +
                        "mortar. Brew it at the hearth. Seal it in a flask its carrier already trusts.\n" +
                        "Tam used to split the logs. Now I count them every morning.",
                        DiaryUnlock.Flag(StoryDirector.RulesKnown)),

                    DiaryEntryData.Create("diary_rookie", "Four Dents",
                        "The Rookie will not tell me their name. \"Names are for people who come back,\" they said, and laughed, " +
                        "and then stopped.\n" +
                        "The copper flask was their mother's. She put a dent in it for every road she came home from. There are four, " +
                        "and a smooth place left for the fifth.",
                        DiaryUnlock.Flag(StoryDirector.KnowsRookie)),

                    DiaryEntryData.Create("diary_mira", "The Slot in the Green Jar",
                        "Mira Thorn signed on today. Too old to brew, she says, and not too old to stand in front of something.\n" +
                        "Her jar has a slot down the side no wider than a grass blade. It opens when the ladle comes near and shuts " +
                        "when it leaves. She cut it to watch the leaf turn. When I asked who taught her that, she looked at the kettle.",
                        DiaryUnlock.Flag(StoryDirector.KnowsMira)),

                    DiaryEntryData.Create("diary_otho", "What Otho Is Paying For",
                        "Otho Vance counts everything twice, so I asked what a caravan factor wants on the mountain road.\n" +
                        "His daughter Lise went to the Coven's school four winters ago. She wrote every week, and then she didn't. " +
                        "His flask is square brass, so it cannot roll off a wagon. He means to get it all the way up there.",
                        DiaryUnlock.Flag(StoryDirector.KnowsOtho)),

                    DiaryEntryData.Create("diary_ww", "Under the Whispering Woods",
                        "Rookie came back with bark in their hair. They said the trees whispered all the way home, " +
                        "the same word over and over.\n" +
                        "It was Grandmother's name. I have not written it here since she went up the mountain. Ysolde.",
                        DiaryUnlock.Biome(0)),

                    DiaryEntryData.Create("diary_perfect", "A Flask Without a Flaw",
                        "Perfect. I held the green the whole brew and the cork went in like it belonged.\n" +
                        "For one afternoon the fire did what fire is told. If I can do it once I can do it five times.",
                        DiaryUnlock.Perfect),

                    DiaryEntryData.Create("diary_woodwose", "What the Woodwose Remembered",
                        "The old guardian knew my work. \"Her girl brewed what you carry. I would know Ysolde's hand.\" Then: " +
                        "\"She kept the kettle, so they could not find the child.\"\n" +
                        "Which child? There is only one kettle in this house, and it has not gone cold in forty years.",
                        DiaryUnlock.Boss("woodwose")),

                    DiaryEntryData.Create("diary_cinder", "A Page That Would Not Burn",
                        "A scorched page from a Coven outpost in the Peaks, in Grandmother's hand. I would know it anywhere:\n" +
                        "\"...when they come for the child... let the child sleep where none may follow... " +
                        "only the one who spoke it may wake them...\"\nThe rest is ash.",
                        DiaryUnlock.Biome(1)),

                    DiaryEntryData.Create("diary_frost", "Sleepers in the Ice",
                        "There are children asleep in the caverns, under the ice, a violet thread tied round every wrist.\n" +
                        "Tam had a thread like that the night Veil brought the letter. I thought it was a ribbon from the school.\n" +
                        "One of them has a name stitched in her collar. Lise.",
                        DiaryUnlock.Biome(2)),

                    DiaryEntryData.Create("diary_swamp", "What Mira Would Not Say",
                        "Mira finally told me, hands shaking. Grandmother did not go up the mountain to study. " +
                        "She went to stop them taking children.\n" +
                        "\"If I don't come back,\" she told Mira, \"watch the kettle.\"",
                        DiaryUnlock.Biome(3)),

                    DiaryEntryData.Create("diary_woodwose_broken", "It Came Back Broken",
                        "Again. It came out of the Swamp split from crown to root, and the light in the cracks was not amber any more.\n" +
                        "It was violet. Coven violet. Someone keeps waking the old guardian and sending it to stand in our way, " +
                        "and under the rot in its heartwood there was a mark I have seen every morning of my life, scratched into the kettle.",
                        DiaryUnlock.Boss("woodwose", 2)),

                    DiaryEntryData.Create("diary_veil", "The Envoy's Patience",
                        "Veil asked after the cure again today, and after Tam. Not how Tam is. Where.\n" +
                        "I told her Tam is asleep in the back room. I wish I hadn't.",
                        DiaryUnlock.Flag(StoryDirector.VeilWarned)),

                    DiaryEntryData.Create("diary_mask", "Behind the Mask",
                        "Her mask broke along the old crack, and it was Grandmother under it. The Coven made her their Mother " +
                        "and sent Veil down for the child she hid.\n" +
                        "My charm was never a curse. It was her ward, doing what she built it to do.",
                        DiaryUnlock.Boss("matriarch")),

                    DiaryEntryData.Create("diary_end", "The Kettle, Boiling",
                        "The ward would lift only when the one who spoke it let the anger go. So I poured their cure into the fire " +
                        "and sat with Tam until I meant it.\n" +
                        "Tam woke up and asked if the kettle was on. It was.",
                        DiaryUnlock.Flag(StoryDirector.EndingWatched)),

                    DiaryEntryData.Create("diary_after", "The Doorway",
                        "Veil came back for Tam this morning. She found every hero I have ever armed standing in my doorway.\n" +
                        "Otho was there with Lise, who has slept four winters and will not sit down.\n" +
                        "The Coven is bigger than one Matriarch. Fine. The shop is bigger than one witch.",
                        DiaryUnlock.Flag(StoryDirector.Epilogue)),
                };
                return _entries;
            }
        }

        public static DiaryEntryData Get(string id) => ((List<DiaryEntryData>)All).Find(e => e.id == id);

        /// <summary>New game: unlock the opening cinematic so it plays after the first Day Intro.</summary>
        public static void UnlockOpening(RunState state)
        {
            TryUnlock(state, "diary_00");
        }

        /// <summary>Called by the loop at BeginEvening with the finished run.</summary>
        public static void EvaluateAfterExpedition(RunState state, int biomeIndex, ExpeditionReport report)
        {
            if (state == null || report == null) return;
            EvaluateStory(state);

            foreach (DiaryEntryData e in All)
            {
                if (state.HasDiary(e.id)) continue;
                bool hit = e.unlock.kind switch
                {
                    DiaryUnlockKind.BiomeCleared => report.won && ParseInt(e.unlock.param) == biomeIndex,
                    DiaryUnlockKind.FirstPerfectPotion => report.craftedGrade == PotionGrade.Perfect,
                    DiaryUnlockKind.IngredientDiscovered => report.herbDrops.ContainsKey(e.unlock.param ?? ""),
                    DiaryUnlockKind.BossDefeated => report.won && report.bossDefeated && !string.IsNullOrEmpty(report.bossId)
                                                    && (e.unlock.param == report.bossId || e.unlock.param == report.bossId + ":" + report.bossTier),
                    _ => false,
                };
                if (hit) TryUnlock(state, e.id);
            }
        }

        /// <summary>Unlock every entry whose story flag has been set.</summary>
        public static void EvaluateStory(RunState state)
        {
            if (state == null) return;
            StoryDirector.NoteWhoIsHere(state);
            foreach (DiaryEntryData e in All)
                if (e.unlock.kind == DiaryUnlockKind.StoryFlag && !state.HasDiary(e.id) && StoryDirector.Has(state, e.unlock.param))
                    TryUnlock(state, e.id);
        }

        private static void TryUnlock(RunState state, string id)
        {
            if (state == null || state.HasDiary(id)) return;
            state.unlockedDiary.Add(id);
            DiaryEntryData entry = Get(id);
            if (entry != null)
            {
                Debug.Log($"[Diary] unlocked '{entry.entryTitle}'");
                OnEntryUnlocked?.Invoke(entry);
            }
        }

        private static int ParseInt(string s) => int.TryParse(s, out int v) ? v : -1;
    }
}
