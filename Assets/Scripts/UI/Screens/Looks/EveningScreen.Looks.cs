using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Audio;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Data;

namespace AlchemistsArsenal.UI
{
    /// <summary>
    /// The evening of each look. The same pages and the same buttons: the library lays them
    /// out along the shelf, the crypt lists them beside its windows.
    /// </summary>
    public partial class EveningScreen
    {
        private readonly Button[] _marks = new Button[3];
        private readonly Image[] _markSigns = new Image[3];
        private readonly TextMeshProUGUI[] _markNames = new TextMeshProUGUI[3];
        private RectTransform _night;      // what the night brought home, whatever page is open
        private RectTransform _detail;     // the upgrade under the pointer
        private bool _shelfLook = Look.Now == Look.Kind.Library;

        private static void OpenDiary()
        {
            DiaryScreen.OpenEntryId = null;
            DiaryScreen.FromOpeningCinematic = false;
            UIManager.Instance.Show(ScreenId.Diary);
        }

        private void BuildLook()
        {
            if (_shelfLook) BuildShelfEvening(); else BuildWindowEvening();
            _menuBtn.gameObject.SetActive(false);
        }

        private static readonly (string icon, string text)[] Pages = { ("Credits", "Report"), ("Settings", "Upgrades"), ("Shield", "Party"), ("NewGame", "Diary") };

        private System.Action Opens(int page) => page switch { 0 => ShowReport, 1 => ShowUpgrades, 2 => ShowRoster, _ => OpenDiary };

        private void BuildShelfEvening()
        {
            LookParts.Room(transform, Rt, "st_shop_night", 0.45f);
            foreach (var hearth in GetComponentsInChildren<HearthView>()) hearth.Level = 0.4f;   // burned low, under the tabs
            Transform banner = LookParts.Banner(transform, 0.008f, 0.155f, 0.182f, 1.012f);
            _title = LookParts.Text(banner, "Evening", 30, UITheme.Candle, TextAlignmentOptions.Center, 0.08f, 0.84f, 0.92f, 0.95f, display: true, wrap: true);
            LookParts.Icon(banner, PixelSprites.Coin(), 0.30f, 0.79f, 0.42f, 0.83f);
            _gold = LookParts.Text(banner, "", UITheme.SizeHeading, UITheme.TextHi, TextAlignmentOptions.Left, 0.45f, 0.785f, 0.95f, 0.835f);
            _night = UIFactory.Root(banner, "Night");
            UIFactory.Place(_night, 0.11f, 0.20f, 0.89f, 0.755f);
            _menuBtn = UIFactory.Button(banner, "MENU", () => GameLoopManager.Instance.SaveAndGoToMainMenu(), primary: false);
            UIFactory.Place(_menuBtn.image.rectTransform, 0.2f, 0.19f, 0.8f, 0.245f);

            _body = UIFactory.Rect(transform, "Body", new Vector2(0.195f, 0.19f), new Vector2(0.988f, 0.985f), Vector2.zero, Vector2.zero);

            Transform shelf = LookParts.Shelf(transform, out Transform row);
            for (int i = 0; i < Pages.Length; i++)
            {
                var b = LookParts.Thing(row, "EveningPage", Look.Sprite("rail_" + Pages[i].icon), Pages[i].text, Opens(i), out Image cloth, out TextMeshProUGUI label);
                Keep(i, b, cloth, label);
            }
            LookParts.Pick(_diaryTab, _diaryCloth, _diaryTab.GetComponentInChildren<TextMeshProUGUI>(), false);
            SleepButton(shelf, 0.79f, 0.09f, 0.985f, 0.60f);
        }

        private Image _diaryCloth;

        private void Keep(int i, Button b, Image sign, TextMeshProUGUI label)
        {
            if (i == 3) { _diaryTab = b; _diaryCloth = sign; return; }
            _tabButtons[i] = _marks[i] = b;
            _markSigns[i] = sign;
            _markNames[i] = label;
        }

        private void SleepButton(Transform parent, float x0, float y0, float x1, float y1)
        {
            _sleepBtn = UIFactory.Button(parent, "SLEEP", () => GameLoopManager.Instance.BeginBiomeMap());
            UIFactory.Place(_sleepBtn.image.rectTransform, x0, y0, x1, y1);
        }

        private void BuildWindowEvening()
        {
            LookParts.Room(transform, Rt, "title_bg", 0f);
            Transform state = LookParts.Window(transform, "State", 0.70f, 0.87f, 0.996f, 0.994f);
            _title = LookParts.Text(state, "Evening", UITheme.SizeHeading, UITheme.Candle, TextAlignmentOptions.Left, 0.07f, 0.18f, 0.5f, 0.84f);
            LookParts.Icon(state, PixelSprites.Coin(), 0.50f, 0.38f, 0.56f, 0.64f);
            _gold = LookParts.Text(state, "", UITheme.SizeHeading, UITheme.TextHi, TextAlignmentOptions.Left, 0.57f, 0.18f, 0.75f, 0.84f);
            _menuBtn = UIFactory.Button(state, "MENU", () => GameLoopManager.Instance.SaveAndGoToMainMenu(), primary: false);
            UIFactory.Place(_menuBtn.image.rectTransform, 0.75f, 0.3f, 0.935f, 0.72f);

            Transform list = LookParts.Window(transform, "Pages", 0.004f, 0.425f, 0.19f, 0.80f);
            var col = UIFactory.VStack(list, 2f, new RectOffset(30, 34, 36, 26));
            UIFactory.Stretch((RectTransform)col.transform);
            for (int i = 0; i < Pages.Length; i++)
            {
                var b = LookParts.Line(col.transform, "EveningPage", Pages[i].text, Opens(i), 52f, out Image cursor, out TextMeshProUGUI label, 25);
                if (i == 3) cursor.enabled = false;
                Keep(i, b, cursor, label);
            }
            SleepButton(list, 0.11f, 0.10f, 0.89f, 0.27f);

            Transform home = LookParts.Window(transform, "Home", 0.004f, 0.015f, 0.19f, 0.418f);
            _night = UIFactory.Root(home, "Night");
            UIFactory.Place(_night, 0.1f, 0.09f, 0.92f, 0.91f);
            _body = UIFactory.Rect(transform, "Body", new Vector2(0.194f, 0.015f), new Vector2(0.996f, 0.80f), Vector2.zero, Vector2.zero);
        }

        private void PaintTabs()
        {
            for (int i = 0; i < _marks.Length; i++)
            {
                bool on = i == (int)_activeTab;
                if (_shelfLook) { LookParts.Pick(_marks[i], _markSigns[i], _markNames[i], on); continue; }
                _markSigns[i].enabled = on;
                _markNames[i].color = on ? UITheme.Candle : UITheme.TextHi;
            }
        }

        // ------------------------------------------------------------- the report

        /// <summary>Where a report sheet hangs: today's box, or the look's own.</summary>
        private void Hang(Image card, int sheet, float x0, float y0, float x1, float y1)
        {
            if (Look.On && _shelfLook) (x0, y0, x1, y1) = sheet switch
            {
                0 => (0f, 0.20f, 0.325f, 0.985f),        // three sheets pinned to the wall, none quite level with the next
                1 => (0.3375f, 0.26f, 0.6625f, 1f),
                _ => (0.675f, 0.20f, 1f, 0.975f),
            };
            else if (Look.On) (x0, y0, x1, y1) = sheet switch
            {
                0 => (0f, 0f, 0.36f, 1f),
                1 => (0.364f, 0f, 0.70f, 1f),
                _ => (0.704f, 0f, 1f, 1f),
            };
            UIFactory.Place(card.rectTransform, x0, y0, x1, y1);
            if (!Look.On) return;
            // The inked double line under the sheet's header, and a wax seal in the corner of the middle sheet.
            Image plain = null;
            foreach (Image im in card.GetComponentsInChildren<Image>(true)) if (im.name == "Rule") { plain = im; break; }
            if (plain != null && Look.Sprite("ui_paper_rule") != null)
            {
                plain.enabled = false;
                RectTransform line = LookParts.Picture(plain.transform, "ui_paper_rule", 0f, 0f, 1f, 1f).rectTransform;
                line.anchorMin = new Vector2(0f, 0.5f); line.anchorMax = new Vector2(1f, 0.5f);
                line.offsetMin = new Vector2(0f, -6f); line.offsetMax = new Vector2(0f, 6f);
            }
            if (sheet == 1) LookParts.Picture(card.transform, "ui_seal", 0.76f, 0.01f, 0.98f, 0.2f, aspect: true);
        }

        private void ClearNight()
        {
            if (_night == null) return;
            for (int i = _night.childCount - 1; i >= 0; i--) Destroy(_night.GetChild(i).gameObject);
        }

        /// <summary>What came home, kept in sight on every page of the evening.</summary>
        private void LookNight(ExpeditionReport r)
        {
            var v = UIFactory.VStack(_night, 0f);
            UIFactory.Stretch((RectTransform)v.transform);

            void Line(string what, string amount, Color color, float high = 36f, int size = UITheme.SizeBody + 2)
            {
                var row = UIFactory.Root(v.transform, "Line");
                UIFactory.FixedHeight(row.gameObject, high);
                LookParts.Text(row, what, size, color, TextAlignmentOptions.Left, 0f, 0f, 1f, 1f);
                if (amount != null) LookParts.Text(row, amount, size, color, TextAlignmentOptions.Right, 0f, 0f, 1f, 1f);
            }
            void Rule()
            {
                var gap = UIFactory.Root(v.transform, "Rule");
                UIFactory.FixedHeight(gap.gameObject, 21f);
                var rule = UIFactory.Panel(gap, UITheme.Alpha(UITheme.Brass, 0.55f), "Line");
                UIFactory.Place(rule.rectTransform, 0f, 0.46f, 1f, 0.54f);
            }

            Line("Brought home", null, UITheme.TextMid, 26f);
            var total = UIFactory.Label(v.transform, $"{r.TotalGold} g", 44, UITheme.Candle, TextAlignmentOptions.Left, font: UITheme.Display);
            UIFactory.FixedHeight(total.gameObject, 56f);
            Rule();
            Line("Fee", $"{r.goldPaidByGrade} g", UITheme.TextHi);
            Line("Loot", $"{r.goldFromLoot - r.guardianBounty} g", UITheme.TextHi);
            if (r.guardianBounty > 0) Line("Guardian", $"{r.guardianBounty} g", UITheme.TextHi);
            if (r.speedBonus > 0) Line("Quick hands", $"{r.speedBonus} g", UITheme.TextHi);
            Rule();
            if (r.herbDrops.Count == 0) Line("No herbs tonight", null, UITheme.TextMid);
            foreach (var kv in r.herbDrops) Line(kv.Key.ToString(), $"x{kv.Value}", UITheme.TextHi);
            Rule();
            var next = UIFactory.Label(v.transform, "Spend it on Upgrades, then Sleep to pick tomorrow's road.", UITheme.SizeBody + 1, UITheme.TextMid, TextAlignmentOptions.TopLeft);
            next.lineSpacing = 12f;
            UIFactory.Flex(next.gameObject, 1f, 1f);
        }

        // ------------------------------------------------------------- upgrades

        private static bool Has(RunState s, UpgradeDefinition up) => s.HasUpgrade(up.Id);

        private static bool CanBuy(RunState s, UpgradeDefinition up) =>
            !Has(s, up) && UpgradeCatalog.IsAvailable(up.Id, s) && s.gold >= up.Cost;

        private static string PriceTag(RunState s, UpgradeDefinition up) =>
            Has(s, up) ? up.IsBench ? "Installed" : "Owned" : UpgradeCatalog.IsAvailable(up.Id, s) ? $"Buy for {up.Cost} g" : "Locked";

        private Button PriceButton(Transform parent, RunState s, UpgradeDefinition up, float x0, float y0, float x1, float y1)
        {
            bool open = !Has(s, up) && UpgradeCatalog.IsAvailable(up.Id, s);
            string id = up.Id; int cost = up.Cost;
            var buy = UIFactory.Button(parent, PriceTag(s, up), open ? () => BuyUpgrade(id, cost) : (System.Action)null, primary: open);
            UIFactory.Place(buy.image.rectTransform, x0, y0, x1, y1);
            buy.interactable = CanBuy(s, up);
            return buy;
        }

        /// <summary>What an upgrade installs, drawn as it stands on its bench.</summary>
        private static void Draw(RectTransform box, RunState s, UpgradeDefinition up)
        {
            bool shut = !Has(s, up) && !UpgradeCatalog.IsAvailable(up.Id, s);
            var composed = ComposedPreview(up.Id);
            if (composed != null) { ShopPreview.Compose(box, composed); return; }
            foreach (Sprite sp in Preview(up.Id))
            {
                var icon = LookParts.Icon(box, sp, 0.03f, 0.03f, 0.97f, 0.97f);
                if (shut) icon.color = UITheme.Alpha(Color.white, 0.4f);
            }
        }

        /// <summary>
        /// Every upgrade at once, each with its own price button, and beside them the one
        /// under the pointer: large, with what it does.
        /// </summary>
        private void LookUpgrades(RunState s)
        {
            var benches = new List<UpgradeDefinition>();
            var road = new List<UpgradeDefinition>();
            UpgradeDefinition? first = null, bought = null;
            foreach (var up in UpgradeCatalog.All)
            {
                (up.IsBench ? benches : road).Add(up);
                if (up.Id == _justBought) bought = up;
                if (first == null && CanBuy(s, up)) first = up;
            }
            _detail = UIFactory.Root(_body, "Detail");
            if (_shelfLook)
            {
                UIFactory.Place(_detail, 0.72f, 0.06f, 1f, 0.97f);
                WallShelf("For the benches: each works differently from tomorrow", benches, s, 0.5f);
                WallShelf("For the road: what the party carries", road, s, 0f);
            }
            else
            {
                UIFactory.Place(_detail, 0.665f, 0f, 1f, 1f);
                Transform w = LookParts.Window(_body, "Stock", 0f, 0f, 0.66f, 1f);
                StockList(w, "For the benches", benches, s, 0.04f, 0.49f);
                StockList(w, "For the road", road, s, 0.51f, 0.96f);
            }
            Inspect(bought ?? first ?? benches[0], s);
            _justBought = null;
        }

        /// <summary>One shelf on the wall: the things stand on it, their price tags hang under it.</summary>
        private void WallShelf(string title, List<UpgradeDefinition> ups, RunState s, float y)
        {
            var part = UIFactory.Root(_body, "WallShelf");
            UIFactory.Place(part, 0f, y, 0.705f, y + 0.5f);
            var plate = LookParts.Window(part, "Plate", 0f, 0.87f, 1f, 0.97f);
            LookParts.Text(plate, title, UITheme.SizeBody, UITheme.Candle, TextAlignmentOptions.Left, 0.02f, 0f, 0.98f, 1f);
            LookParts.Picture(part, "ui_shelf", 0f, 0.30f, 1f, 0.46f);
            var row = UIFactory.HStack(part, 8f);
            UIFactory.Place((RectTransform)row.transform, 0.01f, 0f, 0.99f, 0.86f);
            foreach (var up in ups)
            {
                var it = up;
                var cell = UIFactory.Root(row.transform, "Upgrade");
                UIFactory.Flex(cell.gameObject, 1f, 1f, minWidth: 100f);
                cell.gameObject.AddComponent<Image>().color = Color.clear;   // the pointer finds the whole thing
                LookParts.OnHover(cell.gameObject, () => Inspect(it, s));
                var box = UIFactory.Root(cell, "Picture");
                UIFactory.Place(box, 0.03f, 0.50f, 0.97f, 0.98f);
                Draw(box, s, up);
                LookParts.Text(cell, up.DisplayName, UITheme.SizeBody - 1, UITheme.TextHi, TextAlignmentOptions.Center, 0.01f, 0.36f, 0.99f, 0.51f, wrap: true);
                LookParts.OnHover(PriceButton(cell, s, up, 0.02f, 0.13f, 0.98f, 0.31f).gameObject, () => Inspect(it, s), picked: true);
                if (up.Id == _justBought) UpgradeReveal.Play(cell);
            }
        }

        /// <summary>One column of the stock: a line each, the price at its end.</summary>
        private void StockList(Transform window, string title, List<UpgradeDefinition> ups, RunState s, float x0, float x1)
        {
            var col = UIFactory.VStack(window, 6f);
            UIFactory.Place((RectTransform)col.transform, x0, 0.05f, x1, 0.94f);
            var head = UIFactory.Label(col.transform, title, 24, UITheme.Candle, font: UITheme.Display);
            UIFactory.FixedHeight(head.gameObject, 44f);
            foreach (var up in ups)
            {
                var it = up;
                var line = UIFactory.Root(col.transform, "Upgrade");
                UIFactory.FixedHeight(line.gameObject, 82f);
                var back = UIFactory.Panel(line, UITheme.SurfaceHi, "Back");
                UIFactory.Stretch(back.rectTransform);
                LookParts.OnHover(line.gameObject, () => Inspect(it, s));
                var box = UIFactory.Root(line, "Picture");
                UIFactory.Place(box, 0.015f, 0.06f, 0.18f, 0.94f);
                Draw(box, s, up);
                LookParts.Text(line, up.DisplayName, UITheme.SizeBody + 1, Has(s, up) ? UITheme.Ok : UITheme.TextHi, TextAlignmentOptions.Left, 0.20f, 0.05f, 0.64f, 0.95f, wrap: true);
                LookParts.OnHover(PriceButton(line, s, up, 0.645f, 0.18f, 0.975f, 0.82f).gameObject, () => Inspect(it, s), picked: true);
                if (up.Id == _justBought) UpgradeReveal.Play(line);
            }
        }

        /// <summary>Shows one upgrade large: the thing itself, what it does and what it costs.</summary>
        private void Inspect(UpgradeDefinition up, RunState s)
        {
            if (_detail == null) return;
            for (int i = _detail.childCount - 1; i >= 0; i--) Destroy(_detail.GetChild(i).gameObject);
            bool shut = !Has(s, up) && !UpgradeCatalog.IsAvailable(up.Id, s);
            Transform at = _shelfLook ? LookParts.Sheet(_detail, "Sheet", 0f, 0f, 1f, 1f) : LookParts.Window(_detail, "Window", 0f, 0f, 1f, 1f);
            var shown = UIFactory.Panel(at, _shelfLook ? UITheme.Slate : UITheme.Line, "Preview");
            UIFactory.Place(shown.rectTransform, 0.08f, 0.50f, 0.92f, 0.95f);
            var box = UIFactory.Root(shown.transform, "Picture");
            UIFactory.Place(box, 0.05f, 0.05f, 0.95f, 0.95f);
            Draw(box, s, up);
            LookParts.Text(at, up.DisplayName, 32, UITheme.Candle, TextAlignmentOptions.TopLeft, 0.08f, 0.37f, 0.92f, 0.475f, display: true, wrap: true);
            LookParts.Text(at, up.IsBench ? $"Goes to the {up.Bench} bench" : "Goes with the party", UITheme.SizeBody, UITheme.TextLow, TextAlignmentOptions.TopLeft, 0.08f, 0.32f, 0.92f, 0.37f);
            LookParts.Text(at, shut ? $"{up.Description}\n{UpgradeCatalog.UnlockHint(up.Id)}" : up.Description, 20, UITheme.TextHi, TextAlignmentOptions.TopLeft, 0.08f, 0.15f, 0.92f, 0.315f, wrap: true);
            PriceButton(at, s, up, 0.08f, 0.04f, 0.92f, 0.125f);
        }

        // ------------------------------------------------------------- the party

        private int _cell;

        // The fighter list on the left, one card under another; the muster scroll on the right.
        private const float ListRight = 0.49f, ListTop = 0.885f, CardGap = 0.015f;

        /// <summary>
        /// A fighter in the list, hired or asking to be: face, name, perk and level, how they fight in
        /// a line, and room for two buttons (<see cref="CardSlot"/>). Clicking it unrolls their scroll.
        /// </summary>
        private Transform FighterCard(Transform parent, RunState s, HeroRecord hero, string pick, string perkLine)
        {
            bool picked = pick == _picked;
            Image card = UIKit.Surface(parent, out Transform at, UITheme.SurfaceHi, picked ? UITheme.Candle : UITheme.LineSoft, "FighterCard", picked ? 3f : 2f);
            float h = (ListTop - CardGap * (HeroCatalog.MaxRoster - 1)) / HeroCatalog.MaxRoster, y1 = ListTop - _cell++ * (h + CardGap);
            UIFactory.Place(card.rectTransform, 0f, y1 - h, ListRight, y1);
            var area = LookParts.Area(at, "Pick", () => { if (_picked == pick) return; _picked = pick; AudioManager.Play(Sfx.Confirm); ShowRoster(); });
            UIFactory.Stretch((RectTransform)area.transform);

            var portrait = UIKit.Portrait(at, PixelSprites.Buyer(hero.portraitId), 64f);
            UIFactory.Place((RectTransform)portrait.transform.parent.parent, 0.035f, 0.13f, 0.29f, 0.88f);
            portrait.raycastTarget = false;
            LookParts.Text(at, hero.displayName, 25, UITheme.TextHi, TextAlignmentOptions.Left, 0.32f, 0.74f, 0.97f, 0.9f);
            LookParts.Icon(at, PixelSprites.ElementIcon(hero.affinity), 0.32f, 0.6f, 0.355f, 0.7f);
            LookParts.Text(at, perkLine, UITheme.SizeBody, UITheme.Element(hero.affinity), TextAlignmentOptions.Left, 0.37f, 0.6f, 0.97f, 0.7f);
            HeroArchetype kind = HeroPerks.Archetype(hero.archetypeId);
            LookParts.Text(at, $"{kind.DisplayName}: {HeroPerks.Reach(kind)}, runs at {Mathf.RoundToInt(kind.RetreatHealthFraction * 100f)}% health",
                UITheme.SizeBody, UITheme.TextMid, TextAlignmentOptions.Left, 0.32f, 0.46f, 0.97f, 0.57f);
            return at;
        }

        /// <summary>The two button places at the foot of a fighter card (x0, y0, x1, y1).</summary>
        private static readonly Vector4[] CardSlots = { new Vector4(0.32f, 0.12f, 0.635f, 0.32f), new Vector4(0.655f, 0.12f, 0.97f, 0.32f) };

        private static void CardSlot(Component button, int slot)
        {
            Vector4 b = CardSlots[slot];
            UIFactory.Place((RectTransform)button.transform, b.x, b.y, b.z, b.w);
        }

        private Transform LookParty(string title)
        {
            _cell = 0;
            Transform head = LookParts.Window(_body, "Heading", 0f, 0.9f, ListRight, 1f);
            bool note = !string.IsNullOrEmpty(LevelUpNote);
            LookParts.Text(head, title, UITheme.SizeHeading, UITheme.Candle, TextAlignmentOptions.Left, 0.04f, note ? 0.45f : 0f, 0.98f, 1f);
            if (note)
                LookParts.Text(head, LevelUpNote, UITheme.SizeSmall, UITheme.CandleHot, TextAlignmentOptions.Left, 0.04f, 0.05f, 0.98f, 0.5f);
            var cards = UIFactory.Root(_body, "Cards");
            UIFactory.Stretch(cards);
            return cards;
        }

        // ------------------------------------------------------- the muster scroll

        /// <summary>
        /// The picked fighter's muster scroll, built from the rendered parchment and its parts: what
        /// they want and what to watch for either side of their bust, a breastplate for every fifty
        /// points of health, brass-pinned bars whose pale end is what the next level adds, and the
        /// wax seal once they have signed on. Every figure is read live, so a level or a piece of
        /// road kit changes it at once. Laid out in the parchment's own 1240x1480 pixels.
        /// </summary>
        private void MusterScroll(Transform parent, RunState s, HeroRecord hero, bool hired, int price)
        {
            if (hero == null) return;
            var holder = UIFactory.Root(parent, "MusterScroll");
            UIFactory.Place(holder, ListRight + 0.01f, 0f, 1f, 1f);
            var paper = UIFactory.Root(holder, "Paper");
            UIFactory.Stretch(paper);
            var fit = paper.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = W / H;

            Color ink = new Color32(58, 38, 30, 255), soft = new Color32(112, 82, 62, 255), red = new Color32(140, 36, 30, 255), green = new Color32(58, 98, 44, 255);
            const TextAlignmentOptions mid = TextAlignmentOptions.Center, left = TextAlignmentOptions.Left, right = TextAlignmentOptions.Right;
            TextMeshProUGUI T(string text, int size, Color c, TextAlignmentOptions a, float x0, float y0, float x1, float y1, bool display = false, bool wrap = false) =>
                LookParts.Text(paper, text, size, c, a, x0 / W, 1f - y1 / H, x1 / W, 1f - y0 / H, display, wrap);
            Image Pic(string key, float cx, float cy, float w, float h) =>
                LookParts.Picture(paper, key, (cx - w / 2f) / W, 1f - (cy + h / 2f) / H, (cx + w / 2f) / W, 1f - (cy - h / 2f) / H, aspect: true);
            Image Box(Transform under, Color c, float x0, float y0, float x1, float y1)
            {
                var b = UIFactory.Panel(under, c, "Fill");
                b.raycastTarget = false;
                UIFactory.Place(b.rectTransform, x0 / W, 1f - y1 / H, x1 / W, 1f - y0 / H);
                return b;
            }
            void Rule(float y)
            {
                Box(paper, new Color32(150, 112, 74, 255), 200f, y - 1f, W - 200f, y + 1f);
                Box(paper, new Color32(168, 116, 48, 255), W / 2f - 6f, y - 6f, W / 2f + 6f, y + 6f).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            Pic("muster_scroll", W / 2f, H / 2f, W, H);
            HeroArchetype kind = HeroPerks.Archetype(hero.archetypeId);
            T(hero.displayName, 30, ink, mid, 150f, 200f, W - 150f, 272f, display: true);
            T($"{kind.DisplayName}. {kind.Blurb.Split('.')[0]}", 17, soft, mid, 150f, 266f, W - 150f, 302f);

            // The bust in its oval, what they want on the left, what to watch for on the right.
            const float cx = W / 2f, cy = 536f, lx = 282f, rx = W - 282f;
            Pic("muster_frame", cx, cy, 384f, 448f);
            Image oval = Box(paper, Color.white, cx - 134f, cy - 158f, cx + 134f, cy + 158f);
            oval.sprite = Art.BossArt.Disc();
            oval.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Sprite face = PixelSprites.Buyer(hero.portraitId);
            float fw = face != null ? 300f * face.rect.width / face.rect.height : 0f;
            var bust = LookParts.Icon(oval.transform, face, (134f - fw / 2f) / 268f, -4f / 316f, (134f + fw / 2f) / 268f, 300f / 316f - 4f / 316f);
            bust.raycastTarget = false;

            string el = hero.affinity.ToString();
            T("Wants", 17, soft, mid, lx - 130f, 385f, lx + 130f, 420f);
            Pic("flask_" + el, lx, 500f, 120f, 150f);
            T($"{el} flask", 18, ink, mid, lx - 150f, 582f, lx + 150f, 618f);
            T($"+{Mathf.RoundToInt((HeroPerks.AttunementMultiplier - 1f) * 100f)}% damage", 17, green, mid, lx - 150f, 620f, lx + 150f, 652f);
            var (weak, line) = HeroPerks.Weakness(hero.archetypeId);
            T("Weakness", 17, soft, mid, rx - 130f, 385f, rx + 130f, 420f);
            T(weak, 18, red, mid, rx - 150f, 430f, rx + 150f, 468f);
            T(line, 16, ink, TextAlignmentOptions.Top, rx - 120f, 470f, rx + 120f, 560f, wrap: true);
            T("Shrugs off", 17, soft, mid, rx - 130f, 583f, rx + 130f, 618f);
            LookParts.Icon(paper, PixelSprites.ElementIcon(hero.affinity), (rx - 80f) / W, 1f - 658f / H, (rx - 44f) / W, 1f - 622f / H).raycastTarget = false;
            T(el, 17, ink, left, rx - 38f, 622f, rx + 120f, 658f);
            Rule(764f);

            // Armour: one breastplate for every fifty points of health, the last part filled.
            HeroStats now = HeroStats.For(hero.level, s);
            HeroStats? next = HeroCatalog.CanLevel(hero) ? HeroStats.For(hero.level + 1, s) : (HeroStats?)null;
            T("Armour", 18, ink, left, 200f, 780f, 520f, 816f);
            T($"{now.Hp} health" + (next is { } n ? $"   ({n.Hp} next)" : ""), 17, soft, right, 560f, 780f, W - 200f, 816f).name = "ScrollHealth";
            for (int i = 0; i < Plates; i++)
            {
                float x = cx - 118f * (Plates - 1) / 2f + i * 118f, k = Mathf.Clamp01(now.Hp / (float)HpPerPlate - i);
                Pic("muster_slot", x, 898f, 112f, 152f).color = new Color(1f, 1f, 1f, 0.45f);
                Image plate = Pic("muster_plate", x, 898f, 112f, 152f);
                plate.type = Image.Type.Filled;
                plate.fillMethod = Image.FillMethod.Vertical;
                plate.fillOrigin = (int)Image.OriginVertical.Bottom;
                plate.fillAmount = k;
                plate.enabled &= k > 0f;
            }
            Rule(988f);

            // The bars: brass-pinned, the pale end what the next level adds.
            void Bar(float y, string what, float has, float then, string shown, Color col)
            {
                T(what, 18, ink, left, 200f, y - 18f, 540f, y + 18f);
                Pic("muster_bar", 758f, y, 420f, 60f);
                const float l = 578f, w = 360f;
                if (then > has) Box(paper, new Color32(214, 178, 110, 255), l, y - 14f, l + w * Mathf.Clamp01(then), y + 14f);
                Box(paper, col, l, y - 14f, l + w * Mathf.Clamp01(has), y + 14f);
                Box(paper, Color.Lerp(col, Color.white, 0.3f), l, y - 14f, l + w * Mathf.Clamp01(has), y - 9f);
                T(shown, 18, ink, right, 960f, y - 18f, W - 190f, y + 18f);
            }
            int flasks = LoadoutBuilder.AmmoFor(PotionGrade.Poor);   // the least a fighter carries: a better brew adds to it
            Bar(1030f, "Damage a flask", now.Damage / 60f, next is { } d ? d.Damage / 60f : 0f, $"{now.Damage}", new Color32(176, 66, 44, 255));
            Bar(1084f, "Flasks carried", (flasks + now.FlaskBonus) / 44f, next is { } f ? (flasks + f.FlaskBonus) / 44f : 0f, $"{flasks + now.FlaskBonus}", new Color32(64, 112, 150, 255));
            Bar(1138f, "Nerve", 1f - kind.RetreatHealthFraction, 0f, $"{Mathf.RoundToInt(kind.RetreatHealthFraction * 100f)}%", new Color32(104, 128, 62, 255));
            Bar(1192f, "Distance", kind.IdealRange / 11f, 0f, $"{kind.IdealRange:0.#}", new Color32(150, 112, 58, 255));

            // Signed on, with the seal pressed on, or still asking.
            if (hired)
            {
                Pic("muster_ribbon", cx + 262f, 1330f, 200f, 200f);
                Pic("muster_seal", cx + 262f, 1290f, 176f, 176f);
            }
            T(hired ? $"Signed on, level {hero.level}" : $"Asks {price} g to sign on", 18, ink, left, 250f, 1244f, 760f, 1280f).name = "ScrollSigned";
            Box(paper, soft, 250f, 1293f, 610f, 1295f);
            T(hired ? "in the shop's service" : "not yet signed", 15, soft, mid, 250f, 1302f, 610f, 1334f);
        }

        private const float W = 1240f, H = 1480f;
        private const int Plates = 6, HpPerPlate = 50;
    }
}
