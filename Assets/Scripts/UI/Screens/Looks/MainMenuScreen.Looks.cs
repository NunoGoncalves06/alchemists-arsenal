using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;

namespace AlchemistsArsenal.UI
{
    /// <summary>The title screen of each sample look. Same actions, same clicks, another page.</summary>
    public partial class MainMenuScreen
    {
        private RectTransform _rows;

        private static readonly (string icon, string text)[] Rows =
            { ("NewGame", "New game"), ("Settings", "Settings"), ("Credits", "Credits"), ("Quit", "Quit") };

        private static System.Action RowAction(int i) => i switch
        {
            0 => () => SlotScreen.Open(newGame: true),
            1 => () => UIManager.Instance.Show(ScreenId.Settings),
            2 => () => UIManager.Instance.Show(ScreenId.Credits),
            _ => Quit,
        };

        private void BuildLook()
        {
            UIFactory.Box(transform, UITheme.Ground, Rt);
            LookParts.Picture(transform, "title_bg", 0f, 0f, 1f, 1f);
            switch (Look.Now)
            {
                case Look.Kind.Library: BuildShelfMenu(); break;
                case Look.Kind.Crypt: BuildNightMenu(); break;
                default: BuildJournalMenu(); break;
            }
        }

        private void ContinueCard(Transform parent, float x0, float y0, float x1, float y1)
        {
            var root = UIFactory.Root(parent, "ContinueCard");
            UIFactory.Place(root, x0, y0, x1, y1);
            _card = root.gameObject;
        }

        // ------------------------------------------------------------- library: a banner and a shelf

        private void BuildShelfMenu()
        {
            // the name hangs in the room on the shop's own banner
            var banner = LookParts.Picture(transform, "ui_banner", 0.035f, 0.17f, 0.265f, 1.02f).transform;
            LookParts.Text(banner, "Alchemist's\nArsenal", 64, UITheme.Candle, TextAlignmentOptions.Center, 0.06f, 0.70f, 0.94f, 0.93f, display: true);
            _sub = LookParts.Text(banner, "", UITheme.SizeBody, UITheme.TextMid, TextAlignmentOptions.Top, 0.12f, 0.55f, 0.88f, 0.69f, wrap: true);

            ContinueCard(banner, 0.1f, 0.17f, 0.9f, 0.52f);
            _summary = LookParts.Text(_card.transform, "", UITheme.SizeHeading, UITheme.TextHi, TextAlignmentOptions.Center, 0f, 0.62f, 1f, 1f, wrap: true);
            _slotLine = LookParts.Text(_card.transform, "", UITheme.SizeSmall, UITheme.TextMid, TextAlignmentOptions.Center, 0f, 0.48f, 1f, 0.62f);
            _continue = UIFactory.Button(_card.transform, "CONTINUE", ContinueLatest);
            UIFactory.Place(_continue.image.rectTransform, 0.06f, 0.22f, 0.94f, 0.44f);
            _otherSaves = UIFactory.Button(_card.transform, "Other saves", () => SlotScreen.Open(newGame: false), primary: false);
            UIFactory.Place(_otherSaves.image.rectTransform, 0.06f, 0.02f, 0.94f, 0.18f);

            // the menu stands on a shelf: a thing for each choice
            LookParts.Picture(transform, "ui_shelf", 0f, 0f, 1f, 0.13f);
            for (int i = 0; i < Rows.Length; i++)
            {
                float x = 0.34f + i * 0.155f;
                var b = LookParts.Area(transform, Rows[i].text, RowAction(i));
                UIFactory.Place((RectTransform)b.transform, x, 0.005f, x + 0.145f, 0.33f);
                b.targetGraphic = LookParts.Picture(b.transform, "rail_" + Rows[i].icon, 0.06f, 0.365f, 0.94f, 1f, aspect: true);
                UIFactory.BoardStates(b);
                var states = b.colors;   // the picked thing lights up for the keyboard as it does under the pointer
                states.normalColor = new Color(0.78f, 0.78f, 0.78f);
                states.selectedColor = Color.white;
                b.colors = states;
                LookParts.Text(b.transform, Rows[i].text, 27, UITheme.TextHi, TextAlignmentOptions.Center, 0f, 0.04f, 1f, 0.26f, display: true);
            }
            _warn = LookParts.Text(transform, "", UITheme.SizeSmall, UITheme.Danger, TextAlignmentOptions.Left, 0.34f, 0.335f, 0.9f, 0.375f);
        }

        // ------------------------------------------------------------- crypt: words on the night

        private void BuildNightMenu()
        {
            var name = LookParts.Text(transform, "Alchemist's Arsenal", 90, UITheme.TextHi, TextAlignmentOptions.Right, 0.3f, 0.83f, 0.955f, 1f, display: true);
            LookParts.Shadow(name, UITheme.Ground, 5f);
            _sub = LookParts.Text(transform, "", UITheme.SizeHeading, UITheme.TextHi, TextAlignmentOptions.Right, 0.4f, 0.805f, 0.955f, 0.85f);
            UIFactory.Place(UIFactory.Panel(transform, UITheme.Surface, "Choices").rectTransform, 0.77f, 0.012f, 0.975f, 0.272f);

            ContinueCard(transform, 0.5f, 0.30f, 0.955f, 0.42f);
            UIFactory.Place(UIFactory.Panel(_card.transform, UITheme.Surface, "Window").rectTransform, 0.13f, -0.13f, 1.044f, 1.13f);
            _summary = LookParts.Text(_card.transform, "", UITheme.SizeHeading + 4, UITheme.Candle, TextAlignmentOptions.Right, 0f, 0f, 0.62f, 0.45f);
            _slotLine = LookParts.Text(_card.transform, "", UITheme.SizeBody, UITheme.TextMid, TextAlignmentOptions.Right, 0f, 0.5f, 0.62f, 0.95f);
            _continue = NightRow(_card.transform, "Continue", ContinueLatest, 0.66f, 0f, 1f, 0.45f);
            _otherSaves = NightRow(_card.transform, "Other saves", () => SlotScreen.Open(newGame: false), 0.66f, 0.5f, 1f, 0.95f);

            for (int i = 0; i < Rows.Length; i++)
                NightRow(transform, Rows[i].text, RowAction(i), 0.80f, 0.205f - i * 0.058f, 0.955f, 0.262f - i * 0.058f);
            _warn = LookParts.Text(transform, "", UITheme.SizeBody, UITheme.Danger, TextAlignmentOptions.Left, 0.04f, 0.04f, 0.6f, 0.08f);
        }

        /// <summary>A choice is only its word; a dagger points at the one you are on.</summary>
        private static Button NightRow(Transform parent, string text, System.Action onClick, float x0, float y0, float x1, float y1)
        {
            var b = LookParts.Area(parent, text, onClick);
            UIFactory.Place((RectTransform)b.transform, x0, y0, x1, y1);
            b.targetGraphic = LookParts.Picture(b.transform, "ui_cursor", -0.06f, 0.15f, 0.2f, 0.85f, aspect: true);
            LookParts.Text(b.transform, text, 30, UITheme.TextHi, TextAlignmentOptions.Right, 0.1f, 0f, 1f, 1f);
            return b;
        }

        // ------------------------------------------------------------- workshop: a page of the journal

        private void BuildJournalMenu()
        {
            var board = UIFactory.Panel(transform, UITheme.Surface, "Board");
            UIFactory.Place(board.rectTransform, 0f, 0f, 0.30f, 1f);
            LookParts.Text(board.transform, "Alchemist's\nArsenal", 62, UITheme.Candle, TextAlignmentOptions.Left, 0.1f, 0.76f, 0.95f, 0.95f, display: true);

            var page = UIFactory.Panel(board.transform, UITheme.Parchment, "Page");
            UIFactory.Place(page.rectTransform, 0.08f, 0.05f, 0.92f, 0.75f);
            _sub = LookParts.Text(page.transform, "", UITheme.SizeBody, UITheme.TextMid, TextAlignmentOptions.TopLeft, 0.08f, 0.84f, 0.92f, 0.96f, wrap: true);

            ContinueCard(page.transform, 0f, 0.52f, 1f, 0.82f);
            _summary = LookParts.Text(_card.transform, "", UITheme.SizeHeading, UITheme.TextHi, TextAlignmentOptions.Left, 0.08f, 0.74f, 0.94f, 1f);
            _slotLine = LookParts.Text(_card.transform, "", UITheme.SizeSmall, UITheme.TextLow, TextAlignmentOptions.Left, 0.08f, 0.58f, 0.6f, 0.74f);
            _continue = UIFactory.Button(_card.transform, "CONTINUE", ContinueLatest);
            UIFactory.Place(_continue.image.rectTransform, 0.08f, 0.28f, 0.92f, 0.56f);
            _otherSaves = JournalRow(_card.transform, "Other saves", () => SlotScreen.Open(newGame: false), UITheme.SizeBody, 0.02f, 0.22f);

            _rows = UIFactory.Root(page.transform, "Rows");
            for (int i = 0; i < Rows.Length; i++)
                JournalRow(_rows, Rows[i].text, RowAction(i), 30, 0.78f - i * 0.22f, 0.98f - i * 0.22f);
            _warn = LookParts.Text(page.transform, "", UITheme.SizeSmall, UITheme.Danger, TextAlignmentOptions.Left, 0.08f, 0.01f, 0.95f, 0.05f);
        }

        /// <summary>A line of the page, with a wash of ink under the pointer.</summary>
        private static Button JournalRow(Transform page, string text, System.Action onClick, int size, float y0, float y1)
        {
            var b = LookParts.Area(page, text, onClick);
            UIFactory.Place((RectTransform)b.transform, 0f, y0, 1f, y1);
            var wash = UIFactory.Panel(b.transform, UITheme.Alpha(UITheme.Candle, 0.45f), "Mark");
            wash.raycastTarget = false;
            UIFactory.Place(wash.rectTransform, 0.04f, 0.04f, 0.96f, 0.96f);
            b.targetGraphic = wash;
            LookParts.Text(b.transform, text, size, UITheme.TextHi, TextAlignmentOptions.Left, 0.08f, 0f, 0.92f, 1f, display: true);
            return b;
        }
    }
}
