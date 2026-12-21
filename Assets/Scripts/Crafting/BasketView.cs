using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Combat;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// A basket and what is in it: the basket's back, then the plants lying inside it at several depths,
    /// then its front rim over them. Plants settle among each other in the basket, never piled on top.
    /// Every plant is drawn from its own leaf picture, the one the tray uses, at the tray's size.
    /// </summary>
    public sealed class BasketView
    {
        /// <summary>How long a leaf is drawn, world units: the same on the tray (<see cref="KilnBench"/>).</summary>
        public const float LeafLength = 0.82f;
        public const int Depths = 4;

        /// <summary>The scale that draws the basket at its real width (<see cref="RealSize.Basket"/>).</summary>
        public static float TrueScale => RealSize.Wu(RealSize.Basket) / MaltArt.BasketBack().bounds.size.x;

        /// <summary>How much of the basket picture's width is its inside (the opening between the walls).</summary>
        public const float InsideShare = 164f / 208f;

        /// <summary>The scale at which the basket's inside is <paramref name="width"/> world units across (never smaller than <see cref="TrueScale"/>).</summary>
        public static float ScaleToHold(float width) =>
            Mathf.Max(TrueScale, width / (MaltArt.BasketBack().bounds.size.x * InsideShare));

        private readonly Transform _root;
        private readonly SpriteRenderer _back, _rim;
        private readonly List<SpriteRenderer> _items = new List<SpriteRenderer>();
        private readonly float _scale;
        private bool _visible = true;
        private readonly List<SpriteRenderer> _ghosts = new List<SpriteRenderer>();   // the picture a plant had until its crossfade ends
        private readonly List<float> _fadeFrom = new List<float>();   // when that crossfade began, or -1
        private const float FadeSeconds = 0.4f;

        /// <summary>When on, a plant whose picture changes (seed to shoot to leaf) crossfades instead of jumping. Only the steep bench's basket asks for it.</summary>
        public bool Crossfade;

        public SpriteRenderer Back => _back;
        public SpriteRenderer Rim => _rim;
        public IReadOnlyList<SpriteRenderer> Items => _items;
        public int Shown { get; private set; }
        public Transform Root => _root;

        private BasketView(Transform parent, int order, float scale)
        {
            _scale = scale;
            var go = new GameObject("Basket");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            _root = go.transform;
            var group = go.AddComponent<SortingGroup>();   // the whole basket sorts as one: a basket in front hides the one behind
            group.sortingOrder = order;
            _back = MaltShared.AddArt(_root, MaltArt.BasketBack(), 0, 1f);
            _rim = MaltShared.AddArt(_root, MaltArt.BasketRim(), Depths + 1, 1f);
        }

        public static BasketView Create(Transform parent, int order, float scale) => new BasketView(parent, order, scale);

        public void SetVisible(bool on)
        {
            _visible = on;
            _back.enabled = _rim.enabled = on;
            if (!on) foreach (var gh in _ghosts) gh.enabled = false;
            for (int i = 0; i < _items.Count; i++) _items[i].enabled = on && i < Shown;
        }

        /// <summary>
        /// Fills the basket: stage 0 empty, 1 sprouting seeds, 2 shoots, 3 leaves (<paramref name="dried"/>: the
        /// kiln-dried leaves). One plant per entry of <paramref name="kinds"/>.
        /// </summary>
        /// <paramref name="sprout"/> 1-3 shows the leaves still growing out of the seed instead of the full leaf.
        public void Show(IList<ElementType> kinds, int stage, bool dried = false, int sprout = 0)
        {
            Shown = stage <= 0 || kinds == null ? 0 : kinds.Count;
            while (_items.Count < Shown) _items.Add(MaltShared.AddArt(_root, MaltArt.Seed(ElementType.Nature, 0), 1, 1f));
            Bounds b = _back.sprite != null ? _back.sprite.bounds : new Bounds();
            for (int i = 0; i < _items.Count; i++)
            {
                SpriteRenderer sr = _items[i];
                sr.enabled = _visible && i < Shown;
                if (i >= Shown) { if (i < _ghosts.Count) { _ghosts[i].enabled = false; _fadeFrom[i] = -2f; } continue; }
                Sprite grown = sprout > 0 ? MaltArt.Shoot(kinds[i], sprout) : null;
                Sprite art = grown != null ? grown : stage >= 3 ? MaltArt.Leaf(kinds[i], dried) ?? MaltArt.Seed(kinds[i], 3) : MaltArt.Seed(kinds[i], stage + 1);
                if (Crossfade)
                {
                    while (_ghosts.Count <= i)
                    {
                        var gh = MaltShared.AddArt(_root, art, 1, 1f);
                        gh.enabled = false;
                        _ghosts.Add(gh);
                        _fadeFrom.Add(-2f);   // -2: not drawn yet, so its first picture just appears
                    }
                    SpriteRenderer ghost = _ghosts[i];
                    if (sr.sprite != art && _fadeFrom[i] > -2f && _visible)
                    {
                        MaltShared.SetArt(ghost, sr.sprite);
                        ghost.transform.localPosition = sr.transform.localPosition;
                        ghost.transform.localRotation = sr.transform.localRotation;
                        ghost.transform.localScale = sr.transform.localScale;
                        ghost.sortingOrder = sr.sortingOrder;
                        _fadeFrom[i] = Time.time;
                    }
                    else if (_fadeFrom[i] < -1f) _fadeFrom[i] = -1f;
                    float k = _fadeFrom[i] < 0f ? 1f : Mathf.Clamp01((Time.time - _fadeFrom[i]) / FadeSeconds);
                    if (k >= 1f) _fadeFrom[i] = -1f;
                    ghost.enabled = _visible && k < 1f;
                    ghost.color = new Color(1f, 1f, 1f, 1f - k);
                    sr.color = new Color(1f, 1f, 1f, k);
                }
                MaltShared.SetArt(sr, art);
                Place(sr, i, art, stage >= 3 && grown == null, b, grown != null);
            }
        }

        /// <summary>Where plant <paramref name="i"/> lies: a spread across the opening, at one of a few depths, the deeper higher.</summary>
        private void Place(SpriteRenderer sr, int i, Sprite art, bool leaf, Bounds b, bool sprout = false)
        {
            int depth = (i * 3 + i / Depths) % Depths;   // 0 the back
            float across = (i * 0.618f) % 1f - 0.5f;
            float x = b.center.x + across * b.size.x * 0.62f;
            float y = b.min.y + b.size.y * (MaltArt.BasketRimHeight + 0.02f + 0.045f * (Depths - 1 - depth)) + ((i * 7) % 5 - 2) * 0.012f;
            sr.sortingOrder = 1 + depth;
            sr.transform.localPosition = new Vector3(x, y, 0f);
            float lean = (((i * 47) % 70) - 35f) * (leaf ? 1f : sprout ? 0.4f : 1.6f);   // a shoot stands near upright
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, lean);
            float world = leaf && art.bounds.size.x > 0f ? Mathf.Min(LeafLength, b.size.x * _scale * 0.75f) / art.bounds.size.x : 1f;   // seeds keep the jar's size
            sr.transform.localScale = Vector3.one * world / _scale;
        }
    }
}
