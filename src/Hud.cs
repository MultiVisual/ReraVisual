using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace FoxVisuals
{
    internal static class Hud
    {
        /// <summary>Drawn in world-aligned space (below screen HUD).</summary>
        public static void DrawWorld()
        {
            if (Config.EspOn && Config.Hitboxes)
            {
                Player p = Main.LocalPlayer;
                Rectangle r = Esp.ToScreen(p.position.X, p.position.Y, p.width, p.height);
                Gfx.Frame(r, Ui.Accent * 0.9f, 1);
            }
        }

        /// <summary>Glass panels: watermark, position, nearby ores. Called inside the glass renderer's frame.</summary>
        public static void Panels()
        {
            float k = Draw.S, x = 14 * k, y = 14 * k;
            if (Config.Watermark)
            {
                float w = 214 * k, h = 54 * k;
                Theme.Glass(x, y, w, h, h / 2);
                Draw.Logo(x + 32 * k, y + h / 2, 56 * k, 1);
                Draw.TextMid(Draw.Bold + 17, x + 63 * k, y + h / 2 - 6 * k, Theme.Text.Solid, "Rera Visual");
                Draw.RoundH(x + 63 * k, y + h / 2 + 8 * k, 60 * k, 3 * k, 1.5f * k, Theme.Accent(0).Solid, Theme.Accent(1).A(40));
                float cx = x + 184 * k;
                Draw.Rect(cx - 25 * k, y + 14 * k, 1, h - 28 * k, Theme.White.A(46));
                string fps = ((int)Overlay.Fps).ToString();
                Draw.TextCenter(Draw.Bold + 17, cx, y + h / 2 - 6 * k, Theme.Text.Solid, fps);
                Draw.TextCenter(14, cx, y + h / 2 + 10 * k, Theme.Muted.Solid, "FPS");
                Winter.Cap(x + 18 * k, x + w - 18 * k, y + 1, 7 * k, 2, false);
                y += h + 10 * k;
            }
            if (Config.Coords && !Main.gameMenu && Main.myPlayer >= 0 && Main.LocalPlayer != null)
            {
                Vector2 c = Main.LocalPlayer.Center / 16f;
                int d = (int)(c.Y - Main.worldSurface);
                string s = "X " + (int)c.X + "   Y " + (int)c.Y + "   " + (d >= 0 ? "глубина " + d : "высота " + (-d))
                    + (Config.Clock ? "   " + Fx.ClockText() : "");
                float w = Draw.TextWidth(15, s) + 32 * k, h = 34 * k;
                Theme.Glass(x, y, w, h, h / 2);
                Draw.TextMid(15, x + 16 * k, y + h / 2, Theme.Text.Solid, s);
                y += h + 10 * k;
            }
            if (!Main.gameMenu && (Config.OreEsp || Config.Treasure) && Config.OrePanel && Esp.Groups.Count > 0)
                OrePanel(x, y);
        }

        static void OrePanel(float x, float y)
        {
            float k = Draw.S;
            int rows = Math.Min(8, Esp.Groups.Count);
            float w = 232 * k, h = (42 + rows * 23) * k;
            Theme.Glass(x, y, w, h, 22 * k);
            Draw.TextMid(Draw.Bold + 15, x + 16 * k, y + 20 * k, Theme.Accent(0.2f).Solid, "Рядом");
            for (int i = 0; i < rows; i++)
            {
                Esp.Group g = Esp.Groups[i];
                float ry = y + (34 + i * 23) * k;
                Draw.Disc(x + 21 * k, ry + 10 * k, 4.5f * k, new Rgb(g.Col.R, g.Col.G, g.Col.B).Solid);
                Draw.TextMid(14, x + 34 * k, ry + 10 * k, Theme.Text.Solid, Menu.Fit(14, g.Name, 110 * k));
                string info = g.Count + "  |  " + (int)g.Nearest + " бл";
                Draw.TextMid(14, x + w - 16 * k - Draw.TextWidth(14, info), ry + 10 * k, Theme.Muted.Solid, info);
            }
        }

        /// <summary>Cursor and crosshair, the topmost glass layer.</summary>
        public static void Cursor()
        {
            float k = Draw.S, mx = Ui.Mouse.X, my = Ui.Mouse.Y;
            bool overMenu = Menu.Visible && Menu.Win.Contains(Ui.Mouse);
            if (Config.SmoothCursor || overMenu)
            {
                if (Config.CursorGlow) Draw.Glow(mx, my, 20 * k, Theme.Accent(0.5f).A(110));
                if (Config.CursorKind == 1)
                {
                    Draw.Disc(mx, my, 6.5f * k, Theme.Night.A(200));
                    Draw.Disc(mx, my, 5 * k, Theme.White.Solid);
                }
                else if (Config.CursorKind == 2)
                {
                    float r = (Ui.Down ? 8 : 11) * k;
                    Draw.Circle(mx, my, r, Theme.Night.A(200), 5 * k);
                    Draw.Circle(mx, my, r, Theme.Accent(0.3f).Solid, 2.6f * k);
                    Draw.Disc(mx, my, 2.4f * k, Theme.White.Solid);
                }
                else
                {
                    float[] p = { 0, 0, 0, 20, 5.2f, 15.4f, 14.6f, 14.6f };
                    uint light = Theme.White.Solid;
                    Draw.Quad(mx, my, light, mx + p[2] * k, my + p[3] * k, light, mx + p[4] * k, my + p[5] * k, light, mx + p[6] * k, my + p[7] * k, light);
                    for (int i = 0; i < 4; i++)
                    {
                        int j = (i + 1) % 4;
                        Draw.Line(mx + p[i * 2] * k, my + p[i * 2 + 1] * k, mx + p[j * 2] * k, my + p[j * 2 + 1] * k, Theme.Night.Solid, 1.6f * k);
                    }
                }
            }
            if (overMenu || Main.gameMenu || !Config.Crosshair) return;
            float s = Config.CrosshairSize, gap = 4f;
            uint col = Theme.Accent(0.3f).Solid;
            Draw.Line(mx - s, my, mx - gap, my, col, 2f);
            Draw.Line(mx + gap, my, mx + s, my, col, 2f);
            Draw.Line(mx, my - s, mx, my - gap, col, 2f);
            Draw.Line(mx, my + gap, mx, my + s, col, 2f);
        }
    }
}
