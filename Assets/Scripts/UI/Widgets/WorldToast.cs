using TMPro;
using UnityEngine;

namespace AlchemistsArsenal.UI
{
    /// <summary>
    /// One line of text in the arena, over a fighter's head, that follows them: the
    /// HUD's "Nature flask — 34 dmg to 2" for that fighter's own last bomb. It is not
    /// parented to the fighter (their art flips and scales), it just tracks them in
    /// LateUpdate, and hides itself once they are gone (withdrawn, fallen, destroyed).
    /// </summary>
    public sealed class WorldToast : MonoBehaviour
    {
        /// <summary>Above the health bar (which sits at +1.25).</summary>
        public const float Lift = 1.75f;

        private Transform _follow;
        private Combat.CombatantBody _body;
        private TextMeshPro _text;
        private Material _ownMaterial;
        private SpriteRenderer _plate;   // a look's slip of parchment behind the words

        /// <summary>The line on show, or null while hidden.</summary>
        public string Text => _line != null && Alive() ? _line : null;

        // The line is kept (the playtest reads it) but not drawn over the fighters.
        private string _line;

        /// <summary>Where the toast is, in the world.</summary>
        public Vector3 Position => transform.position;

        /// <summary>A hidden toast for <paramref name="follow"/>, a sibling of it in the arena.</summary>
        public static WorldToast For(Transform follow)
        {
            var go = new GameObject("WorldToast");
            if (follow != null && follow.parent != null) go.transform.SetParent(follow.parent, false);
            var toast = go.AddComponent<WorldToast>();
            toast._follow = follow;
            toast._body = follow != null ? follow.GetComponent<Combat.CombatantBody>() : null;
            var t = toast._text = go.AddComponent<TextMeshPro>();
            t.font = UITheme.Mono;
            t.fontSize = 2.4f;
            t.alignment = TextAlignmentOptions.Bottom;
            t.color = UITheme.TextHi;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(6f, 0.6f);
            t.rectTransform.pivot = new Vector2(0.5f, 0f);
            t.sortingOrder = Art.Look.On ? 320 : 60;   // over the fighters, monsters and their bars
            t.outlineWidth = 0.22f;
            t.outlineColor = new Color32(21, 15, 25, 255);
            // The outline needs this text's own material instance; keep it to free it with the toast.
            toast._ownMaterial = t.fontMaterial;
            if (t.font != null && toast._ownMaterial == t.font.material) toast._ownMaterial = null;
            toast._plate = Plate(t);
            t.enabled = false;
            toast.Follow();
            return toast;
        }

        /// <summary>Shows <paramref name="richText"/> until the next line or until the fighter is gone.</summary>
        public void Set(string richText)
        {
            if (_text == null || !Alive()) return;
            _line = richText;
        }

        /// <summary>In a look, a slip of parchment behind words that stand on a picture (their ink is set to suit); otherwise null.</summary>
        public static SpriteRenderer Plate(TextMeshPro t)
        {
            if (!Art.Look.On) return null;
            t.color = UITheme.Ink900;
            t.outlineWidth = 0f;
            var go = new GameObject("Plate");
            go.transform.SetParent(t.transform, false);
            var plate = go.AddComponent<SpriteRenderer>();
            plate.sprite = Slip();
            plate.drawMode = SpriteDrawMode.Sliced;
            plate.sharedMaterial = Art.SpriteMaterials.For(plate.sprite);
            plate.sortingOrder = t.sortingOrder - 1;
            plate.enabled = false;
            return plate;
        }

        private static Sprite _slip;

        /// <summary>The look's paper, with its edge kept whole at any size.</summary>
        private static Sprite Slip()
        {
            if (_slip != null) return _slip;
            Texture2D paper = Art.Look.Sprite("ui_paper").texture;
            return _slip = Sprite.Create(paper, new Rect(0, 0, paper.width, paper.height), new Vector2(0.5f, 0.5f), 220f, 0,
                SpriteMeshType.FullRect, Vector4.one * 8f);
        }

        public static void Fit(SpriteRenderer plate, TextMeshPro t)
        {
            if (plate == null) return;
            t.ForceMeshUpdate();
            Bounds b = t.textBounds;
            plate.transform.localPosition = new Vector3(b.center.x, b.center.y, 0f);
            plate.size = new Vector2(b.size.x + 0.22f, b.size.y + 0.12f);
        }

        private bool Alive()
        {
            if (_follow == null || !_follow.gameObject.activeInHierarchy) return false;
            return (object)_body == null || (_body != null && _body.IsAlive && !_body.IsWithdrawn);
        }

        private void Follow()
        {
            if (_follow != null) transform.position = _follow.position + new Vector3(0f, Lift, 0f);
        }

        // The outline gives this text its own material instance: it goes with the toast.
        private void OnDestroy()
        {
            if (_ownMaterial != null) Destroy(_ownMaterial);
        }

        private void LateUpdate()
        {
            if (_plate != null) _plate.enabled = _text != null && _text.enabled && Alive();
            if (!Alive())
            {
                if (_text != null && _text.enabled) _text.enabled = false;
                if (_follow == null) Destroy(gameObject);
                return;
            }
            Follow();
        }
    }
}
