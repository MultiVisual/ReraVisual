using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace FoxVisuals
{
    /// <summary>
    /// Winter mode: soft parallax snowfall everywhere (menus included), Santa hats on players and NPCs,
    /// a string of Christmas lights, frost on the screen edges and snow caps + icicles on the GUI.
    /// Everything is built from the same anti-aliased primitives, so nothing is pixelated.
    /// </summary>
    internal static class Winter
    {
        // ------------------------------------------------------------------ snowfall
        const int Max = 260;
        static readonly float[] fx = new float[Max], fy = new float[Max], fz = new float[Max], fs = new float[Max],
            fv = new float[Max], fp = new float[Max], fw = new float[Max];
        static bool seeded;
        static float lastSX, lastSY;
        static bool haveLast;
        static float clock;

        static readonly Color Flake = new Color(244, 249, 255);
        static readonly Color Bokeh = new Color(205, 226, 255);
        static readonly Color Snow = new Color(249, 252, 255);
        static readonly Color SnowShade = new Color(172, 198, 236);

        static void Seed()
        {
            var r = new Random(1224);
            for (int i = 0; i < Max; i++)
            {
                fx[i] = (float)r.NextDouble(); fy[i] = (float)r.NextDouble();
                // layer: 0 far (many, tiny) .. 1 near (few, big and blurry)
                float k = (float)r.NextDouble();
                fz[i] = k < 0.50f ? 0f : (k < 0.83f ? 0.5f : 1f);
                fs[i] = 0.65f + (float)r.NextDouble() * 0.7f;
                fv[i] = 0.75f + (float)r.NextDouble() * 0.5f;
                fp[i] = (float)r.NextDouble() * 6.283f;
                fw[i] = 0.5f + (float)r.NextDouble();
            }
            seeded = true;
        }

        /// <summary>Snowfall, drawn in front of everything (also over the menu).</summary>
        public static void DrawSnow()
        {
            if (!Config.WinterOn || !Config.SnowFall) return;
            if (!seeded) Seed();
            float W = Main.screenWidth, H = Main.screenHeight;
            float dt = Ui.Dt;
            clock += dt;
            float scale = H / 720f;

            // camera parallax: flakes drift against the player's movement
            float dx = 0f, dy = 0f;
            if (!Main.gameMenu && Main.myPlayer >= 0)
            {
                float sx = Main.screenPosition.X, sy = Main.screenPosition.Y;
                if (haveLast) { dx = sx - lastSX; dy = sy - lastSY; if (Math.Abs(dx) > 300f || Math.Abs(dy) > 300f) dx = dy = 0f; }
                lastSX = sx; lastSY = sy; haveLast = true;
            }
            else haveLast = false;

            float wind = (Main.gameMenu ? 0f : Main.windSpeedCurrent) * 55f + Config.SnowWind * 38f;
            int n = (int)(Max * Config.SnowAmount);
            float size = 0.6f + Config.SnowSize * 1.2f;

            for (int i = 0; i < n; i++)
            {
                float z = fz[i];
                float layerSpeed = 34f + z * 70f;
                float par = 0.10f + z * 0.55f;
                float px = fx[i] * W, py = fy[i] * H;
                px += (wind * (0.5f + z) + (float)Math.Sin(clock * fw[i] + fp[i]) * (10f + 14f * z)) * dt * scale - dx * par;
                py += layerSpeed * fv[i] * dt * scale - dy * par;
                if (py > H + 12f) { py -= H + 24f; px = (px + fp[i] * 97f) % W; }
                if (py < -12f) py += H + 24f;
                px = ((px % W) + W) % W;
                fx[i] = px / W; fy[i] = py / H;

                var p = new Vector2(px, py);
                float r = fs[i] * size * (1.1f + z * 3.4f) * scale;
                if (z < 0.25f)
                {
                    float tw = 0.65f + 0.35f * (float)Math.Sin(clock * 3f + fp[i] * 7f);
                    Gfx.Disc(p, Math.Max(0.9f, r), Flake * (0.80f * tw));
                }
                else if (z < 0.75f)
                {
                    Gfx.Glow(p, r * 2.4f, Bokeh * 0.20f);
                    Gfx.Disc(p, r, Flake * 0.92f);
                }
                else
                {
                    // near flakes: soft out-of-focus bokeh
                    Gfx.Glow(p, r * 2.6f, Bokeh * 0.30f);
                    Gfx.Disc(p, r * 0.9f, Flake * 0.45f);
                }
            }
        }

        // ------------------------------------------------------------------ screen-edge frost + lights
        public static void DrawBelow()
        {
            if (!Config.WinterOn) return;
            float W = Main.screenWidth, H = Main.screenHeight;
            if (Config.Frost)
            {
                Color ice = new Color(150, 205, 255, 0);
                var sb = Gfx.SB;
                int bx = (int)(W * 0.16f), by = (int)(H * 0.20f);
                Color c = ice * 0.34f;
                sb.Draw(Gfx.GradH, new Rectangle(0, 0, bx, (int)H), null, Gfx.Col(c), 0f, Vector2.Zero, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
                sb.Draw(Gfx.GradH, new Rectangle((int)W - bx, 0, bx, (int)H), null, Gfx.Col(c), 0f, Vector2.Zero, Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally, 0f);
                sb.Draw(Gfx.GradV, new Rectangle(0, 0, (int)W, by), null, Gfx.Col(c), 0f, Vector2.Zero, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
                sb.Draw(Gfx.GradV, new Rectangle(0, (int)H - by, (int)W, by), null, Gfx.Col(c * 0.8f), 0f, Vector2.Zero, Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipVertically, 0f);
            }
            if (Config.Garland) DrawGarland(W);
        }

        static readonly Color[] BulbCols =
        {
            new Color(255, 70, 80), new Color(255, 200, 70), new Color(90, 230, 120), new Color(90, 170, 255), new Color(255, 120, 220)
        };

        static void DrawGarland(float W)
        {
            int segs = Math.Max(3, (int)(W / 260f));
            float segW = W / segs;
            int bulb = 0;
            for (int s = 0; s < segs; s++)
            {
                float x0 = s * segW, x1 = x0 + segW;
                float sag = 24f + 8f * (float)Math.Sin(s * 1.7f);
                Vector2 prev = new Vector2(x0, 0f);
                for (int i = 1; i <= 24; i++)
                {
                    float u = i / 24f;
                    var pt = new Vector2(x0 + segW * u, 4f * u * (1f - u) * sag + 2f);
                    Gfx.Line(prev, pt, new Color(18, 70, 40) * 0.9f, 2f);
                    prev = pt;
                }
                int nb = Math.Max(3, (int)(segW / 52f));
                for (int b = 1; b <= nb; b++, bulb++)
                {
                    float u = b / (nb + 1f);
                    var pt = new Vector2(x0 + segW * u, 4f * u * (1f - u) * sag + 2f);
                    Color col = BulbCols[bulb % BulbCols.Length];
                    float tw = 0.55f + 0.45f * (float)Math.Sin(clock * 2.4f + bulb * 1.3f);
                    var bp = pt + new Vector2(0f, 7f);
                    Gfx.Rect(new Rectangle((int)pt.X - 1, (int)pt.Y, 3, 4), new Color(20, 40, 30) * 0.9f);
                    Gfx.Glow(bp, 24f, new Color(col.R, col.G, col.B, 0) * (0.30f * tw));
                    Gfx.Disc(bp, 4.2f, Color.Lerp(col, Color.White, 0.25f * tw) * (0.55f + 0.45f * tw));
                    Gfx.Disc(bp + new Vector2(-1.2f, -1.4f), 1.4f, Color.White * (0.65f * tw));
                }
            }
        }

        // ------------------------------------------------------------------ hats
        // The hat is rasterised once, with supersampling, into three textures (192/96/48 px) and then drawn as a
        // single smooth sprite. Shape: straight-sided cone with a flat base hidden under the fur brim, a drooping tip
        // and a pom-pom - no seams, no holes and no red below the brim.
        static Texture2D[] hatTex;
        static GraphicsDevice hatGd;
        static readonly int[] HatSizes = { 192, 96, 48 };

        static void EnsureHats()
        {
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            if (hatTex != null && hatGd == gd && !hatTex[0].IsDisposed) return;
            hatGd = gd;
            const int N = 110;
            var cx = new float[N]; var cy = new float[N]; var cr = new float[N];
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), v = 1f - u;
                cx[i] = v * v * 96f + 2f * v * u * 92f + u * u * 24f;
                cy[i] = v * v * 150f + 2f * v * u * 38f + u * u * 84f;
                cr[i] = MathHelper.Lerp(52f, 8f, (float)Math.Pow(u, 0.85));
            }
            hatTex = new Texture2D[HatSizes.Length];
            for (int t = 0; t < HatSizes.Length; t++)
            {
                int S = HatSizes[t];
                int ss = S >= 192 ? 2 : 3;
                float k = S / 192f;
                var data = new Color[S * S];
                for (int py = 0; py < S; py++)
                    for (int px = 0; px < S; px++)
                    {
                        float r = 0, g = 0, b = 0, a = 0;
                        for (int sy = 0; sy < ss; sy++)
                            for (int sx = 0; sx < ss; sx++)
                            {
                                float x = (px + (sx + 0.5f) / ss) / k, y = (py + (sy + 0.5f) / ss) / k;
                                float cr_, cg_, cb_;
                                if (HatSample(x, y, cx, cy, cr, out cr_, out cg_, out cb_)) { r += cr_; g += cg_; b += cb_; a += 255f; }
                            }
                        float n = ss * ss;
                        // premultiplied colour = average of (colour * coverage)
                        data[py * S + px] = new Color((int)(r / n), (int)(g / n), (int)(b / n), (int)(a / n));
                    }
                var tex = new Texture2D(gd, S, S);
                tex.SetData(data);
                hatTex[t] = tex;
            }
        }

        static bool HatSample(float x, float y, float[] cx, float[] cy, float[] cr, out float R, out float G, out float B)
        {
            // pom-pom
            float dx = x - 24f, dy = y - 84f;
            float pd = (float)Math.Sqrt(dx * dx + dy * dy);
            if (pd <= 17f)
            {
                float sh = Math.Max(0f, Math.Min(1f, 0.5f + (dx * 0.5f + dy * 0.8f) / 34f));
                R = 255f - 38f * sh * sh; G = 255f - 22f * sh * sh; B = 255f - 6f * sh * sh;
                return true;
            }
            // fur brim (rounded rectangle)
            float qx = Math.Abs(x - 96f) - (66f - 17f), qy = Math.Abs(y - 148f) - 0f;
            float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            float sdf = (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - 17f;
            if (sdf <= 0f)
            {
                float t = Math.Max(0f, Math.Min(1f, (y - 131f) / 34f));
                t *= t;
                R = 255f - 40f * t; G = 255f - 26f * t; B = 255f - 8f * t;
                return true;
            }
            // cone: variable-radius tube around the axis, cut flat at the base line
            if (y <= 152f)
            {
                float best = float.MaxValue; int bi = 0;
                for (int i = 0; i < cx.Length; i++)
                {
                    float ex = x - cx[i], ey = y - cy[i];
                    float d = (float)Math.Sqrt(ex * ex + ey * ey) - cr[i];
                    if (d < best) { best = d; bi = i; }
                }
                if (best <= 0f)
                {
                    float nx = (x - cx[bi]) / cr[bi], ny = (y - cy[bi]) / cr[bi];
                    float k = 0.55f + 0.45f * Math.Max(-1f, Math.Min(1f, -(nx * 0.55f + ny * 0.85f)));
                    k = Math.Max(0f, Math.Min(1f, k));
                    float r = 146f + (214f - 146f) * k, g = 16f + (34f - 16f) * k, b = 30f + (48f - 30f) * k;
                    if (k > 0.82f) { float h = (k - 0.82f) / 0.18f * 0.42f; r += (248f - r) * h; g += (98f - g) * h; b += (104f - b) * h; }
                    if (y > 128f) { float d = Math.Min(1f, (y - 128f) / 24f) * 0.38f; r *= 1f - d; g *= 1f - d; b *= 1f - d; }
                    R = r; G = g; B = b;
                    return true;
                }
            }
            R = G = B = 0f;
            return false;
        }

        /// <summary>Santa hat. b = top of the head, s = head width in px, dir = facing (the tip trails behind), flip = ±1 for gravity.</summary>
        public static void Hat(Vector2 b, float s, int dir, float flip)
        {
            if (s < 9f) return;
            EnsureHats();
            float brimPx = 1.26f * s;
            int lvl = brimPx >= 90f ? 0 : (brimPx >= 46f ? 1 : 2);
            Texture2D t = hatTex[lvl];
            float q = t.Width / 192f;
            float k = brimPx / (132f * q);
            var origin = new Vector2(96f * q, 148f * q);
            SpriteEffects fx = SpriteEffects.None;
            if (dir < 0) fx |= SpriteEffects.FlipHorizontally;
            if (flip < 0f) { fx |= SpriteEffects.FlipVertically; origin.Y = t.Height - origin.Y; }
            float sway = (float)Math.Sin(clock * 1.6f + b.X * 0.013f) * 0.045f * (dir < 0 ? -1f : 1f);
            Gfx.SB.Draw(t, b + new Vector2(0f, 0.04f * s * flip), null, Gfx.Col(Color.White), sway, origin, k, fx, 0f);
        }

        public static void DrawHats()
        {
            if (!Config.WinterOn) return;
            float zoom = Esp.Zoom;
            if (Config.HatPlayers)
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active || p.dead || p.ghost) continue;
                    float flip = p.gravDir < 0f ? -1f : 1f;
                    float hy = flip > 0f ? p.position.Y + 4f : p.position.Y + p.height - 4f;
                    Vector2 b = Esp.W2S(new Vector2(p.position.X + p.width * 0.5f, hy));
                    if (OffScreen(b)) continue;
                    Hat(b, p.width * zoom * 1.12f, p.direction, flip);
                }
            if (Config.HatNpcs)
            {
                int max = Math.Min(Main.npc.Length, Main.maxNPCs);
                float flip = Main.LocalPlayer.gravDir < 0f ? -1f : 1f;
                for (int i = 0; i < max; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || n.type == 0 || n.width < 8) continue;
                    if (n.realLife >= 0 && n.realLife != i) continue;
                    float hy = flip > 0f ? n.position.Y + 3f : n.position.Y + n.height - 3f;
                    Vector2 b = Esp.W2S(new Vector2(n.position.X + n.width * 0.5f, hy));
                    if (OffScreen(b)) continue;
                    float s = Math.Min(Math.Max(n.width * zoom * (n.townNPC ? 1.08f : 0.8f), 12f), 78f);
                    Hat(b, s, n.direction, flip);
                }
            }
        }

        static bool OffScreen(Vector2 p)
        {
            return p.X < -90f || p.Y < -120f || p.X > Main.screenWidth + 90f || p.Y > Main.screenHeight + 120f;
        }

        // ------------------------------------------------------------------ snow on the GUI
        /// <summary>
        /// Snow drift lying on the top edge of a panel (glass renderer). Overlapping discs on a flat base line with a
        /// smooth envelope, so both ends slope down into the edge like a little hill.
        /// </summary>
        public static void Cap(float x0, float x1, float baseY, float thick, int seed, bool icicles = true)
        {
            if (!Config.WinterOn || !Config.GuiSnow || x1 - x0 < 30) return;
            float ramp = Math.Min((x1 - x0) * 0.5f, Math.Max(thick * 5f, 28f));
            float step = Math.Max(1.2f, thick * 0.22f);
            var white = new Rgb(Snow.R, Snow.G, Snow.B);
            var shade = new Rgb(SnowShade.R, SnowShade.G, SnowShade.B);
            for (int pass = 0; pass < 2; pass++)
            {
                for (float x = x0; x <= x1; x += step)
                {
                    float t = Math.Min((x - x0) / ramp, (x1 - x) / ramp);
                    float f = t >= 1f ? 1f : (t <= 0f ? 0f : t * t * (3f - 2f * t));
                    float n = 0.5f + 0.5f * (float)(Math.Sin(x * 0.09 + seed) * 0.6 + Math.Sin(x * 0.031 + seed * 2.3) * 0.4);
                    float h = thick * (0.62f + 0.38f * n) * f;
                    float r = h * 0.5f;
                    if (r < 0.25f) continue;
                    float a = Math.Min(1f, 0.25f + 0.75f * f);
                    Draw.Disc(x, baseY - r, r * (pass == 0 ? 1.10f : 1f) + (pass == 0 ? 0.5f * f : 0f), (pass == 0 ? shade : white).A(255 * a * (pass == 0 ? 0.85f : 1f)));
                }
            }
            if (!icicles) return;
            int k = 0;
            var ice = new Rgb(214, 234, 255);
            for (float x = x0 + ramp * 0.8f; x < x1 - ramp * 0.8f; x += 24 + (seed + k * 7) % 16, k++)
            {
                if (k % 3 == 1) continue;
                float len = (6f + ((seed * 13 + k * 29) % 17)) * Draw.S, top = baseY - 1f;
                Draw.Triangle(x - 3.5f, top, ice.A(245), x + 3.5f, top, ice.A(245), x, top + len, ice.A(170));
                Draw.Line(x - 1f, top + 1, x - 0.3f, top + len * 0.55f, white.A(190), 1f);
            }
        }
    }
}
