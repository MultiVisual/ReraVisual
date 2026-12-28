using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;

namespace FoxVisuals
{
    /// <summary>
    /// Small 2D drawing toolkit on top of SpriteBatch: anti-aliased rounded rects, discs, rings, glows, lines, text.
    /// Round shapes come from a "ladder" of pre-rendered textures (16..256 px); the closest size above the target
    /// is picked so shapes are never magnified and always stay smooth.
    /// </summary>
    internal static class Gfx
    {
        public static SpriteBatch SB;
        /// <summary>Global alpha multiplier (used for fade animations).</summary>
        public static float A = 1f;

        static readonly int[] Sizes = { 16, 32, 64, 128, 256 };
        static Texture2D[] _disc, _ring, _glow;
        static Texture2D _round;
        /// <summary>Soft ramps, alpha 1 -> 0 along the texture axis (horizontal: left to right, vertical: top to bottom).</summary>
        public static Texture2D GradH, GradV;
        static GraphicsDevice _gd;
        const int RT = 128;          // rounded-rect texture size
        const int RS = 32;           // its corner size (px)

        public static Texture2D Px { get { return TextureAssets.MagicPixel.Value; } }
        public static DynamicSpriteFont Font { get { return FontAssets.MouseText.Value; } }

        public static void Ensure(GraphicsDevice gd)
        {
            if (_gd == gd && _round != null && !_round.IsDisposed) return;
            _gd = gd;
            _round = Make(gd, RT, (x, y, s) => RoundAlpha(x, y, s, RS));
            _disc = Ladder(gd, DiscAlpha);
            _ring = Ladder(gd, RingAlpha);
            _glow = Ladder(gd, GlowAlpha);
            GradH = MakeGrad(gd, true);
            GradV = MakeGrad(gd, false);
        }

        static Texture2D MakeGrad(GraphicsDevice gd, bool horizontal)
        {
            const int n = 128;
            var tex = horizontal ? new Texture2D(gd, n, 1) : new Texture2D(gd, 1, n);
            var data = new Color[n];
            for (int i = 0; i < n; i++)
            {
                float a = 1f - i / (n - 1f);
                a = a * a * (3f - 2f * a);
                byte b = (byte)(a * 255f + 0.5f);
                data[i] = new Color(b, b, b, b);
            }
            tex.SetData(data);
            return tex;
        }

        static Texture2D[] Ladder(GraphicsDevice gd, Func<int, int, int, float> f)
        {
            var l = new Texture2D[Sizes.Length];
            for (int i = 0; i < l.Length; i++) l[i] = Make(gd, Sizes[i], f);
            return l;
        }

        static Texture2D Pick(Texture2D[] l, float diameter)
        {
            for (int i = 0; i < l.Length; i++) if (l[i].Width >= diameter) return l[i];
            return l[l.Length - 1];
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        static float RoundAlpha(int px, int py, int size, float r)
        {
            float c = size / 2f;
            float qx = Math.Abs(px + 0.5f - c) - (c - r);
            float qy = Math.Abs(py + 0.5f - c) - (c - r);
            float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            float d = (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
            return Clamp01(0.5f - d);
        }

        static float Dist(int x, int y, int s)
        {
            float c = s / 2f, dx = x + 0.5f - c, dy = y + 0.5f - c;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        static float DiscAlpha(int x, int y, int s) { return Clamp01(0.5f - (Dist(x, y, s) - (s / 2f - 1f))); }

        static float RingAlpha(int x, int y, int s)
        {
            float d = Dist(x, y, s), outer = s / 2f - 1f, t = Math.Max(1.4f, outer * 0.16f);
            return Clamp01(Clamp01(0.5f - (d - outer)) - Clamp01(0.5f - (d - (outer - t))));
        }

        static float GlowAlpha(int x, int y, int s)
        {
            float v = Clamp01(1f - Dist(x, y, s) / (s / 2f));
            return v * v * (3f - 2f * v) * v;   // soft falloff, no visible edge
        }

        static Texture2D Make(GraphicsDevice gd, int size, Func<int, int, int, float> f)
        {
            var tex = new Texture2D(gd, size, size);
            var data = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    byte b = (byte)(f(x, y, size) * 255f + 0.5f);
                    data[y * size + x] = new Color(b, b, b, b); // premultiplied white
                }
            tex.SetData(data);
            return tex;
        }

        // ---------- colour helpers
        public static Color Col(Color c, float alpha = 1f) { return c * (alpha * A); }
        public static Color Rgb(int r, int g, int b, int a = 255) { return new Color(r, g, b) * (a / 255f); }

        public static Color Hsv(float h, float s, float v)
        {
            h = h - (float)Math.Floor(h);
            float c = v * s, x = c * (1f - Math.Abs((h * 6f) % 2f - 1f)), m = v - c;
            float r, g, b;
            int i = (int)(h * 6f);
            switch (i)
            {
                case 0: r = c; g = x; b = 0; break;
                case 1: r = x; g = c; b = 0; break;
                case 2: r = 0; g = c; b = x; break;
                case 3: r = 0; g = x; b = c; break;
                case 4: r = x; g = 0; b = c; break;
                default: r = c; g = 0; b = x; break;
            }
            return new Color(r + m, g + m, b + m);
        }

        public static void ToHsv(Color c, out float h, out float s, out float v)
        {
            float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max; s = max <= 0f ? 0f : d / max;
            if (d <= 1e-5f) h = 0f;
            else if (max == r) h = ((g - b) / d + 6f) % 6f / 6f;
            else if (max == g) h = ((b - r) / d + 2f) / 6f;
            else h = ((r - g) / d + 4f) / 6f;
        }

        public static Color Lerp(Color a, Color b, float t) { return Color.Lerp(a, b, MathHelper.Clamp(t, 0f, 1f)); }

        // ---------- primitives
        public static void Rect(Rectangle r, Color c)
        {
            SB.Draw(Px, r, Col(c));
        }

        public static void Round(Rectangle r, int rad, Color c)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
            if (rad < 1) { Rect(r, c); return; }
            Color col = Col(c);
            int[] sx = { 0, RS, RT - RS, RT };
            int[] dx = { r.X, r.X + rad, r.Right - rad, r.Right };
            int[] dy = { r.Y, r.Y + rad, r.Bottom - rad, r.Bottom };
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    var dst = new Rectangle(dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]);
                    if (dst.Width <= 0 || dst.Height <= 0) continue;
                    var src = new Rectangle(sx[i], sx[j], sx[i + 1] - sx[i], sx[j + 1] - sx[j]);
                    SB.Draw(_round, dst, src, col);
                }
        }

        public static void Frame(Rectangle r, Color c, int t = 1)
        {
            Rect(new Rectangle(r.X, r.Y, r.Width, t), c);
            Rect(new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
            Rect(new Rectangle(r.X, r.Y + t, t, r.Height - 2 * t), c);
            Rect(new Rectangle(r.Right - t, r.Y + t, t, r.Height - 2 * t), c);
        }

        public static void Corners(Rectangle r, Color c, int len, int t = 2)
        {
            len = Math.Min(len, Math.Min(r.Width, r.Height) / 2);
            if (len < 2) { Frame(r, c, t); return; }
            Rect(new Rectangle(r.X, r.Y, len, t), c); Rect(new Rectangle(r.X, r.Y, t, len), c);
            Rect(new Rectangle(r.Right - len, r.Y, len, t), c); Rect(new Rectangle(r.Right - t, r.Y, t, len), c);
            Rect(new Rectangle(r.X, r.Bottom - t, len, t), c); Rect(new Rectangle(r.X, r.Bottom - len, t, len), c);
            Rect(new Rectangle(r.Right - len, r.Bottom - t, len, t), c); Rect(new Rectangle(r.Right - t, r.Bottom - len, t, len), c);
        }

        static void Stamp(Texture2D[] ladder, Vector2 center, float radius, Color c)
        {
            if (radius <= 0.2f) return;
            Texture2D tex = Pick(ladder, radius * 2f);
            SB.Draw(tex, center, null, Col(c), 0f, new Vector2(tex.Width / 2f), radius * 2f / tex.Width, SpriteEffects.None, 0f);
        }

        public static void Disc(Vector2 center, float radius, Color c) { Stamp(_disc, center, radius, c); }
        public static void Ring(Vector2 center, float radius, Color c) { Stamp(_ring, center, radius, c); }
        public static void Glow(Vector2 center, float radius, Color c) { Stamp(_glow, center, radius, c); }

        public static void Line(Vector2 a, Vector2 b, Color c, float thick = 1.5f)
        {
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 0.5f) return;
            SB.Draw(Px, a, null, Col(c), (float)Math.Atan2(d.Y, d.X), new Vector2(0f, Px.Height / 2f),
                new Vector2(len / Px.Width, thick / Px.Height), SpriteEffects.None, 0f);
        }

        // ---------- text
        public static Vector2 Measure(string s, float scale = 0.9f)
        {
            return Font.MeasureString(s) * scale;
        }

        public static void Text(string s, float x, float y, Color c, float scale = 0.9f, bool shadow = false)
        {
            if (string.IsNullOrEmpty(s)) return;
            DynamicSpriteFont f = Font;
            if (shadow)
                SB.DrawString(f, s, new Vector2(x + 1f, y + 1f), Col(Color.Black, 0.75f * (c.A / 255f)), 0f, Vector2.Zero,
                    new Vector2(scale), SpriteEffects.None, 0f);
            SB.DrawString(f, s, new Vector2(x, y), Col(c), 0f, Vector2.Zero, new Vector2(scale), SpriteEffects.None, 0f);
        }

        /// <summary>Text anchored: ax=0 left, 0.5 centred, 1 right.</summary>
        public static void TextAt(string s, float x, float y, Color c, float scale = 0.9f, float ax = 0f, bool shadow = false)
        {
            Vector2 m = Measure(s, scale);
            Text(s, x - m.X * ax, y, c, scale, shadow);
        }
    }
}
