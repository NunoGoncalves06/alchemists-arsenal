using System;
using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Combat.Considerations;
using AlchemistsArsenal.Data;

namespace AlchemistsArsenal.Core
{
    /// <summary>
    /// Builds one afternoon expedition arena from a biome + the morning's loadout,
    /// wires <see cref="ExpeditionTelemetry"/>, and raises <see cref="OnFinished"/>
    /// with the finished report. The loop-owned root that carries this component is
    /// destroyed at BeginEvening.
    ///
    /// This is the runtime path; <c>ExpeditionBootstrap</c> stays as the editor
    /// drop-in demo (its OnGUI HUD is gone — the real HUD is <c>ExpeditionHudScreen</c>).
    /// </summary>
    public class ExpeditionWorld : MonoBehaviour
    {
        public event Action<ExpeditionReport> OnFinished;

        public ExpeditionManager Expedition { get; private set; }
        public ExpeditionTelemetry Telemetry { get; private set; }
        public Camera ArenaCamera { get; private set; }
        public IReadOnlyList<CombatantBody> Party => _party;

        /// <summary>
        /// The morning contract's buyer. Only the fallback identity for an arena built
        /// without a roster (the bootstrap demo): since the hero roster, the party is
        /// whoever was deployed, and the buyer stays at the Counter.
        /// </summary>
        public string FighterName { get; private set; } = "Rookie";

        /// <summary>Portrait/sprite key for <see cref="FighterName"/>.</summary>
        public string FighterId { get; private set; } = "rookie";

        private readonly List<CombatantBody> _party = new List<CombatantBody>();
        private BiomeData _biome;

        private readonly List<ElementType> _flaskElements = new List<ElementType>();
        /// <summary>The element in this party member's flasks.</summary>
        public ElementType FlaskElement(int i) => i >= 0 && i < _flaskElements.Count ? _flaskElements[i] : ElementType.Nature;

        /// <summary>Who went out today, in party order. Parallel to <see cref="Party"/>.</summary>
        public IReadOnlyList<HeroRecord> PartyRecords => _partyRecords;

        private readonly List<HeroRecord> _partyRecords = new List<HeroRecord>();

        /// <summary>The harness's variation: when set, fights are seeded with it instead of the road's own seed.</summary>
        public static int? SpawnSeedOverride;

        /// <summary>The spawner's seed for a road: the road alone decides it (or the harness's override).</summary>
        public static int SpawnSeed(int biomeIndex) => SpawnSeedOverride ?? 7919 + 31 * biomeIndex;

        public void Build(BiomeData biome, IReadOnlyList<AdventurerLoadout> loadouts,
            IReadOnlyList<HeroRecord> party)
        {
            _biome = biome;
            transform.position = Vector3.zero;
            DangerZones.Clear();

            ElementalMatrix matrix = DefaultExpeditionData.Matrix();

            var camGo = new GameObject("ArenaCamera") { tag = "MainCamera" }; // movement code reads Camera.main (reviewer N1)
            ArenaCamera = camGo.AddComponent<Camera>();
            ArenaCamera.transform.SetParent(transform, false);
            ArenaCamera.transform.position = new Vector3(0f, 0f, -10f);
            ArenaCamera.orthographic = true;
            // Tall enough for the height, and wide enough that the walls of the widest
            // road (The Coven's Peak, ±15.5) stay on screen at the actual aspect.
            float halfWidthNeeded = biome.ArenaWidth * 0.5f + 2.1f;
            // Batchmode has no real window (its "screen" is 4:3), while the playtest
            // captures at 16:9, so frame for what is actually looked at.
            float aspect = Application.isBatchMode ? 16f / 9f : ArenaCamera.aspect;
            ArenaCamera.orthographicSize = Mathf.Max(8.5f, halfWidthNeeded / Mathf.Max(1f, aspect));
            ArenaCamera.clearFlags = CameraClearFlags.SolidColor;
            ArenaCamera.backgroundColor = new Color(0.06f, 0.05f, 0.07f);
            ArenaCamera.depth = -1;
            camGo.AddComponent<Vfx.CameraRig>().Configure(new Vector3(0f, 0f, -10f));

            // Presentation that lives and dies with the arena.
            Vfx.VfxWorld.Create(transform, seed: 4242);
            BombProjectile2D.OnDetonatedGlobal += OnDetonated;

            // The region itself: its floor, its scenery, the air over it. This was one
            // tinted ellipse on black for all five roads.
            Vfx.BiomeBackdrop.Create(transform, biome.Theme);
            if (biome.Theme == ElementType.Poison) ArenaSurface.BuildBogs(transform);

            // Invisible arena bounds so nobody (adventurer especially) walks off camera.
            float halfW = biome.ArenaWidth * 0.5f + 1.5f;
            const float halfH = 7f;
            BuildWall(new Vector2(-halfW, 0f), new Vector2(1f, halfH * 2f));
            BuildWall(new Vector2(halfW, 0f), new Vector2(1f, halfH * 2f));
            BuildWall(new Vector2(0f, halfH), new Vector2(halfW * 2f, 1f));
            BuildWall(new Vector2(0f, -halfH), new Vector2(halfW * 2f, 1f));

            ResolveFighter();

            int adventurerCount = Mathf.Clamp(party != null ? party.Count : 1, 1, 4);
            for (int i = 0; i < adventurerCount; i++)
            {
                HeroRecord hero = party != null && i < party.Count ? party[i] : null;
                AdventurerLoadout lo = loadouts != null && loadouts.Count > 0
                    ? loadouts[Mathf.Min(i, loadouts.Count - 1)]
                    : null;
                BuildAdventurer(i, adventurerCount, lo, hero, matrix);
            }

            var spawner = new GameObject("MonsterSpawner").AddComponent<MonsterSpawner>();
            spawner.transform.SetParent(transform, false);
            // Deterministic per road, so a road is the same fight every time it is walked
            // (a replay is exactly as hard as the first try, whatever the day), and isolated
            // from the global random stream so unrelated features cannot shift it.
            RunState run = SaveSystem.Instance != null ? SaveSystem.Instance.State : null;
            int biomeIndex = run != null ? run.TargetBiomeIndex : 0;
            spawner.Configure(matrix, biome.ArenaWidth * 0.5f, SpawnSeed(biomeIndex));
            spawner.PartySize = adventurerCount;
            ElementType ground = biome.Theme;
            spawner.Spawned += body => ArenaSurface.Apply(body, ground);

            Expedition = new GameObject("ExpeditionManager").AddComponent<ExpeditionManager>();
            Expedition.transform.SetParent(transform, false);

            Telemetry = gameObject.AddComponent<ExpeditionTelemetry>();

            // Configure() starts the run on the same frame — begin telemetry first.
            Telemetry.Begin(Expedition, biome.BiomeName, adventurerCount, biome.Waves.Count);
            Expedition.OnFinished += HandleFinished;
            Expedition.Configure(biome, spawner);
        }

        /// <summary>Read the day's customer off the contract; fall back to Rookie.</summary>
        private void ResolveFighter()
        {
            RunState s = SaveSystem.Instance != null ? SaveSystem.Instance.State : null;
            ContractRecord job = s != null && s.contracts != null && s.contracts.Count > 0 ? s.contracts[0] : null;
            CustomerDefinition buyer = job != null && job.accepted
                ? CustomerCatalog.ById(job.buyerId)
                : CustomerCatalog.Rookie;

            FighterName = buyer.DisplayName;
            FighterId = buyer.PortraitId;
        }

        private void BuildWall(Vector2 pos, Vector2 size)
        {
            var wall = new GameObject("ArenaWall");
            wall.transform.SetParent(transform, false);
            wall.transform.position = pos;
            wall.AddComponent<BoxCollider2D>().size = size;
            PhysicsKit.GameLayers.Assign(wall, PhysicsKit.GameLayers.ArenaBounds);
        }

        private void HandleFinished(bool won)
        {
            OnFinished?.Invoke(Telemetry != null ? Telemetry.Report : new ExpeditionReport { won = won });
        }

        /// <summary>Every flask that bursts gets a flash, sparks the size of its blast, and a kick.</summary>
        private void OnDetonated(DetonationInfo d)
        {
            if (Vfx.VfxWorld.Active != null)
                Vfx.VfxWorld.Active.Explosion(d.Position, PixelArt.Element(d.Element), d.Radius);
            Vfx.CameraRig.Shake(Mathf.Clamp(0.16f + 0.05f * d.HitCount, 0.16f, 0.4f));
        }

        private void OnDestroy()
        {
            BombProjectile2D.OnDetonatedGlobal -= OnDetonated;
            DangerZones.Clear();
            // Belt-and-braces: the static registries must not carry this run's
            // corpses into tomorrow (reviewer P1). Monsters/adventurers are parented
            // under this root and die with it; stray projectiles get swept here.
            MonsterRegistry.Clear();
            AdventurerRegistry.Clear();
            foreach (var p in FindObjectsByType<BombProjectile2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p != null) Destroy(p.gameObject);
        }

        /// <summary>
        /// Re-weight the IAUS axes for an archetype. Only the three axes the
        /// archetypes differ on are touched; ward avoidance is left alone because
        /// dodging a warded element is never a stylistic choice.
        /// </summary>
        private static void ApplyArchetypeWeights(List<UtilityConsideration> axes, HeroArchetype archetype)
        {
            if (axes == null) return;
            foreach (UtilityConsideration axis in axes)
            {
                if (axis == null) continue;
                switch (axis)
                {
                    case ElementalVulnerabilityConsideration: axis.SetWeight(archetype.ElementalWeight); break;
                    case DistanceConsideration: axis.SetWeight(archetype.DistanceWeight); break;
                    case SelfHealthConsideration: axis.SetWeight(archetype.SelfHealthWeight); break;
                }
            }
        }

        private void BuildAdventurer(int index, int count, AdventurerLoadout loadout,
            HeroRecord hero, ElementalMatrix matrix)
        {
            float y = (index - (count - 1) * 0.5f) * 2.2f;

            // Identity comes from the roster now. The contract's buyer stays a
            // Counter-side narrative element (who ordered the flask), and is only
            // the fallback for the bootstrap/demo path that has no roster.
            string fighterName = hero != null ? hero.displayName : (index == 0 ? FighterName : "Rookie");
            string fighterId = hero != null ? hero.portraitId : (index == 0 ? FighterId : "rookie");
            _partyRecords.Add(hero);
            _flaskElements.Add(loadout != null && loadout.Slots.Count > 0 && loadout.Slots[0].bomb != null ? loadout.Slots[0].bomb.Element : ElementType.Nature);

            var go = new GameObject($"Adventurer_{fighterName}");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            // Was 2 units from the left edge — with the arena walls (ExpeditionWorld
            // now builds them) that's almost no room to Retreat into: fleeing straight
            // away from an approaching monster pins the adventurer against its own
            // spawn wall almost immediately. Starting a quarter of the way into the
            // arena gives real maneuvering room in both directions.
            go.transform.position = new Vector2(-_biome.ArenaWidth * 0.25f, y);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = 2.5f;
            rb.freezeRotation = true;
            rb.mass = 1.2f;
            go.AddComponent<CircleCollider2D>().radius = 0.4f;

            RunState s = SaveSystem.Instance != null ? SaveSystem.Instance.State : null;
            int level = hero != null ? hero.level : 1;
            // What the roster showed for this level is what the fighter takes into the fight.
            HeroStats stats = HeroStats.For(level, s);
            int maxHp = stats.Hp;
            ElementType affinity = hero != null ? hero.affinity : ElementType.Nature;
            HeroArchetype archetype = HeroPerks.Archetype(hero != null ? hero.archetypeId : null);

            var body = go.AddComponent<CombatantBody>();
            // The element was hardcoded Nature for everyone, which also made every
            // hero maximally vulnerable to Fire and Poison. It is the hero's own
            // affinity now.
            body.Initialise(Team.Adventurer, affinity, maxHp);
            _party.Add(body);

            // The defensive half of the perk. Must go on before the GameObject is
            // activated: CombatantBody.Awake caches the provider exactly once.
            go.AddComponent<HeroWard>().Configure(affinity);

            if (hero != null) go.AddComponent<HeroTag>().heroId = hero.id;

            var move = go.AddComponent<AdventurerMovementController>();
            // Deliberately tighter than the arena walls (half-height 7): the band the
            // fighter circles inside keeps clear of the HUD slabs at the top and
            // bottom of the screen, so they never end up standing behind a button.
            move.ConfigureArena(new Vector2(_biome.ArenaWidth * 0.5f + 1f, 5.2f));
            move.Configure(archetype, index);
            ArenaSurface.Apply(go, _biome.Theme);

            // Fresh axes per hero. These used to be built once and the same
            // ScriptableObject instances handed to every party member, so any
            // per-hero weight would have been written into all of them.
            var considerations = DefaultExpeditionData.AdventurerConsiderations();
            ApplyArchetypeWeights(considerations, archetype);

            var ai = go.AddComponent<UtilityAI_CombatController>();
            ai.Configure(body, loadout, matrix, considerations);
            ai.ConfigureHero(affinity, stats.DamageScale, index * 0.08f);
            if (loadout != null) ai.ConfigurePotionQuality(loadout.PotionQuality01);
            var launcher = go.AddComponent<BallisticBombLauncher>();
            launcher.Configure(ai, matrix);
            launcher.FighterId = fighterId;

            // A player-marker ring under the adventurer's feet — no monster has one —
            // plus a larger sprite than before. Exhaustive code search found no
            // mechanism for the sprite/colour to actually change at runtime (every
            // SpriteRenderer in the project is created once and never touched
            // again), so this isn't chasing a confirmed swap bug; it's making the
            // adventurer impossible to mistake for a monster regardless of cause —
            // a fast-moving 16px sprite at typical arena zoom is genuinely hard to
            // track by eye once several monsters close in around it (playtest).
            // At the feet, not the body centre: centred, the ring sat almost entirely
            // behind the 1.9-wide sprite and was invisible. A flattened ellipse under
            // the boots reads as a ground marker.
            var marker = new GameObject("PlayerMarker");
            marker.transform.SetParent(go.transform, false);
            marker.transform.localPosition = new Vector3(0f, Art.Look.On ? -0.82f : -0.95f, 0f);
            PixelArt.AddDisc(marker, new Color(0.35f, 0.95f, 1f, Art.Look.On ? 0.3f : 0.55f), 4);
            marker.transform.localScale = Art.Look.On ? new Vector3(1.25f, 0.36f, 1f) : new Vector3(1.5f, 0.55f, 1f);

            var art = new GameObject("Art");
            art.transform.SetParent(go.transform, false);
            PixelArt.AddSprite(art, Art.PixelSprites.Fighter(fighterId), 6, 1.9f);
            // The flask they were handed at the Delivery bench, at their belt.
            if (loadout != null && loadout.Slots.Count > 0 && loadout.Slots[0].bomb != null)
            {
                // The belt follows the drawn waist frame by frame; the flask hangs from it by the neck and swings.
                var belt = new GameObject("BeltFlask");
                belt.transform.SetParent(art.transform, false);
                belt.transform.localPosition = new Vector3(-0.07f, -0.02f, 0f);
                var flask = new GameObject("Flask");
                flask.transform.SetParent(belt.transform, false);
                SpriteRenderer flaskArt = PixelArt.AddSprite(flask, Art.PixelSprites.Flask(loadout.Slots[0].bomb.Element, fighterId), 7, 0.2f);
                if (flaskArt.sprite != null)
                    flask.transform.localPosition = new Vector3(0f, -0.85f * flaskArt.sprite.bounds.max.y * flask.transform.localScale.y, 0f);
                belt.AddComponent<BeltFlaskView>().Bind(ai);   // empty-handed after the last throw
            }
            Vfx.BodyVisuals.Attach(go, art.transform);
            go.SetActive(true);

            // Everyone in the arena carries a health bar now, the party included —
            // the HUD card is easy to miss while you are watching the fight itself.
            // The sprite's top is at +1.07 (18 px tall at 1.9 wide); 0.85 put the bar
            // across the hero's face.
            HealthBar2D.Attach(body, width: 1.2f, lift: 1.25f);
        }
    }
}
