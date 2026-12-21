using UnityEngine;
using UnityEngine.UI;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Vfx;

namespace AlchemistsArsenal.UI
{
    /// <summary>
    /// The fire burning in the hearth of a painted shop, wherever that picture hangs
    /// (the story, the menus, the evening). The kettle over it is part of the picture.
    /// The same flames as <see cref="HearthFire"/>, placed in 0..1 of the picture.
    /// </summary>
    public class HearthView : MonoBehaviour
    {
        // The middle of the hearth's slab, under the kettle, in art pixels from the bottom left.
        private const float FireX = 50f, FireY = 12.6f;
        private static readonly Color Warm = new Color(1f, 0.55f, 0.2f), Violet = new Color(0.9f, 0.45f, 1f);

        // x from the middle, height (art pixels), where in the loop it starts; the first three stand behind the logs.
        private static readonly Vector3[] Plan =
        {
            new Vector3(-8f, 17f, 0f), new Vector3(8f, 16f, 0.37f), new Vector3(0f, 21f, 0.68f), new Vector3(-5f, 12f, 0.21f), new Vector3(5f, 11f, 0.55f),
        };

        private readonly Image[] _flames = new Image[5];
        private Sprite[] _soft, _sharp;
        private Image _glow;

        /// <summary>How high it burns, 0..1.</summary>
        public float Level { get; set; }

        /// <summary>The fire burns violet while the cure goes into it.</summary>
        public bool Cursed { get; set; }

        /// <summary>Lights the hearth of <paramref name="key"/> if it is a picture of the shop.</summary>
        public static HearthView Light(Transform picture, string key)
        {
            if (key != "st_shop_night" && key != "st_shop_dawn" && key != "st_shop_sleep") return null;
            var root = UIFactory.Root(picture, "Hearth");
            var view = root.gameObject.AddComponent<HearthView>();
            view.Level = key == "st_shop_dawn" ? 0.65f : 1f;
            view.Build();
            return view;
        }

        private void Build()
        {
            _soft = HearthFire.Strip("flame_soft");
            _sharp = HearthFire.Strip("flame_sharp");
            for (int i = 0; i < 3; i++) _flames[i] = Part("Flame");
            Image logs = Part("Logs");
            logs.sprite = MaltArt.BurningLogs(3);
            Put(logs, FireX, FireY + 1.5f, 24f, 12f);
            for (int i = 3; i < 5; i++) _flames[i] = Part("Lick");
            _glow = Part("Glow");
            _glow.sprite = HearthFire.Soft();
            Put(_glow, FireX, FireY + 12f, 76f, 62f);
            Step();
        }

        private Image Part(string what)
        {
            var go = new GameObject(what, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static void Put(Image img, float x, float y, float w, float h) =>
            UIFactory.Place(img.rectTransform, (x - w / 2f) / StoryArt.W, (y - h / 2f) / StoryArt.H, (x + w / 2f) / StoryArt.W, (y + h / 2f) / StoryArt.H);

        private void Update() => Step();

        private void Step()
        {
            if (_soft == null || _sharp == null) return;
            float t = SettingsService.ReduceMotion ? 0f : Time.unscaledTime;
            float flicker = 0.9f + 0.1f * Mathf.Sin(t * 9f) * Mathf.Sin(t * 5.3f + 1f);
            for (int i = 0; i < _flames.Length; i++)
            {
                Sprite[] strip = i < 3 ? _soft : _sharp;
                float h = Plan[i].y * Level * (0.95f + 0.05f * Mathf.Sin(t * 3f + i));
                _flames[i].sprite = strip[(int)((t + Plan[i].z) * HearthFire.FramesPerSecond) % strip.Length];
                _flames[i].color = Cursed ? Violet : Color.white;
                _flames[i].rectTransform.localScale = new Vector3(i % 2 == 1 ? -1f : 1f, 1f, 1f);
                Put(_flames[i], FireX + Plan[i].x, FireY + (i < 3 ? 1.5f : 0f) + h / 2f, h / 2f, h);
            }
            _glow.color = UITheme.Alpha(Cursed ? Violet : Warm, 0.30f * Level * flicker);
        }
    }
}
