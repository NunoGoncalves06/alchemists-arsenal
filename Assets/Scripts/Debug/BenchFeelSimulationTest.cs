using UnityEngine;
using UnityEngine.SceneManagement;
using AlchemistsArsenal.UI;

namespace AlchemistsArsenal.DebugTools
{
    /// <summary>
    /// The rules behind how the benches read: the spotlight's round soft edge, the shop cards'
    /// composition, the wrong-way warning, the cauldron's fire, the Steep turn window and the
    /// vat's fill bar. Pure functions only; the live benches are checked by the playtest.
    /// </summary>
    public class BenchFeelSimulationTest : MonoBehaviour, ISimulationSuite
    {
        public bool Done { get; private set; }

        private int _pass, _fail;

        private void Start()
        {
            Debug.Log("<color=cyan><b>=== BENCH FEEL SIMULATION ===</b></color>");
            TestSpotlight();
            TestShopCards();
            TestWrongWay();
            TestFire();
            TestSprouting();
            TestVatBar();
            TestSeedPile();
            TestSeedsSettleIn();
            TestHuskBin();
            TestVatChurn();
            TestLeafAir();
            TestLogFeeder();
            TestFightSpeeds();
            TestFillSlit();
            TestPressScrew();
            Done = true;
            Debug.Log($"<color=cyan><b>=== DONE — {_pass} pass, {_fail} fail ===</b></color>");
        }

        private void Check(bool ok, string what)
        {
            if (ok) { _pass++; Debug.Log($"<color=green>✔</color> {what}"); }
            else { _fail++; Debug.LogError($"❌ {what}"); }
        }

        /// <summary>The flask's fill slit: hidden unless it is being filled, fading in and out, and no see-through view of the brew anywhere.</summary>
        private void TestFillSlit()
        {
            var root = new GameObject("SlitTest");
            var v = Crafting.BottleView.Create(root.transform, 1f, 0);
            v.Graduate(f => Art.ShopArt.FlaskLevelRow(f * Art.ShopArt.FlaskBulbVolumePx), Crafting.BottlingBench.TargetLow, Crafting.BottlingBench.TargetHigh);
            int row = Art.ShopArt.FlaskLevelRow(0.6f * Art.ShopArt.FlaskBulbVolumePx);
            for (int i = 0; i < 30; i++) v.Draw(row, Color.red, false, false, 0.02f);
            Check(!v.ShowsInside && v.Open == 0f, "slit: a flask nobody is filling shows no slit");
            v.Draw(row, Color.red, true, true, 0.1f);
            bool gradual = Core.SettingsService.ReduceMotion || (v.Open > 0f && v.Open < 1f);
            for (int i = 0; i < 20; i++) v.Draw(row, Color.red, true, true, 0.05f);
            Check(gradual && v.ShowsInside && v.Open >= 1f, "slit: it fades in, not at once, while the flask is filled");
            for (int i = 0; i < 20; i++) v.Draw(row, Color.red, false, false, 0.05f);
            Check(!v.ShowsInside, "slit: once the filling stops it fades out and the flask is solid again");
            Destroy(root);

            Check(Resources.Load<TextAsset>(Art.Look.Folder + "bottle_xray_rookie") == null && Resources.Load<TextAsset>("Art/bottle_xray_rookie") == null,
                "slit: no X-ray picture is left to load");
#if UNITY_EDITOR
            string dir = System.IO.Path.Combine(Application.dataPath, "Scripts");
            string xray = null;
            foreach (string f in new[] { "Crafting/BottleView.cs", "Crafting/BottlingBench.cs", "Data/FlaskStyles.cs", "Art/ShopArt.cs" })
            {
                string path = System.IO.Path.Combine(dir, f);
                if (System.IO.File.Exists(path) && System.IO.File.ReadAllText(path).ToLowerInvariant().Contains("bottle_" + "xray")) xray = f;
            }
            Check(xray == null, $"slit: no X-ray key is referenced ({xray ?? "none"})");
#endif
        }

        /// <summary>The press screw on its hinge: a steady hand's torque runs it at full flow, a rushed one floods, let go it stops, the motor turns it alone.</summary>
        private void TestPressScrew()
        {
            Scene scene = SceneManager.CreateScene("PressScrew", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            PhysicsScene2D world = scene.GetPhysicsScene2D();
            var root = new GameObject("Press");
            SceneManager.MoveGameObjectToScene(root, scene);
            var (body, hinge) = Crafting.BottlingBench.BuildScrewBody(root.transform, new Vector2(3f, 2f));
            Vector2 axis = body.position;
            float full = Crafting.BottlingBench.FullTurn, dregs = Crafting.BottlingBench.DregsTurn, steadyPace = full * 0.85f;
            float Run(float seconds, float hand, bool self)
            {
                for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
                {
                    Crafting.BottlingBench.TurnScrew(body, hinge, hand, self);
                    world.Simulate(Time.fixedDeltaTime);
                }
                return Mathf.Abs(body.angularVelocity);
            }
            float steady = Run(2f, steadyPace, false);
            Check(Mathf.Abs(steady - steadyPace) < 15f && steady < dregs, $"press: a steady hand's torque turns the screw at {steady:0} deg/s, full flow and no dregs");
            float rushed = Run(2f, dregs * 1.3f, false);
            Check(rushed > dregs, $"press: a rushed hand turns it at {rushed:0} deg/s, past {dregs:0}, and floods");
            float rest = Run(1f, 0f, false);
            Check(rest < 1f, $"press: let go, drag and the thread's friction stop it ({rest:0.0} deg/s)");
            float self = Run(2f, 0f, true);
            Check(Mathf.Abs(self - steadyPace) < 15f, $"press: the self-turning screw's motor runs it at {self:0} deg/s");
            Check(Vector2.Distance(body.position, axis) < 0.01f, "press: the hinge holds the screw on its axis");
            SceneManager.UnloadSceneAsync(scene);
        }

        private void TestSprouting()
        {
            float g = Crafting.SteepBench.GerminateSeconds, from = Crafting.SteepBench.TurnFrom, by = Crafting.SteepBench.TurnBy;
            Check(g >= 9f && g <= 11f, $"sprouting: the sprout takes about ten seconds ({g:0.0} s)");
            Check(from * g >= 3.5f, $"sprouting: there is time to see it coming before the window opens ({from * g:0.0} s)");
            Check((by - from) * g >= 4f, $"sprouting: the window to turn the bed is long enough to hit ({(by - from) * g:0.0} s)");
            Check((1f - by) * g >= 1f, $"sprouting: the bed mats before it is done, with a second to spare ({(1f - by) * g:0.0} s)");
        }

        private void TestVatBar()
        {
            int target = Data.QualityBudget.GrainTarget, slack = Data.QualityBudget.GrainSlack;
            var bare = Crafting.SteepBench.FillGauge(vat: false);
            Check(Mathf.Approximately(bare.full, target * 1.6f)
                  && Mathf.Approximately(bare.bandMin01, (target - slack) / (target * 1.6f))
                  && Mathf.Approximately(bare.bandMax01, (target + slack * 2f) / (target * 1.6f)),
                "vat bar: a bare jar's gauge is as it always was");
            var vat = Crafting.SteepBench.FillGauge(vat: true);
            Check(Mathf.Approximately(vat.full, target), $"vat bar: the bar runs from nothing to the {target} grains the machine needs");
            Check(Mathf.Approximately(vat.bandMax01, 1f), "vat bar: the green box ends at the end of the bar");
            Check(vat.bandMax01 - vat.bandMin01 > 0f && vat.bandMax01 - vat.bandMin01 <= 0.15f, $"vat bar: the green box is small ({vat.bandMax01 - vat.bandMin01:P0} of the bar)");
        }

        private void TestFire()
        {
            Check(Crafting.CauldronView.FireBurns(brewFinished: false, anotherWaiting: false), "fire: a pot with a brew to do is lit");
            Check(Crafting.CauldronView.FireBurns(brewFinished: false, anotherWaiting: true), "fire: a pot with more waiting is lit");
            Check(!Crafting.CauldronView.FireBurns(brewFinished: true, anotherWaiting: false), "fire: a finished pot with nothing waiting goes out");
            Check(Crafting.CauldronView.FireBurns(brewFinished: true, anotherWaiting: true), "fire: a finished pot relights when another recipe waits");
        }

        private void TestWrongWay()
        {
            var w = new Crafting.WrongWayWarning();
            for (int i = 0; i < 9; i++) w.Tick(true, 0.1f);
            Check(!w.Visible, "wrong way: 0.9 s of it is not yet worth a warning");
            for (int i = 0; i < 2; i++) w.Tick(true, 0.1f);
            Check(w.Visible, "wrong way: more than a second of it shows the warning");
            w.Tick(false, 0.02f);
            Check(!w.Visible, "wrong way: the warning is gone the moment the spoon is right again");
            for (int i = 0; i < 9; i++) w.Tick(true, 0.1f);
            Check(!w.Visible, "wrong way: after a right stretch the second starts again from nothing");

            w.Tick(true, 0.3f);
            float lo = 1f, hi = 0f;
            for (int i = 0; i < 10; i++) { w.Tick(true, 0.1f); lo = Mathf.Min(lo, w.Blink01); hi = Mathf.Max(hi, w.Blink01); }
            Check(lo < 0.2f && hi > 0.8f, $"wrong way: the warning blinks ({lo:0.00} to {hi:0.00})");
            Check(Crafting.WrongWayWarning.Text.Split(' ').Length <= 4, $"wrong way: the warning is four words or fewer (\"{Crafting.WrongWayWarning.Text}\")");
        }

        private void TestShopCards()
        {
            var box = new Vector2(200f, 160f);
            bool centred = true, inside = true, kept = true;
            foreach (var content in new[] { new Rect(-4f, -1f, 8f, 2f), new Rect(-1f, -4f, 2f, 8f), new Rect(1f, 2f, 4f, 4f) })
            {
                var (scale, offset) = ShopPreview.Fit(content, box);
                Vector2 mid = content.center * scale + offset;
                centred &= mid.magnitude < 0.01f;
                inside &= content.width * scale <= box.x * 0.96f + 0.01f && content.height * scale <= box.y * 0.96f + 0.01f;
                kept &= scale > 0f && (content.width * scale >= box.x * 0.8f || content.height * scale >= box.y * 0.8f);   // as big as fits
            }
            Check(centred, "cards: a picture is centred in its card");
            Check(inside, "cards: a picture sits inside its card with a margin");
            Check(kept, "cards: a picture is as large as the card allows, at one scale for every layer");
        }

        /// <summary>
        /// Seeds poured into the real jar (its glass and water) pile up the way seeds do: each at rest on
        /// the floor or on others, none inside another, none through the glass, none still twitching. Then
        /// they swell and sprout in place, and the pile must hold just as well. A few and a jarful.
        /// </summary>
        private void TestSeedPile()
        {
            foreach (int count in new[] { 6, 18, 24, 80 })
            {
                Scene scene = SceneManager.CreateScene("SeedPile" + count, new CreateSceneParameters(LocalPhysicsMode.Physics2D));
                PhysicsScene2D world = scene.GetPhysicsScene2D();
                var jar = new GameObject("Jar");
                SceneManager.MoveGameObjectToScene(jar, scene);
                Crafting.SteepBench.BuildGlass(jar.transform);
                var seeds = new System.Collections.Generic.List<Crafting.Grain>();
                float dt = Time.fixedDeltaTime;
                Vector2 spout = Crafting.SteepBench.JarOffset(Art.MaltArt.JarW * 0.5f, -3f);
                int blocked = 0;
                for (int step = 0; seeds.Count < count && blocked < 250 && step < 9000; step++)   // 80 is more than the jar holds: it fills to the neck (the line is 18)
                {
                    bool clear = world.OverlapCircle(spout, 0.2f, PhysicsKit.GameLayers.ShopPropMask) == null;
                    blocked = clear ? 0 : blocked + 1;
                    if (step % 6 == 0 && clear)
                    {
                        int n = seeds.Count;
                        var kind = (Combat.ElementType)(n % 5);
                        var seed = Crafting.MaltShared.SpawnGrain(jar.transform, spout + new Vector2(((n * 37) % 11) / 11f * 0.16f - 0.08f, 0f), false, kind);
                        Crafting.MaltShared.Sink(seed, seeds, 0.15f + 0.65f * ((n * 5) % 7) / 6f);
                        seeds.Add(seed);
                    }
                    foreach (var g in seeds) Crafting.MaltShared.SinkStep(g, dt);
                    world.Simulate(dt);
                }
                Check(count <= 30 ? seeds.Count == count : seeds.Count >= 30, $"seed pile: {seeds.Count} seeds went into the jar (the line is {Data.QualityBudget.GrainTarget})");
                Settle(world, 12f, null, seeds);
                Pile(world, seeds, 0, $"{seeds.Count} seeds");
                if (count > 30) { SceneManager.UnloadSceneAsync(scene); continue; }   // a jar full to the neck swells over its lip, as real seed would

                // As on the bench: they swell over the soak, then sprout a stage at a time.
                float fastest = 0f;
                for (float t = 0f; t < 6f; t += Time.fixedDeltaTime)
                {
                    foreach (var g in seeds) Crafting.MaltShared.SetSwell(g, 1f + (Crafting.MaltShared.SwellMax - 1f) * Mathf.Min(1f, t / 5f));
                    world.Simulate(Time.fixedDeltaTime);
                    if (t > 1f) foreach (var g in seeds) fastest = Mathf.Max(fastest, g.Body.linearVelocity.magnitude);   // after the pile has settled
                }
                Check(fastest < 0.05f, $"seed pile ({count} seeds soaking): a seed resting while it swells never moves faster than 0.05 ({fastest:0.000})");
                int through = 0;
                foreach (var g in seeds) Crafting.MaltShared.SetGrainArt(g, 1);   // the root tip: all the vat ever grows
                through += Settle(world, 5f, seeds, seeds);
                Check(through == 0, $"seed pile ({count} seeds sprouting): no root or shoot is drawn through the glass while it grows ({through} steps with one)");
                Pile(world, seeds, 1, $"{count} swollen seeds with a root tip");
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        /// <summary>Seeds poured in batches settle in among the earlier ones: the last batch lies no higher than the first, give or take a little.</summary>
        private void TestSeedsSettleIn()
        {
            foreach (bool settleIn in new[] { true, false })   // false is the old way: the check must see seeds piled on top
            {
                Scene scene = SceneManager.CreateScene("SettleIn" + settleIn, new CreateSceneParameters(LocalPhysicsMode.Physics2D));
                PhysicsScene2D world = scene.GetPhysicsScene2D();
                var jar = new GameObject("Jar");
                SceneManager.MoveGameObjectToScene(jar, scene);
                Crafting.SteepBench.BuildGlass(jar.transform);
                var seeds = new System.Collections.Generic.List<Crafting.Grain>();
                float dt = Time.fixedDeltaTime;
                Vector2 spout = Crafting.SteepBench.JarOffset(Art.MaltArt.JarW * 0.5f, -10f);
                const int batches = 4, per = 6;
                for (int b = 0; b < batches; b++)
                {
                    for (int i = 0; i < per; i++)
                    {
                        for (int w = 0; w < 6; w++) world.Simulate(dt);
                        int n = seeds.Count;
                        var seed = Crafting.MaltShared.SpawnGrain(jar.transform, spout + new Vector2(((n * 37) % 11) / 11f * 0.16f - 0.08f, 0f), false, Combat.ElementType.Nature);
                        if (settleIn) Crafting.MaltShared.Sink(seed, seeds, 0.15f + 0.65f * ((n * 5) % 7) / 6f);
                        seeds.Add(seed);
                        foreach (var g in seeds) Crafting.MaltShared.SinkStep(g, dt);
                    }
                    for (float t = 0f; t < 4f; t += dt) { foreach (var g in seeds) Crafting.MaltShared.SinkStep(g, dt); world.Simulate(dt); }
                }
                float first = 0f, last = 0f;
                for (int i = 0; i < per; i++) { first += seeds[i].Body.position.y / per; last += seeds[seeds.Count - 1 - i].Body.position.y / per; }
                float rise = last - first;
                if (settleIn) Check(rise < 0.3f, $"settling in: the last seeds poured lie no higher than the first ({rise:0.00} above)");
                else Check(rise >= 0.3f, $"settling in: without it the last seeds pile on top of the first ({rise:0.00} above), so the check can fail");
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        /// <summary>A skimmed husk's trip ends at the bin's mouth and then inside it,</summary>
        private void TestHuskBin()
        {
            var mouth = new Vector2(4.6f, -4.0f);
            var from = new Vector2(0.2f, 0.5f);
            Vector2 start = Crafting.SteepBench.BinPath(from, mouth, 0f), end = Crafting.SteepBench.BinPath(from, mouth, Crafting.SteepBench.BinTripSeconds);
            float lowest = float.MaxValue;
            for (float t = 0f; t <= Crafting.SteepBench.BinTripSeconds; t += 0.02f) lowest = Mathf.Min(lowest, Crafting.SteepBench.BinPath(from, mouth, t).y);
            Check((start - from).magnitude < 0.01f && end.y < mouth.y && Mathf.Abs(end.x - mouth.x) < 0.01f,
                $"husks: a skimmed husk starts where it was and ends inside the bin ({end} against its mouth {mouth})");
            Check(lowest >= end.y - 0.001f, "husks: the trip never dips below where the husk comes to rest in the bin");
            Check(Crafting.SteepBench.OutOfJar(new Vector2(3f, 0f), 0f, 5f, -5f, 1.45f) && Crafting.SteepBench.OutOfJar(new Vector2(0f, 6f), 0f, 5f, -5f, 1.45f)
                  && !Crafting.SteepBench.OutOfJar(new Vector2(0.5f, 0f), 0f, 5f, -5f, 1.45f),
                "husks: a seed placed outside the glass is a stray (grabbed where it lies, carried back), one inside is not, so it never blocks finishing");
        }

        /// <summary>
        /// The vat's turn is 2.5 times what it was and tumbles the bed; over eight turns no seed ends up outside the vat's walls,
        /// and a seed put outside one is brought back (so the check can fail). The basket holds a whole handful with 15% to spare,
        /// and a falling husk is drawn between the bin's back and front.
        /// </summary>
        private void TestVatChurn()
        {
            Scene scene = SceneManager.CreateScene("VatChurn", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            PhysicsScene2D world = scene.GetPhysicsScene2D();
            var jar = new GameObject("Jar");
            SceneManager.MoveGameObjectToScene(jar, scene);
            Crafting.SteepBench.BuildGlass(jar.transform);
            var seeds = new System.Collections.Generic.List<Crafting.Grain>();
            float dt = Time.fixedDeltaTime;
            Vector2 spout = Crafting.SteepBench.JarOffset(Art.MaltArt.JarW * 0.5f, -10f), pivot = jar.transform.position;
            for (int n = 0; n < Data.QualityBudget.GrainTarget; n++)
            {
                for (int w = 0; w < 6; w++) world.Simulate(dt);
                var seed = Crafting.MaltShared.SpawnGrain(jar.transform, spout + new Vector2(((n * 37) % 11) / 11f * 0.16f - 0.08f, 0f), false, Combat.ElementType.Nature);
                Crafting.MaltShared.Sink(seed, seeds, 0.15f + 0.65f * ((n * 5) % 7) / 6f);
                seeds.Add(seed);
                foreach (var g in seeds) Crafting.MaltShared.SinkStep(g, dt);
            }
            Settle(world, 3f, null, seeds);
            foreach (var g in seeds) Crafting.SteepBench.KeepInVat(g, pivot);   // each is seen inside
            float rest = float.MinValue, lift = 0f, r = Crafting.MaltShared.GrainRadius * 0.8f - 0.001f;
            foreach (var g in seeds) rest = Mathf.Max(rest, g.Body.position.y);
            int outside = 0, corrected = 0;
            for (int turn = 0; turn < 8; turn++)
            {
                for (int i = 0; i < seeds.Count; i++) Crafting.SteepBench.Churn(seeds[i].Body, ((i * 37) % 11) / 11f - 0.5f);
                for (float t = 0f; t < 1f; t += dt)
                {
                    foreach (var g in seeds) Crafting.MaltShared.SinkStep(g, dt);
                    world.Simulate(dt);
                    foreach (var g in seeds)
                    {
                        if (Crafting.SteepBench.KeepInVat(g, pivot)) corrected++;
                        if (Crafting.SteepBench.InVat(g.Body.position - pivot, r).magnitude > 0.01f) outside++;
                        lift = Mathf.Max(lift, g.Body.position.y - rest);
                    }
                }
            }
            Check(outside == 0, $"vat churn: over eight turns no seed is ever outside the vat's walls ({outside} steps outside; the glass held all but {corrected} steps)");
            Check(lift > 0.05f, $"vat churn: the turn lifts the bed ({lift:0.00} above where it lay)");
            // The soak's gentle churn, six seconds of it, with husks afloat: nothing escapes and the husks still ride above the grain.
            var husks = new System.Collections.Generic.List<Crafting.Grain>();
            for (int h = 0; h < 4; h++)
            {
                husks.Add(Crafting.MaltShared.SpawnGrain(jar.transform, spout + new Vector2((h - 1.5f) * 0.18f, 0.3f * h), true, Combat.ElementType.Nature));
                for (int w = 0; w < 10; w++) world.Simulate(dt);
            }
            Settle(world, 2f);
            var all = new System.Collections.Generic.List<Crafting.Grain>(seeds);
            all.AddRange(husks);
            foreach (var g in all) Crafting.SteepBench.KeepInVat(g, pivot);
            int soakOutside = 0;
            for (float t = 0f; t < 6f; t += dt)
            {
                Crafting.SteepBench.Stir(all, t);
                foreach (var g in seeds) Crafting.MaltShared.SinkStep(g, dt);
                world.Simulate(dt);
                foreach (var g in all)
                {
                    Crafting.SteepBench.KeepInVat(g, pivot);
                    if (Crafting.SteepBench.InVat(g.Body.position - pivot, r).magnitude > 0.01f) soakOutside++;
                }
            }
            float huskY = 0f, grainY = 0f;
            foreach (var g in husks) huskY += g.Body.position.y / husks.Count;
            foreach (var g in seeds) grainY += g.Body.position.y / seeds.Count;
            Check(soakOutside == 0, $"vat soak churn: six seconds of steady stirring and no seed or husk is outside the walls ({soakOutside} steps)");
            Check(huskY >= grainY + 0.3f, $"vat soak churn: husks still ride above the grain ({huskY:0.00} against {grainY:0.00})");
            var stray = seeds[0];
            stray.InVat = true;
            stray.Body.position = pivot + new Vector2(2f, 1f);
            Check(Crafting.SteepBench.KeepInVat(stray, pivot) && Crafting.SteepBench.InVat(stray.Body.position - pivot, r).magnitude < 0.01f,
                "vat churn: a seed found outside the walls is put back inside them");

            float inside = Crafting.SteepBench.KilnSackScale * Art.MaltArt.BasketBack().bounds.size.x * Crafting.BasketView.InsideShare;
            Check(inside >= Crafting.SteepBench.HandWidth * 1.15f - 0.001f,
                $"basket: the steep basket is {inside:0.00} wide inside for a handful {Crafting.SteepBench.HandWidth:0.00} wide (15% to spare)");
            Check(Crafting.SteepBench.BinHuskOrder > Crafting.SteepBench.BinBackOrder && Crafting.SteepBench.BinHuskOrder < Crafting.SteepBench.BinFrontOrder, "husks: a husk falling into the bin is drawn between its back and its front");
            SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Runs the scene on; while seeds grow, counts the steps on which one is drawn through the glass (as the playtest watches every frame).</summary>
        private static int Settle(PhysicsScene2D world, float seconds, System.Collections.Generic.List<Crafting.Grain> growing = null, System.Collections.Generic.List<Crafting.Grain> all = null)
        {
            int through = 0;
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                                if (all != null) foreach (var g in all) Crafting.MaltShared.SinkStep(g, Time.fixedDeltaTime);   // as the bench does each step
                world.Simulate(Time.fixedDeltaTime);
                if (growing != null && growing.Exists(g => !Crafting.SteepBench.InGlass(g.Body.position - (Vector2)g.Body.transform.parent.position,
                        g.Body.rotation, g.Art.transform.localScale.x, g.Stage, g.Size))) through++;
            }
            return through;
        }

        private void Pile(PhysicsScene2D world, System.Collections.Generic.List<Crafting.Grain> seeds, int sprout, string what)
        {
            // A seed pressed against the glass by the whole pile keeps the stage its root reached: most get there.
            int grown = seeds.FindAll(g => g.Stage == sprout).Count;
            if (sprout > 0) Check(grown >= seeds.Count * 2 / 3, $"seed pile ({what}): {grown} of {seeds.Count} drawn fully sprouted, the rest at the stage their root reached");
            var before = new Vector2[seeds.Count];
            for (int i = 0; i < seeds.Count; i++) before[i] = seeds[i].Body.position;
            Settle(world, 1f, null, seeds);
            float drift = 0f, overlap = 0f, worst = 0f, top = float.MinValue, bottom = float.MaxValue;
            int outside = 0, onOthers = 0;
            var touching = new ContactPoint2D[16];
            for (int i = 0; i < seeds.Count; i++)
            {
                Rigidbody2D a = seeds[i].Body;
                drift = Mathf.Max(drift, Vector2.Distance(before[i], a.position));
                top = Mathf.Max(top, a.position.y); bottom = Mathf.Min(bottom, a.position.y);
                Vector2 at = a.position - (Vector2)a.transform.parent.position;
                float off = Crafting.SteepBench.IntoGlass(at, a.rotation, seeds[i].Art.transform.localScale.x, seeds[i].Stage, seeds[i].Size).magnitude;
                worst = Mathf.Max(worst, off);
                if (!Crafting.SteepBench.InGlass(at, a.rotation, seeds[i].Art.transform.localScale.x, seeds[i].Stage, seeds[i].Size)) outside++;
                int k = a.GetContacts(touching);
                for (int c = 0; c < k; c++)
                {
                    Rigidbody2D other = touching[c].rigidbody == a ? touching[c].otherRigidbody : touching[c].rigidbody;
                    if (other != null && touching[c].point.y < a.position.y && other.position.y < a.position.y - 0.05f) { onOthers++; break; }
                }
                for (int j = i + 1; j < seeds.Count; j++)   // the seeds themselves: roots and shoots thread between them
                {
                    ColliderDistance2D d = seeds[i].Collider.Distance(seeds[j].Collider);
                    if (d.isValid) overlap = Mathf.Max(overlap, -d.distance);
                }
            }
            float thick = Crafting.MaltShared.SeedSize(Combat.ElementType.Fire).y * Crafting.MaltShared.ArtScale * Crafting.MaltShared.SwellMax;
            Check(drift < 0.01f, $"seed pile ({what}): at rest, the most any seed moved in the last second is {drift:0.000}");
            Check(overlap < 0.03f, $"seed pile ({what}): no seed sinks into another (deepest {overlap:0.000})");
            Check(outside == 0, $"seed pile ({what}): every seed is drawn inside the glass ({outside} not, worst {worst:0.000} out)");
            // The drawn bean is as long as the body the hand grabs (it was once under half of it: dots far apart).
            Sprite pic = seeds.Count > 0 && seeds[0].Art != null ? seeds[0].Art.sprite : null;
            var raw = pic != null ? Resources.Load<TextAsset>(Art.Look.Folder + $"seed_{seeds[0].Kind}_0") : null;
            if (raw != null)
            {
                var tex = new Texture2D(2, 2);
                tex.LoadImage(raw.bytes);
                Color32[] px = tex.GetPixels32();
                int lo = tex.width, hi = -1;
                for (int i = 0; i < px.Length; i++) if (px[i].a > 128) { lo = Mathf.Min(lo, i % tex.width); hi = Mathf.Max(hi, i % tex.width); }
                UnityEngine.Object.Destroy(tex);
                float drawn = (hi - lo + 1) / pic.pixelsPerUnit, body = seeds[0].Size.x;
                Check(Mathf.Abs(drawn - body) < body * 0.15f, $"seed pile ({what}): the bean is drawn {drawn:0.00} long for a {body:0.00} body");
            }
            if (seeds.Count >= 20)
                Check(onOthers >= seeds.Count / 4 && top - bottom > thick * 1.8f,
                      $"seed pile ({what}): seeds lie on one another ({onOthers} rest on a seed, the pile is {(top - bottom) / thick:0.0} seeds deep)");
        }

        /// <summary>A leaf is held up by its face and slips along its edge, which is what makes it flutter.</summary>
        private void TestLeafAir()
        {
            PhysicsKit.LeafBody.AirOn(Vector2.down, 0f, 0f, out Vector2 flat, out _);
            PhysicsKit.LeafBody.AirOn(Vector2.down, Mathf.PI * 0.5f, 0f, out Vector2 edge, out _);
            Check(flat.y > edge.y * 5f && edge.y > 0f, $"leaf: falling flat the air holds it far harder than edge first ({flat.y:0.0} to {edge.y:0.0})");
            PhysicsKit.LeafBody.AirOn(Vector2.down, 0.5f, 0f, out Vector2 tilted, out float one);
            PhysicsKit.LeafBody.AirOn(Vector2.down, -0.5f, 0f, out _, out float other);
            Check(Mathf.Abs(tilted.x) > 1f && one * other < 0f, "leaf: tilted, it glides sideways and is turned back the other way");
        }

        /// <summary>Every log sent for reaches the fire, at any frame rate, and the crib holds what is left.</summary>
        private void TestLogFeeder()
        {
            foreach (float dt in new[] { 1f / 144f, 0.02f, 0.25f })
            {
                int burned = 0;
                var feeder = Crafting.LogFeeder.Create(transform, new Vector2(900f, 900f), new Vector2(899f, 900f), new Vector2(898f, 900f), _ => burned++);
                feeder.Stock(10);
                for (int i = 0; i < 4; i++) feeder.Send();
                feeder.Stock(6);
                float took = 0f;
                for (; feeder.Riding > 0 && took < 30f; took += dt) { feeder.Tick(dt); feeder.Stock(6); }
                for (float rest = 0f; rest < 4f; rest += dt) feeder.Tick(dt);
                Check(burned == 4 && feeder.Riding == 0 && feeder.BeltSpeed == 0f, $"feeder: four logs sent for, {burned} in the fire after {took:0.0} s and the belt at rest (frames of {dt * 1000f:0} ms)");
                Destroy(feeder.gameObject);
            }
        }

        /// <summary>The fight's three speeds, and what is made of a setting that is none of them.</summary>
        private void TestFightSpeeds()
        {
            bool kept = true;
            foreach (int s in new[] { 1, 2, 4 }) kept &= Core.SettingsService.ValidSpeed(s) == s;
            Check(kept, "speed: 1x, 2x and 4x are all kept");
            Check(Core.SettingsService.ValidSpeed(0) == 1 && Core.SettingsService.ValidSpeed(3) == 1 && Core.SettingsService.ValidSpeed(-4) == 1, "speed: anything else is 1x");
        }

        private void TestSpotlight()
        {
            Check(Spotlight.HoleAlpha(0f) == 0f && Spotlight.HoleAlpha(0.5f) == 0f, "spotlight: the middle of the hole is fully clear");
            Check(Spotlight.HoleAlpha(1.3f) == 1f, "spotlight: well outside the hole it is fully dark");
            bool rising = true;
            float prev = 0f, d10 = -1f, d90 = -1f;
            for (float d = 0f; d <= 1.3f; d += 0.01f)
            {
                float a = Spotlight.HoleAlpha(d);
                rising &= a >= prev - 1e-5f;
                prev = a;
                if (d10 < 0f && a >= 0.1f) d10 = d;
                if (d90 < 0f && a >= 0.9f) d90 = d;
            }
            Check(rising, "spotlight: the dark only ever gets darker moving out");
            Check(d90 - d10 >= 0.15f, $"spotlight: the edge is a soft fade, not a rim ({d90 - d10:0.00} of a radius from 10% to 90%)");

            var box = new Rect(100f, 100f, 20f, 20f);
            Check(Spotlight.RectAlpha(110f, 110f, box, 3f) == 0f, "spotlight: the middle of a lit box is clear");
            Check(Spotlight.RectAlpha(110f, 100f, box, 3f) == 0f, "spotlight: the box's own edge is fully lit");
            Check(Spotlight.RectAlpha(200f, 200f, box, 3f) == 1f, "spotlight: far from the box it is dark");
            Check(Spotlight.RectAlpha(120f, 120f, box, 3f) > 0.3f, "spotlight: the corner of a lit box is rounded, not square");
        }
    }
}
