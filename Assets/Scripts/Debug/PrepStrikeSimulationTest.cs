using System.Collections;
using UnityEngine;
using AlchemistsArsenal.Crafting;
using AlchemistsArsenal.PhysicsKit;

namespace AlchemistsArsenal.DebugTools
{
    /// <summary>
    /// The pestle's strike speed has one source. <see cref="PrepBench.FallSpeed"/> is what
    /// the dial predicts; a real body of the pestle's own mass, drag and shape is dropped
    /// onto a plank and its measured impact (<see cref="Impact.Vertical"/>, what the ledger
    /// is written from) must agree within a tenth of a metre a second, from rest and from
    /// a release that is still rising.
    /// </summary>
    public class PrepStrikeSimulationTest : MonoBehaviour, ISimulationSuite
    {
        public bool Done { get; private set; }

        private int _pass, _fail;

        private const float Damping = 0.05f;   // the pestle's linearDamping in PrepBench.BuildPestle

        private void Start()
        {
            Debug.Log("<color=cyan><b>=== PREP STRIKE SIMULATION ===</b></color>");
            StartCoroutine(Run());
        }

        private void Check(bool ok, string what)
        {
            if (ok) { _pass++; Debug.Log($"<color=green>✔</color> {what}"); }
            else { _fail++; Debug.LogError($"❌ {what}"); }
        }

        /// <summary>A pile of loose leaves under the pestle: every blow is felt, however the leaves lie.</summary>
        private IEnumerator OntoLeaves()
        {
            const int Trials = 60, AtOnce = 20;
            int felt = 0;
            string missed = "";
            for (int first = 0; first < Trials; first += AtOnce)
            {
                var made = new System.Collections.Generic.List<GameObject>();
                var hits = new float[AtOnce];
                for (int k = 0; k < AtOnce; k++)
                {
                    int n = k;
                    float x = 600f + 8f * k;
                    hits[k] = -1f;
                    var bowl = new GameObject("StrikeTestBowl");
                    bowl.transform.position = new Vector3(x, 0f, 0f);
                    var edge = bowl.AddComponent<EdgeCollider2D>();
                    float sk = PrepBench.Shrink;   // the mortar is drawn at the bench's scale; the leaves keep theirs
                    edge.points = new[] { new Vector2(-1.2f, 1f) * sk, new Vector2(-0.8f, 0.2f) * sk, new Vector2(-0.3f, 0f) * sk, new Vector2(0.3f, 0f) * sk, new Vector2(0.8f, 0.2f) * sk, new Vector2(1.2f, 1f) * sk };
                    GameLayers.Assign(bowl, GameLayers.ShopStatic);
                    made.Add(bowl);
                    for (int i = 0; i < 3; i++)
                        made.Add(LeafBody.Create(null, "StrikeTestLeaf", new Vector2(x + 0.25f * Mathf.Sin((first + k) * 1.7f + i * 2.1f), 0.5f + 0.35f * i), null, 0.7f, 0.12f, 0.2f, 0, false, first + k + i).gameObject);
                    var body = new GameObject("StrikeTestPestle");
                    body.transform.position = new Vector3(x, 2f + (1.6f + 1.3f) * PrepBench.Shrink, 0f);
                    var rb = body.AddComponent<Rigidbody2D>();
                    rb.mass = 2f;
                    rb.linearDamping = Damping;
                    rb.freezeRotation = true;
                    rb.gravityScale = 0f;
                    body.AddComponent<CapsuleCollider2D>().size = PrepBench.PestleSize;
                    var sensor = body.AddComponent<ImpactSensor2D>();
                    sensor.Configure(GameLayers.ShopPropMask | GameLayers.ShopStaticMask, PrepBench.MinStrikeSpeed);
                    GameLayers.Assign(body, GameLayers.ShopProp);
                    sensor.OnImpact += (_, hit) => { if (hits[n] < 0f) hits[n] = hit.Vertical; };
                    made.Add(body);
                }
                yield return new WaitForSeconds(1.2f);   // the leaves come to rest
                foreach (var go in made) if (go.name == "StrikeTestPestle") go.GetComponent<Rigidbody2D>().gravityScale = 1f;
                yield return new WaitForSeconds(1.5f);
                for (int k = 0; k < AtOnce; k++)
                    if (hits[k] >= 4f * Mathf.Sqrt(PrepBench.Shrink)) felt++; else missed += $" {first + k}:{hits[k]:0.0}";
                foreach (var go in made) Destroy(go);
                yield return null;
            }
            Check(felt == Trials, $"strike: {felt} of {Trials} blows onto three loose leaves are felt at full speed (missed:{missed})");
        }

        /// <summary>
        /// Five leaves laid as the Prep bench lays them (<see cref="PrepBench.BuildLeaf"/> on its slots, gravity on,
        /// resting on a plank at the bench top): a click on the stem, the middle or the tip of a leaf, found on the
        /// leaf's real shape, takes that leaf, not its neighbour, whichever element sits in which slot. The old
        /// ranking (nearest body origin, stems only) mis-picked tips lying over a neighbour; the ranking kept here
        /// is the grabber's own Pick, which ranks by the collider under the pointer.
        /// </summary>
        private IEnumerator PickedLeafIsTheClickedOne()
        {
            int elements = System.Enum.GetValues(typeof(AlchemistsArsenal.Combat.ElementType)).Length;
            int slots = 5, wrong = 0, tried = 0;
            var origin = new Vector2(700f, 0f);
            var plank = new GameObject("PickTestPlank");
            plank.transform.position = origin + new Vector2(0f, PrepBench.BenchTopY);
            plank.AddComponent<EdgeCollider2D>().points = new[] { new Vector2(-6f, 0f), new Vector2(6f, 0f) };
            GameLayers.Assign(plank, GameLayers.ShopStatic);
            for (int shift = 0; shift < elements; shift++)
            {
                var made = new System.Collections.Generic.List<LeafBody>();
                var element = new System.Collections.Generic.Dictionary<Grabbable2D, int>();
                var grabber = new GameObject("PickTestGrabber").AddComponent<PointerGrabber>();
                grabber.Configure(null, GameLayers.ShopPropMask, 0.34f);   // the bench's own radius
                grabber.enabled = false;   // only Pick is under test, not the pointer
                for (int s = 0; s < slots; s++)
                {
                    int e = (s + shift) % elements;
                    var herb = Data.HerbData.Create("PickTest", (AlchemistsArsenal.Combat.ElementType)e, 2 + s % 2, s == 3);
                    LeafBody leaf = PrepBench.BuildLeaf(null, herb, origin + PrepBench.BowlSlotLocal((AlchemistsArsenal.Combat.ElementType)e, 0), s, null, out Grabbable2D grab, out Grabbable2D tipGrab);
                    element[grab] = e;
                    element[tipGrab] = e;
                    made.Add(leaf);
                }
                // A second leaf in one bowl, as the bench stacks them: it crowds that bowl's first leaf and must not steal its clicks.
                var extra = Data.HerbData.Create("PickTest", (AlchemistsArsenal.Combat.ElementType)shift, 2, false);
                LeafBody second = PrepBench.BuildLeaf(null, extra, origin + PrepBench.BowlSlotLocal((AlchemistsArsenal.Combat.ElementType)shift, 1), 9, null, out Grabbable2D g2, out Grabbable2D t2);
                element[g2] = shift;
                element[t2] = shift;
                made.Add(second);
                yield return new WaitForSeconds(1.5f);   // the leaves settle on the plank
                for (int s = 0; s < slots; s++)
                    foreach (float t in new[] { 0.1f, 0.35f, 0.5f, 0.65f, 0.9f })
                    {
                        Vector2 p = Vector2.Lerp(made[s].Stem.position, made[s].Tip.position, t);
                        Grabbable2D g = grabber.Pick(p);
                        tried++;
                        if (g == null || element[g] != (s + shift) % elements) wrong++;
                    }
                foreach (var l in made) { Destroy(l.Tip.gameObject); Destroy(l.gameObject); }
                Destroy(grabber.gameObject);
                yield return null;
            }
            Destroy(plank);
            Check(wrong == 0, $"pick: {tried - wrong} of {tried} clicks along a leaf take that leaf, whatever its neighbours are");
        }

        private IEnumerator Run()
        {
            yield return PickedLeafIsTheClickedOne();
            var plank = new GameObject("StrikeTestPlank");
            plank.transform.position = new Vector3(500f, 0f, 0f);
            var box = plank.AddComponent<BoxCollider2D>();
            box.size = new Vector2(4f, 0.4f);
            box.offset = new Vector2(0f, -0.2f);   // the top face is at y = 0

            foreach (float vyUp in new[] { 0f, 1.6f * Mathf.Sqrt(PrepBench.Shrink) })
            {
                foreach (float drop in new[] { 0.8f * PrepBench.Shrink, 1.5f * PrepBench.Shrink, 2.5f * PrepBench.Shrink, 3.5f * PrepBench.Shrink })
                {
                    float measured = -1f;
                    var body = new GameObject("StrikeTestPestle");
                    body.transform.position = new Vector3(500f, drop + PrepBench.PestleHalfLength, 0f);   // the capsule's foot is half its length below its middle
                    var rb = body.AddComponent<Rigidbody2D>();
                    rb.mass = 2f;
                    rb.linearDamping = Damping;
                    rb.freezeRotation = true;
                    rb.gravityScale = 0f;   // held in place until it is let go
                    var cap = body.AddComponent<CapsuleCollider2D>();
                    cap.size = PrepBench.PestleSize;
                    var sensor = body.AddComponent<ImpactSensor2D>();
                    sensor.Configure(~0, 0.1f);
                    sensor.OnImpact += (_, hit) => { if (measured < 0f) measured = hit.Vertical; };
                    yield return new WaitForFixedUpdate();   // placed; now let go, rising or not
                    rb.linearVelocity = new Vector2(0f, vyUp);
                    rb.gravityScale = 1f;

                    for (int i = 0; i < 300 && measured < 0f; i++) yield return new WaitForFixedUpdate();
                    float predicted = PrepBench.FallSpeed(drop, vyUp, Damping, Time.fixedDeltaTime);
                    Check(measured >= 0f && Mathf.Abs(measured - predicted) <= 0.1f,
                        $"strike: dropped {drop:0.0} m, rising at {vyUp:0.0} m/s: predicted {predicted:0.00}, hit at {measured:0.00} m/s");
                    Destroy(body);
                    yield return null;
                }
            }
            yield return OntoLeaves();
            Destroy(plank);
            Done = true;
            Debug.Log($"<color=cyan><b>=== DONE — {_pass} pass, {_fail} fail ===</b></color>");
        }
    }
}
