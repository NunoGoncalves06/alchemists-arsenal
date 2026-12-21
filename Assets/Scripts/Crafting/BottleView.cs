using System.Collections.Generic;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.Data;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// The flask on the Bottling bench as it is drawn: the fighter's own, solid, with
    /// nothing of the brew to be seen until it is being filled. Then a narrow horn
    /// window in a riveted brass frame fades in down the middle of its front, with
    /// engraved ticks and the two gold lines to stop between, and fades out again once
    /// the filling is done. Only a picture: the bench owns the pour and says how high
    /// the brew stands.
    /// </summary>
    public class BottleView : MonoBehaviour
    {
        private const float Px = 1f / 128f;        // one texture pixel, in the flask's own units
        private const int RowPx = 8;               // texture pixels to a row of the flask's height
        private const int SlotFoot = 8;            // the slit's frame foot above the flask's, in texture pixels
        private const int WindowHalf = 11;         // the window's half width, in texture pixels
        private const float OpenSeconds = 0.25f;

        private string _owner;
        private int _order;
        private SpriteRenderer _front, _band, _plate, _brew, _surface, _glow, _shine, _lip;
        private readonly List<SpriteRenderer> _ticks = new List<SpriteRenderer>();
        private readonly SpriteRenderer[] _goal = new SpriteRenderer[2];
        private Texture2D _hollow;                 // the window's mask: the shape the brew fills
        private float _level;                      // the brew's height, in texture pixels of the flask
        private int _cutBrew = -1;

        /// <summary>0 hidden .. 1 the slit fully shown.</summary>
        public float Open { get; private set; }
        /// <summary>The flask's row the brew is drawn up to (its height is <see cref="ShopArt.FlaskH"/> rows).</summary>
        public float DrawnRow => ShopArt.FlaskH - _level / RowPx;
        /// <summary>Draw the near side of the neck over the cork (which goes at <see cref="CorkAbove"/>), so it goes down into the mouth.</summary>
        public bool LipOverCork { get; set; }
        /// <summary>The cork's sorting order above the flask's own.</summary>
        public const int CorkAbove = 5;
        /// <summary>Anything of the inside on show.</summary>
        public bool ShowsInside => _plate != null && _plate.enabled;

        public static BottleView Create(Transform parent, float scale, int order)
        {
            var go = new GameObject("Bottle");
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var v = go.AddComponent<BottleView>();
            v._order = order;
            v._front = v.Part("Front", 0);
            v._band = v.Part("Band", 1);
            v._glow = v.Part("Glow", 1);
            v._plate = v.Part("Slit", 1);
            v._brew = v.Part("Brew", 2);
            v._surface = v.Part("Surface", 3);
            v._shine = v.Part("Shine", 4);
            for (int i = 0; i < 2; i++) v._goal[i] = v.Part("Goal", 4);
            for (int i = 1; i <= 10; i++) v._ticks.Add(v.Part("Tick", 4));
            v._lip = v.Part("Lip", CorkAbove + 1);
            v.Show("rookie");
            return v;
        }

        private SpriteRenderer Part(string what, int above)
        {
            var go = new GameObject(what);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = _order + above;
            return sr;
        }

        private static Sprite Filed(string key, float pivotX = 0.5f, float pivotY = 0f) => MaltArt.Filed(key, new Vector2(pivotX, pivotY));

        private static void Set(SpriteRenderer sr, Sprite s)
        {
            sr.sprite = s;
            if (s != null) sr.sharedMaterial = SpriteMaterials.For(s);
        }

        /// <summary>Puts <paramref name="fighterId"/>'s empty, closed flask on the bench.</summary>
        public void Show(string fighterId)
        {
            _owner = FlaskStyles.Owner(fighterId);
            Set(_front, Filed("bottle_" + _owner));
            Set(_lip, Filed("bottle_lip_" + _owner));
            Set(_band, Filed("bottle_band_" + _owner));
            Set(_plate, Filed("sight_slot"));
            Set(_glow, Filed("glow_soft", 0.5f, 0.5f));
            Set(_shine, Filed("sight_shine"));
            Sprite mask = Filed("sight_glass");
            _hollow = mask != null ? mask.texture : null;
            foreach (var sr in new[] { _plate, _shine }) sr.transform.localPosition = new Vector3(0f, SlotFoot * Px, 0f);
            foreach (var t in _ticks) Set(t, Filed("sight_tick", 0f, 0.5f));
            foreach (var g in _goal) Set(g, Filed("sight_target", 0.5f, 0.5f));
            _band.enabled = false;
            _level = 0f;
            _cutBrew = -1;
            Open = 0f;
            Paint(Color.white, 0f);
        }

        /// <summary>The band in the element's colour, once the flask is labelled.</summary>
        public void Band(Color element)
        {
            _band.enabled = _band.sprite != null;
            _band.color = element;
        }

        /// <summary>The rows the brew stands at for a tenth full, two tenths .. full, and the two lines to pour between.</summary>
        public void Graduate(System.Func<float, int> rowAtFill, float low, float high)
        {
            for (int i = 0; i < _ticks.Count; i++)
            {
                float y = (ShopArt.FlaskH - rowAtFill((i + 1) / 10f)) * RowPx * Px;
                _ticks[i].transform.localPosition = new Vector3(WindowHalf * Px, y, 0f);
                _ticks[i].transform.localScale = new Vector3((i + 1) % 5 == 0 ? 1.5f : 1f, 1f, 1f);   // halves and full cut longer
            }
            for (int i = 0; i < 2; i++)
                _goal[i].transform.localPosition = new Vector3(0f, (ShopArt.FlaskH - rowAtFill(i == 0 ? low : high)) * RowPx * Px, 0f);
        }

        /// <summary>A slice of the window, <paramref name="from"/> texture pixels up and <paramref name="tall"/> high.</summary>
        private void Cut(SpriteRenderer sr, int from, int tall)
        {
            if (sr.sprite != null) Destroy(sr.sprite);   // only ever a slice made below
            if (_hollow == null) { sr.sprite = null; return; }
            from = Mathf.Clamp(from, 0, _hollow.height - 1);
            tall = Mathf.Clamp(tall, 1, _hollow.height - from);
            Sprite s = Sprite.Create(_hollow, new Rect(0, from, _hollow.width, tall), new Vector2(0.5f, 0f), 128f, 0, SpriteMeshType.FullRect);
            Set(sr, s);
            sr.transform.localPosition = new Vector3(0f, (SlotFoot + from) * Px, 0f);
        }

        /// <summary>
        /// One frame. <paramref name="row"/>: how high the brew stands (flask rows from the top);
        /// <paramref name="engaged"/>: the filling has started; <paramref name="pouring"/>: brew is running in.
        /// The slit fades in while either holds and fades out after.
        /// </summary>
        public void Draw(int row, Color brew, bool engaged, bool pouring, float dt)
        {
            bool open = engaged || pouring;
            Open = SettingsService.ReduceMotion ? (open ? 1f : 0f) : Mathf.MoveTowards(Open, open ? 1f : 0f, dt / OpenSeconds);
            float target = (ShopArt.FlaskH - row) * RowPx;
            _level = Mathf.Abs(target - _level) > 60f ? target : Mathf.MoveTowards(_level, target, dt * 120f);
            Paint(brew, Open);
        }

        private void Paint(Color brew, float k)
        {
            bool on = k > 0.01f;
            float a = Mathf.SmoothStep(0f, 1f, k);
            int fill = Mathf.RoundToInt(_level) - SlotFoot;

            _plate.enabled = on;
            _lip.enabled = LipOverCork && !on;
            _plate.color = new Color(1f, 1f, 1f, a);

            bool wet = on && fill > 2 && _hollow != null;
            _brew.enabled = _surface.enabled = wet;
            if (wet && fill != _cutBrew) { _cutBrew = fill; Cut(_brew, 0, fill); Cut(_surface, fill - 4, 4); }
            _brew.color = new Color(brew.r, brew.g, brew.b, a);
            Color top = Color.Lerp(brew, Color.white, 0.65f);
            _surface.color = new Color(top.r, top.g, top.b, a);

            _glow.enabled = on;
            Color light = Color.Lerp(brew, new Color(1f, 0.86f, 0.55f), 0.4f);
            _glow.color = new Color(light.r, light.g, light.b, 0.30f * a);
            _glow.transform.localPosition = new Vector3(0f, 18f * RowPx * Px, 0f);
            _glow.transform.localScale = new Vector3(1.6f, 2.6f, 1f);

            foreach (var tick in _ticks) { tick.enabled = on && tick.sprite != null; tick.color = new Color(1f, 1f, 1f, a); }
            foreach (var g in _goal) { g.enabled = on && g.sprite != null; g.color = new Color(1f, 1f, 1f, a); }
            _shine.enabled = on;
            _shine.color = new Color(1f, 1f, 1f, a);
        }

        private void OnDestroy()
        {
            foreach (var sr in new[] { _brew, _surface })
                if (sr != null && sr.sprite != null) Destroy(sr.sprite);
        }
    }
}
