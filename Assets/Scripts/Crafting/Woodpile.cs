using TMPro;
using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.UI;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>The firewood standing at a bench: as many logs as are left, and the number on a tag, unless something else there counts them.</summary>
    public class Woodpile : MonoBehaviour
    {
        private SpriteRenderer _art;
        private TextMeshPro _tag;
        private SpriteRenderer _plate;
        private int _shown = -1;

        public static Woodpile Create(Transform parent, Vector2 at, int order, bool counted = true)
        {
            var go = new GameObject("LogPile");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var pile = go.AddComponent<Woodpile>();
            ShopArt.AddShadow(go.transform, new Vector2(0.05f, 0.03f), 2.1f, order - 1, 0.16f);
            pile._art = MaltShared.AddArt(go.transform, MaltArt.Pile(MaltArt.PileMax), order, 1f);
            if (!counted) return pile;

            var tag = new GameObject("Count");
            tag.transform.SetParent(go.transform, false);
            pile._tag = tag.AddComponent<TextMeshPro>();
            pile._tag.font = UITheme.Body;
            pile._tag.fontSize = 2.6f;
            pile._tag.alignment = TextAlignmentOptions.Center;
            pile._tag.color = UITheme.TextHi;
            pile._tag.sortingOrder = order + 20;
            pile._tag.rectTransform.sizeDelta = new Vector2(1.6f, 0.4f);
            pile._plate = WorldToast.Plate(pile._tag);
            if (pile._plate != null) pile._plate.enabled = true;
            return pile;
        }

        public void Show(int logs)
        {
            if (logs == _shown) return;
            _shown = logs;
            Sprite s = MaltArt.Pile(logs);
            _art.enabled = s != null;
            if (s != null) MaltShared.SetArt(_art, s);
            if (_tag == null) return;
            _tag.text = logs == 1 ? "1 log" : $"{logs} logs";
            WorldToast.Fit(_plate, _tag);
            _tag.transform.localPosition = new Vector3(0f, 0.35f + 0.33f * Rows(logs), 0f);
        }

        /// <summary>How many rows the drawn pile is high.</summary>
        private static int Rows(int logs) => logs <= 0 ? 0 : logs <= 4 ? 1 : logs <= 7 ? 2 : logs <= 9 ? 3 : 4;
    }
}
