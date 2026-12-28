using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace FoxVisuals
{
    /// <summary>Entity ESP (NPCs, players, items, projectiles) and the ore / treasure finder.</summary>
    internal static class Esp
    {
        // ------------------------------------------------------------ world -> screen
        public static Vector2 W2S(Vector2 world)
        {
            Vector2 p = Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.ZoomMatrix);
            if (Main.LocalPlayer.gravDir < 0f) p.Y = Main.screenHeight - p.Y;
            return p;
        }

        public static float Zoom { get { return Main.GameViewMatrix.Zoom.X; } }

        public static Rectangle ToScreen(float wx, float wy, float ww, float wh)
        {
            Vector2 a = W2S(new Vector2(wx, wy));
            Vector2 b = W2S(new Vector2(wx + ww, wy + wh));
            float x0 = Math.Min(a.X, b.X), y0 = Math.Min(a.Y, b.Y);
            return new Rectangle((int)x0, (int)y0, Math.Max(1, (int)Math.Abs(b.X - a.X)), Math.Max(1, (int)Math.Abs(b.Y - a.Y)));
        }

        static bool OnScreen(Rectangle r)
        {
            return r.Right > -40 && r.Bottom > -40 && r.X < Main.screenWidth + 40 && r.Y < Main.screenHeight + 40;
        }

        static Vector2 playerScreen, playerWorld;

        // ------------------------------------------------------------ entry
        public static void Draw()
        {
            Player lp = Main.LocalPlayer;
            playerWorld = lp.Center;
            playerScreen = W2S(playerWorld);
            float t = (float)Main.timeForVisualEffects;

            if (Config.EspOn)
            {
                DrawNpcs();
                if (Config.Players) DrawPlayers();
                if (Config.Items) DrawItems();
                if (Config.Projectiles) DrawProjectiles();
            }
            if (Config.OreEsp || Config.Treasure) DrawOres();
            else { Groups.Clear(); }
        }

        // ------------------------------------------------------------ entities
        static void DrawNpcs()
        {
            int max = Math.Min(Main.npc.Length, Main.maxNPCs);
            for (int i = 0; i < max; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.type == 0) continue;
                if (n.realLife >= 0 && n.realLife != i) continue;      // only the head of worm-like bosses

                Color col; bool boss = n.boss;
                if (n.townNPC) { if (!Config.Town) continue; col = new Color(90, 235, 145); }
                else if (n.catchItem > 0 || (n.friendly && n.damage == 0 && !boss)) { if (!Config.Critters) continue; col = new Color(170, 175, 190); }
                else
                {
                    if (!Config.Hostile && !boss) continue;
                    col = boss ? new Color(190, 110, 255) : new Color(255, 85, 100);
                }

                Rectangle r = ToScreen(n.position.X, n.position.Y, n.width, n.height);
                if (!OnScreen(r)) continue;
                NPC src = n.realLife >= 0 ? Main.npc[n.realLife] : n;
                string name = Config.Names ? n.GivenOrTypeName : null;
                Entity(r, n.Center, col, name, src.life, src.lifeMax, boss);
            }
        }

        static void DrawPlayers()
        {
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active || p.dead || i == Main.myPlayer) continue;
                Rectangle r = ToScreen(p.position.X, p.position.Y, p.width, p.height);
                if (!OnScreen(r)) continue;
                Color col = p.hostile ? new Color(255, 120, 80) : new Color(90, 200, 255);
                Entity(r, p.Center, col, Config.Names ? p.name : null, p.statLife, p.statLifeMax2, false);
            }
        }

        static void DrawItems()
        {
            for (int i = 0; i < Main.maxItems; i++)
            {
                WorldItem it = Main.item[i];
                if (it == null || !it.active || it.stack <= 0) continue;
                Rectangle r = ToScreen(it.position.X, it.position.Y, it.width, it.height);
                if (!OnScreen(r)) continue;
                Color c = Rarity(it.inner.rare);
                var ctr = new Vector2(r.Center.X, r.Center.Y);
                float pulse = 0.6f + 0.4f * (float)Math.Sin(Main.timeForVisualEffects * 0.08 + i);
                Gfx.Glow(ctr, 16f * pulse + 8f, c * 0.45f);
                Gfx.Ring(ctr, 5f, c);
                if (Config.Names)
                {
                    string s = it.stack > 1 ? it.Name + " x" + it.stack : it.Name;
                    Gfx.TextAt(s, ctr.X, r.Y - 18, c, 0.66f, 0.5f, true);
                }
            }
        }

        static void DrawProjectiles()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || !p.hostile) continue;
                Rectangle r = ToScreen(p.position.X, p.position.Y, p.width, p.height);
                if (!OnScreen(r)) continue;
                float pulse = 0.5f + 0.5f * (float)Math.Sin(Main.timeForVisualEffects * 0.25 + i);
                var red = new Color(255, 70, 70);
                Gfx.Round(new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), 4, red * (0.10f + 0.12f * pulse));
                Gfx.Frame(r, red * 0.9f, 1);
            }
        }

        static void Entity(Rectangle r, Vector2 worldCenter, Color col, string name, int life, int lifeMax, bool boss)
        {
            var ctr = new Vector2(r.Center.X, r.Center.Y);
            if (Config.Tracers)
                Gfx.Line(playerScreen, ctr, col * 0.45f, boss ? 2f : 1.2f);
            if (Config.Hitboxes) Gfx.Frame(r, col * 0.85f, 1);
            if (Config.Boxes)
            {
                var b = new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6);
                Gfx.Round(b, 4, col * 0.07f);
                Gfx.Corners(b, col, Math.Max(6, Math.Min(b.Width, b.Height) / 3), 2);
            }
            float y = r.Y - 20;
            if (name != null)
            {
                Gfx.TextAt(name, ctr.X, y, col, boss ? 0.82f : 0.72f, 0.5f, true);
            }
            float by = r.Bottom + 6;
            if (Config.Health && lifeMax > 0)
            {
                float ratio = MathHelper.Clamp(life / (float)lifeMax, 0f, 1f);
                int bw = Math.Max(26, r.Width + 6);
                var bar = new Rectangle((int)ctr.X - bw / 2, (int)by, bw, 5);
                Gfx.Round(new Rectangle(bar.X - 1, bar.Y - 1, bar.Width + 2, bar.Height + 2), 3, Color.Black * 0.65f);
                Color hc = ratio > 0.5f ? Gfx.Lerp(new Color(255, 205, 70), new Color(90, 230, 120), (ratio - 0.5f) * 2f)
                                        : Gfx.Lerp(new Color(255, 70, 80), new Color(255, 205, 70), ratio * 2f);
                Gfx.Round(new Rectangle(bar.X, bar.Y, Math.Max(3, (int)(bar.Width * ratio)), bar.Height), 2, hc);
                by += 9;
            }
            if (Config.Distance)
            {
                float d = Vector2.Distance(worldCenter, playerWorld) / 16f;
                Gfx.TextAt(((int)d) + " tiles", ctr.X, by, Gfx.Rgb(255, 255, 255, 170), 0.6f, 0.5f, true);
            }
        }

        static Color Rarity(int rare)
        {
            switch (rare)
            {
                case -1: return new Color(150, 150, 150);
                case 0: return new Color(235, 235, 235);
                case 1: return new Color(150, 150, 255);
                case 2: return new Color(150, 255, 150);
                case 3: return new Color(255, 200, 150);
                case 4: return new Color(255, 150, 150);
                case 5: return new Color(255, 150, 255);
                case 6: return new Color(210, 160, 255);
                case 7: return new Color(150, 255, 10);
                case 8: return new Color(255, 255, 10);
                case 9: return new Color(5, 200, 255);
                case 10: return new Color(255, 40, 100);
                default: return new Color(180, 40, 255);
            }
        }

        // ------------------------------------------------------------ ore finder
        public sealed class Group
        {
            public string Name; public Color Col; public int Count;
            public float Nearest = float.MaxValue; public Vector2 NearestWorld;
        }

        struct Hit { public int X, Y, W, H; public ushort Type; }

        sealed class Info
        {
            public string Name; public Color Col; public int W = 1, H = 1, FrameW = 0, FrameH = 0; public bool Treasure;
        }

        static readonly Dictionary<int, Info> Known = BuildKnown();
        public static readonly List<Group> Groups = new List<Group>();
        static readonly List<Hit> hits = new List<Hit>();
        static readonly HashSet<long> hitSet = new HashSet<long>();
        static int scanTick;

        static Dictionary<int, Info> BuildKnown()
        {
            var d = new Dictionary<int, Info>();
            Action<int, string, int, int, int> ore = (id, n, r, g, b) => d[id] = new Info { Name = n, Col = new Color(r, g, b) };
            ore(7, "Copper", 214, 125, 75); ore(166, "Tin", 190, 190, 150);
            ore(6, "Iron", 190, 150, 130); ore(167, "Lead", 110, 140, 190);
            ore(9, "Gold", 255, 215, 70); ore(168, "Tungsten", 120, 205, 150);
            ore(8, "Silver", 205, 215, 235); ore(169, "Platinum", 170, 235, 245);
            ore(22, "Demonite", 170, 100, 235); ore(204, "Crimtane", 235, 75, 95);
            ore(37, "Meteorite", 255, 120, 55); ore(58, "Hellstone", 255, 90, 25);
            ore(107, "Cobalt", 60, 120, 255); ore(221, "Palladium", 255, 130, 90);
            ore(108, "Mythril", 110, 235, 170); ore(222, "Orichalcum", 240, 110, 200);
            ore(111, "Adamantite", 240, 60, 90); ore(223, "Titanium", 190, 205, 235);
            ore(211, "Chlorophyte", 120, 255, 70); ore(408, "Luminite", 85, 230, 255);
            ore(63, "Sapphire", 70, 110, 255); ore(64, "Ruby", 255, 60, 80);
            ore(65, "Emerald", 70, 235, 110); ore(66, "Topaz", 255, 205, 60);
            ore(67, "Amethyst", 200, 90, 255); ore(68, "Diamond", 175, 240, 255);
            ore(178, "Gem", 255, 160, 235); ore(404, "Desert fossil", 235, 210, 130);
            ore(471, "Hive?", 255, 200, 60); d.Remove(471);

            Action<int, string, int, int, int, int, int, int, int> tre = (id, n, r, g, b, w, h, fw, fh) =>
                d[id] = new Info { Name = n, Col = new Color(r, g, b), W = w, H = h, FrameW = fw, FrameH = fh, Treasure = true };
            tre(21, "Chest", 255, 190, 70, 2, 2, 36, 36);
            tre(467, "Chest", 255, 190, 70, 2, 2, 36, 36);
            tre(12, "Life crystal", 255, 85, 130, 2, 2, 36, 36);
            tre(26, "Altar", 200, 90, 255, 3, 2, 54, 36);
            tre(236, "Life fruit", 120, 255, 100, 2, 2, 36, 36);
            tre(238, "Plantera bulb", 255, 120, 220, 3, 3, 54, 54);
            tre(441, "Chest", 255, 190, 70, 2, 2, 36, 36);
            return d;
        }

        static bool Classify(Tile t, out Info info, out int w, out int h)
        {
            w = h = 1; info = null;
            int type = t.type;
            if (Known.TryGetValue(type, out info))
            {
                if (info.Treasure)
                {
                    if (!Config.Treasure) return false;
                    if (t.frameX % info.FrameW != 0 || t.frameY % info.FrameH != 0) return false;   // origin tile only
                    w = info.W; h = info.H;
                    return true;
                }
                return Config.OreEsp;
            }
            if (Config.OreEsp && type < Main.tileSpelunker.Length && Main.tileSpelunker[type] && !Main.tileContainer[type])
            {
                info = Unknown;
                return true;
            }
            return false;
        }

        static readonly Info Unknown = new Info { Name = "Ore", Col = new Color(255, 225, 90) };

        static void Scan()
        {
            hits.Clear(); hitSet.Clear();
            var map = new Dictionary<string, Group>();
            Groups.Clear();

            Vector2 pc = playerWorld / 16f;
            int R = (int)Config.OreRadius;
            int x0 = Math.Max(1, (int)pc.X - R), x1 = Math.Min(Main.maxTilesX - 2, (int)pc.X + R);
            int y0 = Math.Max(1, (int)pc.Y - R), y1 = Math.Min(Main.maxTilesY - 2, (int)pc.Y + R);
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t == null || !t.active()) continue;
                    Info info; int w, h;
                    if (!Classify(t, out info, out w, out h)) continue;
                    if (hits.Count < 4000)
                    {
                        hits.Add(new Hit { X = x, Y = y, W = w, H = h, Type = t.type });
                        hitSet.Add(((long)x << 20) | (long)y);
                    }
                    Group g;
                    if (!map.TryGetValue(info.Name, out g)) { g = new Group { Name = info.Name, Col = info.Col }; map[info.Name] = g; Groups.Add(g); }
                    g.Count++;
                    var wc = new Vector2((x + w / 2f) * 16f, (y + h / 2f) * 16f);
                    float d = Vector2.Distance(wc, playerWorld) / 16f;
                    if (d < g.Nearest) { g.Nearest = d; g.NearestWorld = wc; }
                }
            }
            Groups.Sort((a, b) => a.Nearest.CompareTo(b.Nearest));
        }

        static void DrawOres()
        {
            if ((scanTick++ % 12) == 0) Scan();
            float tm = (float)Main.timeForVisualEffects;
            float z = Zoom;

            foreach (Hit h in hits)
            {
                Info info;
                if (!Known.TryGetValue(h.Type, out info)) info = Unknown;
                Rectangle r = ToScreen(h.X * 16f, h.Y * 16f, h.W * 16f, h.H * 16f);
                if (!OnScreen(r)) continue;
                float pulse = 0.55f + 0.45f * (float)Math.Sin(tm * 0.07f + (h.X + h.Y) * 0.6f);
                var ctr = new Vector2(r.Center.X, r.Center.Y);
                Color c = info.Col;
                Gfx.Glow(ctr, r.Width * 1.6f + 6f, c * (0.55f * pulse));
                Gfx.Round(new Rectangle(r.X, r.Y, r.Width, r.Height), 3, c * (0.20f + 0.15f * pulse));
                Gfx.Frame(new Rectangle(r.X, r.Y, r.Width, r.Height), c * (0.75f + 0.25f * pulse), info.Treasure ? 2 : 1);

                if (Config.OreLabels && r.Width >= 6 &&
                    !hitSet.Contains(((long)(h.X - 1) << 20) | (long)h.Y) && !hitSet.Contains(((long)h.X << 20) | (long)(h.Y - 1)))
                    Gfx.TextAt(info.Name, ctr.X, r.Y - 16, c, 0.64f, 0.5f, true);
            }

            if (Config.OreTracers)
            {
                foreach (Group g in Groups)
                {
                    if (g.Nearest > Config.OreRadius * 1.5f) continue;
                    Vector2 target = W2S(g.NearestWorld);
                    Gfx.Line(playerScreen, target, g.Col * 0.45f, 1.2f);
                    if (target.X < 20 || target.Y < 20 || target.X > Main.screenWidth - 20 || target.Y > Main.screenHeight - 20)
                    {
                        Vector2 e = EdgePoint(playerScreen, target, 26f);
                        Gfx.Glow(e, 20f, g.Col * 0.6f);
                        Gfx.Disc(e, 6f, g.Col);
                        Gfx.TextAt(g.Name + " " + (int)g.Nearest, e.X, e.Y + 8, g.Col, 0.62f, 0.5f, true);
                    }
                }
            }
        }

        static Vector2 EdgePoint(Vector2 from, Vector2 to, float margin)
        {
            Vector2 d = to - from;
            float tx = float.MaxValue, ty = float.MaxValue;
            if (d.X > 0.001f) tx = (Main.screenWidth - margin - from.X) / d.X; else if (d.X < -0.001f) tx = (margin - from.X) / d.X;
            if (d.Y > 0.001f) ty = (Main.screenHeight - margin - from.Y) / d.Y; else if (d.Y < -0.001f) ty = (margin - from.Y) / d.Y;
            float t = Math.Max(0f, Math.Min(Math.Min(tx, ty), 1f));
            return from + d * t;
        }
    }
}
