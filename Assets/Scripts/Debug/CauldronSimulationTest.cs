using UnityEngine;
using AlchemistsArsenal.Systems;
using AlchemistsArsenal.Combat;

namespace AlchemistsArsenal.DebugTools
{
    /// <summary>
    /// Headless checks for the reworked <see cref="ActiveOrder"/> quality model:
    /// born at 25 (Poor), raised by clean brewing, lowered by a pot left to catch, and
    /// graded on the 4-band <see cref="PotionGrade"/> (reviewer X4).
    /// </summary>
    public class CauldronSimulationTest : MonoBehaviour, ISimulationSuite
    {
        public bool Done { get; private set; }

        [SerializeField] private float simStepTime = 0.1f;

        private void Start() => RunFullSimulationSuite();

        public void RunFullSimulationSuite()
        {
            Debug.Log("<color=cyan><b>=== CAULDRON QUALITY MODEL SIMULATION ===</b></color>");
            Scenario_CleanBrewClimbs();
            Scenario_BurningPenalises();
            Scenario_UntouchedStaysPoor();
            Scenario_SpoonOnlyPushes();
            Scenario_ClockworkGearsMesh();
            Scenario_PaddleStaysInBrew();
            Scenario_TrueScaleFraming();
            Done = true;
            Debug.Log("<color=cyan><b>=== SIMULATION SUITE COMPLETE ===</b></color>");
        }

        private void Scenario_CleanBrewClimbs()
        {
            Debug.Log("\n<b>[1: Clean brew]</b> 10 steps in the green zone should raise quality toward Great/Perfect.");
            var order = new ActiveOrder("SIM-001", "Perfect Healing Potion", ElementType.Nature);
            int raises = 0;
            order.OnQualityChanged += _ => raises++;

            // 7 a step: from the starting 25 that reaches 95 (Perfect) on the tenth
            // step without clamping. At 9 a step the tenth bonus hit the 100 cap, a
            // clamped no-op fires no change event, and this check could never pass.
            for (int step = 1; step <= 10; step++)
                order.ApplyBonus(7, "Cauldron Brewing", "held green zone step " + step, step * simStepTime);

            Debug.Log($"Result: quality {order.qualityScore}/100 | grade {order.GetGrade()} | events {raises}");
            bool ok = order.qualityScore > ActiveOrder.StartingQuality
                      && order.GetGrade() is PotionGrade.Great or PotionGrade.Perfect
                      && raises == 10;
            Report(ok, "Clean brewing raised quality and fired OnQualityChanged upward.");
        }

        private void Scenario_BurningPenalises()
        {
            Debug.Log("\n<b>[2: Burning]</b> A bottom left catching for 5 s should drive a mid brew back down to Poor.");
            var order = new ActiveOrder("SIM-002", "Fire Blast Potion", ElementType.Fire);
            order.ApplyBonus(55, "Cauldron Brewing", "decent brew so far", 0f); // ~80, Great

            float scorch = 0.95f, nextDeduction = 0f, interval = 1f;
            for (float t = 0f; t <= 5f; t += simStepTime)
            {
                if (scorch > 0.7f && t >= nextDeduction)
                {
                    float severity = (scorch - 0.7f) / (1f - 0.7f);
                    int pts = 5 + Mathf.RoundToInt(severity * 10f);
                    order.ApplyDeduction(pts, "Cauldron Brewing", $"burning on the bottom at {t:F1}s", t);
                    nextDeduction = t + interval;
                }
            }

            Debug.Log($"Result: quality {order.qualityScore}/100 | grade {order.GetGrade()} | logs {order.deductions.Count}");
            Report(order.qualityScore < 80 && order.GetGrade() == PotionGrade.Poor,
                   "A bottom left to burn collapsed a Great brew to Poor.");
        }

        private void Scenario_UntouchedStaysPoor()
        {
            Debug.Log("\n<b>[3: Untouched]</b> A never-brewed order ships at the starting floor — Poor, non-zero.");
            var order = new ActiveOrder("SIM-003", "Frost Ward Potion", ElementType.Water);
            Debug.Log($"Result: quality {order.qualityScore}/100 | grade {order.GetGrade()}");
            Report(order.qualityScore == ActiveOrder.StartingQuality && order.GetGrade() == PotionGrade.Poor,
                   "Untouched order is a fixed-floor Poor potion, never empty.");
        }

        private void Scenario_SpoonOnlyPushes()
        {
            Debug.Log("\n<b>[4: Momentum]</b> The spoon pushes the swirl when faster or against it, and slides through otherwise.");
            bool faster = Crafting.PhysicsCauldronManager.SpoonPushes(400f, 200f, 45f);
            bool against = Crafting.PhysicsCauldronManager.SpoonPushes(-200f, 300f, 45f);
            bool slower = Crafting.PhysicsCauldronManager.SpoonPushes(150f, 300f, 45f);
            bool resting = Crafting.PhysicsCauldronManager.SpoonPushes(10f, 300f, 45f);
            bool fromStill = Crafting.PhysicsCauldronManager.SpoonPushes(-90f, 0f, 45f);
            Report(faster && against && !slower && !resting && fromStill,
                   "A faster or opposing spoon pushes; a slower or resting one lets the brew coast.");
        }

        private void Scenario_ClockworkGearsMesh()
        {
            Debug.Log("\n<b>[5: Clockwork]</b> The gear train meshes: neighbours turn opposite ways at equal rim speed, ending on the crank.");
            bool ok = Crafting.CauldronView.GearDeg(4, 90f) == 90f;
            for (int i = 0; i < 4; i++)
            {
                float a = Crafting.CauldronView.GearDeg(i, 90f), b = Crafting.CauldronView.GearDeg(i + 1, 90f);
                ok &= a * b < 0f && Crafting.CauldronView.GearsMesh(i);
            }
            Report(ok, "Gears alternate direction and their centres sit a radius sum apart.");
        }

        private void Scenario_PaddleStaysInBrew()
        {
            Debug.Log("\n<b>[5b: Clockwork paddle]</b> Over a full turn, full and then half full, the blade end stays inside the walls and on the brew.");
            float k = Crafting.CauldronView.PotScale, u = k / 128f;
            Vector2 mouth = Vector2.zero;   // as CauldronView.BuildClockwork, from the mouth
            float rx = Art.ShopArt.LiquidRX / Art.ShopArt.PPU * k, ry = Art.ShopArt.LiquidRY / Art.ShopArt.PPU * k;
            float bladeHalf = 21f / 128f * k;
            Vector2 eye = mouth + new Vector2(0f, 0.55f * k);
            Vector2 hub = eye - Crafting.CauldronView.GuideEyeAt * u + Crafting.CauldronView.GearAt[Crafting.CauldronView.GearAt.Length - 1] * u;
            Vector2 tip = Vector2.zero;
            bool first = true;
            float fullA = 0f;
            foreach (float fill in new[] { 1f, 0.5f })
            {
                Vector2 c = Crafting.CauldronView.SurfaceCentre(mouth, fill);
                float a = Crafting.CauldronView.TipRadius(rx, fill, bladeHalf), b = a * ry / rx;
                if (fill == 1f) fullA = a;
                float worst = 0f, minX = float.MaxValue, maxX = float.MinValue;
                // the half-full pass starts from the full pot's tip: the brew dropping under the blade must not leave it outside
                for (int deg = 0; deg <= 360; deg++)
                {
                    float rad = deg * Mathf.Deg2Rad;
                    Vector2 pin = hub + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * Crafting.CauldronView.CrankPinPx * u;
                    Vector2 target = Crafting.CauldronView.PaddleTip(pin, eye, rad, c, a, b);
                    tip = first ? target : Crafting.CauldronView.StepPaddleTip(tip, target, c, a, b, 1f / 60f);
                    first = false;
                    foreach (Vector2 p in new[] { target, tip })
                    {
                        Vector2 d = p - c;
                        worst = Mathf.Max(worst, (d.x / a) * (d.x / a) + (d.y / b) * (d.y / b));
                    }
                    minX = Mathf.Min(minX, tip.x);
                    maxX = Mathf.Max(maxX, tip.x);
                }
                bool ok = a > 0f && worst <= 1.0001f && maxX - minX > 0.01f && (fill == 1f || (c.y < mouth.y && a < fullA));
                Report(ok, $"Fill {fill:0.0}: worst (dx/a)^2+(dz/b)^2 = {worst:0.000} inside a {a:0.00} x {b:0.00} surface at y {c.y:0.00}; blade sweeps {maxX - minX:0.00} across.");
            }
        }

        private void Scenario_TrueScaleFraming()
        {
            Debug.Log("\n<b>[6: True scale]</b> The pot is drawn 0.98 m across, and each zoomed bench view shows its whole frame inside the bench column.");
            float potWu = 456f / 128f * Crafting.CauldronView.PotScale;
            Report(Mathf.Abs(potWu - Art.RealSize.Wu(Art.RealSize.Pot)) < 0.02f, $"The pot is {potWu:0.00} units across (0.98 m at {Art.RealSize.WuPerMetre} a metre).");

            Rect pour = Core.ShopWorld.BottlingPourFrame;
            bool reach = true;
            foreach (Vector2 p in Crafting.BottlingBench.PourWorkLocal) reach &= pour.Contains(p);
            float pourZoom = Core.ShopWorld.ZoomFor(pour);
            Report(reach && pourZoom >= 1.3f, $"The pour frame zooms {pourZoom:0.00}x and keeps the T-bar's ends and the flask in view.");

            foreach (Rect frame in new[] { Core.ShopWorld.CauldronFrame, Core.ShopWorld.BottlingCloseFrame, pour })
            {
                float zoom = Core.ShopWorld.ZoomFor(frame), size = Art.Look.FullOrtho / zoom, aspect = Art.Look.Aspect;
                Vector2 bench = new Vector2(16f, 0f);
                Vector3 cam = Core.ShopWorld.FramedView(bench, frame, size);
                Vector2 Screen01(Vector2 local)
                {
                    Vector2 d = bench + local - (Vector2)cam;
                    return new Vector2(0.5f + d.x / (2f * size * aspect), 0.5f + d.y / (2f * size));
                }
                Rect area = Core.ShopWorld.FrameArea;
                Vector2 lo = Screen01(frame.min), hi = Screen01(frame.max);
                bool inside = lo.x >= area.xMin - 0.002f && lo.y >= area.yMin - 0.002f && hi.x <= area.xMax + 0.002f && hi.y <= area.yMax + 0.002f;
                Report(zoom > 1.05f && inside, $"Frame {frame} zooms {zoom:0.00}x and lands at {lo}..{hi}, inside the column {area}.");
            }
        }

        private static void Report(bool ok, string what)
        {
            if (ok) Debug.Log($"<color=green><b>✔ PASS:</b></color> {what}");
            else Debug.LogError($"❌ FAIL: {what}");
        }
    }
}
