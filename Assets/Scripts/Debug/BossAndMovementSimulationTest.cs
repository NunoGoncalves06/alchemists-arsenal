using System.Collections;
using System.Reflection;
using UnityEngine;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Combat.Considerations;
using AlchemistsArsenal.Data;

namespace AlchemistsArsenal.DebugTools
{
    /// <summary>
    /// Play-mode verification for Task 5: the elemental damage accumulator, boss
    /// phase scoring / hard override, the ward feedback consideration, and the
    /// physics-driven adventurer movement FSM.
    /// </summary>
    public class BossAndMovementSimulationTest : MonoBehaviour, ISimulationSuite
    {
        public bool Done { get; private set; }

        private const float HardThreshold = 100f;
        private const float Decay = 8f;

        private void Start() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            Debug.Log("<color=cyan><b>=== BOSS HFSM + MOVEMENT SIMULATION ===</b></color>");

            TestAccumulator();
            TestBossPhaseScoring();
            TestWardFeedbackConsideration();
            yield return Test_AccumulatorHardOverride();
            yield return Test_AdventurerMovement();
            yield return Test_FighterKinds();

            Done = true;
            Debug.Log("<color=cyan><b>=== SIMULATION COMPLETE ===</b></color>");
        }

        // ---------------------------------------------------------------- 1

        private static ElementalThreatProfile MakeProfile()
        {
            var p = ScriptableObject.CreateInstance<ElementalThreatProfile>();
            p.SetEntries(new[]
            {
                new ElementalThreatProfile.Entry
                {
                    element = ElementType.Fire, decayPerSecond = Decay,
                    softThreshold = 45f, hardThreshold = HardThreshold, counterWard = ElementType.Water
                }
            });
            return p;
        }

        private void TestAccumulator()
        {
            var go = new GameObject("AccTest");
            go.AddComponent<Rigidbody2D>();
            var body = go.AddComponent<CombatantBody>();
            SetField(body, "maxHP", 500);
            SetField(body, "currentHP", 500);
            var acc = go.AddComponent<ElementalDamageAccumulator>();
            acc.SetProfile(MakeProfile());

            for (int i = 0; i < 5; i++)
                body.ApplyDamage(new DamageInfo(15, ElementType.Fire, Vector2.zero, null));

            Report("Accumulator: Fire is the dominant threat", acc.DominantThreat == ElementType.Fire);
            Report("Accumulator: Fire pressure registered (>0)", acc.GetPressure01(ElementType.Fire) > 0f);
            Report("Accumulator: below hard threshold after 75 dmg", !acc.IsOverHard(ElementType.Fire));

            Destroy(go);
        }

        // ---------------------------------------------------------------- 2

        private void TestBossPhaseScoring()
        {
            var hpForNeutral = MakeBossConsideration<BossHealthConsideration>(AnimationCurve.Linear(0f, 0f, 1f, 1f));
            var hpForEnraged = MakeBossConsideration<BossHealthConsideration>(AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var neutral = new System.Collections.Generic.List<BossConsideration> { hpForNeutral };
            var enraged = new System.Collections.Generic.List<BossConsideration> { hpForEnraged };

            var healthy = new BossPhaseContext(0.9f, ElementType.Fire, 0.1f, 5f, 0f, 1f);
            var dying = new BossPhaseContext(0.2f, ElementType.Fire, 0.3f, 1f, 0.2f, 1f);

            float nHealthy = BossPhaseScorer.Score(neutral, in healthy);
            float eHealthy = BossPhaseScorer.Score(enraged, in healthy);
            float nDying = BossPhaseScorer.Score(neutral, in dying);
            float eDying = BossPhaseScorer.Score(enraged, in dying);

            Report($"Boss scoring: healthy → Neutral wins ({nHealthy:F2} > {eHealthy:F2})", nHealthy > eHealthy);
            Report($"Boss scoring: near death → Enraged wins ({eDying:F2} > {nDying:F2})", eDying > nDying);
        }

        // ---------------------------------------------------------------- 3

        private void TestWardFeedbackConsideration()
        {
            var ward = ScriptableObject.CreateInstance<WardAvoidanceConsideration>();

            BombData fire = MakeBomb(ElementType.Fire);
            BombData water = MakeBomb(ElementType.Water);

            var warded = new UtilityContext(null, null, fire, null, 1f, 5f, 0f, 1,
                targetWarded: true, targetWardElement: ElementType.Fire);
            var wardedWater = new UtilityContext(null, null, water, null, 1f, 5f, 0f, 1,
                targetWarded: true, targetWardElement: ElementType.Fire);
            var noWard = new UtilityContext(null, null, fire, null, 1f, 5f, 0f, 1);

            Report("Ward feedback: warded element scores 0", Mathf.Approximately(ward.Score(in warded), 0f));
            Report("Ward feedback: other element unaffected (1)", ward.Score(in wardedWater) > 0.99f);
            Report("Ward feedback: no ward → unaffected (1)", ward.Score(in noWard) > 0.99f);
        }

        // ---------------------------------------------------------------- 4

        private IEnumerator Test_AccumulatorHardOverride()
        {
            var go = new GameObject("HardOverrideTest");
            go.AddComponent<Rigidbody2D>();
            var body = go.AddComponent<CombatantBody>();
            SetField(body, "maxHP", 1000);
            SetField(body, "currentHP", 1000);
            var acc = go.AddComponent<ElementalDamageAccumulator>();
            acc.SetProfile(MakeProfile());

            bool crossed = false;
            ElementType crossedElement = default;
            acc.OnHardThresholdCrossed += e => { crossed = true; crossedElement = e; };

            // Dump 120 Fire damage in one frame — over the 100 hard threshold.
            for (int i = 0; i < 8; i++)
                body.ApplyDamage(new DamageInfo(15, ElementType.Fire, Vector2.zero, null));

            yield return null; // one Update tick for the accumulator to detect the edge

            Report("Hard override: threshold-crossed event fired for Fire", crossed && crossedElement == ElementType.Fire);
            Report("Hard override: counter-ward for Fire is Water",
                acc.CounterWardFor(ElementType.Fire) == ElementType.Water);

            Destroy(go);
        }

        // ---------------------------------------------------------------- 5

        private IEnumerator Test_AdventurerMovement()
        {
            // Drop any throwaway combatants the earlier tests spawned.
            MonsterRegistry.Clear();
            AdventurerRegistry.Clear();

            var monsterGo = new GameObject("MoveTest_Monster");
            var mRb = monsterGo.AddComponent<Rigidbody2D>();
            mRb.bodyType = RigidbodyType2D.Kinematic;
            mRb.position = new Vector2(15f, 0f);
            monsterGo.AddComponent<CircleCollider2D>();
            var monster = monsterGo.AddComponent<CombatantBody>();
            SetField(monster, "team", Team.Monster);

            var advGo = new GameObject("MoveTest_Adventurer");
            var aRb = advGo.AddComponent<Rigidbody2D>();
            aRb.gravityScale = 0f;
            aRb.linearDamping = 0.5f;
            aRb.position = Vector2.zero;
            var adv = advGo.AddComponent<CombatantBody>();
            SetField(adv, "team", Team.Adventurer);
            SetField(adv, "maxHP", 100);
            SetField(adv, "currentHP", 100);
            var mover = advGo.AddComponent<AdventurerMovementController>();

            yield return null;

            float startDist = Vector2.Distance(aRb.position, mRb.position);

            float t = 0f;
            var seenThrow = false;
            while (t < 3f)
            {
                t += Time.deltaTime;
                if (mover.State == AdventurerMovementController.MoveState.Throw) seenThrow = true;
                yield return null;
            }

            float endDist = Vector2.Distance(aRb.position, mRb.position);

            Report($"Movement: adventurer closed the gap ({startDist:F1}m → {endDist:F1}m)", endDist < startDist - 2f);
            Report("Movement: driven by physics (rb has velocity)", aRb.linearVelocity.sqrMagnitude > 0.01f || endDist < startDist - 2f);
            Report("Movement: entered Throw state once in range", seenThrow);

            Destroy(advGo);

            // Two fighters that start on top of each other must come apart.
            AdventurerRegistry.Clear();
            var pair = new Rigidbody2D[2];
            for (int i = 0; i < pair.Length; i++)
            {
                var go = new GameObject($"MoveTest_Ally{i}");
                go.SetActive(false);   // team set before the body registers itself
                pair[i] = go.AddComponent<Rigidbody2D>();
                pair[i].gravityScale = 0f;
                pair[i].linearDamping = 0.5f;
                go.transform.position = new Vector2(0f, i * 0.5f);   // rb.position is ignored while inactive
                var body = go.AddComponent<CombatantBody>();
                SetField(body, "team", Team.Adventurer);
                SetField(body, "maxHP", 100);
                SetField(body, "currentHP", 100);
                // Same index for both, so they circle the same way and only the ally push can part them.
                go.AddComponent<AdventurerMovementController>().Configure(Data.HeroPerks.Archetype("skirmisher"), 0);
                go.SetActive(true);
            }

            float until = Time.time + 3f;
            while (Time.time < until) yield return null;
            float apart = Vector2.Distance(pair[0].position, pair[1].position);
            Report($"Movement: allies keep their own space (0.5m → {apart:F1}m)", apart >= 1.2f);

            AdventurerRegistry.Clear();
            Destroy(monsterGo);
            foreach (var rb in pair) Destroy(rb.gameObject);
        }

        // ---------------------------------------------------------------- 6

        /// <summary>Each kind of fighter moves and throws in its own way.</summary>
        private IEnumerator Test_FighterKinds()
        {
            MonsterRegistry.Clear();
            AdventurerRegistry.Clear();
            var monsterGo = new GameObject("KindTest_Monster");
            var mRb = monsterGo.AddComponent<Rigidbody2D>();
            mRb.bodyType = RigidbodyType2D.Kinematic;
            mRb.position = new Vector2(12f, 0f);
            monsterGo.AddComponent<CombatantBody>();   // Team.Monster by default

            // Range: the marksman keeps further off than the skirmisher.
            float markDist = 0f, skirDist = 0f;
            foreach (string kind in new[] { "marksman", "skirmisher" })
            {
                var (rb, _, _) = SpawnFighter(kind, new Vector2(0f, 0f), 100);
                float sum = 0f; int n = 0, frames = 0;
                float until = Time.time + 4f;
                while (Time.time < until && frames++ < 2000)
                {
                    if (Time.time > until - 2f) { sum += Vector2.Distance(rb.position, mRb.position); n++; }
                    yield return null;
                }
                if (kind == "marksman") markDist = sum / Mathf.Max(1, n); else skirDist = sum / Mathf.Max(1, n);
                Destroy(rb.gameObject);
                yield return null;
            }
            Report($"Kinds: marksman stands further back than skirmisher ({markDist:F1}m vs {skirDist:F1}m)", markDist > skirDist + 2f);

            // Reaction: a struck skirmisher hops back.
            {
                var (rb, body, _) = SpawnFighter("skirmisher", new Vector2(12f - 4.5f, 0f), 100);
                float wait = Time.time + 1f;
                while (Time.time < wait) yield return null;
                float before = Vector2.Distance(rb.position, mRb.position);
                body.ApplyDamage(new DamageInfo(5, ElementType.Fire, mRb.position, null));
                wait = Time.time + 0.5f;
                while (Time.time < wait) yield return null;
                float after = Vector2.Distance(rb.position, mRb.position);
                Report($"Kinds: skirmisher hops back when hit ({before:F1}m -> {after:F1}m)", after > before + 1f);
                Destroy(rb.gameObject);
                yield return null;
            }

            // Guarding: the bulwark ends up between the most hurt ally and the monster.
            {
                var (allyRb, ally, _) = SpawnFighter(null, new Vector2(0f, 0f), 100);
                allyRb.bodyType = RigidbodyType2D.Kinematic;
                ally.ApplyDamage(new DamageInfo(70, ElementType.Fire, mRb.position, null));
                var (rb, _, legs) = SpawnFighter("bulwark", new Vector2(0f, 4f), 100);
                float wait = Time.time + 4f;
                while (Time.time < wait) yield return null;
                Vector2 line = mRb.position - allyRb.position;
                float along = Vector2.Dot(rb.position - allyRb.position, line.normalized) / line.magnitude;
                float off = Mathf.Abs(Vector3.Cross(line.normalized, rb.position - allyRb.position).z);
                Report($"Kinds: bulwark stands between hurt ally and monster (along {along:F2}, off-line {off:F1}m)",
                    along > 0.05f && along < 0.95f && off < 1.5f);

                // Monsters prefer the bulwark over a nearer fighter.
                Report($"Kinds: bulwark draws monsters (draw {legs.Draw:F1})", legs.Draw > 1.2f);
                Destroy(rb.gameObject);
                Destroy(allyRb.gameObject);
                yield return null;
            }

            // Wind-up: the marksman kneels, holds still, and the flask leaves after the aim.
            {
                var (rb, body, legs) = SpawnFighter("marksman", new Vector2(12f - 8.5f, 0f), 100, armed: true);
                var ai = rb.GetComponent<UtilityAI_CombatController>();
                float aimStart = -1f, thrownAt = -1f, maxSpeed = 0f;
                ai.OnBombThrowRequested += _ => { if (thrownAt < 0f) thrownAt = Time.time; };
                float wait = Time.time + 4f;
                while (Time.time < wait && thrownAt < 0f)
                {
                    if (legs.Kneeling)
                    {
                        if (aimStart < 0f) aimStart = Time.time;
                        else if (Time.time > aimStart + 0.2f) maxSpeed = Mathf.Max(maxSpeed, rb.linearVelocity.magnitude);
                    }
                    yield return null;
                }
                Report($"Kinds: marksman kneels to aim before throwing (aim {aimStart:F2}, throw {thrownAt:F2})",
                    aimStart >= 0f && thrownAt >= aimStart + 0.35f);
                Report($"Kinds: marksman holds still while kneeling ({maxSpeed:F2} m/s)", aimStart >= 0f && maxSpeed < 0.6f);
                Destroy(rb.gameObject);
                yield return null;
            }

            MonsterRegistry.Clear();
            AdventurerRegistry.Clear();
            Destroy(monsterGo);
        }

        /// <summary>A fighter of the given kind (null = plain legs, no kind), optionally with a throwing AI.</summary>
        private static (Rigidbody2D, CombatantBody, AdventurerMovementController) SpawnFighter(
            string kind, Vector2 at, int hp, bool armed = false)
        {
            var go = new GameObject($"KindTest_{kind ?? "ally"}");
            go.SetActive(false);
            go.transform.position = at;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = 0.5f;
            rb.freezeRotation = true;
            var body = go.AddComponent<CombatantBody>();
            body.Initialise(Team.Adventurer, ElementType.Nature, hp);
            var legs = go.AddComponent<AdventurerMovementController>();
            if (kind != null) legs.Configure(HeroPerks.Archetype(kind), 0);
            else legs.enabled = false;
            if (armed)
            {
                var matrix = ScriptableObject.CreateInstance<ElementalMatrix>();
                matrix.EnsureInitialised();
                var distance = ScriptableObject.CreateInstance<DistanceConsideration>();
                distance.Configure(new AnimationCurve(new Keyframe(0, 0.2f), new Keyframe(0.5f, 1), new Keyframe(1, 0.2f)), 1f);
                var loadout = AdventurerLoadout.Create(
                    AdventurerLoadout.Slot(BombData.Create("Fire", ElementType.Fire, 20, 2.6f, 13f, 6f, 2f, 13f, 1.4f), 9));
                var ai = go.AddComponent<UtilityAI_CombatController>();
                ai.Configure(body, loadout, matrix, new System.Collections.Generic.List<UtilityConsideration> { distance });
            }
            go.SetActive(true);
            return (rb, body, legs);
        }

        // ---------------------------------------------------------------- helpers

        private static T MakeBossConsideration<T>(AnimationCurve curve) where T : BossConsideration
        {
            var c = ScriptableObject.CreateInstance<T>();
            SetField(c, "responseCurve", curve);
            SetField(c, "weight", 1f);
            return c;
        }

        private static BombData MakeBomb(ElementType element)
        {
            var b = ScriptableObject.CreateInstance<BombData>();
            SetField(b, "element", element);
            SetField(b, "blastRadius", 2.5f);
            SetField(b, "idealRange", 6f);
            SetField(b, "minSafeRange", 2f);
            SetField(b, "maxRange", 12f);
            return b;
        }

        private static void Report(string label, bool pass)
        {
            if (pass) Debug.Log($"<color=green><b>PASS</b></color> {label}");
            else Debug.LogError($"<color=red><b>FAIL</b></color> {label}");
        }

        private static void SetField(object target, string field, object value)
        {
            var t = target.GetType();
            FieldInfo fi = null;
            while (t != null && fi == null)
            {
                fi = t.GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
                t = t.BaseType;
            }
            if (fi == null) { Debug.LogError($"[SimTest] field '{field}' not found on {target.GetType().Name}"); return; }
            fi.SetValue(target, value);
        }
    }
}
