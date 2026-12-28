using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics.Effects;

namespace FoxVisuals
{
    /// <summary>Registers / re-activates the sky in Terraria's own SkyManager (the same mechanism boss and event skies use).</summary>
    internal static class SkyHost
    {
        static FoxSky sky;

        public static void Stop()
        {
            if (sky == null) return;
            SkyManager.Instance.Deactivate(FoxSky.Id);
            sky.Registered = false;
        }

        public static void Tick()
        {
            if (!Config.SkyOn) return;
            if (sky == null)
            {
                sky = new FoxSky();
                SkyManager.Instance.Bind(FoxSky.Id, sky);
            }
            if (!sky.Registered) SkyManager.Instance.Activate(FoxSky.Id);
        }
    }

    /// <summary>
    /// Shader-pack style procedural sky: time-of-day gradient, sun/moon with halo and god rays, twinkling stars,
    /// Milky Way, nebulae, aurora curtains, soft or blocky clouds, shooting stars and horizon haze.
    /// Drawn through Terraria's CustomSky layer, i.e. behind mountains, trees and tiles.
    /// </summary>
    internal sealed class FoxSky : CustomSky
    {
        public const string Id = "FoxVisuals:Sky";
        public bool Registered;

        // ------------------------------------------------------------------ palettes
        struct Palette
        {
            public string Name;
            public Color DayTop, DayHor, NightTop, NightHor, DuskTop, DuskHor, AurA, AurB, NebA, NebB, NebC;
        }

        static Color C(int r, int g, int b) { return new Color(r, g, b); }

        static readonly Palette[] Presets =
        {
            new Palette { Name = "Soft Day",
                DayTop = C(54, 124, 232), DayHor = C(168, 218, 255), NightTop = C(3, 6, 22), NightHor = C(20, 32, 70),
                DuskTop = C(66, 62, 150), DuskHor = C(255, 152, 92), AurA = C(60, 255, 160), AurB = C(120, 90, 255),
                NebA = C(90, 60, 200), NebB = C(40, 140, 220), NebC = C(200, 70, 160) },
            new Palette { Name = "Golden Hour",
                DayTop = C(86, 126, 205), DayHor = C(255, 214, 150), NightTop = C(8, 6, 30), NightHor = C(66, 36, 76),
                DuskTop = C(112, 56, 124), DuskHor = C(255, 104, 58), AurA = C(255, 120, 200), AurB = C(120, 255, 200),
                NebA = C(190, 80, 140), NebB = C(255, 150, 90), NebC = C(110, 70, 200) },
            new Palette { Name = "Aurora Night",
                DayTop = C(40, 100, 190), DayHor = C(140, 190, 235), NightTop = C(2, 8, 26), NightHor = C(8, 44, 64),
                DuskTop = C(28, 50, 112), DuskHor = C(92, 172, 204), AurA = C(70, 255, 170), AurB = C(70, 160, 255),
                NebA = C(30, 120, 180), NebB = C(60, 200, 160), NebC = C(120, 90, 230) },
            new Palette { Name = "Nebula",
                DayTop = C(70, 62, 172), DayHor = C(196, 156, 240), NightTop = C(10, 0, 32), NightHor = C(84, 22, 96),
                DuskTop = C(124, 42, 154), DuskHor = C(255, 92, 164), AurA = C(255, 90, 220), AurB = C(90, 200, 255),
                NebA = C(200, 40, 200), NebB = C(60, 120, 255), NebC = C(255, 120, 120) },
            new Palette { Name = "Candy",
                DayTop = C(122, 192, 255), DayHor = C(255, 204, 238), NightTop = C(30, 20, 72), NightHor = C(124, 62, 144),
                DuskTop = C(204, 114, 224), DuskHor = C(255, 164, 176), AurA = C(255, 150, 230), AurB = C(150, 240, 255),
                NebA = C(255, 120, 200), NebB = C(140, 160, 255), NebC = C(255, 210, 140) },
            new Palette { Name = "Deep Space",
                DayTop = C(22, 32, 74), DayHor = C(86, 112, 176), NightTop = C(0, 0, 6), NightHor = C(6, 10, 32),
                DuskTop = C(32, 22, 74), DuskHor = C(144, 84, 114), AurA = C(80, 220, 255), AurB = C(170, 110, 255),
                NebA = C(70, 70, 220), NebB = C(190, 60, 170), NebC = C(40, 170, 210) },
        };

        public static readonly string[] PresetNames = BuildNames();
        static string[] BuildNames() { var n = new string[Presets.Length]; for (int i = 0; i < n.Length; i++) n[i] = Presets[i].Name; return n; }

        // ------------------------------------------------------------------ random scenery (fixed seed => stable sky)
        const int NS = 1500, NM = 520, NC = 34, NBlk = 26;
        static readonly float[] sx = new float[NS], sy = new float[NS], ssz = new float[NS], sph = new float[NS], ssp = new float[NS];
        static readonly Color[] scol = new Color[NS];
        static readonly float[] mu = new float[NM], mv = new float[NM], mph = new float[NM];

        sealed class Cloud { public float X, Y, Scale, Speed, Layer; public float[] Puff; }
        static readonly Cloud[] Clouds = new Cloud[NC];

        sealed class Block { public float X, Y, Speed; public int[] Row = new int[6]; }
        static readonly Block[] Blocks = new Block[NBlk];

        sealed class Meteor { public Vector2 P, V; public float Life, Max; }
        readonly List<Meteor> meteors = new List<Meteor>();
        readonly Random rng = new Random();

        static FoxSky()
        {
            var r = new Random(20250);
            for (int i = 0; i < NS; i++)
            {
                sx[i] = (float)r.NextDouble(); sy[i] = (float)Math.Pow(r.NextDouble(), 0.85);
                ssz[i] = i % 14 == 0 ? 2.4f + (float)r.NextDouble() : 1f + (float)r.NextDouble() * 0.9f;
                sph[i] = (float)r.NextDouble() * 6.283f; ssp[i] = 0.8f + (float)r.NextDouble() * 2.6f;
                float k = (float)r.NextDouble();
                scol[i] = k < 0.55f ? C(235, 240, 255) : (k < 0.8f ? C(170, 200, 255) : (k < 0.93f ? C(255, 236, 190) : C(255, 180, 160)));
            }
            for (int i = 0; i < NM; i++)
            {
                mu[i] = (float)(r.NextDouble() * 2 - 1);
                double g = (r.NextDouble() + r.NextDouble() + r.NextDouble() - 1.5) / 1.5;
                mv[i] = (float)g; mph[i] = (float)r.NextDouble() * 6.283f;
            }
            for (int i = 0; i < NC; i++)
            {
                var c = new Cloud
                {
                    X = (float)r.NextDouble(), Y = (float)r.NextDouble(), Layer = (float)r.NextDouble(),
                };
                c.Scale = 0.7f + c.Layer * 0.9f;
                c.Speed = 0.006f + c.Layer * 0.010f + (float)r.NextDouble() * 0.004f;
                int puffs = 7 + r.Next(5);
                c.Puff = new float[puffs * 3];
                for (int j = 0; j < puffs; j++)
                {
                    float t = puffs <= 1 ? 0f : j / (float)(puffs - 1) * 2f - 1f;
                    c.Puff[j * 3] = t * 150f + (float)(r.NextDouble() - 0.5) * 40f;
                    c.Puff[j * 3 + 1] = -(1f - t * t) * 34f * (0.5f + (float)r.NextDouble()) + (float)(r.NextDouble() - 0.5) * 12f;
                    c.Puff[j * 3 + 2] = 46f + (1f - Math.Abs(t)) * 40f * (0.6f + (float)r.NextDouble() * 0.6f);
                }
                Clouds[i] = c;
            }
            for (int i = 0; i < NBlk; i++)
            {
                var b = new Block { X = (float)r.NextDouble(), Y = (float)r.NextDouble(), Speed = 14f + (float)r.NextDouble() * 12f };
                int w = 3 + r.Next(5);
                b.Row[0] = w; b.Row[1] = Math.Max(2, w - 1 - r.Next(2)); b.Row[2] = Math.Max(1, b.Row[1] - r.Next(2));
                b.Row[3] = r.Next(0, 2); b.Row[4] = r.Next(0, 2); b.Row[5] = 0;
                Blocks[i] = b;
            }
        }

        // ------------------------------------------------------------------ per-frame sky state
        float alt, dayf, nightf, tw, prog;
        bool isDay;
        Palette pal;
        float lastT;
        Texture2D curtain; GraphicsDevice curtainGd;
        static readonly Stopwatch Clock = Stopwatch.StartNew();

        static float Sat(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        static float Smooth(float a, float b, float x) { float t = Sat((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, Sat(t)); }
        /// <summary>Additive colour (alpha 0) with brightness k, for the premultiplied AlphaBlend batch.</summary>
        static Color Add(Color c, float k) { return new Color((int)Math.Min(255f, c.R * k), (int)Math.Min(255f, c.G * k), (int)Math.Min(255f, c.B * k), 0); }
        static Color Solid(Color c, float a) { return c * Sat(a); }

        void ComputeTime()
        {
            pal = Presets[Math.Max(0, Math.Min(Config.SkyPreset, Presets.Length - 1))];
            double time = Main.time; bool day = Main.dayTime;
            if (Config.SkyLockTime)
            {
                float h = Config.SkyHour % 24f;
                if (h >= 4.5f && h < 19.5f) { day = true; time = (h - 4.5f) / 15f * 54000.0; }
                else { day = false; float hh = h >= 19.5f ? h - 19.5f : h + 4.5f; time = hh / 9f * 32400.0; }
            }
            isDay = day;
            prog = (float)(day ? time / 54000.0 : time / 32400.0);
            prog = Sat(prog);
            alt = (float)(Math.Sin(Math.PI * prog) * (day ? 1.0 : -1.0));
            dayf = Smooth(-0.12f, 0.30f, alt);
            nightf = 1f - dayf;
            tw = (float)Math.Pow(Sat(1f - Math.Abs(alt - 0.03f) / 0.32f), 1.3);
        }

        float SkyAlpha()
        {
            if (Main.gameMenu) return 1f;
            float cy = (Main.screenPosition.Y + Main.screenHeight * 0.5f) / 16f;
            return Sat(((float)Main.worldSurface + 30f - cy) / 45f);
        }

        // ------------------------------------------------------------------ CustomSky API
        public override void Update(GameTime gameTime) { }
        public override bool IsActive() { bool a = Config.SkyOn && Payload.Active; if (!a) Registered = false; return a; }
        public override void Reset() { Registered = false; }
        public override void Activate(Vector2 position, params object[] args) { Registered = true; }
        public override void Deactivate(params object[] args) { Registered = false; }
        public override float GetCloudAlpha() { return Payload.Active && Config.SkyOn && Config.SkyClouds ? 0.15f : 1f; }

        public override Color OnTileColor(Color inColor)
        {
            if (!Payload.Active || !Config.SkyOn || !Config.SkyTintTiles) return inColor;
            try
            {
                ComputeTime();
                float a = SkyAlpha();
                if (a < 0.01f) return inColor;
                Color warm = Mix(Color.White, pal.DuskHor, 0.78f);
                Color cool = C(176, 196, 255);
                Color tint = Mix(Color.White, warm, tw * 0.7f * a);
                tint = Mix(tint, cool, nightf * 0.35f * a);
                return new Color(inColor.R * tint.R / 255, inColor.G * tint.G / 255, inColor.B * tint.B / 255, inColor.A);
            }
            catch { return inColor; }
        }

        // ------------------------------------------------------------------ drawing
        public override void Draw(SpriteBatch sb, float minDepth, float maxDepth)
        {
            if (!Payload.Active) return;
            if (!Config.SkyOn) return;
            if (!(maxDepth >= 1E+30f && minDepth < 1E+30f)) return;     // backdrop: only at the farthest layer
            float alpha = 0f;
            bool swapped = false;
            try
            {
                ComputeTime();
                alpha = SkyAlpha();
                if (alpha < 0.01f) return;

                GraphicsDevice gd = Main.instance.GraphicsDevice;
                Gfx.Ensure(gd);
                EnsureCurtain(gd);

                float t = (float)Clock.Elapsed.TotalSeconds;
                float dt = Math.Min(0.1f, Math.Max(0f, t - lastT)); lastT = t;

                // our own batch: linear filtering (the game uses point sampling here) on the same transform
                var beginner = new SpriteBatchBeginner(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Main.LatestSurfaceBackgroundBeginner.transformMatrix);
                sb.End();
                beginner.Begin(sb);
                swapped = true;

                Gfx.SB = sb; Gfx.A = alpha;
                float W = Main.screenWidth, H = Main.screenHeight;
                float horizon = HorizonY(W, H);

                DrawBase(W, H, horizon);
                if (Config.SkyNebula) DrawNebula(W, H, horizon, t);
                if (Config.SkyMilky) DrawMilky(W, H, horizon, t);
                if (Config.SkyStars) DrawStars(W, H, horizon, t);
                if (Config.SkyAurora) DrawAurora(W, H, horizon, t);
                if (Config.SkyShooting) DrawMeteors(W, H, horizon, dt);
                if (Config.SkyHaze) DrawHaze(W, H, horizon);
                DrawSunMoon(W, H, horizon, t);
                if (Config.SkyClouds) { if (Config.SkyBlocky) DrawBlockClouds(W, H, horizon, t); else DrawSoftClouds(W, H, horizon, t); }
            }
            catch (Exception e)
            {
                Log.Write("Sky error: " + e);
                Config.SkyOn = false;           // never take the game down because of a visual
            }
            finally
            {
                Gfx.A = 1f;
                if (swapped)
                {
                    try { sb.End(); } catch { }
                    Main.LatestSurfaceBackgroundBeginner.Begin(sb);
                }
            }
        }

        float HorizonY(float W, float H)
        {
            float centre = Main.screenPosition.Y + H * 0.5f;
            float y = H * 0.64f + ((float)Main.worldSurface * 16f - centre) * 0.075f;
            return MathHelper.Clamp(y, H * 0.30f, H * 1.6f);
        }

        void EnsureCurtain(GraphicsDevice gd)
        {
            if (curtain != null && !curtain.IsDisposed && curtainGd == gd) return;
            curtainGd = gd;
            // 2D texture: bright lower edge fading upward, and a soft gaussian falloff sideways so that
            // overlapping columns blend into one smooth veil (no stripes)
            const int w = 32, h = 128;
            curtain = new Texture2D(gd, w, h);
            var d = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (h - 1f);                                  // 0 top .. 1 bottom
                float prof = (float)(Math.Pow(v, 2.2) * Math.Pow(1f - v, 0.6) * 3.0);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2f - 1f;                  // -1 .. 1
                    float g = (float)Math.Exp(-u * u * 3.6);
                    if (x == 0 || x == w - 1) g = 0f;
                    byte b = (byte)(Sat(prof * g) * 255f);
                    d[y * w + x] = new Color(b, b, b, b);
                }
            }
            curtain.SetData(d);
        }

        // ---- base gradient
        void DrawBase(float W, float H, float horizon)
        {
            Color top = Mix(pal.NightTop, pal.DayTop, dayf);
            top = Mix(top, pal.DuskTop, tw * 0.75f);
            Color hor = Mix(pal.NightHor, pal.DayHor, dayf);
            hor = Mix(hor, pal.DuskHor, tw * 0.9f);
            const int bands = 72;
            float y0 = -160f, y1 = H + 160f, step = (y1 - y0) / bands;
            for (int i = 0; i < bands; i++)
            {
                float y = y0 + i * step, yc = y + step * 0.5f;
                float k = Sat(yc / Math.Max(1f, horizon));
                k = (float)Math.Pow(k, 1.55);
                Color c = Mix(top, hor, k);
                if (yc > horizon) c = Mix(hor, hor * 0.62f, Sat((yc - horizon) / (H * 0.8f)));
                Gfx.Rect(new Rectangle(-160, (int)y, (int)W + 320, (int)Math.Ceiling(step) + 1), Solid(c, 1f));
            }
        }

        // ---- nebula clouds (night)
        void DrawNebula(float W, float H, float horizon, float t)
        {
            float vis = (float)Math.Pow(nightf, 1.4) * 0.8f + tw * 0.06f;
            if (vis < 0.02f) return;
            float par = -Main.screenPosition.X * 0.012f;
            for (int i = 0; i < 6; i++)
            {
                float bx = (float)(0.1 + 0.85 * Frac(i * 0.37 + 0.11)) * W + par * (1 + i * 0.2f) + (float)Math.Sin(t * 0.03f + i * 1.7f) * 40f;
                float by = (float)(0.08 + 0.7 * Frac(i * 0.61 + 0.27)) * horizon;
                float r = H * (0.30f + 0.22f * (float)Frac(i * 0.43 + 0.5));
                Color col = i % 3 == 0 ? pal.NebA : (i % 3 == 1 ? pal.NebB : pal.NebC);
                Gfx.Glow(new Vector2(bx, by), r * 1.25f, Add(col, 0.10f * vis * 255f / 255f * 1.0f));
                Gfx.Glow(new Vector2(bx + r * 0.12f, by - r * 0.06f), r * 0.65f, Add(Mix(col, Color.White, 0.25f), 0.12f * vis));
            }
        }

        static double Frac(double v) { return v - Math.Floor(v); }

        // ---- Milky Way band
        void DrawMilky(float W, float H, float horizon, float t)
        {
            float vis = (float)Math.Pow(nightf, 1.6);
            if (vis < 0.03f) return;
            float par = -Main.screenPosition.X * 0.015f;
            var ctr = new Vector2(W * 0.5f + par, horizon * 0.42f);
            float ang = -0.38f, ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
            float len = W * 0.78f, wid = H * 0.17f;
            for (int g = 0; g < 7; g++)
            {
                float u = g / 6f * 2f - 1f;
                var p = ctr + new Vector2(u * len * ca, u * len * sa);
                Color col = g % 2 == 0 ? pal.NebA : pal.NebB;
                Gfx.Glow(p, wid * 1.5f, Add(col, 0.10f * vis));
                Gfx.Glow(p, wid * 0.7f, Add(Mix(col, Color.White, 0.5f), 0.07f * vis));
            }
            for (int i = 0; i < NM; i++)
            {
                float u = mu[i], v = mv[i];
                var p = ctr + new Vector2(u * len * ca - v * wid * sa, u * len * sa + v * wid * ca);
                float tw2 = 0.5f + 0.5f * (float)Math.Sin(t * 1.3f + mph[i]);
                float a = (0.18f + 0.22f * tw2) * vis * (1f - Math.Abs(v) * 0.6f);
                Gfx.Rect(new Rectangle((int)p.X, (int)p.Y, i % 5 == 0 ? 2 : 1, i % 5 == 0 ? 2 : 1), Add(C(220, 215, 255), a));
            }
        }

        // ---- stars
        void DrawStars(float W, float H, float horizon, float t)
        {
            float vis = (float)Math.Pow(nightf, 1.2) + tw * 0.04f;
            if (vis < 0.02f) return;
            int n = (int)(NS * Config.StarAmount);
            float offX = Main.screenPosition.X * 0.02f, offY = Main.screenPosition.Y * 0.01f;
            for (int i = 0; i < n; i++)
            {
                float x = (sx[i] * W - offX) % W; if (x < 0) x += W;
                float y = sy[i] * horizon * 0.98f - offY;
                if (y < -4 || y > H + 4) continue;
                float tl = 0.6f + 0.4f * (float)Math.Sin(t * ssp[i] + sph[i]);
                float a = vis * tl;
                Color c = Add(scol[i], a);
                float sz = ssz[i];
                if (sz > 2.2f)
                {
                    Gfx.Glow(new Vector2(x, y), 9f + sz * 2.5f, Add(scol[i], 0.35f * a));
                    Gfx.Rect(new Rectangle((int)x - 4, (int)y, 9, 1), Add(scol[i], 0.5f * a));
                    Gfx.Rect(new Rectangle((int)x, (int)y - 4, 1, 9), Add(scol[i], 0.5f * a));
                    Gfx.Rect(new Rectangle((int)x - 1, (int)y - 1, 3, 3), Add(Color.White, a));
                }
                else
                {
                    int s = sz > 1.5f ? 2 : 1;
                    Gfx.Rect(new Rectangle((int)x, (int)y, s, s), c);
                }
            }
        }

        // ---- aurora curtains
        void DrawAurora(float W, float H, float horizon, float t)
        {
            float vis = (float)Math.Pow(nightf, 1.7) * Config.AuroraAmount;
            if (vis < 0.03f) return;
            float par = -Main.screenPosition.X * 0.01f;
            for (int k = 0; k < 3; k++)
            {
                float baseY = horizon * (0.34f + 0.10f * k);
                for (float x = -24f; x < W + 24f; x += 4f)
                {
                    float xx = x - par * (1f + k * 0.3f);
                    float wave = (float)(Math.Sin(xx * 0.0042 + t * 0.21 * (k + 1) + k * 2.0) * 0.6 + Math.Sin(xx * 0.0113 - t * 0.34 + k) * 0.4);
                    float y = baseY + wave * H * 0.07f;
                    float hgt = H * (0.30f + 0.16f * (float)Math.Sin(xx * 0.006 + t * 0.4 + k * 1.3));
                    float pulse = 0.65f + 0.35f * (float)Math.Sin(xx * 0.0065 + t * 0.7 + k * 3.1);   // slow swell, no fine detail
                    float mixk = 0.5f + 0.5f * (float)Math.Sin(xx * 0.0031 + k + t * 0.07);
                    Color col = Mix(pal.AurA, pal.AurB, mixk);
                    float a = 0.19f * vis * pulse * (k == 1 ? 1f : 0.7f);
                    SpriteBatchDraw(curtain, new Rectangle((int)x - 10, (int)(y - hgt), 20, (int)hgt), Add(col, a));
                }
            }
        }

        static void SpriteBatchDraw(Texture2D tex, Rectangle r, Color c)
        {
            Gfx.SB.Draw(tex, r, Gfx.Col(c));
        }

        // ---- shooting stars
        void DrawMeteors(float W, float H, float horizon, float dt)
        {
            float vis = (float)Math.Pow(nightf, 1.5);
            if (vis > 0.5f && meteors.Count < 3 && rng.NextDouble() < dt * 0.22)
            {
                float sp = 900f + (float)rng.NextDouble() * 500f;
                float ang = 0.35f + (float)rng.NextDouble() * 0.35f;
                meteors.Add(new Meteor
                {
                    P = new Vector2((float)rng.NextDouble() * W * 0.9f, (float)rng.NextDouble() * horizon * 0.35f),
                    V = new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) * sp,
                    Life = 0f, Max = 0.8f + (float)rng.NextDouble() * 0.5f
                });
            }
            for (int i = meteors.Count - 1; i >= 0; i--)
            {
                Meteor m = meteors[i];
                m.Life += dt; m.P += m.V * dt;
                if (m.Life > m.Max) { meteors.RemoveAt(i); continue; }
                float f = (float)Math.Sin(Math.PI * m.Life / m.Max);
                Vector2 tail = m.P - m.V * 0.16f;
                Gfx.Line(tail, m.P, Add(C(180, 210, 255), 0.35f * f), 5f);
                Gfx.Line(tail + (m.P - tail) * 0.3f, m.P, Add(Color.White, 0.9f * f), 2f);
                Gfx.Glow(m.P, 16f, Add(C(220, 235, 255), 0.7f * f));
            }
        }

        // ---- horizon haze
        void DrawHaze(float W, float H, float horizon)
        {
            Color hor = Mix(Mix(pal.NightHor, pal.DayHor, dayf), pal.DuskHor, tw);
            float k = 0.20f + 0.40f * dayf + 0.25f * tw;
            int up = (int)(H * 0.34f), dn = (int)(H * 0.22f);
            Gfx.SB.Draw(Gfx.GradV, new Rectangle(-160, (int)horizon - up, (int)W + 320, up), null, Gfx.Col(Add(hor, k)), 0f, Vector2.Zero, SpriteEffects.FlipVertically, 0f);
            Gfx.SB.Draw(Gfx.GradV, new Rectangle(-160, (int)horizon, (int)W + 320, dn), Gfx.Col(Add(hor, k * 0.7f)));
        }

        // ---- sun & moon
        Vector2 Arc(float p, float W, float H, float horizon)
        {
            float peak = Math.Min(horizon - 30f, H * 0.78f);
            return new Vector2(-W * 0.06f + p * W * 1.12f, horizon + 24f - (float)Math.Sin(Math.PI * p) * peak);
        }

        void DrawSunMoon(float W, float H, float horizon, float t)
        {
            bool blocky = Config.SkyBlocky;
            Vector2 pos = Arc(prog, W, H, horizon);
            if (isDay)
            {
                Color sunCol = Mix(C(255, 246, 208), C(255, 140, 64), tw);
                float vis = 0.5f + 0.5f * Sat(alt * 3f);
                Gfx.Glow(pos, 720f, Add(Mix(sunCol, pal.DuskHor, 0.5f), 0.20f * (0.45f + tw)));
                Gfx.Glow(pos, 320f, Add(sunCol, 0.30f * vis));
                Gfx.Glow(pos, 130f, Add(Color.White, 0.55f * vis));
                if (Config.SkyRays)
                {
                    for (int i = 0; i < 18; i++)
                    {
                        float a = i * 6.2832f / 18f + t * 0.025f;
                        float len = 760f + 220f * (float)Math.Sin(t * 0.6f + i * 1.9f);
                        var d = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                        Color rc = Add(sunCol, 0.020f + 0.040f * tw);
                        Gfx.Line(pos + d * 70f, pos + d * len, rc, 44f);
                        Gfx.Line(pos + d * 70f, pos + d * len * 0.8f, Add(sunCol, 0.030f + 0.04f * tw), 14f);
                        Gfx.Line(pos + d * 70f, pos + d * len * 0.6f, Add(Color.White, 0.025f), 4f);
                    }
                }
                if (blocky)
                {
                    Gfx.Rect(new Rectangle((int)pos.X - 40, (int)pos.Y - 40, 80, 80), Solid(C(255, 238, 150), 1f));
                    Gfx.Rect(new Rectangle((int)pos.X - 30, (int)pos.Y - 30, 60, 60), Solid(C(255, 252, 214), 1f));
                }
                else
                {
                    Gfx.Disc(pos, 46f, Add(sunCol, 0.35f));
                    Gfx.Disc(pos, 36f, Solid(Mix(C(255, 252, 226), sunCol, tw * 0.6f), 1f));
                }
            }
            else
            {
                Color moon = C(226, 234, 255);
                float vis = 0.45f + 0.55f * Sat(-alt * 3f);
                Gfx.Glow(pos, 520f, Add(C(70, 100, 190), 0.16f * vis));
                Gfx.Glow(pos, 200f, Add(C(150, 180, 255), 0.30f * vis));
                if (blocky)
                {
                    Gfx.Rect(new Rectangle((int)pos.X - 34, (int)pos.Y - 34, 68, 68), Solid(C(214, 222, 240), 1f));
                    Gfx.Rect(new Rectangle((int)pos.X - 12, (int)pos.Y - 20, 20, 20), Solid(C(188, 198, 224), 1f));
                    Gfx.Rect(new Rectangle((int)pos.X + 8, (int)pos.Y + 6, 16, 16), Solid(C(196, 205, 230), 1f));
                }
                else
                {
                    Gfx.Disc(pos, 33f, Add(C(170, 190, 255), 0.45f));
                    Gfx.Disc(pos, 28f, Solid(moon, 1f));
                    Gfx.Disc(pos + new Vector2(-8, -6), 7f, Solid(C(196, 206, 232), 0.9f));
                    Gfx.Disc(pos + new Vector2(9, 8), 5f, Solid(C(200, 210, 236), 0.9f));
                    Gfx.Disc(pos + new Vector2(7, -12), 3.5f, Solid(C(204, 214, 238), 0.9f));
                }
                if (Config.SkyRays && vis > 0.4f)
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 6.2832f / 10f - t * 0.015f;
                        var d = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                        Gfx.Line(pos + d * 50f, pos + d * (360f + 80f * (float)Math.Sin(t * 0.5f + i)), Add(C(150, 180, 255), 0.022f * vis), 26f);
                    }
            }
        }

        // ---- clouds
        void CloudColors(out Color lit, out Color shade)
        {
            lit = Mix(C(66, 78, 124), C(255, 255, 255), dayf);
            lit = Mix(lit, Mix(C(255, 190, 140), pal.DuskHor, 0.4f), tw * 0.75f);
            shade = Mix(lit, Mix(C(70, 80, 130), pal.DuskTop, tw * 0.6f), 0.52f);
        }

        void DrawSoftClouds(float W, float H, float horizon, float t)
        {
            Color lit, shade; CloudColors(out lit, out shade);
            int count = (int)(8 + Config.CloudAmount * (NC - 8));
            float wind = 1f + Math.Abs(Main.windSpeedCurrent) * 2f;
            float par = Main.screenPosition.X;
            for (int i = 0; i < count; i++)
            {
                Cloud c = Clouds[i];
                float span = W + 700f;
                float x = (float)Frac(c.X + t * c.Speed * wind * 0.05) * span - 350f - par * (0.04f + c.Layer * 0.05f);
                x = ((x % span) + span) % span - 350f;
                float y = horizon * (0.10f + c.Y * 0.62f) + (1f - c.Layer) * 0f;
                float s = c.Scale;
                float a = 0.50f + 0.35f * c.Layer;
                for (int pass = 0; pass < 2; pass++)
                {
                    Color col = pass == 0 ? shade : lit;
                    float oy = pass == 0 ? 14f * s : 0f;
                    for (int j = 0; j < c.Puff.Length; j += 3)
                    {
                        var p = new Vector2(x + c.Puff[j] * s, y + c.Puff[j + 1] * s + oy);
                        float r = c.Puff[j + 2] * s * (pass == 0 ? 1.1f : 0.95f);
                        Gfx.Glow(p, r * 1.55f, Solid(col, a * (pass == 0 ? 0.9f : 0.8f)));
                    }
                }
                // warm rim light facing the sun at dusk
                if (tw > 0.1f)
                    for (int j = 0; j < c.Puff.Length; j += 6)
                        Gfx.Glow(new Vector2(x + c.Puff[j] * s, y + c.Puff[j + 1] * s - 6f * s), c.Puff[j + 2] * s * 0.9f, Add(pal.DuskHor, 0.16f * tw));
            }
        }

        void DrawBlockClouds(float W, float H, float horizon, float t)
        {
            Color lit, shade; CloudColors(out lit, out shade);
            int count = (int)(6 + Config.CloudAmount * (NBlk - 6));
            const int U = 56;
            float par = Main.screenPosition.X * 0.06f;
            for (int i = 0; i < count; i++)
            {
                Block b = Blocks[i];
                float span = W + 900f;
                float x = (float)Frac(b.X + t * b.Speed / span) * span - 450f - par;
                x = ((x % span) + span) % span - 450f;
                int gx = (int)Math.Round(x / U) * U;
                int gy = (int)Math.Round(horizon * (0.08f + b.Y * 0.5f) / U) * U;
                int off = 0;
                for (int r = 0; r < 3; r++)
                {
                    int w = b.Row[r] * U;
                    int ox = r == 0 ? 0 : (r == 1 ? U : U * 2);
                    var body = new Rectangle(gx + ox - off, gy + r * (U / 2), w, U / 2);
                    Gfx.Rect(body, Solid(lit, 0.92f));
                    Gfx.Rect(new Rectangle(body.X, body.Bottom - U / 8, body.Width, U / 8), Solid(shade, 0.92f));
                }
            }
        }
    }
}
