using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Story;

namespace AlchemistsArsenal.UI
{
    /// <summary>Story scenes: a painting on the library's wall, or the crypt's wide view over its deck.</summary>
    public partial class CutsceneScreen
    {
        private Transform _who;   // the crypt's window for the speaker, empty while nobody speaks

        private void PlaceLook(RectTransform stage)
        {
            _sceneTitle.alignment = TextAlignmentOptions.Center;
            _sceneTitle.characterSpacing = _speaker.characterSpacing = 0f;
            int under = stage.GetSiblingIndex();
            if (LookPages.Library)
            {
                var wall = LookParts.Picture(transform, "title_bg", 0f, 0f, 1f, 1f);
                wall.color = new Color(0.36f, 0.36f, 0.4f);
                Transform frame = LookParts.Window(transform, "Frame", 0.105f, 0.215f, 0.895f, 0.995f);
                frame.SetSiblingIndex(under);
                wall.transform.SetSiblingIndex(under);
                UIFactory.Place(stage, 0.12f, 0.235f, 0.88f, 0.975f);
                Transform paper = LookParts.Sheet(_captionBar, "Paper", 0f, 0f, 1f, 1f);
                paper.SetAsFirstSibling();
                Through(frame, paper);
                UIFactory.Place(_captionBar, 0.12f, 0.015f, 0.88f, 0.205f);
                UIFactory.Place(_speaker.rectTransform, 0.03f, 0.70f, 0.9f, 0.93f);
                UIFactory.Place(_line.rectTransform, 0.03f, 0.06f, 0.94f, 0.68f);
                UIFactory.Place(_cont.rectTransform, 0.95f, 0.06f, 0.98f, 0.4f);
                UIFactory.Place(_sceneTitle.rectTransform, 0.90f, 0.35f, 0.995f, 0.60f);
                UIFactory.Place(_skip.image.rectTransform, 0.905f, 0.92f, 0.99f, 0.985f);
                _speaker.color = _cont.color = UITheme.Madder;
                return;
            }
            UIFactory.Place(stage, 0f, 0.235f, 1f, 1.235f);   // the full width of the screen: only what is above the people is lost
            var deck = UIFactory.Panel(transform, UITheme.Line, "Deck");
            UIFactory.Place(deck.rectTransform, 0f, 0f, 1f, 0.235f);
            _who = LookParts.Window(transform, "Who", 0.004f, 0.01f, 0.187f, 0.23f);
            Transform words = LookParts.Window(transform, "Words", 0.19f, 0.01f, 0.845f, 0.23f);
            Transform ways = LookParts.Window(transform, "Ways", 0.848f, 0.01f, 0.996f, 0.23f);
            Through(deck.transform, _who, words, ways);
            _captionBar.SetAsLastSibling();
            _titleBox.SetAsLastSibling();
            _sceneTitle.transform.SetAsLastSibling();
            _skip.transform.SetAsLastSibling();
            UIFactory.Place(_captionBar, 0f, 0f, 1f, 0.235f);
            UIFactory.Place(_speaker.rectTransform, 0.016f, 0.1f, 0.176f, 0.92f);
            _speaker.alignment = TextAlignmentOptions.Center;
            _speaker.fontSize *= 1.2f;
            UIFactory.Place(_line.rectTransform, 0.21f, 0.12f, 0.80f, 0.86f);
            _line.alignment = TextAlignmentOptions.Left;
            UIFactory.Place(_cont.rectTransform, 0.80f, 0.14f, 0.83f, 0.4f);
            UIFactory.Place(_skip.image.rectTransform, 0.865f, 0.04f, 0.98f, 0.11f);
            UIFactory.Place(_sceneTitle.rectTransform, 0.858f, 0.115f, 0.986f, 0.205f);
            UIFactory.Place(_titleBox, 0.1f, 0.42f, 0.9f, 0.74f);
        }

        /// <summary>Panels that let a click through, so clicking anywhere still moves the story on.</summary>
        private static void Through(params Transform[] panels)
        {
            foreach (Transform p in panels) p.GetComponent<Image>().raycastTarget = false;
        }
    }

    /// <summary>The diary: a picture and its page, with the way through the book set apart.</summary>
    public partial class DiaryScreen
    {
        private Transform _pages;   // the crypt lists every page that is written

        private void BuildLook()
        {
            bool library = LookPages.Library;
            LookParts.Room(transform, Rt, library ? "st_shop_night" : "title_bg", library ? 0.45f : 0f);
            Transform picture, page;
            if (library)
            {
                Transform banner = LookParts.Banner(transform, 0.008f, 0.155f, 0.182f, 1.012f);
                LookParts.Text(banner, "The diary", 38, UITheme.Candle, TextAlignmentOptions.Center, 0.06f, 0.80f, 0.94f, 0.93f, display: true, wrap: true);
                _pageOf = LookParts.Text(banner, "", UITheme.SizeBody + 1, UITheme.TextHi, TextAlignmentOptions.Top, 0.1f, 0.66f, 0.9f, 0.79f, wrap: true);
                picture = LookParts.Window(transform, "PictureFrame", 0.195f, 0.38f, 0.605f, 0.83f);
                page = LookParts.Sheet(transform, "Page", 0.615f, 0.19f, 0.985f, 0.975f);
                _title = LookParts.Text(page, "", 32, UITheme.Candle, TextAlignmentOptions.TopLeft, 0.09f, 0.80f, 0.92f, 0.94f, display: true, wrap: true);
                _text = LookParts.Text(page, "", 20, UITheme.TextHi, TextAlignmentOptions.TopLeft, 0.09f, 0.06f, 0.92f, 0.79f, wrap: true);
                LookParts.Picture(transform, "ui_shelf", 0f, 0f, 1f, 0.125f);
            }
            else
            {
                Transform list = LookParts.Window(transform, "Index", 0.004f, 0.005f, 0.262f, 0.995f);
                LookParts.Text(list, "The diary", 40, UITheme.Candle, TextAlignmentOptions.Left, 0.09f, 0.90f, 0.95f, 0.97f, display: true);
                _pageOf = LookParts.Text(list, "", UITheme.SizeBody, UITheme.TextMid, TextAlignmentOptions.Left, 0.09f, 0.86f, 0.95f, 0.905f);
                _pages = UIFactory.VStack(list, 0f).transform;
                UIFactory.Place((RectTransform)_pages, 0.06f, 0.17f, 0.94f, 0.85f);
                picture = LookParts.Window(transform, "PictureFrame", 0.265f, 0.335f, 0.996f, 0.995f);
                page = LookParts.Window(transform, "Page", 0.265f, 0.005f, 0.996f, 0.33f);
                _title = LookParts.Text(page, "", 30, UITheme.Candle, TextAlignmentOptions.TopLeft, 0.035f, 0.70f, 0.96f, 0.91f, display: true);
                _text = LookParts.Text(page, "", 20, UITheme.TextHi, TextAlignmentOptions.TopLeft, 0.035f, 0.08f, 0.965f, 0.69f, wrap: true);
            }
            _cut = UIFactory.Rect(picture, "Cut", Vector2.zero, Vector2.one, new Vector2(22, 22), new Vector2(-22, -22));
            _frameImg = UIFactory.Icon(_cut, null, 10f);
            UIFactory.Stretch(_frameImg.rectTransform);
            _frameImg.gameObject.SetActive(false);
            _proceduralScene = UIFactory.Root(_cut, "Picture");
            _picture = StoryStage.Create(_proceduralScene);

            void Go(string name, System.Action act, bool main, float x0, float y0, float x1, float y1) =>
                UIFactory.Place(UIFactory.Button(transform, name, act, primary: main).image.rectTransform, x0, y0, x1, y1);
            if (library)
            {
                Go("Previous page", () => Step(-1), false, 0.195f, 0.022f, 0.345f, 0.105f);
                Go("Next page", () => Step(1), false, 0.36f, 0.022f, 0.51f, 0.105f);
                Go("CLOSE", Close, true, 0.79f, 0.022f, 0.985f, 0.105f);
            }
            else
            {
                Go("Previous", () => Step(-1), false, 0.02f, 0.095f, 0.13f, 0.15f);
                Go("Next", () => Step(1), false, 0.137f, 0.095f, 0.247f, 0.15f);
                Go("CLOSE", Close, true, 0.02f, 0.025f, 0.247f, 0.085f);
            }
        }

        /// <summary>The written pages by name, the open one marked. Any of them is one click away.</summary>
        private void ShowIndex()
        {
            if (_pages == null) return;
            for (int i = _pages.childCount - 1; i >= 0; i--) Destroy(_pages.GetChild(i).gameObject);
            float height = Mathf.Min(44f, 720f / Mathf.Max(1, _ids.Count));
            for (int i = 0; i < _ids.Count; i++)
            {
                int at = i;
                LookParts.Line(_pages, "DiaryPage", DiaryManager.Get(_ids[i]).entryTitle, () => { _index = at; Render(); }, height, out Image cursor, out TextMeshProUGUI label, UITheme.SizeBody);
                cursor.enabled = i == _index;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.color = i == _index ? UITheme.Candle : UITheme.TextHi;
            }
        }
    }
}
