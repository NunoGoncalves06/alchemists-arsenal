using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Combat;

namespace AlchemistsArsenal.UI
{
    /// <summary>The fight's HUD in each sample look. The same widgets, told the same things.</summary>
    public partial class ExpeditionHudScreen
    {
        private void PlaceLook(Image banner, HorizontalLayoutGroup speed, Image ticker)
        {
            void At(RectTransform r, float x0, float y0, float x1, float y1) => UIFactory.Place(r, x0, y0, x1, y1);
            var speedRect = (RectTransform)speed.transform;
            switch (Look.Now)
            {
                case Look.Kind.Library:
                    // the party hangs as pennants, the road is named on a board, a guardian's board stands at the foot
                    At(_dock, 0.012f, 0.70f, 0.30f, 1.01f);
                    At(banner.rectTransform, 0.775f, 0.885f, 0.99f, 0.99f);
                    At(ticker.rectTransform, 0.33f, 0.945f, 0.75f, 0.988f);
                    At(speedRect, 0.825f, 0.025f, 0.985f, 0.085f);
                    break;
                case Look.Kind.Crypt:
                    // one deck of three windows; the arena above it is left alone
                    var deck = UIFactory.Panel(transform, UITheme.Line, "Deck");
                    At(deck.rectTransform, 0f, 0f, 1f, 0.185f);
                    var a = UIFactory.Panel(deck.transform, UITheme.Surface, "Speed");
                    At(a.rectTransform, 0.004f, 0.03f, 0.145f, 0.985f);
                    var b = UIFactory.Panel(deck.transform, UITheme.Surface, "Log");
                    At(b.rectTransform, 0.148f, 0.03f, 0.50f, 0.985f);
                    var c = UIFactory.Panel(deck.transform, UITheme.Surface, "Party");
                    At(c.rectTransform, 0.503f, 0.03f, 0.996f, 0.985f);
                    speedRect.SetParent(a.transform, false);
                    At(speedRect, 0.14f, 0.28f, 0.86f, 0.74f);
                    ticker.transform.SetParent(b.transform, false);
                    ticker.color = Color.clear;
                    ((SkinImage)ticker).Skin = Skin.Flat;
                    _ticker.color = UITheme.TextHi;
                    _ticker.fontSize *= 1.25f;
                    _ticker.alignment = TextAlignmentOptions.TopLeft;
                    At(ticker.rectTransform, 0.06f, 0.48f, 0.95f, 0.82f);
                    _dock.SetParent(c.transform, false);
                    At(_dock, 0.04f, 0.14f, 0.96f, 0.86f);
                    At(banner.rectTransform, 0.36f, 0.895f, 0.64f, 0.99f);
                    _banner.font = UITheme.Body;   // the wave count is too small for blackletter
                    _banner.fontSize *= 1.15f;
                    break;
                default:
                    // slips pinned down the left edge, the road's name on a hanging sign
                    At(_dock, 0.008f, 0.49f, 0.165f, 0.985f);
                    At(banner.rectTransform, 0.39f, 0.90f, 0.61f, 1.0f);
                    At(ticker.rectTransform, 0.28f, 0.02f, 0.72f, 0.068f);
                    At(speedRect, 0.008f, 0.02f, 0.125f, 0.08f);
                    break;
            }
        }

        /// <summary>How the fight ended: a banner dropped over the road, or the crypt's deck saying so.</summary>
        private void PlaceSlab()
        {
            bool library = Look.Now == Look.Kind.Library;
            Transform at = library ? LookParts.Banner(_slabPanel, 0.36f, 0.16f, 0.64f, 1.02f) : LookParts.Window(_slabPanel, "Window", 0.004f, 0.005f, 0.996f, 0.31f);
            _slab.transform.SetParent(at, false);
            _tips.transform.SetParent(at, false);
            _continueBtn.transform.SetParent(at, false);
            _tips.fontSize *= 1.1f;
            if (library)
            {
                UIFactory.Place(_slab.rectTransform, 0.05f, 0.70f, 0.95f, 0.88f);
                UIFactory.Place(_tips.rectTransform, 0.11f, 0.34f, 0.89f, 0.68f);
                UIFactory.Place(_continueBtn.image.rectTransform, 0.15f, 0.21f, 0.85f, 0.31f);
                return;
            }
            _tips.alignment = TextAlignmentOptions.Left;
            UIFactory.Place(_slab.rectTransform, 0.02f, 0.15f, 0.32f, 0.85f);
            UIFactory.Place(_tips.rectTransform, 0.33f, 0.12f, 0.73f, 0.88f);
            UIFactory.Place(_continueBtn.image.rectTransform, 0.755f, 0.34f, 0.965f, 0.66f);
        }

        private void LookCard(int i, CombatantBody body, string who, string whoId)
        {
            Image card;
            float n = Mathf.Max(3, _world.Party.Count);
            if (Look.Now == Look.Kind.Library) card = LookParts.Picture(_dock, "ui_pennant", i / n, 0f, (i + 0.95f) / n, 1f);
            else
            {
                bool crypt = Look.Now == Look.Kind.Crypt;
                card = UIFactory.Panel(_dock, crypt ? UITheme.Alpha(UITheme.SurfaceHi, 0.35f) : UITheme.Parchment, "Card");
                UIFactory.Place(card.rectTransform, 0f, 1f - (i + 0.95f) / n, 1f, 1f - i / n);
            }

            Transform at = card.transform;
            TextMeshProUGUI dmg, flasks, cdText;
            Image hpFill, cdFill, flaskIcon;
            RectTransform above = UIFactory.Root(at, "Above");
            Sprite face = PixelSprites.Buyer(whoId), bottle = PixelSprites.Flask(_world.FlaskElement(i), whoId);
            const TextAlignmentOptions left = TextAlignmentOptions.Left, right = TextAlignmentOptions.Right, mid = TextAlignmentOptions.Center;
            switch (Look.Now)
            {
                case Look.Kind.Library:
                    LookParts.Icon(at, face, 0.2f, 0.66f, 0.8f, 0.93f);
                    LookParts.Text(at, who, UITheme.SizeBody, UITheme.TextHi, mid, 0.05f, 0.56f, 0.95f, 0.66f);
                    LookParts.Bar(at, UITheme.Ok, out hpFill, 0.13f, 0.505f, 0.87f, 0.55f);
                    flaskIcon = LookParts.Icon(at, bottle, 0.12f, 0.385f, 0.3f, 0.49f);
                    flasks = LookParts.Text(at, "", UITheme.SizeSmall, UITheme.TextHi, left, 0.31f, 0.39f, 0.95f, 0.49f);
                    LookParts.Bar(at, UITheme.Candle, out cdFill, 0.13f, 0.345f, 0.60f, 0.38f);
                    cdText = LookParts.Text(at, "", UITheme.SizeTiny, UITheme.TextMid, right, 0.6f, 0.325f, 0.9f, 0.4f);
                    dmg = LookParts.Text(at, "DMG 0", UITheme.SizeSmall, UITheme.CandleHot, mid, 0.1f, 0.215f, 0.9f, 0.32f);
                    UIFactory.Place(above, 0f, 0.06f, 1f, 0.21f);
                    break;
                case Look.Kind.Crypt:
                    LookParts.Icon(at, face, 0.005f, 0.04f, 0.07f, 0.96f);
                    LookParts.Text(at, who, UITheme.SizeBody, UITheme.TextHi, left, 0.08f, 0f, 0.27f, 1f);
                    LookParts.Bar(at, UITheme.Ok, out hpFill, 0.28f, 0.28f, 0.50f, 0.72f);
                    flaskIcon = LookParts.Icon(at, bottle, 0.515f, 0.1f, 0.55f, 0.9f);
                    flasks = LookParts.Text(at, "", UITheme.SizeSmall, UITheme.TextHi, left, 0.555f, 0f, 0.70f, 1f);
                    LookParts.Bar(at, UITheme.Candle, out cdFill, 0.70f, 0.36f, 0.80f, 0.64f);
                    cdText = LookParts.Text(at, "", UITheme.SizeSmall, UITheme.TextMid, left, 0.807f, 0f, 0.87f, 1f);
                    dmg = LookParts.Text(at, "DMG 0", UITheme.SizeSmall, UITheme.Candle, right, 0.86f, 0f, 0.99f, 1f);
                    UIFactory.Place(above, 0.28f, 0.1f, 0.8f, 1.3f);
                    break;
                default:
                    LookParts.Icon(at, face, 0.03f, 0.2f, 0.30f, 0.95f);
                    LookParts.Text(at, who, UITheme.SizeBody, UITheme.TextHi, left, 0.33f, 0.73f, 0.97f, 0.97f);
                    LookParts.Bar(at, UITheme.Ok, out hpFill, 0.33f, 0.61f, 0.95f, 0.72f);
                    flaskIcon = LookParts.Icon(at, bottle, 0.33f, 0.36f, 0.41f, 0.58f);
                    flasks = LookParts.Text(at, "", UITheme.SizeSmall, UITheme.TextHi, left, 0.43f, 0.35f, 0.97f, 0.59f);
                    LookParts.Bar(at, UITheme.Candle, out cdFill, 0.33f, 0.245f, 0.74f, 0.315f);
                    cdText = LookParts.Text(at, "", UITheme.SizeTiny, UITheme.TextLow, right, 0.74f, 0.18f, 0.95f, 0.37f);
                    dmg = LookParts.Text(at, "DMG 0", UITheme.SizeSmall, UITheme.Candle, left, 0.05f, 0.02f, 0.95f, 0.2f);
                    UIFactory.Place(above, 1.02f, 0.2f, 1.8f, 0.9f);
                    break;
            }

            _cards[body] = new FighterCard { Damage = dmg, Above = above };
            _toasts[body] = WorldToast.For(body.transform);
            _cardOrder.Add(body);
            var ai = body.GetComponent<UtilityAI_CombatController>();
            if (ai != null) { _ai.Add(ai); ai.OnBombThrowRequested += OnThrow; }
            card.gameObject.AddComponent<PortraitTracker>().Init(body, hpFill, card, ai, flasks, cdFill, cdText, flaskIcon);
        }
    }
}
