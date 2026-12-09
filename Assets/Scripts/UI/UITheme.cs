using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace AlchemistsArsenal.UI
{
    /// <summary>
    /// The one palette + type source (DESIGN.md §5.2 tokens). A code stand-in for
    /// the <c>UITheme</c> ScriptableObject until the art pass — no hard-coded hex
    /// anywhere else in the UI.
    /// </summary>
    public static class UITheme
    {
        // chrome
        public static readonly Color Ink900     = Hex(0x2b1d12);
        public static readonly Color Ink800     = Hex(0x22180f);
        public static readonly Color Ink700     = Hex(0x3a2a1c);
        public static readonly Color Parchment  = Hex(0xe4d0a0);
        public static readonly Color ParchmentDim = Hex(0xc9ad74);
        public static readonly Color Wood       = Hex(0x6b472b);
        public static readonly Color WoodDark   = Hex(0x4a2820);
        public static readonly Color Candle     = Hex(0xf0c35a);
        public static readonly Color CandleHot  = Hex(0xffdc84);
        public static readonly Color Witch      = Hex(0x7b4d9e);
        public static readonly Color Danger     = Hex(0xc4473a);
        public static readonly Color Ok         = Hex(0x5a9c48);

        // --- surface tokens (UI redesign) -----------------------------------
        // One ramp for every panel so depth reads consistently: the app ground is
        // darkest, cards sit one step up, and anything interactive sits one more.
        // Warm, like the inside of a wooden shop at night: no violet dashboard greys.
        public static readonly Color Ground     = Hex(0x271a10); // behind everything
        public static readonly Color Surface    = Hex(0x3b2718); // cards / docks
        public static readonly Color SurfaceHi  = Hex(0x5b3b24); // rows, inputs, inactive tabs
        public static readonly Color SurfaceTop = Hex(0x7a5030); // hover / selected row
        public static readonly Color Line       = Hex(0x1d120a); // hairline borders (dark wood)
        public static readonly Color LineSoft   = Hex(0x4a3320);

        // materials (see SkinImage)
        public static readonly Color Madder  = Hex(0x9c362a); // painted boards: the main action
        public static readonly Color Slate   = Hex(0x26302c); // the road chalkboard
        public static readonly Color Leather = Hex(0x5a2c24); // book covers
        public static readonly Color Brass   = Hex(0xb88a3c);

        /// <summary>A grade or element colour darkened enough to read as ink, still its own hue.</summary>
        public static Color Inked(Color c) => Color.Lerp(c, Ink900, 0.6f);

        /// <summary>The ink that says on paper what a light text colour says on wood.</summary>
        public static Color OnPaper(Color c)
        {
            Color ink = c;
            if (SkinImage.Same(c, TextHi) || SkinImage.Same(c, TextMid) || SkinImage.Same(c, Parchment)) ink = Ink900;
            else if (SkinImage.Same(c, TextLow) || SkinImage.Same(c, ParchmentDim)) ink = Hex(0x6e5636);
            else if (SkinImage.Same(c, Candle) || SkinImage.Same(c, CandleHot) || SkinImage.Same(c, Danger)) ink = Madder;
            else if (SkinImage.Same(c, Ok)) ink = Hex(0x3f6b3a);
            ink.a = c.a;
            return ink;
        }

        // text roles — never pick a raw palette colour for text
        public static readonly Color TextHi     = Hex(0xf0dfb4);
        public static readonly Color TextMid    = Hex(0xd9c394);
        public static readonly Color TextLow    = Hex(0xb39a72);
        public static readonly Color TextOnGold = Hex(0x2b1d12);

        // elements
        public static readonly Color Nature = Hex(0x5ea637);
        public static readonly Color Fire   = Hex(0xe2683a);
        public static readonly Color Water  = Hex(0x3f8fd0);
        public static readonly Color Poison = Hex(0xb6c33f);
        public static readonly Color Arcane = Hex(0xc451a8);

        public static Color Element(Combat.ElementType e) => e switch
        {
            Combat.ElementType.Fire => Fire,
            Combat.ElementType.Water => Water,
            Combat.ElementType.Nature => Nature,
            Combat.ElementType.Poison => Poison,
            Combat.ElementType.Arcane => Arcane,
            _ => ParchmentDim,
        };

        public static Color GradeColor(Combat.PotionGrade g) => g switch
        {
            Combat.PotionGrade.Perfect => Ok,
            Combat.PotionGrade.Great => Candle,
            Combat.PotionGrade.Okay => Hex(0xd9902e),
            _ => Danger,
        };

        /// <summary>Fade a token without hand-writing a Color constructor at the call site.</summary>
        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ================================================================
        //  TYPE
        // ================================================================
        //
        // Two real typefaces — the whole UI used to render in one
        // sans face at whatever size each call site felt like, which is most of
        // why it read as a debug overlay rather than a game.
        //
        //   Display — a gothic book hand, for titles, the shop sign, big numbers.
        //   Body    — a pixel face, for everything you actually read, figures included.
        //
        // Each is built at runtime from the first FAMILY in its list that the
        // player's OS actually has, and falls back to TMP's own LiberationSans asset
        // — which is also chained as a glyph fallback, so a character the chosen face
        // lacks still renders instead of showing tofu. No font binary is committed;
        // dropping a licensed .ttf into Assets/Fonts and assigning it here is the
        // only change the art pass needs.

        public const int SizeDisplay = 46;
        public const int SizeTitle   = 30;
        public const int SizeHeading = 21;
        public const int SizeBody    = 17;
        public const int SizeSmall   = 14;
        public const int SizeTiny    = 12;

        /// <summary>Tracking (TMP font units) for uppercase headings — caps need air.</summary>
        public const float HeadingTracking = 6f;

        private static readonly string[] DisplayFamilies =
        {
            "Georgia", "Constantia", "Book Antiqua", "Palatino Linotype", "Cambria",
            "Garamond", "Times New Roman", "Serif",
        };

        private static readonly string[] BodyFamilies =
        {
            "Segoe UI", "Tahoma", "Verdana", "Noto Sans", "DejaVu Sans", "Liberation Sans", "Arial",
        };

        private static TMP_FontAsset _display, _body, _mono, _fallback;

        /// <summary>Serif display face — titles, the shop sign, hero numbers.</summary>
        public static TMP_FontAsset Display => _display != null
            ? _display
            : _display = BuildFont("DisplayFont", "Fonts/GrenzeGotisch-SemiBold", DisplayFamilies, 1.18f);

        /// <summary>The reading face — every label, button and paragraph.</summary>
        public static TMP_FontAsset Body => _body != null
            ? _body
            : _body = BuildFont("BodyFont", "Fonts/Jersey15-Regular", BodyFamilies);

        /// <summary>Figures and logs: the reading face (its digits are clear).</summary>
        public static TMP_FontAsset Mono => _mono != null
            ? _mono
            : _mono = Body;

        /// <summary>Back-compat alias for the pre-redesign single font.</summary>
        public static TMP_FontAsset Font => Body;

        /// <summary>
        /// TMP's own imported asset. Also chained onto every built face as a glyph
        /// fallback so an unusual character renders rather than showing tofu (the
        /// "boxes on the SEND button" playtest bug, from the other direction).
        /// </summary>
        private static TMP_FontAsset Fallback
        {
            get
            {
                if (_fallback != null) return _fallback;
                _fallback = TMP_Settings.defaultFontAsset;
                if (_fallback == null)
                {
                    // TMP Essentials was never imported. Last resort: a plain system
                    // face, so the game still has readable text.
                    foreach (string family in new[] { "Segoe UI", "Arial", "Liberation Sans" })
                    {
                        try { _fallback = TMP_FontAsset.CreateFontAsset(family, "Regular", 90); }
                        catch { /* next */ }
                        if (_fallback != null) break;
                    }
                    if (_fallback == null)
                        Debug.LogWarning("[UITheme] No TMP font available at all — run " +
                                         "Window > TextMeshPro > Import TMP Essential Resources.");
                }
                return _fallback;
            }
        }

        /// <summary>
        /// Build a face from the first family in <paramref name="families"/> that the
        /// player's OS actually has.
        ///
        /// It has to be the family-name overload. The obvious route —
        /// <c>Font.CreateDynamicFontFromOSFont</c> then
        /// <c>TMP_FontAsset.CreateFontAsset(Font)</c> — compiles, runs, returns
        /// non-null, and silently gives you TMP's default face instead: a dynamic OS
        /// Font carries no font data for TMP to load a face from, so it logs "Unable
        /// to load font face for [Georgia]" and hands back a fallback. Every title in
        /// the game rendered in the same sans as the body text (caught by comparing a
        /// headless-playtest screenshot against what the serif should look like).
        /// </summary>
        /// <summary>
        /// Gives a face a line box of <paramref name="em"/> ems. Layout stacks take their row
        /// heights from it, so a face with tall native metrics would push buttons down.
        /// </summary>
        private static void SetLineBox(TMP_FontAsset font, float em)
        {
            var face = font.faceInfo;
            float k = em * face.pointSize / (face.ascentLine - face.descentLine);
            face.ascentLine *= k;
            face.descentLine *= k;
            face.lineHeight = face.ascentLine - face.descentLine;
            font.faceInfo = face;
        }

        private static TMP_FontAsset BuildFont(string name, string bundled, string[] families, float emHeight = 0f)
        {
            // The game ships its own faces (Resources/Fonts, SIL OFL, licences beside them), so every
            // OS draws the same letters: Linux has none of the Windows families below. An imported
            // font carries its file data, so CreateFontAsset(Font) works here, unlike an OS font.
            Font file = Resources.Load<Font>(bundled);
            if (file != null)
            {
                TMP_FontAsset own = TMP_FontAsset.CreateFontAsset(file);
                if (own != null)
                {
                    own.name = $"{name} ({file.name})";
                    if (emHeight > 0f) SetLineBox(own, emHeight);
                    TMP_FontAsset fb = Fallback;
                    if (fb != null && fb != own) own.fallbackFontAssetTable = new List<TMP_FontAsset> { fb };
                    return own;
                }
            }
            Debug.LogWarning($"[UITheme] {name}: the bundled face '{bundled}' did not load; trying the system's.");

            foreach (string family in families)
            {
                TMP_FontAsset asset = null;
                try { asset = TMP_FontAsset.CreateFontAsset(family, "Regular", 90); }
                catch (Exception e) { Debug.LogWarning($"[UITheme] {name}: '{family}' failed — {e.Message}"); }
                if (asset == null) continue;   // not installed on this machine

                asset.name = $"{name} ({family})";
                TMP_FontAsset fb = Fallback;
                if (fb != null && fb != asset)
                    asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fb };
                return asset;
            }

            Debug.LogWarning($"[UITheme] None of the {name} families are installed — using TMP's default face.");
            return Fallback;
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
