using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Data;
using AlchemistsArsenal.Systems;

namespace AlchemistsArsenal.UI
{
    /// <summary>
    /// The morning shell of each sample look: the same benches, flasks, clock and Send
    /// button, hung in another place and grouped another way.
    /// </summary>
    public partial class MorningScreen
    {
        private Image _focusFace, _focusFlask, _youAreHere;
        private Transform _shelf;

        /// <summary>The workshop writes on paper; the other two looks write on cloth and in the dark.</summary>
        private static bool OnDark => Look.On && Look.Now != Look.Kind.Workshop;
        private static Color LookInk(Color c) => OnDark ? Color.Lerp(c, Color.white, 0.35f) : UITheme.Inked(c);

        private void BuildLook()
        {
            switch (Look.Now)
            {
                case Look.Kind.Library: BuildShelf(); break;
                case Look.Kind.Crypt: BuildDeck(); break;
                default: BuildWorkshop(); break;
            }
            Rect b = Look.Bench;
            var centre = UIFactory.Rect(transform, "Centre", b.min, b.max, new Vector2(14, 14), new Vector2(-14, -14));
            // The Counter is all panels and no bench, so it may take whatever room the shell leaves free.
            var desk = Look.Now == Look.Kind.Workshop ? centre
                : Look.Now == Look.Kind.Library ? UIFactory.Rect(transform, "Desk", new Vector2(0.195f, 0.215f), new Vector2(0.81f, 0.985f), Vector2.zero, Vector2.zero)
                : UIFactory.Rect(transform, "Desk", new Vector2(0.02f, 0.25f), new Vector2(0.98f, 0.86f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < _stations.Length; i++) _stations[i].Build(i == (int)StationTab.Counter ? desk : centre, OnStationChanged);
            PlaceWords(centre, b);
            if (_shelf != null) _shelf.SetAsLastSibling();   // things on the shelf stand in front of the room
            BuildOverlays(b);
            SwitchTab(StationTab.Counter);
        }

        /// <summary>Lessons keep off the recipe cards; the crypt also moves them to the corner, and a bench's instruction into the flask window.</summary>
        private static void PlaceWords(Transform benches, Rect b)
        {
            Spotlight.KeepClear.Clear();
            foreach (Transform t in benches.GetComponentsInChildren<Transform>(true))
            {
                bool caption = t.name.EndsWith("Caption");
                if (!caption && t.name != "RecipeNote" && t.name != "BrewNote") continue;
                if (!caption) Spotlight.KeepClear.Add((RectTransform)t);
                if (Look.Now != Look.Kind.Crypt) continue;
                Rect on = caption ? Rect.MinMaxRect(0.203f, 0.160f, 0.685f, 0.208f)
                    : t.name == "BrewNote" ? Rect.MinMaxRect(0.012f, 0.915f, 0.19f, 0.985f) : Rect.MinMaxRect(0.012f, 0.855f, 0.25f, 0.985f);
                UIFactory.Place((RectTransform)t, (on.xMin - b.x) / b.width, (on.yMin - b.y) / b.height, (on.xMax - b.x) / b.width, (on.yMax - b.y) / b.height);
            }
        }

        private void Send(Transform parent, float x0, float y0, float x1, float y1)
        {
            _sendBtn = UIFactory.Button(parent, "SEND TO EXPEDITION", () => GameLoopManager.Instance.BeginHandoff());
            UIFactory.Place(_sendBtn.image.rectTransform, x0, y0, x1, y1);
        }

        private void MenuButton(Transform parent, float x0, float y0, float x1, float y1)
        {
            var menu = UIFactory.Button(parent, "MENU", () => Pause?.Open(), primary: false);
            UIFactory.Place(menu.image.rectTransform, x0, y0, x1, y1);
        }

        private void FlaskRows(Transform parent, float spacing, float x0, float y0, float x1, float y1)
        {
            var v = UIFactory.VStack(parent, spacing);
            UIFactory.Place((RectTransform)v.transform, x0, y0, x1, y1);
            _flaskRows = v.transform;
        }

        private void Meter(Transform parent, float x0, float y0, float x1, float y1)
        {
            var hold = UIFactory.VStack(parent, 0f);
            UIFactory.Place((RectTransform)hold.transform, x0, y0, x1, y1);
            _quality = UIKit.Meter(hold.transform, "Quality", UITheme.Candle, withBand: false, height: 16f);
        }

        // ------------------------------------------------------------- library

        /// <summary>
        /// The room is the screen. The flask in hand hangs as a banner on the left, the day
        /// on a board at the top right, and the benches stand as things along one shelf.
        /// </summary>
        private void BuildShelf()
        {
            var banner = LookParts.Picture(transform, "ui_banner", 0.008f, 0.155f, 0.182f, 1.012f).transform;
            _focusFace = LookParts.Icon(banner, null, 0.1f, 0.80f, 0.52f, 0.95f);
            _focusFlask = LookParts.Icon(banner, null, 0.52f, 0.80f, 0.9f, 0.94f);
            _focusTitle = LookParts.Text(banner, "", UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.Top, 0.1f, 0.685f, 0.9f, 0.79f, wrap: true);
            Meter(banner, 0.12f, 0.60f, 0.88f, 0.67f);
            _gradeText = LookParts.Text(banner, "", UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.Top, 0.1f, 0.54f, 0.9f, 0.595f, wrap: true);
            _logText = LookParts.Text(banner, "", UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.TopLeft, 0.12f, 0.17f, 0.9f, 0.52f, wrap: true);
            _logText.overflowMode = TextOverflowModes.Truncate;

            var board = UIFactory.Panel(transform, UITheme.Surface, "DayBoard").transform;
            UIFactory.Place((RectTransform)board, 0.818f, 0.50f, 0.994f, 0.99f);
            _dayText = LookParts.Text(board, "Day 1", 34, UITheme.Candle, TextAlignmentOptions.Left, 0.1f, 0.855f, 0.6f, 0.95f, display: true);
            MenuButton(board, 0.60f, 0.86f, 0.92f, 0.945f);
            LookParts.Icon(board, PixelSprites.Coin(), 0.1f, 0.775f, 0.2f, 0.845f);
            _goldText = LookParts.Text(board, "0 g", UITheme.SizeBody + 2, UITheme.TextHi, TextAlignmentOptions.Left, 0.23f, 0.775f, 0.52f, 0.845f);
            LookParts.Icon(board, MaltArt.Log(), 0.53f, 0.775f, 0.65f, 0.845f);
            _woodText = LookParts.Text(board, "", UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.Left, 0.67f, 0.775f, 0.97f, 0.845f);
            _biomeChip = LookParts.Text(board, "", UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.TopLeft, 0.1f, 0.665f, 0.8f, 0.765f, wrap: true);

            // the morning is a candle on the board, burning down
            var wax = UIFactory.Bar(board, UITheme.Line, UITheme.Parchment, out _clockFill);
            UIFactory.Place(wax.rectTransform, 0.82f, 0.12f, 0.9f, 0.70f);
            _clockFill.fillMethod = Image.FillMethod.Vertical;
            _flame = UIFactory.Icon(wax.transform, RailIcons.Flame(), 34f);
            _flame.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            _clockPct = LookParts.Text(board, "", UITheme.SizeTiny, UITheme.TextMid, TextAlignmentOptions.Center, 0.74f, 0.05f, 0.98f, 0.11f);
            FlaskRows(board, 10f, 0.1f, 0.08f, 0.76f, 0.64f);

            _shelf = LookParts.Shelf(transform, out Transform row);
            for (int i = 0; i < _stations.Length; i++)
            {
                int at = i;
                var b = LookParts.Thing(row, "StationTab", _stations[i].RailIcon, _stations[i].RailName, () => SwitchTab((StationTab)at), out Image cloth, out TextMeshProUGUI label);
                _tabs[i] = new UIKit.RailTab
                {
                    Button = b, IconImage = (Image)b.targetGraphic, Label = label, BaseLabel = _stations[i].RailName,
                    Paint = (active, locked, done) => LookParts.Pick(b, cloth, label, active, locked),
                };
            }
            Send(_shelf, 0.79f, 0.09f, 0.985f, 0.50f);
            _sendHint = LookParts.Text(_shelf, "", UITheme.SizeSmall, UITheme.TextHi, TextAlignmentOptions.Center, 0.77f, 0.51f, 1f, 0.71f);
        }

        // ------------------------------------------------------------- crypt

        /// <summary>
        /// Everything you command is in one deck along the bottom, as in an old role-playing
        /// game: benches as a list, the flask in the middle, the party and the order to leave
        /// on the right. Above it only the room and one window of state.
        /// </summary>
        private void BuildDeck()
        {
            var deck = UIFactory.Panel(transform, UITheme.Line, "Deck").transform;
            UIFactory.Place((RectTransform)deck, 0f, 0f, 1f, 0.235f);

            var list = UIFactory.Panel(deck, UITheme.Surface, "Benches");
            UIFactory.Place(list.rectTransform, 0.004f, 0.03f, 0.186f, 0.985f);
            var col = UIFactory.VStack(list.transform, 0f, new RectOffset(30, 34, 32, 26));
            UIFactory.Stretch((RectTransform)col.transform);
            for (int i = 0; i < _stations.Length; i++)
            {
                int at = i;
                var b = LookParts.Line(col.transform, "StationTab", _stations[i].RailName, () => SwitchTab((StationTab)at), 24f, out Image cursor, out TextMeshProUGUI label);
                _tabs[i] = new UIKit.RailTab
                {
                    Button = b, Label = label, BaseLabel = _stations[i].RailName,
                    Paint = (active, locked, done) =>
                    {
                        cursor.enabled = active;
                        label.color = active ? UITheme.Candle : locked ? UITheme.TextLow : done ? UITheme.Ok : UITheme.TextHi;
                    },
                };
            }

            var talk = UIFactory.Panel(deck, UITheme.Surface, "Flask").transform;
            UIFactory.Place((RectTransform)talk, 0.189f, 0.03f, 0.699f, 0.985f);
            _focusFlask = LookParts.Icon(talk, null, 0.035f, 0.16f, 0.125f, 0.64f);
            _focusTitle = LookParts.Text(talk, "", UITheme.SizeBody + 1, UITheme.Candle, TextAlignmentOptions.Left, 0.14f, 0.47f, 0.98f, 0.64f);
            Meter(talk, 0.14f, 0.235f, 0.50f, 0.46f);
            _gradeText = LookParts.Text(talk, "", UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.Left, 0.14f, 0.11f, 0.52f, 0.24f);
            _logText = LookParts.Text(talk, "", UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.TopLeft, 0.54f, 0.13f, 0.965f, 0.47f);
            _logText.overflowMode = TextOverflowModes.Truncate;

            var party = UIFactory.Panel(deck, UITheme.Surface, "Party").transform;
            UIFactory.Place((RectTransform)party, 0.702f, 0.03f, 0.996f, 0.985f);
            FlaskRows(party, 2f, 0.06f, 0.42f, 0.94f, 0.86f);
            _sendHint = LookParts.Text(party, "", UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.Left, 0.07f, 0.30f, 0.94f, 0.42f);
            Send(party, 0.06f, 0.115f, 0.94f, 0.30f);

            var state = UIFactory.Panel(transform, UITheme.Surface, "State").transform;
            UIFactory.Place((RectTransform)state, 0.70f, 0.87f, 0.996f, 0.994f);
            _dayText = LookParts.Text(state, "Day 1", UITheme.SizeHeading, UITheme.Candle, TextAlignmentOptions.Left, 0.07f, 0.48f, 0.3f, 0.84f);
            LookParts.Icon(state, PixelSprites.Coin(), 0.30f, 0.54f, 0.36f, 0.80f);
            _goldText = LookParts.Text(state, "0 g", UITheme.SizeHeading, UITheme.TextHi, TextAlignmentOptions.Left, 0.37f, 0.48f, 0.66f, 0.84f);
            MenuButton(state, 0.71f, 0.47f, 0.935f, 0.83f);
            _biomeChip = LookParts.Text(state, "", UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.Left, 0.07f, 0.17f, 0.56f, 0.46f);
            LookParts.Bar(state, UITheme.Parchment, out _clockFill, 0.60f, 0.24f, 0.84f, 0.38f);
            _flame = UIFactory.Icon(_clockFill.transform.parent, RailIcons.Flame(), 24f);
            _flame.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            _clockPct = LookParts.Text(state, "", UITheme.SizeTiny, UITheme.TextMid, TextAlignmentOptions.Right, 0.84f, 0.17f, 0.935f, 0.46f);
        }

        // ------------------------------------------------------------- workshop

        // Where each bench stands on the floor plan (288 x 176 pixels, from the top left), in rail order.
        private static readonly RectInt[] OnPlan =
        {
            new RectInt(16, 118, 64, 44), new RectInt(10, 45, 58, 62), new RectInt(84, 33, 36, 34), new RectInt(96, 122, 52, 40),
            new RectInt(130, 61, 46, 48), new RectInt(148, 5, 36, 63), new RectInt(216, 32, 68, 62),
        };

        /// <summary>
        /// You walk the shop on its own floor plan: click the thing you want to work at. Under
        /// it lies the journal page with the day and its flasks. The bench has the other side.
        /// </summary>
        private void BuildWorkshop()
        {
            var wood = UIFactory.Panel(transform, UITheme.Surface, "Workshop");
            UIFactory.Place(wood.rectTransform, 0f, 0f, 0.30f, 1f);

            var plan = LookParts.Picture(wood.transform, "ui_plan", 0.065f, 0.642f, 0.935f, 0.958f).transform;
            _youAreHere = UIFactory.Icon(plan, PixelSprites.Fighter("rookie"), 78f);
            for (int i = 0; i < _stations.Length; i++)
            {
                int at = i;
                RectInt p = OnPlan[i];
                var b = LookParts.Area(plan, "StationTab", () => SwitchTab((StationTab)at));
                UIFactory.Place((RectTransform)b.transform, p.xMin / 288f, 1f - p.yMax / 176f, p.xMax / 288f, 1f - p.yMin / 176f);
                var glow = UIFactory.Panel(b.transform, UITheme.Alpha(UITheme.CandleHot, 0.34f), "Glow");
                glow.raycastTarget = false;
                UIFactory.Stretch(glow.rectTransform);
                b.targetGraphic = glow;
                var strip = UIFactory.Panel(b.transform, UITheme.Alpha(UITheme.Line, 0.86f), "Name");
                strip.raycastTarget = false;
                strip.rectTransform.anchorMin = strip.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                var label = LookParts.Text(strip.transform, _stations[i].RailName, UITheme.SizeBody - 1, UITheme.TextHi,
                    TextAlignmentOptions.Center, 0f, 0f, 1f, 1f);
                _tabs[i] = new UIKit.RailTab
                {
                    Button = b, Label = label, BaseLabel = _stations[i].RailName,
                    Paint = (active, locked, done) =>
                    {
                        strip.color = active ? UITheme.Alpha(UITheme.Candle, 0.89f) : UITheme.Alpha(UITheme.Line, 0.86f);
                        label.color = active ? UITheme.TextOnGold : locked ? UITheme.TextLow : done ? UITheme.Ok : UITheme.TextHi;
                        strip.rectTransform.sizeDelta = new Vector2(label.preferredWidth + 16f, 24f);
                        if (active) StandAt((RectTransform)b.transform);
                    },
                };
            }

            var page = UIFactory.Panel(wood.transform, UITheme.Parchment, "Page").transform;
            UIFactory.Place((RectTransform)page, 0.065f, 0.042f, 0.935f, 0.63f);
            _dayText = LookParts.Text(page, "Day 1", 34, UITheme.Candle, TextAlignmentOptions.Left, 0.06f, 0.885f, 0.32f, 0.985f, display: true);
            LookParts.Icon(page, PixelSprites.Coin(), 0.34f, 0.91f, 0.40f, 0.965f);
            _goldText = LookParts.Text(page, "0 g", UITheme.SizeBody + 2, UITheme.TextHi, TextAlignmentOptions.Left, 0.41f, 0.89f, 0.7f, 0.98f);
            MenuButton(page, 0.75f, 0.90f, 0.95f, 0.975f);
            _biomeChip = LookParts.Text(page, "", UITheme.SizeBody, UITheme.TextLow, TextAlignmentOptions.Left, 0.06f, 0.83f, 0.94f, 0.885f);
            LookParts.Bar(page, UITheme.Candle, out _clockFill, 0.06f, 0.80f, 0.84f, 0.82f);
            _flame = UIFactory.Icon(_clockFill.transform.parent, RailIcons.Flame(), 26f);
            _flame.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            _clockPct = LookParts.Text(page, "", UITheme.SizeTiny, UITheme.TextLow, TextAlignmentOptions.Right, 0.85f, 0.785f, 0.94f, 0.835f);

            FlaskRows(page, 4f, 0.05f, 0.555f, 0.95f, 0.775f);
            _focusTitle = LookParts.Text(page, "", UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.BottomLeft, 0.06f, 0.46f, 0.94f, 0.545f, wrap: true);
            Meter(page, 0.06f, 0.365f, 0.94f, 0.455f);
            _gradeText = LookParts.Text(page, "", UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.Left, 0.06f, 0.315f, 0.94f, 0.36f);
            _logText = LookParts.Text(page, "", UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.TopLeft, 0.06f, 0.135f, 0.95f, 0.31f, wrap: true);
            _logText.overflowMode = TextOverflowModes.Truncate;
            _sendHint = LookParts.Text(page, "", UITheme.SizeSmall, UITheme.TextLow, TextAlignmentOptions.Left, 0.06f, 0.095f, 0.94f, 0.135f);
            Send(page, 0.06f, 0.015f, 0.94f, 0.09f);
        }

        /// <summary>The little figure on the plan stands by the bench you opened.</summary>
        private void StandAt(RectTransform bench)
        {
            if (_youAreHere == null) return;
            _youAreHere.rectTransform.anchorMin = _youAreHere.rectTransform.anchorMax = new Vector2(bench.anchorMax.x, bench.anchorMin.y);
            _youAreHere.rectTransform.anchoredPosition = new Vector2(14f, 26f);
            _youAreHere.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------- shared

        /// <summary>Who the flask in hand is for, and the flask itself.</summary>
        private void ShowLookFocus(ActiveOrder order)
        {
            if (_focusFlask != null) { _focusFlask.sprite = PixelSprites.Flask(order.element, order.FighterId); _focusFlask.enabled = true; }
            RunState s = SaveSystem.Instance != null ? SaveSystem.Instance.State : null;
            if (_focusFace == null || s == null) return;
            foreach (HeroRecord h in s.DeployedParty())
                if (CraftingManager.Instance.OrderFor(h.id) == order)
                { _focusFace.sprite = PixelSprites.Buyer(h.portraitId); _focusFace.enabled = true; }
        }

        /// <summary>One fighter's flask: the face, the name, the element, the bench it is at and its score.</summary>
        private void LookRow(HeroRecord h, ActiveOrder o, bool focused)
        {
            bool tall = Look.Now == Look.Kind.Library;
            var row = UIFactory.Root(_flaskRows, "FlaskRow");
            UIFactory.FixedHeight(row.gameObject, tall ? 78f : Look.Now == Look.Kind.Crypt ? 30f : 38f);
            if (focused)
            {
                var mark = UIFactory.Panel(row, UITheme.Alpha(OnDark ? UITheme.SurfaceTop : UITheme.Candle, 0.5f), "Focus");
                mark.raycastTarget = false;
                UIFactory.Stretch(mark.rectTransform);
            }
            string stage = o == null ? "at the counter" : StageName(o.stage);
            LookParts.Icon(row, PixelSprites.Buyer(h.portraitId), 0.01f, 0.04f, tall ? 0.36f : 0.13f, 0.96f);
            if (tall)
            {
                LookParts.Text(row, h.displayName, UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.BottomLeft, 0.38f, 0.5f, 1f, 0.96f);
                LookParts.Text(row, stage, UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.TopLeft, 0.38f, 0.06f, 0.82f, 0.48f);
            }
            else
            {
                LookParts.Text(row, h.displayName, UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.Left, 0.15f, 0f, 0.5f, 1f);
                LookParts.Text(row, stage, UITheme.SizeBody, UITheme.TextMid, TextAlignmentOptions.Left, 0.60f, 0f, 0.86f, 1f);
            }
            if (o == null) return;
            LookParts.Icon(row, PixelSprites.ElementIcon(o.element), tall ? 0.80f : 0.51f, tall ? 0.56f : 0.12f, tall ? 0.97f : 0.58f, 0.92f);
            LookParts.Text(row, o.qualityScore.ToString(), UITheme.SizeBody, UITheme.TextHi, TextAlignmentOptions.Right, 0.8f, 0f, 0.97f, tall ? 0.5f : 1f);
        }
    }
}
