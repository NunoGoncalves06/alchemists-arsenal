using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;

namespace AlchemistsArsenal.UI
{
    /// <summary>Small pieces the sample looks share.</summary>
    internal static class LookParts
    {
        /// <summary>A picture from the look's art, filling a 0..1 box of its parent.</summary>
        public static Image Picture(Transform parent, string key, float x0, float y0, float x1, float y1, bool aspect = false)
        {
            var go = new GameObject(key, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = Look.Sprite(key);
            img.enabled = img.sprite != null;
            img.preserveAspect = aspect;
            img.raycastTarget = false;
            UIFactory.Place(img.rectTransform, x0, y0, x1, y1);
            HearthView.Light(img.transform, key);
            return img;
        }

        /// <summary>A sprite in a 0..1 box, aspect kept; nothing is drawn until it has one.</summary>
        public static Image Icon(Transform parent, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            var img = UIFactory.Icon(parent, sprite, 10f);
            img.enabled = sprite != null;
            UIFactory.Place(img.rectTransform, x0, y0, x1, y1);
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, int size, Color color, TextAlignmentOptions align,
            float x0, float y0, float x1, float y1, bool display = false, bool wrap = false)
        {
            var t = UIFactory.Label(parent, text, size, color, align, font: display ? UITheme.Display : null);
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            UIFactory.Place(t.rectTransform, x0, y0, x1, y1);
            return t;
        }

        /// <summary>A dark copy behind words that stand on a picture.</summary>
        public static void Shadow(TextMeshProUGUI t, Color dark, float px)
        {
            foreach (var d in new[] { new Vector2(px, -px), new Vector2(-px, -px), new Vector2(0f, -px * 1.6f) })
            {
                var s = UnityEngine.Object.Instantiate(t, t.transform.parent);
                s.color = dark;
                s.rectTransform.anchoredPosition += d;
            }
            t.transform.SetAsLastSibling();
        }

        /// <summary>
        /// A clickable area with nothing drawn on it but its target graphic, which shows
        /// under the pointer and while picked (a cursor, a glow).
        /// </summary>
        public static Button Area(Transform parent, string name, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = Color.clear;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = null;
            var c = btn.colors;
            c.normalColor = new Color(1f, 1f, 1f, 0f);
            c.highlightedColor = c.selectedColor = c.pressedColor = Color.white;
            c.disabledColor = new Color(1f, 1f, 1f, 0f);
            c.fadeDuration = 0.06f;
            btn.colors = c;
            btn.onClick.AddListener(() => onClick());
            return btn;
        }

        /// <summary>A horizontal bar in a 0..1 box.</summary>
        public static Image Bar(Transform parent, Color fill, out Image fillImg, float x0, float y0, float x1, float y1)
        {
            Image bg = UIFactory.Bar(parent, UITheme.Line, fill, out fillImg);
            UIFactory.Place(bg.rectTransform, x0, y0, x1, y1);
            return bg;
        }

        // ------------------------------------------------------------- whole pages

        /// <summary>A picture behind a page, darkened so that words stand on it.</summary>
        public static void Room(Transform page, RectTransform rt, string picture, float dusk)
        {
            UIFactory.Box(page, UITheme.Ground, rt);
            Picture(page, picture, 0f, 0f, 1f, 1f);
            if (dusk <= 0f) return;
            var shade = UIFactory.Panel(page, UITheme.Alpha(UITheme.Ground, dusk), "Dusk");
            shade.raycastTarget = false;
            UIFactory.Stretch(shade.rectTransform);
        }

        /// <summary>A dark window in a 0..1 box.</summary>
        public static Transform Window(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var w = UIFactory.Panel(parent, UITheme.Surface, name);
            UIFactory.Place(w.rectTransform, x0, y0, x1, y1);
            return w.transform;
        }

        /// <summary>A sheet of paper in a 0..1 box.</summary>
        public static Transform Sheet(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var w = UIFactory.Panel(parent, UITheme.Parchment, name);
            UIFactory.Place(w.rectTransform, x0, y0, x1, y1);
            return w.transform;
        }

        /// <summary>The library's cloth banner; everything a page says about itself hangs on it.</summary>
        public static Transform Banner(Transform parent, float x0 = 0.035f, float y0 = 0.17f, float x1 = 0.265f, float y1 = 1.02f) =>
            Picture(parent, "ui_banner", x0, y0, x1, y1).transform;

        /// <summary>The library's shelf along the bottom, and the row its things stand in.</summary>
        public static Transform Shelf(Transform parent, out Transform row)
        {
            var shelf = UIFactory.Root(parent, "Shelf");
            UIFactory.Place(shelf, 0f, 0f, 1f, 0.168f);
            Picture(shelf, "ui_shelf", 0f, 0f, 1f, 0.745f);
            var h = UIFactory.HStack(shelf, 8f);
            UIFactory.Place((RectTransform)h.transform, 0.012f, 0.02f, 0.77f, 1f);
            row = h.transform;
            return shelf;
        }

        /// <summary>A choice of the library: a thing on the shelf, with its name on the board's edge.</summary>
        public static Button Thing(Transform row, string name, Sprite sprite, string text, Action onClick, out Image cloth, out TextMeshProUGUI label)
        {
            var b = Area(row, name, onClick);
            UIFactory.Flex(b.gameObject, 0f, 1f, minWidth: 196f);
            cloth = Picture(b.transform, "ui_runner", 0.02f, 0f, 0.98f, 0.73f);
            b.targetGraphic = Icon(b.transform, sprite, 0.12f, 0.34f, 0.88f, 1f);
            UIFactory.BoardStates(b);
            label = Text(b.transform, text, UITheme.SizeBody + 1, UITheme.TextHi, TextAlignmentOptions.Center, 0f, 0.04f, 1f, 0.32f, display: true);
            return b;
        }

        /// <summary>The picked thing stands forward on its runner.</summary>
        public static void Pick(Button thing, Image cloth, TextMeshProUGUI label, bool active, bool locked = false)
        {
            cloth.enabled = active;
            label.color = active ? UITheme.CandleHot : locked ? UITheme.TextLow : UITheme.TextHi;
            UIFactory.Place(thing.targetGraphic.rectTransform, active ? 0.04f : 0.14f, 0.34f, active ? 0.96f : 0.86f, active ? 1.04f : 0.94f);
        }

        /// <summary>A choice of the crypt: a line of a list, with a dagger at the one you are on.</summary>
        public static Button Line(Transform list, string name, string text, Action onClick, float height, out Image cursor, out TextMeshProUGUI label, int size = UITheme.SizeBody + 2)
        {
            var b = Area(list, name, onClick);
            UIFactory.FixedHeight(b.gameObject, height);
            b.targetGraphic = Picture(b.transform, "ui_row", 0.13f, 0.04f, 1.04f, 0.96f);
            cursor = Picture(b.transform, "ui_cursor", -0.04f, 0.16f, 0.15f, 0.84f, aspect: true);
            label = Text(b.transform, text, size, UITheme.TextHi, TextAlignmentOptions.Left, 0.19f, 0f, 0.96f, 1f);
            return b;
        }

        /// <summary>Larger words where a page has the room; what a button says keeps its size.</summary>
        public static void Grow(Transform under, float by)
        {
            foreach (TextMeshProUGUI t in under.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (t.GetComponentInParent<Button>(true) == null) t.fontSize *= by;
        }

        /// <summary>Tells <paramref name="seen"/> when the pointer comes over, or the keys pick it, without taking the click.</summary>
        public static void OnHover(GameObject go, Action seen, bool picked = false)
        {
            var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = picked
                ? UnityEngine.EventSystems.EventTriggerType.Select : UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ => seen());
            go.AddComponent<UnityEngine.EventSystems.EventTrigger>().triggers.Add(entry);
        }

        /// <summary>A framed picture: the look's own frame with the picture inside it.</summary>
        public static Image Framed(Transform parent, Sprite sprite, float x0, float y0, float x1, float y1, float edge = 8f)
        {
            var frame = UIFactory.Panel(parent, UITheme.Line, "Frame");
            UIFactory.Place(frame.rectTransform, x0, y0, x1, y1);
            var img = UIFactory.Icon(frame.transform, sprite, 10f);
            img.preserveAspect = false;
            UIFactory.Stretch(img.rectTransform, edge);
            return img;
        }
    }
}
