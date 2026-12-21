using UnityEngine;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Crafting;
using AlchemistsArsenal.Data;
using AlchemistsArsenal.Systems;

namespace AlchemistsArsenal.DebugTools
{
    /// <summary>
    /// What a fighter carries out of the shop: only a finished flask handed to them,
    /// otherwise Raw Sludge (null). One order per fighter, and one tray flask per
    /// Delivery order. Runs on the live <see cref="CraftingManager"/> before day one
    /// and clears it after. The tray sync is DeliveryBench.Sync itself, on stand-in flasks.
    /// </summary>
    public class DeliverySimulationTest : MonoBehaviour, ISimulationSuite
    {
        public bool Done { get; private set; }

        private int _pass, _fail;

        private void Start()
        {
            Debug.Log("<color=cyan><b>=== DELIVERY SIMULATION ===</b></color>");
            Run();
            Done = true;
            Debug.Log($"<color=cyan><b>=== DONE — {_pass} pass, {_fail} fail ===</b></color>");
        }

        private void Check(bool ok, string what)
        {
            if (ok) { _pass++; Debug.Log($"<color=green>✔</color> {what}"); }
            else { _fail++; Debug.LogError($"❌ {what}"); }
        }

        private static ContractRecord Job(string hero, ElementType e) =>
            new ContractRecord { accepted = true, element = e, heroId = hero, heroName = hero };

        private void Run()
        {
            CraftingManager cm = CraftingManager.Instance;
            if (cm == null) { Check(false, "A CraftingManager to test with"); return; }
            Random.State random = Random.state;   // StartOrder draws an order id
            cm.ClearOrder();

            ActiveOrder a = cm.StartOrder(Job("h1", ElementType.Fire));
            a.stage = BrewStage.Bottling;
            Check(cm.CarriedBy("h1") == null, "An unfinished flask is not carried: Raw Sludge");
            a.stage = BrewStage.Delivery;
            Check(cm.CarriedBy("h1") == null, "A sealed flask not yet handed over is not carried");
            a.deliveredTo = "h1";
            cm.Advance(a);
            Check(cm.CarriedBy("h1") == a, "A finished flask handed to the fighter is carried");
            Check(cm.CarriedBy("h2") == null && cm.CarriedBy("") == null, "Nobody else carries it");

            cm.ClearOrder();
            cm.StartOrder(Job("h1", ElementType.Fire));
            ActiveOrder second = cm.StartOrder(Job("h1", ElementType.Water));
            Check(cm.Orders.Count == 1 && cm.Orders[0] == second, "Accepting twice for one fighter leaves exactly one order");

            cm.ClearOrder();
            string[] heroes = { "h1", "h2", "h3" };
            foreach (string h in heroes) cm.StartOrder(Job(h, ElementType.Nature)).stage = BrewStage.Delivery;
            Check(cm.CountAt(BrewStage.Delivery) == heroes.Length, "N orders at Delivery are N tray flasks");

            foreach (ActiveOrder o in cm.Orders) { o.deliveredTo = o.heroId; cm.Advance(o); }
            var seen = new System.Collections.Generic.HashSet<ActiveOrder>();
            bool ok = true;
            foreach (string h in heroes)
            {
                ActiveOrder c = cm.CarriedBy(h);
                ok &= c != null && c.Finished && seen.Add(c);
            }
            Check(ok, "The carried list has no duplicates and every flask is finished");

            // An order that has left its first stage is kept when the same fighter is accepted again.
            cm.ClearOrder();
            ActiveOrder moving = cm.StartOrder(Job("h1", ElementType.Fire));
            moving.stage = BrewStage.Bottling;
            Check(cm.StartOrder(Job("h1", ElementType.Water)) == moving && cm.Orders.Count == 1, "An order already under way is kept, not replaced");

            // The real tray sync (the one DeliveryBench runs), on stand-in flasks.
            cm.ClearOrder();
            var tray = new System.Collections.Generic.List<Fake>();
            int dropped = 0;
            void Sync() => DeliveryBench.Sync(tray, cm.Orders, f => f.Order, f => f.Slot, f => f.Flying,
                                              f => dropped++, (o, slot) => new Fake { Order = o, Slot = slot });
            foreach (string h in heroes) cm.StartOrder(Job(h, ElementType.Nature)).stage = BrewStage.Delivery;
            Sync(); Sync();
            Check(tray.Count == heroes.Length, "N delivery orders make N tray flasks, and syncing twice adds none");
            var slots = new System.Collections.Generic.HashSet<int>();
            foreach (Fake f in tray) slots.Add(f.Slot);
            Check(slots.Count == heroes.Length, "Each tray flask has its own slot");

            ActiveOrder gone = cm.Orders[1];
            Fake goneFlask = tray[1];
            gone.stage = CraftingManager.FirstStage;   // a fresh order, so accepting again replaces it
            cm.StartOrder(Job(gone.heroId, ElementType.Water));
            Sync();
            Check(dropped == 1 && !tray.Contains(goneFlask) && tray.Count == heroes.Length - 1, "A replaced order's flask leaves the tray");

            cm.OrderFor(gone.heroId).stage = BrewStage.Delivery;
            Sync();
            slots.Clear();
            foreach (Fake f in tray) slots.Add(f.Slot);
            Check(tray.Count == heroes.Length && slots.Count == heroes.Length, "A new flask never lands on an occupied slot");

            Fake flying = tray[0];
            flying.Flying = true;   // handed over: its slot is free again, and it is not dropped
            ActiveOrder fourth = cm.StartOrder(Job("h4", ElementType.Fire)); fourth.stage = BrewStage.Delivery;
            Sync();
            Fake fresh = tray.Find(f => f.Order == fourth);
            Check(tray.Count == heroes.Length + 1 && tray.Contains(flying) && dropped == 1 && fresh != null && !tray.Exists(f => f != fresh && !f.Flying && f.Slot == fresh.Slot),
                  "A flask mid hand-over stays until it is done, and the new flask never shares a slot with one still on the tray");

            cm.ClearOrder();
            Random.state = random;
        }

        private sealed class Fake { public ActiveOrder Order; public int Slot; public bool Flying; }
    }
}
