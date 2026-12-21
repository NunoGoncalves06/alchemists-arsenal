using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Combat;
using AlchemistsArsenal.Core;

namespace AlchemistsArsenal.UI
{
    /// <summary>What the small screens of both looks share.</summary>
    internal static class LookPages
    {
        public static bool Library => Look.Now == Look.Kind.Library;
        public const TextAlignmentOptions Mid = TextAlignmentOptions.Center, Left = TextAlignmentOptions.Left, Top = TextAlignmentOptions.Top, TopLeft = TextAlignmentOptions.TopLeft;

        /// <summary>A page reached from the title: the same room, its name on the banner or in a window, and the way back.</summary>
        public static TextMeshProUGUI Page(Transform page, RectTransform rt, string title, System.Action back)
        {
            LookParts.Room(page, rt, "title_bg", Library ? 0.5f : 0f);
            if (Library)
            {
                Transform banner = LookParts.Banner(page);
                Back(banner, back, 0.15f, 0.19f, 0.85f, 0.28f);
                return LookParts.Text(banner, title, 44, UITheme.Candle, Mid, 0.06f, 0.70f, 0.94f, 0.92f, display: true, wrap: true);
            }
            Back(LookParts.Window(page, "Back", 0.80f, 0.02f, 0.98f, 0.14f), back, 0.1f, 0.2f, 0.9f, 0.8f);
            return LookParts.Text(LookParts.Window(page, "Name", 0.02f, 0.885f, 0.42f, 0.985f), title, 38, UITheme.Candle, Left, 0.06f, 0.1f, 0.95f, 0.95f, display: true);
        }

        private static void Back(Transform at, System.Action back, float x0, float y0, float x1, float y1) =>
            UIFactory.Place(UIFactory.Button(at, "BACK", back, primary: false).image.rectTransform, x0, y0, x1, y1);
    }

    public partial class BootScreen
    {
        private void BuildLook()
        {
            LookParts.Room(transform, Rt, "title_bg", 0.72f);
            bool library = LookPages.Library;
            if (library) LookParts.Banner(transform, 0.385f, 0.14f, 0.615f, 1.02f);
            var crest = UIFactory.Icon(transform, PixelSprites.BootLogo(), 10f);
            UIFactory.Place(crest.rectTransform, 0.44f, 0.60f, 0.56f, 0.81f);
            LookParts.Text(transform, library ? "Alchemist's\nArsenal" : "Alchemist's Arsenal", library ? 58 : 92, UITheme.Candle, LookPages.Mid, 0.1f, 0.38f, 0.9f, 0.58f, display: true);
            LookParts.Text(transform, $"Art by {Look.Artist}. Sounds made for this game. Music made with AI.", UITheme.SizeBody, UITheme.TextMid, LookPages.Mid, 0.1f, 0.03f, 0.9f, 0.08f);
        }
    }

    public partial class SettingsScreen
    {
        private void BuildLook()
        {
            LookPages.Page(transform, Rt, "Settings", Leave);
            Controls(LookPages.Library ? LookParts.Window(transform, "Levels", 0.34f, 0.25f, 0.90f, 0.86f) : LookParts.Window(transform, "Levels", 0.02f, 0.02f, 0.62f, 0.46f));
        }

        /// <summary>The three levels and the two switches, shared with the pause menu.</summary>
        internal static void Controls(Transform panel)
        {
            var col = UIFactory.VStack(panel, 6f, new RectOffset(54, 54, 44, 40));
            col.childAlignment = TextAnchor.MiddleLeft;
            col.childForceExpandHeight = true;
            UIFactory.Stretch((RectTransform)col.transform);
            Slider(col.transform, "Master volume", () => SettingsService.MasterVolume, v => SettingsService.MasterVolume = v);
            Slider(col.transform, "Music", () => SettingsService.MusicVolume, v => SettingsService.MusicVolume = v);
            Slider(col.transform, "Sound", () => SettingsService.SfxVolume, v => SettingsService.SfxVolume = v);
            Toggle(col.transform, "Reduce motion", () => SettingsService.ReduceMotion, v => SettingsService.ReduceMotion = v);
            Toggle(col.transform, "Screen shake", () => SettingsService.ScreenShake, v => SettingsService.ScreenShake = v);
        }
    }

    public partial class SlotScreen
    {
        private void BuildLook()
        {
            _title = LookPages.Page(transform, Rt, "", () => UIManager.Instance.Show(ScreenId.MainMenu));
            _title.fontSize *= 0.75f;
            if (LookPages.Library) LookParts.Picture(transform, "ui_shelf", 0.31f, 0.515f, 0.985f, 0.635f);

            for (int i = 0; i < SaveSystem.Slots; i++)
            {
                int slot = i;
                System.Action go = () => Choose(slot), del = () => AskDelete(slot);
                if (LookPages.Library)
                {
                    // a book for each run, and the note that hangs under it
                    float x = 0.335f + i * 0.215f;
                    LookParts.Picture(transform, "rail_NewGame", x + 0.015f, 0.585f, x + 0.18f, 0.87f, aspect: true);
                    Transform note = LookParts.Sheet(transform, "Slot" + i, x, 0.10f, x + 0.195f, 0.50f);
                    _head[i] = LookParts.Text(note, $"Slot {i + 1}", 28, UITheme.Candle, LookPages.Left, 0.1f, 0.84f, 0.9f, 0.96f, display: true);
                    _body[i] = LookParts.Text(note, "", UITheme.SizeBody, UITheme.TextMid, LookPages.TopLeft, 0.1f, 0.40f, 0.92f, 0.83f, wrap: true);
                    _go[i] = UIFactory.Button(note, "", go);
                    UIFactory.Place(_go[i].image.rectTransform, 0.08f, 0.20f, 0.92f, 0.37f);
                    _del[i] = UIFactory.Button(note, "DELETE", del, primary: false);
                    UIFactory.Place(_del[i].image.rectTransform, 0.5f, 0.06f, 0.92f, 0.17f);
                    continue;
                }
                float y = 0.32f - i * 0.15f;
                Transform line = LookParts.Window(transform, "Slot" + i, 0.02f, y, 0.78f, y + 0.142f);
                _head[i] = LookParts.Text(line, $"Slot {i + 1}", 30, UITheme.Candle, LookPages.Left, 0.04f, 0f, 0.16f, 1f, display: true);
                _body[i] = LookParts.Text(line, "", UITheme.SizeBody + 1, UITheme.TextHi, LookPages.Left, 0.17f, 0f, 0.56f, 1f);
                _go[i] = UIFactory.Button(line, "", go);
                UIFactory.Place(_go[i].image.rectTransform, 0.57f, 0.24f, 0.80f, 0.76f);
                _del[i] = UIFactory.Button(line, "DELETE", del, primary: false);
                UIFactory.Place(_del[i].image.rectTransform, 0.82f, 0.24f, 0.96f, 0.76f);
            }
            BuildDeleteModal();
        }
    }

    public partial class CreditsScreen
    {
        private void BuildLook()
        {
            bool library = LookPages.Library;
            LookPages.Page(transform, Rt, "Credits", () => UIManager.Instance.Show(ScreenId.MainMenu));
            Transform sheet = library ? LookParts.Sheet(transform, "Scroll", 0.36f, 0.06f, 0.92f, 0.94f) : LookParts.Window(transform, "Names", 0.02f, 0.02f, 0.78f, 0.50f);
            string art = library
                ? "Fantasy Props, Medieval Village, Stylized Nature, Characters, Animations\nand Monsters, by Quaternius (quaternius.com). Jar by CreativeTrio.\nFlames by Thomas Iché, Unity. All CC0"
                : "The GothicVania packs (Legacy Collection, Town, Church and Swamp),\nby Ansimuz (Luis Zuno). CC0, ansimuz.itch.io";
            string type = library
                ? "Vollkorn SC, by Friedrich Althausen. Bitter, by Huerta Tipográfica.\nSIL Open Font License"
                : "Jacquard 24, by Sarah Cadigan-Fried. Pixelify Sans, by Stefie Justprince, some letters redrawn here.\nSIL Open Font License";
            (string head, string body)[] parts =
            {
                ("Art", art), ("Letters", type),
                ("Made here", "The story, the sound effects, the spoken voices, and the small drawings\nthe packs do not have"),
                ("Music", "Generated with Google's generative AI"),
                ("Built with", "Unity 6"),
            };
            float y = library ? 0.94f : 0.91f;
            foreach (var (head, body) in parts)
            {
                int more = body.Split('\n').Length - 1;
                float h = library ? 0.14f + 0.045f * more : more > 0 ? 0.19f : 0.12f;
                float left = library ? 0.09f : 0.05f, words = library ? 0.09f : 0.24f, under = library ? 0.06f : 0f;
                LookParts.Text(sheet, head, library ? 26 : UITheme.SizeBody + 3, UITheme.Candle, LookPages.TopLeft, left, y - h, 0.92f, y, display: library);
                LookParts.Text(sheet, body, UITheme.SizeBody + (library ? 2 : 1), UITheme.TextHi, LookPages.TopLeft, words, y - h - under, 0.97f, y - under);
                y -= h;
            }
        }
    }

    public partial class DayIntroScreen
    {
        private void BuildLook()
        {
            if (LookPages.Library)
            {
                LookParts.Room(transform, Rt, "st_shop_dawn", 0.15f);
                Transform banner = LookParts.Banner(transform, 0.36f, 0.14f, 0.64f, 1.02f);
                _title = LookParts.Text(banner, "", 46, UITheme.Candle, LookPages.Mid, 0.06f, 0.62f, 0.94f, 0.90f, display: true, wrap: true);
                _flavour = LookParts.Text(banner, "", 22, UITheme.TextHi, LookPages.Top, 0.12f, 0.38f, 0.88f, 0.60f, wrap: true);
                _whisper = LookParts.Text(banner, "", UITheme.SizeBody, UITheme.TextMid, LookPages.Top, 0.12f, 0.19f, 0.88f, 0.36f, wrap: true);
            }
            else
            {
                LookParts.Room(transform, Rt, "title_bg", 0f);
                Transform band = LookParts.Window(transform, "Band", 0.004f, 0.005f, 0.996f, 0.37f);
                _title = LookParts.Text(band, "", 64, UITheme.Candle, LookPages.Mid, 0.03f, 0.52f, 0.97f, 0.92f, display: true);
                _flavour = LookParts.Text(band, "", 25, UITheme.TextHi, LookPages.Mid, 0.05f, 0.30f, 0.95f, 0.52f, wrap: true);
                _whisper = LookParts.Text(band, "", UITheme.SizeBody + 2, UITheme.TextMid, LookPages.Mid, 0.05f, 0.10f, 0.95f, 0.29f, wrap: true);
            }
            _whisper.fontStyle = FontStyles.Italic;
        }
    }

    public partial class HandoffScreen
    {
        private Image _roadView;
        private TextMeshProUGUI _roadName;

        private void BuildLook()
        {
            UIFactory.Box(transform, UITheme.Ground, Rt);
            void Begin(Transform at, float x0, float y0, float x1, float y1) =>
                UIFactory.Place(UIFactory.Button(at, "BEGIN EXPEDITION", () => GameLoopManager.Instance.BeginAfternoon()).image.rectTransform, x0, y0, x1, y1);
            if (LookPages.Library)
            {
                LookParts.Picture(transform, "st_shop_dawn", 0f, 0f, 1f, 1f);
                Transform banner = LookParts.Banner(transform);
                LookParts.Text(banner, "Today's party", 44, UITheme.Candle, LookPages.Mid, 0.06f, 0.75f, 0.94f, 0.92f, display: true, wrap: true);
                _sub = LookParts.Text(banner, "", UITheme.SizeBody + 1, UITheme.TextMid, LookPages.Top, 0.1f, 0.64f, 0.9f, 0.75f, wrap: true);
                _roadView = LookParts.Framed(banner, null, 0.12f, 0.36f, 0.88f, 0.61f);
                _roadName = LookParts.Text(banner, "", 24, UITheme.TextHi, LookPages.Top, 0.08f, 0.24f, 0.92f, 0.345f, display: true, wrap: true);
                LookParts.Picture(transform, "ui_shelf", 0f, 0f, 1f, 0.13f);
                Begin(transform, 0.72f, 0.022f, 0.965f, 0.105f);
            }
            else
            {
                _roadView = LookParts.Picture(transform, "title_bg", 0f, 0.36f, 1f, 1f);
                Transform name = LookParts.Window(transform, "Road", 0.30f, 0.86f, 0.70f, 0.985f);
                _roadName = LookParts.Text(name, "", 32, UITheme.Candle, LookPages.Mid, 0.03f, 0.42f, 0.97f, 0.95f, display: true);
                _sub = LookParts.Text(name, "", UITheme.SizeBody, UITheme.TextMid, LookPages.Mid, 0.03f, 0.12f, 0.97f, 0.45f);
                var deck = UIFactory.Panel(transform, UITheme.Line, "Deck");
                UIFactory.Place(deck.rectTransform, 0f, 0f, 1f, 0.36f);
                LookParts.Window(transform, "Places", 0.004f, 0.01f, 0.797f, 0.355f);   // stands empty where a fighter could
                Begin(LookParts.Window(transform, "Go", 0.80f, 0.01f, 0.996f, 0.355f), 0.09f, 0.34f, 0.91f, 0.66f);
            }
            var row = UIFactory.HStack(transform, LookPages.Library ? 14f : 6f);
            row.childAlignment = LookPages.Library ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            _row = (RectTransform)row.transform;
            if (LookPages.Library) UIFactory.Place(_row, 0.30f, 0.20f, 0.965f, 0.90f);
            else UIFactory.Place(_row, 0.004f, 0.01f, 0.797f, 0.355f);
        }

        private void ShowRoad(RunState s)
        {
            if (_roadView == null || s == null) return;
            _roadName.text = BiomeLibrary.Name(s.TargetBiomeIndex);
            _roadView.sprite = Look.Sprite("biome_" + BiomeLibrary.Theme(s.TargetBiomeIndex));
        }

        // the portrait, the name, the flask, what it is, what was asked for
        private static readonly Rect[] OnSheet = { Box(0.2f, 0.56f, 0.8f, 0.95f), Box(0.04f, 0.46f, 0.96f, 0.55f), Box(0.07f, 0.24f, 0.27f, 0.44f), Box(0.31f, 0.24f, 0.97f, 0.44f), Box(0.07f, 0.05f, 0.95f, 0.22f) };
        private static readonly Rect[] InWindow = { Box(0.06f, 0.40f, 0.36f, 0.88f), Box(0.39f, 0.72f, 0.96f, 0.88f), Box(0.39f, 0.42f, 0.50f, 0.70f), Box(0.53f, 0.40f, 0.97f, 0.71f), Box(0.07f, 0.10f, 0.95f, 0.35f) };
        private static Rect Box(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);

        private static void PlacePart(RectTransform part, int i, float x0, float y0, float x1, float y1)
        {
            Rect r = !Look.On ? Box(x0, y0, x1, y1) : LookPages.Library ? OnSheet[i] : InWindow[i];
            UIFactory.Place(part, r.xMin, r.yMin, r.xMax, r.yMax);
        }
    }

    public partial class BiomeMapScreen
    {
        // where each road stands on the wall map, and on the hills
        private static readonly Vector2[] OnPaper = { new Vector2(0.02f, 0.10f), new Vector2(0.21f, 0.47f), new Vector2(0.41f, 0.16f), new Vector2(0.60f, 0.50f), new Vector2(0.80f, 0.20f) };
        private static readonly Vector2[] OnHills = { new Vector2(0.015f, 0.04f), new Vector2(0.215f, 0.14f), new Vector2(0.415f, 0.24f), new Vector2(0.615f, 0.34f), new Vector2(0.815f, 0.44f) };
        private const float StopW = 0.175f, StopH = 0.44f;

        private void BuildLook()
        {
            LookParts.Room(transform, Rt, "title_bg", LookPages.Library ? 0.5f : 0f);
            _dynamic = UIFactory.Root(transform, "Dynamic");
        }

        private static Transform Stack(Transform at, float x0, float y0, float x1, float y1, float gap)
        {
            var v = UIFactory.VStack(at, gap);
            UIFactory.Place((RectTransform)v.transform, x0, y0, x1, y1);
            return v.transform;
        }

        /// <summary>The five roads as places on a map; tomorrow's road, how it works, and the two ways on.</summary>
        private void LookMap(RunState s, out Transform hint, out Transform next)
        {
            bool library = LookPages.Library;
            Transform map, go = _dynamic;
            if (library)
            {
                Transform sheet = LookParts.Sheet(_dynamic, "Map", 0.285f, 0.175f, 0.985f, 0.975f);
                LookParts.Text(sheet, "The five roads", 34, UITheme.Candle, LookPages.Left, 0.04f, 0.885f, 0.6f, 0.97f, display: true);
                map = UIFactory.Root(sheet, "Roads");
                UIFactory.Place((RectTransform)map, 0.02f, 0.18f, 0.98f, 0.90f);
                hint = Stack(sheet, 0.04f, 0.03f, 0.97f, 0.165f, 4f);
                Transform banner = LookParts.Banner(_dynamic, 0.02f, 0.12f, 0.265f, 1.02f);
                _sub = LookParts.Text(banner, "", UITheme.SizeBody, UITheme.TextMid, LookPages.Mid, 0.08f, 0.87f, 0.92f, 0.94f, wrap: true);
                next = Stack(banner, 0.12f, 0.19f, 0.88f, 0.86f, 10f);
                LookParts.Picture(_dynamic, "ui_shelf", 0f, 0f, 1f, 0.125f);
            }
            else
            {
                map = UIFactory.Root(_dynamic, "Roads");
                UIFactory.Place((RectTransform)map, 0.01f, 0.36f, 0.99f, 1f);
                next = Stack(LookParts.Window(_dynamic, "Tomorrow", 0.004f, 0.005f, 0.44f, 0.355f), 0.05f, 0.08f, 0.95f, 0.91f, 5f);
                Transform rules = LookParts.Window(_dynamic, "Rules", 0.443f, 0.005f, 0.80f, 0.355f);
                _sub = LookParts.Text(rules, "", UITheme.SizeHeading, UITheme.Candle, LookPages.Left, 0.06f, 0.76f, 0.95f, 0.90f);
                hint = Stack(rules, 0.06f, 0.08f, 0.95f, 0.75f, 4f);
                go = LookParts.Window(_dynamic, "Go", 0.803f, 0.005f, 0.996f, 0.355f);
            }
            var party = s.DeployedParty();
            _sub.text = party.Count == 1 ? $"Where {party[0].displayName} walks tomorrow" : $"Where the party of {party.Count} walks tomorrow";

            for (int i = 0; i + 1 < BiomeLibrary.Count; i++) Trail(map, s.IsBiomeUnlocked(i + 1), library, i);
            for (int i = 0; i < BiomeLibrary.Count; i++) Road(map, s, i, library);

            var sleep = UIFactory.Button(go, "SLEEP", () => GameLoopManager.Instance.Sleep(-1));
            var back = UIFactory.Button(go, "BACK", GoBack, primary: false);
            if (library)
            {
                UIFactory.Place(sleep.image.rectTransform, 0.79f, 0.022f, 0.985f, 0.105f);
                UIFactory.Place(back.image.rectTransform, 0.645f, 0.022f, 0.775f, 0.105f);
            }
            else
            {
                UIFactory.Place(sleep.image.rectTransform, 0.1f, 0.50f, 0.9f, 0.84f);
                UIFactory.Place(back.image.rectTransform, 0.1f, 0.16f, 0.9f, 0.42f);
            }
        }

        /// <summary>Dots from one road to the next: lit once the next is open.</summary>
        private static void Trail(Transform map, bool open, bool library, int i)
        {
            var at = library ? OnPaper : OnHills;
            var middle = new Vector2(StopW * 0.5f, StopH * 0.7f);
            for (int k = 1; k < 12; k++)
            {
                var dot = UIFactory.Panel(map, library ? open ? UITheme.Madder : UITheme.ParchmentDim : open ? UITheme.Candle : UITheme.SurfaceTop, "Dot");
                ((SkinImage)dot).Skin = Skin.Flat;
                dot.raycastTarget = false;
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.Lerp(at[i], at[i + 1], k / 12f) + middle;
                dot.rectTransform.sizeDelta = new Vector2(10f, 10f);
            }
        }

        private static void Road(Transform map, RunState s, int i, bool library)
        {
            bool unlocked = s.IsBiomeUnlocked(i), current = i == s.TargetBiomeIndex;
            int stars = s.bestGrades[i];
            Vector2 at = (library ? OnPaper : OnHills)[i];
            var stop = UIFactory.Root(map, "Road");
            UIFactory.Place(stop, at.x, at.y, at.x + StopW, at.y + StopH);

            var view = LookParts.Framed(stop, Look.Sprite("biome_" + BiomeLibrary.Theme(i)), 0f, 0.42f, 1f, 1f, current ? 9f : 5f);
            if (current) view.transform.parent.GetComponent<Image>().color = UITheme.Candle;
            view.color = unlocked ? Color.white : new Color(0.42f, 0.42f, 0.48f);
            LookParts.Icon(stop, PixelSprites.ElementIcon(BiomeLibrary.Theme(i)), 0.03f, 0.78f, 0.21f, 0.98f);
            for (int k = 0; k < 3; k++)
            {
                var star = LookParts.Icon(stop, PixelSprites.Star(), 0.50f + k * 0.155f, 0.44f, 0.64f + k * 0.155f, 0.60f);
                if (k >= stars) star.color = UITheme.Alpha(Color.white, 0.25f);
            }
            Transform label = library ? stop : LookParts.Window(stop, "Label", 0f, 0.16f, 1f, 0.43f);
            LookParts.Text(label, BiomeLibrary.Name(i), UITheme.SizeBody + (library ? 1 : 0), current ? UITheme.Candle : library || unlocked ? UITheme.TextHi : UITheme.TextLow,
                LookPages.Mid, 0f, library ? 0.26f : 0.42f, 1f, library ? 0.41f : 0.98f);
            LookParts.Text(label, current ? "tomorrow's road" : !unlocked ? "locked" : stars > 0 ? "cleared" : "open", UITheme.SizeSmall, UITheme.TextLow,
                LookPages.Mid, 0f, library ? 0.15f : 0.02f, 1f, library ? 0.27f : 0.48f);
            if (!unlocked || stars <= 0 || current) return;
            int road = i;
            var replay = UIFactory.Button(stop, "REPLAY", () => GameLoopManager.Instance.Sleep(road), primary: false);
            UIFactory.Place(replay.image.rectTransform, 0.14f, -0.03f, 0.86f, 0.145f);
        }
    }
}
