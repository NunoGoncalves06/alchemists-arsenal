using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Audio;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Crafting;
using AlchemistsArsenal.Data;
using AlchemistsArsenal.Systems;

namespace AlchemistsArsenal.UI.Stations
{
    /// <summary>
    /// The Kiln bench. Everything happens on the bench (<see cref="KilnBench"/>): drag
    /// the waiting sack of fresh leaves onto the tray, drag logs into the fire, keep the
    /// thermometer in the green while it dries. This panel adds one caption, and the
    /// woodcutter's note over the pile, where more logs are bought.
    /// </summary>
    public class KilnStation : StationPanel
    {
        public override string RailName => KilnBench.Station;
        public override Sprite RailIcon => Art.RailIcons.Kiln();
        public override bool ShowsWorld => true;
        public override bool Complete => AllPast(BrewStage.Kiln);

        private static KilnBench Bench => KilnBench.Instance;

        /// <summary>The order drying on the tray, or else the next one waiting on the rack.</summary>
        protected override ActiveOrder Order => Bench == null ? null : Bench.KilnOrder ?? Bench.NextWaiting;

        private UIKit.CaptionView _caption;
        private Transform _note;
        private TextMeshProUGUI _noteHead, _noteStock, _noteMany, _noteWhy;
        private Button _fewer, _more, _buy;
        private int _bundles = 1;
        private (int, int, int, bool) _noteDrawn = (-1, 0, 0, false);

        /// <summary>The woodcutter's note, for the lessons and the playtest.</summary>
        public RectTransform LogNote => (RectTransform)_note;
        public Button BuyLogsButton => _buy;
        public Button MoreLogsButton => _more;

        protected override void BuildContent(RectTransform root)
        {
            _caption = UIKit.Caption(root, "KilnCaption");
            UIFactory.Place(_caption.Root.rectTransform, 0.18f, 0.035f, 0.82f, 0.095f);

            // The woodcutter's note, pinned over the pile.
            _note = LookParts.Sheet(root, "LogNote", 0.825f, 0.49f, 1.005f, 0.775f);
            _noteHead = LookParts.Text(_note, "Firewood", UITheme.SizeHeading, UITheme.Ink900, TextAlignmentOptions.Center, 0.06f, 0.80f, 0.94f, 0.96f, display: true);
            _noteStock = LookParts.Text(_note, "", UITheme.SizeBody, UITheme.Ink800, TextAlignmentOptions.Center, 0.06f, 0.67f, 0.94f, 0.80f);
            _fewer = UIFactory.Button(_note, "-", () => ChangeOrder(-1), primary: false);
            UIFactory.Place(_fewer.image.rectTransform, 0.07f, 0.42f, 0.31f, 0.65f);
            _noteMany = LookParts.Text(_note, "", UITheme.SizeBody + 2, UITheme.Ink900, TextAlignmentOptions.Center, 0.31f, 0.42f, 0.69f, 0.65f);
            _more = UIFactory.Button(_note, "+", () => ChangeOrder(1), primary: false);
            UIFactory.Place(_more.image.rectTransform, 0.69f, 0.42f, 0.93f, 0.65f);
            _buy = UIFactory.Button(_note, "BUY", BuyLogs);
            UIFactory.Place(_buy.image.rectTransform, 0.07f, 0.16f, 0.93f, 0.39f);
            _noteWhy = LookParts.Text(_note, "", UITheme.SizeSmall, UITheme.Ink800, TextAlignmentOptions.Center, 0.04f, 0.02f, 0.96f, 0.15f);
        }

        private static RunState Run => SaveSystem.Instance != null ? SaveSystem.Instance.State : null;

        private void ChangeOrder(int by)
        {
            _bundles += by;
            AudioManager.Play(Sfx.Tab);
            DrawNote();
        }

        private void BuyLogs()
        {
            if (Bench == null || !Bench.BuyLogs(_bundles)) { AudioManager.Play(Sfx.Deny); return; }
            _bundles = 1;
            DrawNote();
            Changed?.Invoke();   // the purse on the board
        }

        /// <summary>What is left, how many to buy and what it comes to; and, if it cannot be bought, why.</summary>
        private void DrawNote()
        {
            RunState s = Run;
            if (s == null || _note == null) return;
            int room = LogStock.Room(s);
            _bundles = Mathf.Clamp(_bundles, 1, Mathf.Max(1, room));
            bool outOf = s.logs <= 0;
            if (_noteDrawn == (s.logs, s.gold, _bundles, outOf)) return;
            _noteDrawn = (s.logs, s.gold, _bundles, outOf);

            int cost = _bundles * LogStock.BundleCost;
            _noteHead.text = outOf ? "Out of logs" : "Firewood";
            _noteHead.color = outOf ? UITheme.Inked(UITheme.Danger) : UITheme.Ink900;
            _noteStock.text = outOf ? "The fire needs more." : $"{s.logs} of {LogStock.Max} by the kiln";
            _noteMany.text = $"{_bundles * LogStock.Bundle} logs";
            UIFactory.SetButtonText(_buy, $"Buy for {cost} g");
            _buy.interactable = LogStock.CanBuy(s, _bundles);
            _fewer.interactable = _bundles > 1;
            _more.interactable = LogStock.CanBuy(s, _bundles + 1);
            _noteWhy.text = room == 0 ? "No room for a bundle." : s.gold < cost ? $"You have {s.gold} g." : "";
        }

        public override void NewDay()
        {
            if (Bench != null) Bench.NewDay();
        }

        public override void OnEnter()
        {
            if (Bench != null) Bench.Attended = true;
        }

        public override void OnExit()
        {
            if (Bench != null) Bench.Attended = false;
        }

        public override void Tick()
        {
            var b = Bench;
            if (b == null) return;
            DrawNote();
            var cm = CraftingManager.Instance;
            string hint = b.Hint;
            if (string.IsNullOrEmpty(hint))
                hint = cm == null || cm.Orders.Count == 0 ? "Take a job at the Counter first."
                    : AllPast(BrewStage.Kiln) ? "All dried. On to Prep." : "Waiting on the Steep bench.";
            ActiveOrder o = Order;
            _caption.Set(o != null && !string.IsNullOrEmpty(o.heroName) && !string.IsNullOrEmpty(b.Hint) ? o.heroName + ": " + hint : hint);
        }
    }
}
