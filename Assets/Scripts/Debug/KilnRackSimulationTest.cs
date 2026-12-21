using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using AlchemistsArsenal.PhysicsKit;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Crafting;
using AlchemistsArsenal.Data;

namespace AlchemistsArsenal.DebugTools
{
    /// <summary>
    /// The Kiln rack and the container sprouted malt travels in: the baskets stand in a
    /// group centred on the rack (so the one a hand takes is where the spotlight points,
    /// and four fit on screen), and the sprouted malt has its own
    /// look, not the dry-seed sack.
    /// </summary>
    public class KilnRackSimulationTest : MonoBehaviour, ISimulationSuite
    {
        public bool Done { get; private set; }

        private int _pass, _fail;

        private void Start()
        {
            Debug.Log("<color=cyan><b>=== KILN RACK SIMULATION ===</b></color>");
            float single = KilnBench.RackSlotX(0, 1);
            bool clear = true, spaced = true;
            for (int count = 1; count <= 4; count++)
            {
                clear &= Mathf.Abs(KilnBench.RackSlotX(count - 1, count) - single) < 1e-4f;   // never nearer the kiln than one basket alone
                for (int i = 1; i < count; i++)
                    spaced &= Mathf.Abs(KilnBench.RackSlotX(i, count) - KilnBench.RackSlotX(i - 1, count) - KilnBench.RackSpacing) < 1e-4f;
            }
            Check(clear, "rack: the baskets line up to the left of the kiln, never into the fireplace");
            Check(spaced, "rack: the baskets stand evenly apart");

            BasketChecks();

            // The basket: empty until the seeds go in, then it grows, and it is empty again for the next jar.
            Check(SteepBench.BasketGrowth(0f, true) == 0 && SteepBench.BasketGrowth(99f, true) == 0, "basket: empty before the seeds go in and after it is taken");
            Check(SteepBench.BasketSprout(0f, false) == 1 && SteepBench.BasketSprout(1f, false) == 2 && SteepBench.BasketSprout(1.5f, false) == 3
                && SteepBench.BasketSprout(2.1f, false) == 0 && SteepBench.BasketSprout(0.5f, true) == 0, "basket: the leaves grow out of the seeds in three steps over 2 s, then show whole");
            Check(SteepBench.BasketGrowth(0f, false) == 3 && SteepBench.BasketGrowth(5f, false) == 3, "basket: the sprouts show as fresh leaves from the start, never back to seeds");
            Color32[] empty = Read(MaltArt.BasketBack());
            Check(Sprouts(empty) == 0, $"art: the empty basket shows nothing green ({Sprouts(empty)} pixels)");
            Check(Differ(Read(MaltArt.Leaf(Combat.ElementType.Fire, false)), Read(MaltArt.Leaf(Combat.ElementType.Fire, true))) > 0.2f, "art: a dried leaf does not look like a fresh one");

            // The kiln charges "gone cool" only after it has been warm.
            Check(!KilnBench.CoolChargeDue(false, 10f, 5f), "kiln: still heating from cold is not 'gone cool'");
            Check(KilnBench.CoolChargeDue(true, 10f, 5f), "kiln: cooling after it was warm still costs");
            Check(!KilnBench.CoolChargeDue(true, 3f, 5f), "kiln: nothing is charged in the first 4 s");

            // Out of logs from a cold kiln: slow hands on split crates still dry the leaves.
            foreach (float hands in new[] { 0.5f, 1.5f, 3f })
                Check(DryingOnCrates(hands) < 60f, $"kiln: with no logs left, {hands:0.0} s a log, split crates dry the leaves ({DryingOnCrates(hands):0} s)");

            LeafIdentity();
            LeavesStay();
            Done = true;
            Debug.Log($"<color=cyan><b>=== DONE — {_pass} pass, {_fail} fail ===</b></color>");
        }

        /// <summary>The basket holds the planted leaves inside it, at several depths between its back and its rim, and the same pictures the tray uses.</summary>
        private void BasketChecks()
        {
            var kinds = new List<Combat.ElementType> { Combat.ElementType.Water, Combat.ElementType.Fire, Combat.ElementType.Nature, Combat.ElementType.Fire, Combat.ElementType.Poison };
            var root = new GameObject("BasketTest");
            BasketView view = BasketView.Create(root.transform, 0, 1f);
            view.Show(kinds, 3);
            bool same = view.Shown == kinds.Count, inside = true, between = true, apart = true;
            var depths = new HashSet<int>();
            Bounds b = view.Back.sprite.bounds;
            for (int i = 0; i < kinds.Count; i++)
            {
                SpriteRenderer it = view.Items[i];
                same &= it.sprite == MaltArt.Leaf(kinds[i], false);
                Vector3 at = it.transform.localPosition;
                inside &= at.x > b.min.x && at.x < b.max.x && at.y > b.min.y && at.y < b.max.y;
                between &= it.sortingOrder > view.Back.sortingOrder && it.sortingOrder < view.Rim.sortingOrder;
                depths.Add(it.sortingOrder);
                for (int j = 0; j < i; j++) apart &= Vector3.Distance(at, view.Items[j].transform.localPosition) > 0.05f;
            }
            Check(same, "basket: it holds the planted kinds, drawn with the same leaf pictures the tray uses");
            Check(inside && apart, "basket: the leaves lie inside it, none on top of another");
            Check(between && depths.Count >= 3, $"basket: the leaves sit between its back and its rim at {depths.Count} depths");
            view.Show(kinds, 3, true);
            bool dried = true;
            for (int i = 0; i < kinds.Count; i++) dried &= view.Items[i].sprite == MaltArt.Leaf(kinds[i], true);
            Check(dried, "basket: dried, the very same leaves, kiln-dried");
            view.Show(kinds, 0);
            Check(view.Shown == 0 && !view.Items[0].enabled, "basket: empty before the seeds go in");
            Destroy(root);

            Check(KilnBench.UnevenCharge(false) == Data.QualityBudget.KilnUneven && Data.QualityBudget.KilnUneven > 0 && KilnBench.UnevenCharge(true) == 0, "kiln: a tray never shaken costs a little, a shaken one nothing");
            Check(KilnBench.ShakeStroke(1.2f, 0.2f) && !KilnBench.ShakeStroke(1.2f, 1.2f) && !KilnBench.ShakeStroke(0.4f, -0.4f), "kiln: one stroke out and back shakes the tray; a short or one-way drag does not");
        }

        /// <summary>The plants planted are the plants on the tray, in order and count; with none recorded the recipe's steps decide.</summary>
        private void LeafIdentity()
        {
            var E = Combat.ElementType.Fire;
            var order = new Systems.ActiveOrder("t", "t", E);
            var planted = new List<Combat.ElementType> { Combat.ElementType.Water, Combat.ElementType.Fire };
            var jar = new List<Grain>
            {
                new Grain { Kind = Combat.ElementType.Poison },
                new Grain { Kind = Combat.ElementType.Arcane, Husk = true },
                new Grain { Kind = Combat.ElementType.Nature },
            };
            order.leafKinds = SteepBench.LeafKinds(planted, jar, 4);
            var want = new[] { Combat.ElementType.Water, Combat.ElementType.Fire, Combat.ElementType.Poison, Combat.ElementType.Nature };
            bool same = order.leafKinds.Count == want.Length;
            for (int i = 0; same && i < want.Length; i++) same &= MaltShared.LeafKind(order, i) == want[i];
            Check(same, "leaf identity: the kinds planted (husks left out) are the kinds on the tray, in order and count");

            order.leafKinds = new List<Combat.ElementType>();
            bool fallback = true;
            for (int i = 0; i < 6; i++) fallback &= MaltShared.LeafKind(order, i) == MaltShared.KindOf(order, i);
            Check(fallback, "leaf identity: with no kinds recorded the tray falls back to the recipe's steps");
        }

        private static int Alive(List<LeafBody> leaves)
        {
            int n = 0;
            foreach (LeafBody l in leaves) if (l != null && l.gameObject.activeInHierarchy) n++;
            return n;
        }

        /// <summary>Leaves shoved off either end of the tray are never lost, never moved for them, and come to rest on a surface.</summary>
        private void LeavesStay()
        {
            // Stepped here in a scene of its own: the checks object is gone two frames after it starts.
            Scene scene = SceneManager.CreateScene("KilnLeaves", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            PhysicsScene2D world = scene.GetPhysicsScene2D();
            var root = new GameObject("KilnLeafTest");
            SceneManager.MoveGameObjectToScene(root, scene);
            Vector2 origin = root.transform.position;
            var plank = new GameObject("Plank");
            plank.transform.SetParent(root.transform, false);
            KilnBench.AddBenchTop(plank);
            KilnBench.BuildTray(root.transform, origin);

            Vector2 left = KilnBench.KilnPoint(origin, 2.5f, MaltArt.KilnTrayY), right = KilnBench.KilnPoint(origin, 41.5f, MaltArt.KilnTrayY);
            float trayY = left.y;
            var leaves = new List<LeafBody>();
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(left.x + 0.8f, right.x - 0.8f, i / 5f);
                leaves.Add(LeafBody.Create(root.transform, "KilnTestLeaf", new Vector2(x, trayY + 0.15f), null, 0.82f, 0.07f, 0.07f, 0, false, i));
            }
            world.Simulate(Time.fixedDeltaTime);
            leaves[0].Push(new Vector2(-6f, 1f));    // off the left end
            leaves[1].Push(new Vector2(-2.5f, 0f));
            leaves[4].Push(new Vector2(2.5f, 0f));
            leaves[5].Push(new Vector2(6f, 1f));     // off the right end

            bool never = true;
            for (float t = 0f; t < 10f; t += Time.fixedDeltaTime)
            {
                // The bench's own keep-on-tray step, the same code its FixedUpdate runs (nothing held).
                KilnBench.KeepOnTray(leaves, null, Time.fixedDeltaTime, KilnBench.KilnPoint(origin, 7f, 0f).x, KilnBench.KilnPoint(origin, 37f, 0f).x, trayY);
                world.Simulate(Time.fixedDeltaTime);
                never &= Alive(leaves) == leaves.Count;
            }
            Check(never, "kiln leaves: the number of leaves never drops while they are pushed about");

            // The counter itself can fail: a leaf destroyed under it is seen.
            var spare = LeafBody.Create(root.transform, "KilnSpareLeaf", new Vector2(origin.x, trayY + 1f), null, 0.82f, 0.07f, 0.07f, 0, false, 9);
            var pair = new List<LeafBody> { leaves[0], spare };
            int before = Alive(pair);
            DestroyImmediate(spare.gameObject);
            Check(before == 2 && Alive(pair) == 1, "kiln leaves: the counter notices a destroyed leaf");
            int sane = 0;
            foreach (LeafBody l in leaves)
                if (l != null && l.Centre.y > origin.y - 0.05f && l.Centre.y < trayY + 0.8f && Mathf.Abs(l.Centre.x - origin.x) < 6.2f && l.Stem.linearVelocity.magnitude < 0.5f) sane++;
            Check(sane == leaves.Count, $"kiln leaves: all {leaves.Count} rest on the tray or the bench after 10 s ({sane} do)");

            // One shake throws every leaf up and turns it over.
            KilnBench.ShakeLeaves(leaves, 1f);
            world.Simulate(Time.fixedDeltaTime);
            int thrown = 0;
            foreach (LeafBody l in leaves)
                if (l.Stem.linearVelocity.y > 0.5f && Mathf.Abs(l.Tip.angularVelocity) > 50f) thrown++;
            Check(thrown == leaves.Count, $"kiln shake: every leaf is thrown up and spinning over ({thrown} of {leaves.Count})");
            SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Seconds to dry a batch from an empty pile, taking <paramref name="hands"/> seconds to carry each log; 90 if it never does.</summary>
        private static float DryingOnCrates(float hands)
        {
            const float dt = 0.02f;
            var run = new RunState { logs = 0 };
            var logs = new System.Collections.Generic.List<float>();
            float heat = 0.12f, dried = 0f, split = 0f, carry = 0f, t = 0f;
            for (; t < 90f && dried < KilnBench.KilnSeconds; t += dt)
            {
                split = run.logs <= 0 ? split + dt : 0f;
                if (split >= LogStock.SplitSeconds) { split = 0f; LogStock.Split(run); }
                carry = run.logs > 0 ? carry + dt : 0f;
                if (carry >= hands && LogStock.Take(run)) { carry = 0f; logs.Add(KilnBench.LogBurnSeconds); }
                heat = KilnBench.Warm(heat, KilnBench.Burn(logs, dt), dt);
                if (heat >= KilnBench.HeatLow) dried += dt;
            }
            return t;
        }

        private void Check(bool ok, string what)
        {
            if (ok) { _pass++; Debug.Log($"<color=green>✔</color> {what}"); }
            else { _fail++; Debug.LogError($"❌ {what}"); }
        }

        /// <summary>A sprite's pixels. Baked sprites are not readable, so it is drawn through a render texture.</summary>
        private static Color32[] Read(Sprite s)
        {
            Texture tex = s.texture;
            int w = tex.width, h = tex.height;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] px = read.GetPixels32();
            Destroy(read);
            return px;
        }

        /// <summary>The share of pixels that differ visibly (colour or whether they are drawn at all).</summary>
        private static float Differ(Color32[] a, Color32[] b)
        {
            if (a.Length != b.Length) return 1f;
            int n = 0;
            for (int i = 0; i < a.Length; i++)
            {
                bool drawnA = a[i].a > 128, drawnB = b[i].a > 128;
                if (drawnA != drawnB || (drawnA && (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b)) > 40)) n++;
            }
            return n / (float)a.Length;
        }

        /// <summary>Pixels of fresh green: a rootlet.</summary>
        private static int Sprouts(Color32[] px)
        {
            int n = 0;
            foreach (Color32 c in px) if (c.a > 128 && c.g > c.r + 12 && c.g > c.b + 40) n++;
            return n;
        }
    }
}
