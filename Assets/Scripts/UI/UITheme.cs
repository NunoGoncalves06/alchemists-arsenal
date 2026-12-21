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
        public static readonly Color Ink900     = Tone(0x2b1d12, 0x1a120c, 0x1d1330, 0x2a160d);
        public static readonly Color Ink800     = Tone(0x22180f, 0x141d25, 0x1a1130, 0x22120b);
        public static readonly Color Ink700     = Tone(0x3a2a1c, 0x24323d, 0x2c1d48, 0x3a2116);
        public static readonly Color Parchment  = Tone(0xe4d0a0, 0xefe2c6, 0xf3e3d0, 0xecd6a8);
        public static readonly Color ParchmentDim = Tone(0xc9ad74, 0xcbb68f, 0xcbb4ae, 0xc9a86f);
        public static readonly Color Wood       = Tone(0x6b472b, 0x6b4a2c, 0x3b2453, 0x7a4d2b);
        public static readonly Color WoodDark   = Tone(0x4a2820, 0x3d291a, 0x2a1a47, 0x4f2d1b);
        public static readonly Color Candle     = Tone(0xf0c35a, 0xffb74a, 0xffb070, 0xf4c255);
        public static readonly Color CandleHot  = Tone(0xffdc84, 0xffd48a, 0xffd2a0, 0xffdf90);
        public static readonly Color Witch      = Tone(0x7b4d9e, 0x6c5fb0, 0x8a4fae, 0x74489a);
        public static readonly Color Danger     = Tone(0xc4473a, 0xf07e68, 0xff7a78, 0xe8664c);
        public static readonly Color Ok         = Tone(0x5a9c48, 0x7cc06a, 0x7fc48f, 0x8cbf52);

        // --- surface tokens (UI redesign) -----------------------------------
        // One ramp for every panel so depth reads consistently: the app ground is
        // darkest, cards sit one step up, and anything interactive sits one more.
        // Warm, like the inside of a wooden shop at night: no violet dashboard greys.
        public static readonly Color Ground     = Tone(0x271a10, 0x14202b, 0x160f29, 0x2b1a14); // behind everything
        public static readonly Color Surface    = Tone(0x3b2718, 0x1b2a36, 0x21163a, 0x4a2c1c); // cards / docks
        public static readonly Color SurfaceHi  = Tone(0x5b3b24, 0x2b3e4b, 0x3a2350, 0x6a4226); // rows, inputs, inactive tabs
        public static readonly Color SurfaceTop = Tone(0x7a5030, 0x3a5261, 0x553272, 0x84552f); // hover / selected row
        public static readonly Color Line       = Tone(0x1d120a, 0x0d151c, 0x0c0818, 0x1c100b); // hairline borders (dark wood)
        public static readonly Color LineSoft   = Tone(0x4a3320, 0x2f4350, 0x4a3069, 0x5c3a24);

        // materials (see SkinImage)
        public static readonly Color Madder  = Tone(0x9c362a, 0x8a3f26, 0x7d2a3f, 0x8e3324); // painted boards: the main action
        public static readonly Color Slate   = Tone(0x26302c, 0x1c3236, 0x1b1233, 0x2c3a2e); // the road chalkboard
        public static readonly Color Leather = Tone(0x5a2c24, 0x1f4a4f, 0x2a1a48, 0x5a3320); // book covers
        public static readonly Color Brass   = Tone(0xb88a3c, 0xc9913f, 0xff9a5a, 0xc08a34);

        /// <summary>A grade or element colour darkened enough to read as ink, still its own hue.</summary>
        public static Color Inked(Color c) => Color.Lerp(c, Ink900, Art.Look.On ? 0.74f : 0.6f);

        /// <summary>The ink that says on paper what a light text colour says on wood.</summary>
        public static Color OnPaper(Color c)
        {
            Color ink = c;
            if (SkinImage.Same(c, TextHi) || SkinImage.Same(c, TextMid) || SkinImage.Same(c, Parchment)) ink = Ink900;
            else if (SkinImage.Same(c, TextLow) || SkinImage.Same(c, ParchmentDim)) ink = Tone(0x6e5636, 0x574226, 0x6e5636, 0x6e5636);
            else if (SkinImage.Same(c, Candle) || SkinImage.Same(c, CandleHot) || SkinImage.Same(c, Danger)) ink = Tone(0x9c362a, 0x702f1b, 0x7d2a3f, 0x8e3324);
            else if (SkinImage.Same(c, Ok)) ink = Tone(0x3f6b3a, 0x33582f, 0x3f6b3a, 0x365f33);
            ink.a = c.a;
            return ink;
        }

        // text roles — never pick a raw palette colour for text
        public static readonly Color TextHi     = Tone(0xf0dfb4, 0xf4ead4, 0xf3e3d1, 0xf6e6c2);
        public static readonly Color TextMid    = Tone(0xd9c394, 0xdccdaf, 0xd9c3c4, 0xe2cc9c);
        public static readonly Color TextLow    = Tone(0xb39a72, 0xb8ab92, 0xb3a0bd, 0xc6ab7e);
        public static readonly Color TextOnGold = Tone(0x2b1d12, 0x1a120d, 0x1d1331, 0x1d0e08);

        // elements
        public static readonly Color Nature = Tone(0x5ea637, 0x68b23f, 0x5ea637, 0x68b23f);
        public static readonly Color Fire   = Tone(0xe2683a, 0xf47c4c, 0xe2683a, 0xf47c4c);
        public static readonly Color Water  = Tone(0x3f8fd0, 0x6cb8f2, 0x6cbcff, 0x62b2f2);
        public static readonly Color Poison = Hex(0xb6c33f);
        public static readonly Color Arcane = Tone(0xc451a8, 0xe586d0, 0xf08adb, 0xe78ad2);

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

        /// <summary>How large each face is set, so every look reads at the size the layouts were drawn for.</summary>
        public static readonly float DisplayScale = Art.Look.Pick(1.08f, 0.9f, 1.3f, 1.02f);
        public static readonly float BodyScale = Art.Look.Pick(1.14f, 0.98f, 1.02f, 1f);

        private static TMP_FontAsset _display, _body, _mono, _fallback;

        /// <summary>Serif display face — titles, the shop sign, hero numbers.</summary>
        public static TMP_FontAsset Display => _display != null
            ? _display
            : _display = BuildFont("DisplayFont", Art.Look.On ? Art.Look.Folder + "Display" : "Fonts/GrenzeGotisch-SemiBold", DisplayFamilies, 1.18f);

        /// <summary>The reading face — every label, button and paragraph.</summary>
        public static TMP_FontAsset Body => _body != null
            ? _body
            : _body = BuildFont("BodyFont", Art.Look.On ? Art.Look.Folder + "Body" : "Fonts/Jersey15-Regular", BodyFamilies, Art.Look.On ? 1f : 0f);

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

        /// <summary>A token in today's palette, or the same token in the look that is on.</summary>
        private static Color Tone(int now, int library, int crypt, int workshop) =>
            Hex(Art.Look.Pick(now, library, crypt, workshop));

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
