using UnityEngine;
using UnityEngine.UI;
using AlchemistsArsenal.Art;

namespace AlchemistsArsenal.UI
{
    /// <summary>The panel materials of a sample look: nine-slice pieces cut from that look's own art pack.</summary>
    public static class LookSkins
    {
        public static bool On => Look.On;

        /// <summary>The paper texture key; switch here when the papyrus art lands.</summary>
        public const string PaperKey = "ui_paper";

        /// <summary>Extra air between lines, in hundredths of the letter size.</summary>
        public static readonly float Leading = Look.Pick(0f, 16f, 12f, 14f);

        /// <summary>How much of a card its carved frame takes, on every side: words start inside it.</summary>
        public static readonly float Frame = Look.Pick(0f, 18f, 14f, 22f);

        /// <summary>One material: its texture, the width of its edge and how large it is drawn.</summary>
        public readonly struct Piece
        {
            public readonly Texture Texture;
            private readonly float _edge, _scale;   // texels, canvas units per texel

            public Piece(string key, float edge, float scale)
            {
                Sprite s = Look.Sprite(key);
                Texture = s != null ? s.texture : Texture2D.whiteTexture;
                _edge = edge * Look.Grow;
                _scale = scale / Look.Grow;
            }

            public void Draw(VertexHelper vh, Rect r, Color color, bool own)
            {
                // A panel recoloured by the game (a fallen fighter's card) takes that colour as a tint.
                Color tint = own ? new Color(1f, 1f, 1f, color.a)
                    : new Color(Mathf.Min(1f, color.r * 2.2f), Mathf.Min(1f, color.g * 2.2f), Mathf.Min(1f, color.b * 2.2f), color.a);
                float b = Mathf.Min(_edge * _scale, r.width * 0.5f, r.height * 0.5f);
                float u = _edge / Texture.width, v = _edge / Texture.height;
                float[] x = { r.xMin, r.xMin + b, r.xMax - b, r.xMax }, y = { r.yMin, r.yMin + b, r.yMax - b, r.yMax };
                float[] tx = { 0f, u, 1f - u, 1f }, ty = { 0f, v, 1f - v, 1f };
                vh.Clear();
                for (int j = 0; j < 4; j++)
                    for (int i = 0; i < 4; i++) vh.AddVert(new Vector3(x[i], y[j]), tint, new Vector2(tx[i], ty[j]));
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 3; i++)
                    {
                        int a = j * 4 + i;
                        vh.AddTriangle(a, a + 4, a + 5);
                        vh.AddTriangle(a + 5, a + 1, a);
                    }
            }
        }

        /// <summary>The piece a panel is cut from: frames only round the big surfaces, plain boards for the rest.</summary>
        public static Piece Cut(SkinImage panel)
        {
            Vector2 size = panel.rectTransform.rect.size;
            float px = Look.Pick(1f, 1f, 3.6f, 2.4f);
            switch (panel.Skin)
            {
                case Skin.Paper: return new Piece(PaperKey, Look.Pick(0f, 8f, 3f, 3f), px);
                case Skin.Painted: return new Piece("ui_main", Look.Pick(0f, 6f, 3f, 4f), px);
                case Skin.Brass: return new Piece("ui_sel", Look.Pick(0f, 6f, 3f, 4f), px);
            }
            float small = panel.name == "Fill" ? 150f : Look.Pick(0f, 96f, 110f, 120f);   // a low card has no room for a frame
            if (Mathf.Min(size.x, size.y) < small) return new Piece("ui_row", Look.Pick(0f, 5f, 3f, 4f), px);
            return new Piece(Look.Now == Look.Kind.Workshop ? "ui_dark" : "ui_panel", Look.Pick(0f, 40f, 10f, 16f), Look.Pick(1f, 0.62f, 2.6f, 2.4f));
        }
    }
}
