using UnityEngine;

namespace AlchemistsArsenal.Story
{
    /// <summary>
    /// <b>The Kettle-Charm</b> — the story, as it is played.
    ///
    /// <para><b>Who.</b> Nell Ashgrove keeps a potion shop at the edge of the
    /// Whispering Woods and writes this diary. Tam is her younger sibling (they).
    /// Grandmother Ysolde raised them both, taught Nell the craft, and went up the
    /// mountain to the Coven's Peak years ago and never came down. Sister Veil is
    /// the Coven's envoy, and a customer. Mira Thorn is a hedge-herbalist who was
    /// Ysolde's friend. The Rookie carries their mother's flask and gives no other
    /// name. Otho Vance hauls freight up the mountain road because his daughter Lise
    /// went to the Coven's school four winters ago and stopped writing.</para>
    ///
    /// <para><b>Why the benches.</b> Kettleleaf is the one leaf that can take any of
    /// the five natures, one for each road. Grandmother's rules are the day's work:
    /// wake the seed in water (Steep), dry the leaf by a fire fed by hand (Kiln, with
    /// the logs Tam used to split), break it in her mortar (Prep), brew it at her
    /// hearth (Cauldron), and seal it in a flask its carrier already trusts (Bottling:
    /// each fighter's own).</para>
    ///
    /// <para><b>The setup.</b> The Coven sends for Tam: a place at its school on
    /// the Peak. The night before Tam leaves, they fight, and Nell, furious, speaks
    /// Grandmother's kettle-charm crooked. Tam falls asleep at the table and does
    /// not wake. Veil tells Nell it is a sleep-curse only the Matriarch can lift,
    /// with a cure whose ingredients lie along five roads. Nell arms heroes.</para>
    ///
    /// <para><b>The clues</b> (fair play; each road gives one): the trees of the
    /// Woods whisper Ysolde's name; the dying Woodwose says "she kept the kettle, so
    /// they could not find the child"; a scorched page from the Cinder Peaks in
    /// Grandmother's hand describes a sleep-ward "for when they come for the
    /// child"; children sleep in the Frostbite ice with a violet Coven thread on
    /// every wrist, as Tam had; in the Venom Swamp Mira admits Ysolde went up the
    /// mountain to stop the Coven taking children. At the Counter, Veil's patience
    /// thins as Nell gets closer.</para>
    ///
    /// <para><b>The twist.</b> The Matriarch is what the Coven made of Ysolde.
    /// Nell's crooked words never cursed Tam: they set off the ward Ysolde hid in
    /// the kettle, which put Tam to sleep where the Coven could not take them.
    /// The "cure" Veil sent Nell to gather is the key that breaks that ward.</para>
    ///
    /// <para><b>The end.</b> Freed, Ysolde fades: "You didn't break my charm, Nell.
    /// You finished it." The ward lifts only when the one who spoke it lets the
    /// anger go. Nell pours the cure into the fire and forgives herself, and Tam
    /// wakes, and so do the children in the ice, Lise among them. Veil arrives for the child and finds every hero Nell armed standing
    /// in the doorway. The Coven is bigger than one Matriarch.</para>
    ///
    /// <para><b>What it is about:</b> the thing she blamed herself for was an act
    /// of love, hers and her grandmother's.</para>
    /// </summary>
    public static class StoryScript
    {
        // Stage heights (0 = bottom of the picture) where the floors are.
        private const float ShopFloor = 0.111f, BedFloor = 0.148f;
        // The middle of the kettle on its chain, as painted in the shop's pictures.
        private const float KettleX = 0.26f, KettleY = 0.33f;
        /// <summary>How large people are where the place is bigger than a room (the summit, the woods).</summary>
        private const float WideShot = 0.5f;

        private static CutsceneActor A(string id, float x, float y, ActorMotion motion = ActorMotion.Breathe,
            bool flip = false, float? fromX = null, float scale = 1f, float delay = 0f, float rotation = 0f, Color? tint = null) =>
            new CutsceneActor
            {
                Id = id, At = new Vector2(x, y), Enters = fromX.HasValue, From = new Vector2(fromX ?? x, y),
                Motion = motion, Flip = flip, Scale = scale, Delay = delay, Rotation = rotation, Tint = tint ?? Color.white,
            };

        private static Shot Say(string scene, string speaker, string line, float pitch, params CutsceneActor[] actors) =>
            new Shot { Scene = scene, Speaker = speaker, Line = line, Pitch = pitch, Actors = actors };

        private static Shot Tell(string scene, string line, params CutsceneActor[] actors) =>
            new Shot { Scene = scene, Line = line, Pitch = 0.95f, Actors = actors };

        private static Shot WithFx(this Shot s, ShotFx fx) { s.Fx = fx; return s; }
        private static Shot Pan(this Shot s, float fromX, float toX, float zoomFrom = 1.04f, float zoomTo = 1.1f)
        {
            s.PanFrom = new Vector2(fromX, 0f); s.PanTo = new Vector2(toX, 0f); s.ZoomFrom = zoomFrom; s.ZoomTo = zoomTo;
            return s;
        }

        private static Shot Card(string title, string sub, ShotStyle style, float hold, string scene = "black") =>
            new Shot { Scene = scene, Line = title, Sub = sub, Style = style, Hold = hold, ZoomFrom = 1f, ZoomTo = 1.03f };

        // Indoors with the light behind them.
        private static readonly Color Shaded = new Color(0.72f, 0.66f, 0.66f, 1f);
        // At the shop's door: where each fighter stands (x), and where they step in from (y).
        private static readonly Vector2[] DoorPlaces = { new Vector2(0.63f, 0.8f), new Vector2(0.37f, 0.2f), new Vector2(0.76f, 0.95f) };

        // ------------------------------------------------------------- opening

        public static readonly Cutscene Opening = Cutscene.Create("opening", "The Night of the Crooked Charm", StoryMusic.Lullaby, new[]
            {
                Tell("shop_night", "The night before Tam was to go up the mountain, it rained.",
                    A("nell", 0.44f, ShopFloor), A("tam", 0.66f, ShopFloor, flip: true))
                    .WithFx(ShotFx.Rain).Pan(0.03f, -0.02f),
                Say("shop_night", "Tam", "They chose me, Nell. The school on the Peak. You can't keep me in this shop forever.", 1.35f,
                    A("nell", 0.44f, ShopFloor), A("tam_talk", 0.66f, ShopFloor, flip: true))
                    .WithFx(ShotFx.Rain),
                Say("shop_night", "Nell", "Grandmother went up that mountain. She never came down.", 1f,
                    A("nell_talk", 0.44f, ShopFloor), A("tam", 0.66f, ShopFloor, flip: true))
                    .WithFx(ShotFx.Rain).Pan(0.04f, 0.06f, 1.06f, 1.14f),
                Say("shop_night", "Tam", "So I stay small because she didn't come back?", 1.35f,
                    A("nell", 0.44f, ShopFloor), A("tam_talk", 0.6f, ShopFloor, flip: true, fromX: 0.66f))
                    .WithFx(ShotFx.Rain),
                Tell("shop_night", "I reached for her kettle-charm, the little one that calms a room. I was too angry to say it straight.",
                    A("kettle_glow", KettleX, KettleY, ActorMotion.Tremble), A("nell", 0.39f, ShopFloor, flip: true, fromX: 0.44f), A("tam", 0.6f, ShopFloor, flip: true))
                    .WithFx(ShotFx.Flash).Pan(-0.06f, -0.08f, 1.1f, 1.2f),
                Tell("shop_sleep", "The words came out crooked. Tam laid their head on the table, and did not wake.",
                    A("kettle_glow", KettleX, KettleY, ActorMotion.Still), A("nell", 0.46f, ShopFloor, ActorMotion.Still, fromX: 0.39f))
                    .WithFx(ShotFx.Motes).Pan(0.04f, 0.06f, 1.08f, 1.18f),
                Say("shop_dawn", "Sister Veil", "A sleep-curse. The Coven knows this kind.", 0.8f,
                    A("nell", 0.44f, ShopFloor), A("veil", 0.84f, ShopFloor, flip: true, fromX: 1.12f)),
                Say("shop_dawn", "Sister Veil", "Our Matriarch can lift it. Bring her what the cure needs. Five roads lie between you and the Peak.", 0.8f,
                    A("nell", 0.44f, ShopFloor), A("veil", 0.76f, ShopFloor, flip: true, fromX: 0.84f))
                    .Pan(0.03f, 0.05f),
                Say("shop_dawn", "Nell", "Then I'll brew for anyone who'll walk them.", 1f,
                    A("nell_talk", 0.48f, ShopFloor), A("veil", 0.76f, ShopFloor, flip: true))
                    .Pan(0.02f, 0.0f, 1.08f, 1.14f),
                // What the benches are for, before the player stands at them.
                Tell("shop_dawn", "Grandmother left me her hearth, a sack of seed, and her rules. One leaf, she said, can learn any road.",
                    A("nell", 0.4f, ShopFloor, flip: true, fromX: 0.5f))
                    .Pan(-0.04f, -0.07f, 1.06f, 1.14f),
                Tell("shop_dawn", "Wake the seed in water. Dry the leaf by fire. Break it, brew it, and seal it in a flask its carrier trusts.",
                    A("kettle_glow", KettleX, KettleY, ActorMotion.Still), A("nell", 0.4f, ShopFloor, ActorMotion.Still, flip: true))
                    .Pan(-0.07f, -0.08f, 1.14f, 1.2f),
                Say("shop_dawn", "The Rookie", "This flask was my mum's. It's been down four of those roads. I can throw. I can't brew.", 1.2f,
                    A("nell", 0.44f, ShopFloor), A("rookie_talk", 0.72f, ShopFloor, flip: true, fromX: 1.12f)),
                Say("shop_dawn", "Nell", "Then between us we make one whole adventurer. Put it on the counter.", 1f,
                    A("nell_talk", 0.48f, ShopFloor), A("rookie", 0.72f, ShopFloor, flip: true))
                    .Pan(0.02f, 0.03f, 1.06f, 1.12f),
                Card("ALCHEMIST'S ARSENAL", "brew in the morning · arm them · bring them home", ShotStyle.Title, 2.6f),
            });

        // ------------------------------------------------------------ woodwose

        // The guardian, slumped where it fell, at three quarters of its arena size so
        // the whole of it fits the frame: arms, body, head, antlers, stacked as its rig stacks them.
        private static CutsceneActor[] FallenWoodwose(ActorMotion head) => new[]
        {
            A("woodwose_arm", 0.576f, 0.353f, ActorMotion.Still, flip: true, scale: 0.75f, tint: new Color(0.68f, 0.68f, 0.72f), rotation: -6f),
            A("woodwose_body", 0.5f, 0.12f, ActorMotion.Breathe, scale: 0.75f),
            A("woodwose_antlers", 0.5f, 0.476f, ActorMotion.Still, scale: 0.75f),
            A("woodwose_head", 0.5f, 0.37f, head, scale: 0.75f),
            A("woodwose_arm", 0.424f, 0.353f, ActorMotion.Still, scale: 0.75f, rotation: 6f),
        };

        /// <summary>The Woodwose rot tint in the Swamp, the same the fight gives it (BossVisual).</summary>
        private static readonly Color Rot = new Color(0.66f, 0.7f, 0.58f), RotBack = new Color(0.45f, 0.48f, 0.42f);

        /// <summary>
        /// The Woodwose fallen in the Swamp, built from the fight's own parts: the body with the chunk
        /// torn from its shoulder, the snapped antler, the split bark, the bog moss and slime, the last ice.
        /// </summary>
        private static CutsceneActor[] BrokenWoodwose(ActorMotion head) => new[]
        {
            A("woodwose_arm", 0.576f, 0.353f, ActorMotion.Still, flip: true, scale: 0.75f, tint: RotBack, rotation: -14f),
            A("woodwose_body_broken", 0.5f, 0.12f, ActorMotion.Breathe, scale: 0.75f, tint: Rot),
            A("woodwose_split", 0.5f, 0.12f, ActorMotion.Breathe, scale: 0.75f),
            A("woodwose_swamp_body", 0.5f, 0.12f, ActorMotion.Breathe, scale: 0.75f),
            A("woodwose_antlers_snapped", 0.5f, 0.476f, ActorMotion.Still, scale: 0.75f, tint: Rot, rotation: -9f),
            A("woodwose_head", 0.5f, 0.37f, head, scale: 0.75f, tint: Rot, rotation: -9f),
            A("woodwose_swamp_head", 0.5f, 0.37f, head, scale: 0.75f, rotation: -9f),
            A("woodwose_arm", 0.424f, 0.353f, ActorMotion.Still, scale: 0.75f, tint: Rot, rotation: 6f),
        };

        public static readonly Cutscene WoodwoseReturn = Cutscene.Create("woodwose_return", "It Came Back Broken", StoryMusic.Lullaby, new[]
            {
                Tell("woods", "It came back split down the middle, and the swamp had filled the cracks.",
                    BrokenWoodwose(ActorMotion.Still))
                    .WithFx(ShotFx.Motes).Pan(0f, 0f, 1.0f, 1.08f),
                Say("woods", "Nell", "Someone keeps waking it. Someone wants us off this road.", 1f,
                    BrokenWoodwose(ActorMotion.Tremble))
                    .WithFx(ShotFx.Motes).Pan(0f, 0.08f, 1.15f, 1.3f),
                Tell("black", "Under the rot, in the heartwood, there was a mark I knew. The same one is scratched into Grandmother's kettle."),
            });

        public static readonly Cutscene Woodwose = Cutscene.Create("woodwose", "What the Woodwose Remembered", StoryMusic.Lullaby, new[]
            {
                Tell("woods", "The heroes found the old guardian where it fell, its heart-knot going dark.",
                    FallenWoodwose(ActorMotion.Still))
                    .WithFx(ShotFx.Fireflies).Pan(0f, 0f, 1.0f, 1.08f),
                Say("woods", "The Elder Woodwose", "...Her girl brewed what you carry. I would know Ysolde's hand.", 0.45f,
                    FallenWoodwose(ActorMotion.Tremble))
                    .WithFx(ShotFx.Fireflies).Pan(0f, 0.08f, 1.15f, 1.3f),
                Say("woods", "The Elder Woodwose", "She kept the kettle... so they could not find the child.", 0.45f,
                    FallenWoodwose(ActorMotion.Still))
                    .WithFx(ShotFx.Fireflies).Pan(0f, 0.1f, 1.3f, 1.4f),
                Tell("black", "They carried the words home like a stone in a pocket. I wrote them down. I did not understand them yet."),
            });

        // -------------------------------------------------------------- reveal

        private static Cutscene _reveal;
        private static string _revealFor;

        /// <summary>The reveal, with the fighters this run hired climbing ahead of Nell (built once per roster).</summary>
        public static Cutscene RevealFor(Core.RunState s)
        {
            string key = string.Join(";", PartyIds(s));
            if (_reveal != null && _revealFor == key) return _reveal;
            _revealFor = key;
            return _reveal = Cutscene.Create("reveal", "Behind the Mask", StoryMusic.Reveal, new[]
            {
                // How Nell is on the summit at all: she climbed behind her fighters for the last road.
                Tell("summit", "I could not wait at the counter for the last road.",
                    With(Party(s, 0.12f, 0.5f, -0.08f, ActorMotion.Breathe, enterBy: 0.32f, delayStep: 0.2f),
                        A("nell_flask", 0.24f, 0.12f, fromX: -0.1f, delay: 0.7f, scale: WideShot)))
                    .WithFx(ShotFx.Motes).Pan(-0.06f, 0.02f, 1.04f, 1.1f),
                Tell("summit", "I climbed behind my fighters with the cure in my arms, and reached the top as she fell.",
                    With(Party(s, 0.12f, 0.52f, -0.08f, ActorMotion.Still),
                        A("matriarch_crown", 0.72f, 0.16f, ActorMotion.Tremble, rotation: -12f, scale: WideShot),
                        A("nell_flask", 0.28f, 0.12f, fromX: 0.18f, scale: WideShot)))
                    .WithFx(ShotFx.Flash).Pan(0.02f, 0.06f, 1.08f, 1.16f),
                Tell("summit", "Her mask broke along the old crack. The face behind it was one I had watched grow old.",
                    A("matriarch_crown", 0.68f, 0.13f, ActorMotion.Still, rotation: -28f), A("mask_l", 0.4f, 0.14f, ActorMotion.Still, rotation: 18f),
                    A("mask_r", 0.6f, 0.16f, ActorMotion.Still, rotation: -12f), A("mask_chin", 0.51f, 0.1f, ActorMotion.Still, rotation: 70f),
                    A("ysolde", 0.5f, 0.15f, flip: true))
                    .WithFx(ShotFx.Motes).Pan(0f, 0f, 1.12f, 1.2f),
                Say("summit", "Nell", "...Grandmother?", 1f,
                    A("mask_l", 0.4f, 0.14f, ActorMotion.Still, rotation: 18f), A("mask_r", 0.6f, 0.16f, ActorMotion.Still, rotation: -12f),
                    A("ysolde", 0.58f, 0.12f, flip: true), A("nell", 0.22f, 0.12f, fromX: -0.1f))
                    .WithFx(ShotFx.Motes),
                Say("summit", "Grandmother Ysolde", "Nell. You came all this way with their cure in your arms.", 0.75f,
                    A("ysolde", 0.58f, 0.12f, flip: true), A("nell_flask", 0.26f, 0.12f, fromX: 0.22f))
                    .WithFx(ShotFx.Motes).Pan(-0.02f, -0.05f, 1.06f, 1.12f),
                Say("summit", "Grandmother Ysolde", "I came up here to stop them taking children. They made me their Mother instead, and sent Veil down for the one I hid.", 0.75f,
                    A("ysolde", 0.58f, 0.12f, flip: true), A("nell_flask", 0.26f, 0.12f))
                    .WithFx(ShotFx.Motes).Pan(-0.05f, -0.07f, 1.12f, 1.18f),
                Say("summit", "Grandmother Ysolde", "Your charm was never a curse, love. It was my ward. It hid Tam where the Coven could not follow.", 0.75f,
                    A("ysolde", 0.58f, 0.12f, flip: true), A("nell_flask", 0.26f, 0.12f, ActorMotion.Tremble))
                    .WithFx(ShotFx.Motes),
                Say("summit", "Grandmother Ysolde", "And what you carry is not a cure. It is the key that breaks my ward.", 0.75f,
                    A("ysolde", 0.58f, 0.12f, flip: true), A("nell_flask", 0.26f, 0.12f))
                    .WithFx(ShotFx.Flash).Pan(0.06f, 0.08f, 1.15f, 1.24f),
                Say("summit", "Nell", "I said it angry. I thought I did this to them.", 1f,
                    A("ysolde", 0.58f, 0.12f, flip: true), A("nell_flask", 0.3f, 0.12f, ActorMotion.Tremble, fromX: 0.26f))
                    .WithFx(ShotFx.Motes),
                Say("summit", "Grandmother Ysolde", "You didn't break my charm, Nell. You finished it.", 0.75f,
                    A("ysolde", 0.58f, 0.12f, ActorMotion.FadeOut, flip: true), A("nell_flask", 0.3f, 0.12f))
                    .WithFx(ShotFx.Motes).Pan(0.03f, 0.03f, 1.1f, 1.04f),
            });
        }

        // -------------------------------------------------------------- ending

        /// <summary>
        /// The fighters this run hired, for the doorway: the Rookie always, then each hire
        /// the art knows, closing in on the doorway from both sides.
        /// </summary>
        public static CutsceneActor[] RosterHeroes(Core.RunState s, bool staggered)
        {
            var ids = PartyIds(s);
            var actors = new CutsceneActor[ids.Count];
            for (int i = 0; i < ids.Count; i++)
                actors[i] = A("hero_" + ids[i], DoorPlaces[i].x, ShopFloor - 0.035f, ActorMotion.Still, flip: DoorPlaces[i].x > 0.5f, tint: Shaded,
                    fromX: staggered ? DoorPlaces[i].y : (float?)null, delay: staggered ? 0.15f * i : 0f);
            return actors;
        }

        /// <summary>The fighters this run has: the Rookie always, then each hire the art knows.</summary>
        public static System.Collections.Generic.List<string> PartyIds(Core.RunState s)
        {
            var ids = new System.Collections.Generic.List<string> { "rookie" };
            if (s != null && s.roster != null)
                foreach (var h in s.roster)
                    if (h != null && (h.portraitId == "herbalist" || h.portraitId == "merchant") && !ids.Contains(h.portraitId))
                        ids.Add(h.portraitId);
            return ids;
        }

        /// <summary>This run's fighters in a row on <paramref name="floor"/>, the first at <paramref name="x"/>.</summary>
        private static CutsceneActor[] Party(Core.RunState s, float floor, float x, float step, ActorMotion motion,
            bool flip = false, float? enterBy = null, float delayStep = 0f, float scale = WideShot)
        {
            var ids = PartyIds(s);
            var actors = new CutsceneActor[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                float at = x + step * i;
                actors[i] = A("hero_" + ids[i], at, floor, motion, flip,
                    fromX: enterBy.HasValue ? at - enterBy.Value : (float?)null, scale: scale, delay: delayStep * i);
            }
            return actors;
        }

        private static Core.RunState Live => Core.SaveSystem.Instance != null ? Core.SaveSystem.Instance.State : null;

        private static CutsceneActor[] With(CutsceneActor[] heroes, params CutsceneActor[] others)
        {
            var all = new CutsceneActor[others.Length + heroes.Length];
            others.CopyTo(all, 0);
            heroes.CopyTo(all, others.Length);
            return all;
        }

        private static Cutscene _ending;
        private static string _endingFor;

        /// <summary>The ending, with this run's roster at the door (built once per roster).</summary>
        public static Cutscene EndingFor(Core.RunState s)
        {
            string key = "";
            foreach (var a in RosterHeroes(s, false)) key += a.Id + ";";
            if (_ending != null && _endingFor == key) return _ending;
            _endingFor = key;
            return _ending = Cutscene.Create("ending", "The Kettle, Boiling", StoryMusic.Resolution, new[]
            {
                Tell("shop_night", "The ward would lift only when the one who spoke it let the anger go.",
                    A("kettle_glow", KettleX, KettleY, ActorMotion.Still), A("nell_flask", 0.42f, ShopFloor, flip: true, fromX: 0.6f))
                    .Pan(0f, -0.04f),
                Tell("shop_night", "So I poured their cure into the fire, and let go of it with both hands.",
                    A("kettle_glow", KettleX, KettleY, ActorMotion.Still), A("nell_pour", 0.4f, ShopFloor, ActorMotion.Still, flip: true))
                    .WithFx(ShotFx.Pour).Pan(-0.08f, -0.12f, 1.12f, 1.22f),
                Say("bedroom", "Nell", "Go wherever you want. Just come home and tell me about it.", 1f,
                    A("nell_talk", 0.34f, BedFloor))
                    .WithFx(ShotFx.Motes).Pan(-0.02f, 0.03f),
                Say("bedroom_awake", "Tam", "...Nell? Is the kettle on?", 1.35f,
                    A("nell", 0.4f, BedFloor, fromX: 0.34f))
                    .Pan(0.05f, 0.08f, 1.08f, 1.16f),
                Tell("shop_dawn", "The ice in the caverns let go the same night. Otho Vance took six wagons up, and brought nineteen children down.",
                    A("nell", 0.4f, ShopFloor), A("tam", 0.5f, ShopFloor), A("merchant", 0.76f, ShopFloor, flip: true, fromX: 1.12f))
                    .WithFx(ShotFx.Motes).Pan(0f, 0.03f, 1.02f, 1.08f),
                Say("doorway", "Sister Veil", "The Coven is more than one Matriarch, witch.", 0.8f,
                    With(RosterHeroes(s, true), A("veil", 0.5f, 0.122f, scale: 0.94f)))
                    .Pan(0f, 0f, 1.02f, 1.1f),
                Say("doorway", "Nell", "And this shop is more than one witch.", 1f,
                    With(With(RosterHeroes(s, false), A("veil", 0.5f, 0.122f, scale: 0.94f)), A("nell", 0.22f, ShopFloor - 0.05f, fromX: -0.1f)))
                    .Pan(-0.03f, 0.02f, 1.1f, 1.14f),
                Card("THE END", "...for now", ShotStyle.Title, 2.8f),
            });
        }

        // ------------------------------------------------------------- credits

        public static readonly Cutscene Credits = Cutscene.Create("credits", "Credits", StoryMusic.Resolution, new[]
            {
                Card("ALCHEMIST'S ARSENAL", "The Kettle-Charm", ShotStyle.Credits, 2.4f),
                Card("NELL ASHGROVE", "who kept the shop, and the kettle", ShotStyle.Credits, 2.2f),
                Card("TAM", "who wanted to go somewhere", ShotStyle.Credits, 2.2f),
                Card("GRANDMOTHER YSOLDE", "who hid a child inside a charm", ShotStyle.Credits, 2.2f),
                Card("SISTER VEIL · MIRA THORN · THE ELDER WOODWOSE", "and every hero who walked the five roads", ShotStyle.Credits, 2.4f),
                Art.Look.On ? Card("ART BY " + Art.Look.Artist.ToUpperInvariant(), "the voices and the story were made for this game", ShotStyle.Credits, 2.4f)
                            : Card("MADE FOR THIS GAME", "the art, the voices and the story", ShotStyle.Credits, 2.4f),
                Card("MUSIC", "generated with Google's generative AI", ShotStyle.Credits, 2.4f),
                Card("THANK YOU FOR PLAYING", "The shop is still open.", ShotStyle.Credits, 2.8f),
            });

        // --------------------------------------------------------------- diary

        private static Shot Picture(string scene, ShotFx fx, params CutsceneActor[] actors) =>
            new Shot { Scene = scene, Fx = fx, Actors = actors, ZoomFrom = 1f, ZoomTo = 1.06f };

        /// <summary>The illustration on the left page of a diary entry.</summary>
        public static Shot DiaryPicture(string entryId) => entryId switch
        {
            "diary_00" => Picture("shop_sleep", ShotFx.Motes,
                A("kettle_glow", KettleX, KettleY, ActorMotion.Still), A("nell", 0.46f, ShopFloor, ActorMotion.Still)),
            "diary_ww" => Picture("woods", ShotFx.Fireflies, Party(Live, 0.12f, 0.36f, 0.13f, ActorMotion.Breathe)),
            "diary_perfect" => Picture("shop_dawn", ShotFx.None,
                A("nell_flask", 0.44f, ShopFloor)),
            "diary_woodwose" => Picture("woods", ShotFx.Fireflies, FallenWoodwose(ActorMotion.Still)),
            "diary_cinder" => Picture("peak", ShotFx.Embers, Party(Live, 0.12f, 0.36f, 0.13f, ActorMotion.Still)),
            "diary_frost" => Picture("bedroom", ShotFx.Motes, A("nell", 0.36f, BedFloor, ActorMotion.Still)),
            "diary_swamp" => Picture("shop_night", ShotFx.None,
                A("kettle_glow", KettleX, KettleY, ActorMotion.Tremble), A("nell", 0.44f, ShopFloor, ActorMotion.Still, flip: true), A("herbalist", 0.66f, ShopFloor, flip: true)),
            "diary_veil" => Picture("shop_dawn", ShotFx.None,
                A("nell", 0.4f, ShopFloor), A("veil", 0.8f, ShopFloor, flip: true)),
            "diary_mask" => Picture("summit", ShotFx.Motes,
                A("mask_l", 0.4f, 0.14f, ActorMotion.Still, rotation: 18f), A("mask_r", 0.6f, 0.16f, ActorMotion.Still, rotation: -12f),
                A("ysolde", 0.5f, 0.15f, flip: true)),
            "diary_end" => Picture("bedroom_awake", ShotFx.None, A("nell", 0.36f, BedFloor)),
            "diary_after" => Picture("doorway", ShotFx.None,
                With(RosterHeroes(Core.SaveSystem.Instance != null ? Core.SaveSystem.Instance.State : null, false),
                    A("veil", 0.5f, 0.122f, scale: 0.94f))),
            "diary_woodwose_broken" => Picture("woods", ShotFx.Motes, BrokenWoodwose(ActorMotion.Still)),
            "diary_rules" => Picture("shop_night", ShotFx.None,
                A("kettle_glow", KettleX, KettleY, ActorMotion.Still), A("nell", 0.42f, ShopFloor, ActorMotion.Still, flip: true)),
            "diary_rookie" => Picture("shop_dawn", ShotFx.None, A("nell", 0.44f, ShopFloor), A("rookie_talk", 0.68f, ShopFloor, flip: true)),
            "diary_mira" => Picture("shop_dawn", ShotFx.None, A("nell", 0.44f, ShopFloor), A("herbalist", 0.68f, ShopFloor, flip: true)),
            "diary_otho" => Picture("shop_night", ShotFx.Rain, A("nell", 0.44f, ShopFloor), A("merchant", 0.68f, ShopFloor, flip: true)),
            _ => Picture("black", ShotFx.Motes),
        };

        public static Cutscene ById(string id) => id switch
        {
            "opening" => Opening,
            "woodwose" => Woodwose,
            "woodwose_return" => WoodwoseReturn,
            "reveal" => RevealFor(Live),
            "ending" => EndingFor(Core.SaveSystem.Instance != null ? Core.SaveSystem.Instance.State : null),
            "credits" => Credits,
            _ => null,
        };
    }
}
