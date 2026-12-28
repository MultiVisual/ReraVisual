using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.IO;

namespace FoxVisuals
{
    /// <summary>
    /// Appearance editor for existing characters. Only cosmetic fields are touched (hair, body/clothing style, colours);
    /// inventory, stats and progress stay as they are. A timestamped backup of the .plr file is made before the first save.
    /// </summary>
    internal static class Character
    {
        static readonly string[] Parts = { "Волосы", "Кожа", "Глаза", "Рубашка", "Майка", "Штаны", "Обувь" };
        static readonly string[] Styles = { "Обычный", "Наклейка", "Гангстер", "Пальто", "Платье", "Кукла" };

        static int sel;                 // index in Main.PlayerList (title screen)
        static int part;
        static float h, s, v;
        static Player loadedFor;
        static int loadedPart = -1;
        static readonly List<int> AllHair = BuildHair();
        static List<int> BuildHair() { var l = new List<int>(); for (int i = 0; i < Main.maxHairStyles; i++) l.Add(i); return l; }
        static bool triedLoad;
        static bool dirty;
        static Player editP; static PlayerFileData editFd;
        static Player prev, prevSrc; static int prevTick; static readonly Item Blank = new Item();
        static string status = "";
        static float statusUntil;
        static readonly HashSet<string> backedUp = new HashSet<string>();

        static bool Get(out Player p, out PlayerFileData fd)
        {
            p = null; fd = null;
            if (!Main.gameMenu && Main.myPlayer >= 0 && Main.LocalPlayer != null && Main.ActivePlayerFileData != null)
            {
                fd = Main.ActivePlayerFileData; p = Main.LocalPlayer;
                return true;
            }
            if (Main.PlayerList.Count == 0 && !triedLoad)
            {
                triedLoad = true;
                try { Main.LoadPlayers(); } catch (Exception e) { Log.Write("LoadPlayers: " + e.Message); }
            }
            if (Main.PlayerList.Count == 0) return false;
            sel = Math.Max(0, Math.Min(sel, Main.PlayerList.Count - 1));
            fd = Main.PlayerList[sel]; p = fd.Player;
            return false;
        }

        static Color GetColor(Player p, int i)
        {
            switch (i)
            {
                case 0: return p.hairColor;
                case 1: return p.skinColor;
                case 2: return p.eyeColor;
                case 3: return p.shirtColor;
                case 4: return p.underShirtColor;
                case 5: return p.pantsColor;
                default: return p.shoeColor;
            }
        }

        static void SetColor(Player p, int i, Color c)
        {
            switch (i)
            {
                case 0: p.hairColor = c; break;
                case 1: p.skinColor = c; break;
                case 2: p.eyeColor = c; break;
                case 3: p.shirtColor = c; break;
                case 4: p.underShirtColor = c; break;
                case 5: p.pantsColor = c; break;
                default: p.shoeColor = c; break;
            }
        }

        static void Touch(Player p, PlayerFileData fd) { dirty = true; editP = p; editFd = fd; }

        /// <summary>Called when the menu closes: writes pending appearance edits so the character list shows them.</summary>
        public static void FlushIfDirty()
        {
            if (!dirty || editP == null || editFd == null) return;
            dirty = false;
            Save(editP, editFd);
        }

        public static bool Dirty { get { return dirty; } }

        /// <summary>Only the player sprite: the card behind it is painted by the menu. Runs inside an open SpriteBatch.</summary>
        public static void DrawPreview(Rectangle r)
        {
            Player p; PlayerFileData fd;
            Get(out p, out fd);
            if (p == null) return;
            var ctr = new Vector2(r.Center.X, r.Center.Y + 6);
            float k = Draw.S;
            try
            {
                if (prev == null) prev = new Player();
                if (prevSrc != p || (prevTick++ % 45) == 0) { prev.CopyVisuals(p); prevSrc = p; }
                prev.skinVariant = p.skinVariant; prev.hair = p.hair; prev.hairDye = p.hairDye; prev.direction = 1;
                prev.hairColor = p.hairColor; prev.skinColor = p.skinColor; prev.eyeColor = p.eyeColor;
                prev.shirtColor = p.shirtColor; prev.underShirtColor = p.underShirtColor;
                prev.pantsColor = p.pantsColor; prev.shoeColor = p.shoeColor;
                prev.inventory[prev.selectedItem] = Blank;
                prev.ResetEffects(); prev.ResetVisibleAccessories(); prev.UpdateMiscCounter(); prev.UpdateDyes(); prev.PlayerFrame();
                prev.bodyFrame.Y = prev.legFrame.Y = prev.headFrame.Y = 0;

                float scale = 2.4f * k;
                var pos = new Vector2(ctr.X - prev.width * 0.5f, ctr.Y - prev.height * 0.5f - 10f * k);
                Microsoft.Xna.Framework.Graphics.SpriteBatch sb = Main.spriteBatch;
                sb.End();
                sb.Begin(Microsoft.Xna.Framework.Graphics.SpriteSortMode.Deferred, Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend,
                    Microsoft.Xna.Framework.Graphics.SamplerState.PointClamp, Microsoft.Xna.Framework.Graphics.DepthStencilState.None,
                    Microsoft.Xna.Framework.Graphics.RasterizerState.CullCounterClockwise, null, Matrix.Identity);
                Main.PlayerRenderer.DrawPlayer(Main.Camera, prev, pos + Main.screenPosition, 0f, Vector2.Zero, 0f, scale);
                Overlay.BeginBatch(false, Rectangle.Empty);
                if (Config.WinterOn && Config.HatPlayers) Winter.Hat(new Vector2(ctr.X - 8f * k, ctr.Y - 86f * k), 40f * k, 1, 1f);
            }
            catch (Exception e)
            {
                Log.Write("Preview: " + e.Message);
                Overlay.BeginBatch(false, Rectangle.Empty);
            }
        }

        static void Say(string t) { status = t; statusUntil = (float)Environment.TickCount / 1000f + 6f; }

        public static void Build(ref float y)
        {
            Player p; PlayerFileData fd;
            bool live = Get(out p, out fd);
            if (p == null) { Ui.Label(ref y, "Персонажи не найдены."); return; }

            Ui.Header(ref y, "Кого меняем");
            if (live)
            {
                Ui.Label(ref y, "Меняем: " + p.name);
            }
            else
            {
                int d = Ui.Stepper(ref y, "Персонаж", fd.Name ?? p.name);
                if (d != 0) sel = (sel + d + Main.PlayerList.Count) % Main.PlayerList.Count;
                Ui.Label(ref y, "Правки пишутся прямо в файл персонажа.");
            }
            if (p != loadedFor) { loadedFor = p; loadedPart = -1;  }

            Ui.Header(ref y, "Тело и одежда");
            bool male = p.Male;
            if (Ui.Toggle(ref y, "Мужское тело", ref male, "chmale")) { p.Male = male; Touch(p, fd); }

            int[] order = p.Male ? PlayerVariantID.Sets.VariantOrderMale : PlayerVariantID.Sets.VariantOrderFemale;
            int idx = Math.Max(0, Array.IndexOf(order, p.skinVariant));
            int dir = Ui.Stepper(ref y, "Стиль одежды", Styles[Math.Min(idx, Styles.Length - 1)]);
            if (dir != 0) { p.skinVariant = order[(idx + dir + order.Length) % order.Length]; Touch(p, fd); }

            List<int> hairs = AllHair;
            if (hairs.Count > 0)
            {
                int hi = Math.Max(0, hairs.IndexOf(p.hair));
                int hd = Ui.Stepper(ref y, "Причёска", (hi + 1) + " / " + hairs.Count);
                if (hd != 0) { p.hair = hairs[(hi + hd + hairs.Count) % hairs.Count]; Touch(p, fd); }
            }

            Ui.End(ref y);
            float hy = y;
            Ui.Header(ref y, "Цвета");
            if (Ui.Chips(ref y, Parts, ref part, "chpart")) loadedPart = -1;
            if (loadedPart != part)
            {
                Gfx.ToHsv(GetColor(p, part), out h, out s, out v);
                loadedPart = part;
            }

            bool ch = false;
            ch |= Ui.Slider(ref y, "Оттенок", ref h, 0f, 1f, "0%", "chH");
            ch |= Ui.Slider(ref y, "Насыщенность", ref s, 0f, 1f, "0%", "chS");
            ch |= Ui.Slider(ref y, "Яркость", ref v, 0f, 1f, "0%", "chV");
            if (ch) { SetColor(p, part, Gfx.Hsv(h, s, v)); Touch(p, fd); }

            // live colour chip next to the section
            Color cur = GetColor(p, part);
            var rgb = new Rgb(cur.R, cur.G, cur.B);
            Draw.Round(Ui.X + Ui.W - 84 * Draw.S, hy + 14 * Draw.S, 64 * Draw.S, 20 * Draw.S, 10 * Draw.S, rgb.Solid);
            Draw.Rim(Ui.X + Ui.W - 84 * Draw.S, hy + 14 * Draw.S, 64 * Draw.S, 20 * Draw.S, 10 * Draw.S, 0.6f);

            Ui.Header(ref y, "Сохранение");
            if (Ui.Button(ref y, live ? "Сохранить сейчас" : "Сохранить в файл персонажа"))
                Save(p, fd);
            if (!live && Ui.Button(ref y, "Перечитать из файла (отменить правки)", false))
            {
                try { var fresh = Player.GetFileData(fd.Path, fd.IsCloudSave); if (fresh != null) Main.PlayerList[sel] = fresh; Say("Перечитано с диска."); }
                catch (Exception e) { Say("Не перечиталось: " + e.Message); }
            }
            Ui.Label(ref y, "Перед сохранением рядом делается копия .foxbak.");
            if (Environment.TickCount / 1000f < statusUntil) Ui.Label(ref y, status);
        }

        static void Save(Player p, PlayerFileData fd)
        {
            try
            {
                if (fd.IsCloudSave) { Say("Облачные персонажи не поддерживаются."); return; }
                string path = fd.Path;
                if (File.Exists(path) && backedUp.Add(path))
                {
                    string bak = path + ".foxbak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    File.Copy(path, bak, false);
                }
                Player.SavePlayer(fd, true);
                dirty = false;
                Say("Сохранено. Прогресс не тронут.");
            }
            catch (Exception e)
            {
                Log.Write("Character save: " + e);
                Say("Не сохранилось: " + e.Message);
            }
        }
    }
}
