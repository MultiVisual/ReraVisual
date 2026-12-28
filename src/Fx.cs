using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace FoxVisuals
{
    /// <summary>Screen effects, trails, tile overlays and the radar.</summary>
    internal static class Fx
    {
        const int TrailLen = 42;
        static readonly Vector2[] playerTrail = new Vector2[TrailLen];
        static int playerCount;
        static Vector2 lastPlayer;
        static readonly Vector2[] cursorTrail = new Vector2[22];
        static int cursorHead;

        public static string ClockText()
        {
            double hour = Main.dayTime ? 4.5 + Main.time / 54000.0 * 15.0 : 19.5 + Main.time / 32400.0 * 9.0;
            hour %= 24.0;
            int hh = (int)hour, mm = (int)((hour - hh) * 60.0);
            return hh.ToString("00") + ":" + mm.ToString("00");
        }

        static Vector2 ScreenToWorld(Vector2 s)
        {
            if (Main.LocalPlayer.gravDir < 0f) s.Y = Main.screenHeight - s.Y;
            Vector2 w = Vector2.Transform(s, Matrix.Invert(Main.GameViewMatrix.ZoomMatrix));
            return w + Main.screenPosition;
        }

        // ------------------------------------------------------------------ below the HUD (affects the picture)
        public static void DrawScreenBelow()
        {
            float W = Main.screenWidth, H = Main.screenHeight;
            bool inWorld = !Main.gameMenu && Main.myPlayer >= 0 && Main.LocalPlayer != null;

            if (Config.Tint)
            {
                Color c = Gfx.Hsv(Config.TintHue, 0.65f, 1f);
                Gfx.Rect(new Rectangle(0, 0, (int)W, (int)H), c * Config.TintAmount);
            }
            if (Config.Vignette) DrawVignette(W, H);

            if (inWorld)
            {
                if (Config.TileGrid) DrawGrid(W, H);
                if (Config.TileSelector) DrawSelector();
                if (Config.PlayerTrail) DrawPlayerTrail();
                else playerCount = 0;
            }
            if (Config.CursorTrail) DrawCursorTrail();
        }

        static void DrawVignette(float W, float H)
        {
            float k = Config.VignetteAmount;
            int bx = (int)(W * 0.30f), by = (int)(H * 0.34f);
            Color c = Color.Black * (0.85f * k);
            SpriteBatch sb = Gfx.SB;
            sb.Draw(Gfx.GradH, new Rectangle(0, 0, bx, (int)H), null, Gfx.Col(c), 0f, Vector2.Zero, SpriteEffects.None, 0f);
            sb.Draw(Gfx.GradH, new Rectangle((int)W - bx, 0, bx, (int)H), null, Gfx.Col(c), 0f, Vector2.Zero, SpriteEffects.FlipHorizontally, 0f);
            sb.Draw(Gfx.GradV, new Rectangle(0, 0, (int)W, by), null, Gfx.Col(c), 0f, Vector2.Zero, SpriteEffects.None, 0f);
            sb.Draw(Gfx.GradV, new Rectangle(0, (int)H - by, (int)W, by), null, Gfx.Col(c), 0f, Vector2.Zero, SpriteEffects.FlipVertically, 0f);
        }

        static void DrawGrid(float W, float H)
        {
            Vector2 tl = ScreenToWorld(Vector2.Zero), br = ScreenToWorld(new Vector2(W, H));
            if (tl.Y > br.Y) { float t = tl.Y; tl.Y = br.Y; br.Y = t; }
            int x0 = (int)Math.Floor(tl.X / 16f), x1 = (int)Math.Ceiling(br.X / 16f);
            int y0 = (int)Math.Floor(tl.Y / 16f), y1 = (int)Math.Ceiling(br.Y / 16f);
            if ((x1 - x0) * (y1 - y0) > 40000) return;
            for (int x = x0; x <= x1; x++)
            {
                int sx = (int)Esp.W2S(new Vector2(x * 16f, 0f)).X;
                Gfx.Rect(new Rectangle(sx, 0, 1, (int)H), Color.White * (x % 8 == 0 ? 0.16f : 0.055f));
            }
            for (int y = y0; y <= y1; y++)
            {
                int sy = (int)Esp.W2S(new Vector2(0f, y * 16f)).Y;
                Gfx.Rect(new Rectangle(0, sy, (int)W, 1), Color.White * (y % 8 == 0 ? 0.16f : 0.055f));
            }
        }

        static void DrawSelector()
        {
            if (Menu.Visible && Menu.Win.Contains(Ui.Mouse)) return;
            Vector2 w = ScreenToWorld(new Vector2(Ui.Mouse.X, Ui.Mouse.Y));
            int tx = (int)Math.Floor(w.X / 16f), ty = (int)Math.Floor(w.Y / 16f);
            if (tx < 0 || ty < 0 || tx >= Main.maxTilesX || ty >= Main.maxTilesY) return;
            Rectangle r = Esp.ToScreen(tx * 16f, ty * 16f, 16f, 16f);
            float pulse = 0.5f + 0.5f * (float)Math.Sin(Ui.Anim("fx.sel", 1f) * 0f + Main.timeForVisualEffects * 0.12);
            Gfx.Round(r, 3, Ui.Accent * (0.10f + 0.10f * pulse));
            Gfx.Frame(r, Ui.Accent, 2);
            Tile t = Main.tile[tx, ty];
            string s = tx + ", " + ty + (t != null && t.active() ? "   tile " + t.type : "");
            Vector2 m = Gfx.Measure(s, 0.68f);
            var tag = new Rectangle(r.Center.X - (int)m.X / 2 - 8, r.Y - 28, (int)m.X + 16, 22);
            Gfx.Round(tag, 8, Color.Black * 0.62f);
            Gfx.TextAt(s, tag.Center.X, tag.Y + 3, Ui.Text, 0.68f, 0.5f);
        }

        static void DrawPlayerTrail()
        {
            Vector2 c = Main.LocalPlayer.Center;
            if (playerCount == 0 || Vector2.DistanceSquared(c, lastPlayer) > 4f)
            {
                for (int i = Math.Min(playerCount, TrailLen - 1); i > 0; i--) playerTrail[i] = playerTrail[i - 1];
                playerTrail[0] = c; lastPlayer = c;
                playerCount = Math.Min(playerCount + 1, TrailLen);
            }
            else if (playerCount > 1 && Main.GameUpdateCount % 3 == 0) playerCount--;   // fade out when standing still
            Vector2 prev = Esp.W2S(playerTrail[0]);
            for (int i = 1; i < playerCount; i++)
            {
                Vector2 cur = Esp.W2S(playerTrail[i]);
                float k = 1f - i / (float)playerCount;
                Color col = Gfx.Lerp(Ui.Accent, Theme.Accent(1f).Xna(), 1f - k);
                Gfx.Line(prev, cur, col * (0.6f * k), 2f + 8f * k);
                Gfx.Glow(cur, 8f + 12f * k, col * (0.35f * k));
                prev = cur;
            }
        }

        static void DrawCursorTrail()
        {
            cursorTrail[cursorHead] = new Vector2(Ui.Mouse.X, Ui.Mouse.Y);
            cursorHead = (cursorHead + 1) % cursorTrail.Length;
            for (int i = 0; i < cursorTrail.Length; i++)
            {
                int idx = (cursorHead + i) % cursorTrail.Length;
                float k = (i + 1f) / cursorTrail.Length;
                Color c = Gfx.Lerp(Theme.Accent(1f).Xna(), Ui.Accent, k);
                Gfx.Disc(cursorTrail[idx], 1.5f + 5f * k, c * (0.45f * k));
            }
        }

        // ------------------------------------------------------------------ above the HUD
        public static void DrawScreenAbove()
        {
            if (Config.Radar && !Main.gameMenu && Main.myPlayer >= 0 && Main.LocalPlayer != null) DrawRadar();
        }

        static void DrawRadar()
        {
            float R = Config.RadarSize * 0.5f;
            var c = new Vector2(24f + R, Main.screenHeight - 90f - R);
            float range = Config.RadarRange;
            float t = (float)Main.timeForVisualEffects;

            Gfx.Glow(c, R * 1.5f, Ui.Accent * 0.10f);
            Gfx.Disc(c, R, new Color(8, 10, 18) * 0.72f);
            Gfx.Ring(c, R, Ui.Accent * 0.9f);
            Gfx.Ring(c, R * 0.66f, Color.White * 0.10f);
            Gfx.Ring(c, R * 0.33f, Color.White * 0.10f);
            Gfx.Rect(new Rectangle((int)(c.X - R), (int)c.Y, (int)(R * 2), 1), Color.White * 0.07f);
            Gfx.Rect(new Rectangle((int)c.X, (int)(c.Y - R), 1, (int)(R * 2)), Color.White * 0.07f);

            float sweep = t * 0.035f;
            for (int i = 0; i < 12; i++)
            {
                float a = sweep - i * 0.045f;
                var d = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                Gfx.Line(c, c + d * (R - 2f), Ui.Accent * (0.20f * (1f - i / 12f)), 3f);
            }

            Vector2 pc = Main.LocalPlayer.Center;
            float rs = R / range;
            int max = Math.Min(Main.npc.Length, Main.maxNPCs);
            for (int i = 0; i < max; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.type == 0 || (n.realLife >= 0 && n.realLife != i)) continue;
                Color col; float size = 3f;
                if (n.townNPC) col = new Color(90, 235, 145);
                else if (n.boss) { col = new Color(190, 110, 255); size = 5f; }
                else if (n.catchItem > 0 || (n.friendly && n.damage == 0)) { if (!Config.Critters) continue; col = new Color(170, 175, 190); size = 2f; }
                else col = new Color(255, 85, 100);
                Blip(c, R, (n.Center - pc) / 16f * rs, col, size);
            }
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active || p.dead || i == Main.myPlayer) continue;
                Blip(c, R, (p.Center - pc) / 16f * rs, new Color(90, 200, 255), 3.5f);
            }
            if (Config.Items)
                for (int i = 0; i < Main.maxItems; i++)
                {
                    WorldItem it = Main.item[i];
                    if (it == null || !it.active) continue;
                    Blip(c, R, (it.Center - pc) / 16f * rs, new Color(255, 214, 90), 2f, false);
                }

            Gfx.Disc(c, 4f, Color.White);
            Gfx.Ring(c, 7f + 2f * (float)Math.Sin(t * 0.1f), Ui.Accent);
            Gfx.TextAt(((int)range) + " tiles", c.X, c.Y + R + 6f, Ui.Dim, 0.62f, 0.5f, true);
        }

        static void Blip(Vector2 c, float R, Vector2 d, Color col, float size, bool clampToEdge = true)
        {
            if (Main.LocalPlayer.gravDir < 0f) d.Y = -d.Y;
            float len = d.Length();
            float a = 1f;
            if (len > R - 4f)
            {
                if (!clampToEdge) return;
                d *= (R - 4f) / len; a = 0.45f;
            }
            Vector2 p = c + d;
            Gfx.Glow(p, size * 3.2f, col * (0.55f * a));
            Gfx.Disc(p, size, col * a);
        }
    }
}
