using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace FoxVisuals
{
    /// <summary>The menu window: liquid glass, a sidebar with a sliding pill and pages of cards.</summary>
    internal static class Menu
    {
        public static bool Open;
        public static Rectangle Win;                 // current window rect (for input blocking)
        public static bool Visible { get { return shown > 0.01f; } }

        const float Width = 860, Height = 640, Side = 234, Header = 100;
        const int CharacterTab = 6;

        static float shown;
        static Vector2 pos = new Vector2(-1f, -1f);
        static bool dragging;
        static Vector2 dragOff;
        static int tab = ParseTab();
        static int ParseTab() { int t; return int.TryParse(Environment.GetEnvironmentVariable("FOXVIS_TAB"), out t) ? t : 0; }
        static float scroll, contentH, appear = 1;

        // filled while painting, used by the sprite pass that follows (the character sprite)
        public static Rectangle PreviewRect = Rectangle.Empty;
        static Vector2 LogoAt;

        static float k { get { return FoxVisuals.Draw.S; } }

        static readonly string[] Tabs = { "Визуал", "ESP", "Руды", "Эффекты", "Небо", "Зима", "Персонаж", "Настройки" };
        static readonly string[] About =
        {
            "Свет, камера, панели и курсор",
            "Враги, игроки, рамки и линии",
            "Поиск руды, сундуков и сокровищ",
            "Эффекты экрана, следы, сетка и радар",
            "Своё небо: солнце, луна, звёзды, сияние, облака",
            "Снег, новогодние шапки, гирлянда и иней",
            "Причёска, одежда и цвета твоего героя",
            "Цвет темы, клавиша меню и конфиг"
        };
        static readonly char[] TabIcons = { Icons.Eye, Icons.Target, Icons.Star, Icons.Magic, Icons.Moon, Icons.Snow, Icons.Person, Icons.Panels };

        public static string Fit(int size, string text, float room)
        {
            if (FoxVisuals.Draw.TextWidth(size, text) <= room) return text;
            while (text.Length > 1 && FoxVisuals.Draw.TextWidth(size, text + "…") > room) text = text.Substring(0, text.Length - 1);
            return text + "…";
        }

        /// <summary>Called inside the glass renderer's frame.</summary>
        public static void Paint()
        {
            PreviewRect = Rectangle.Empty;
            shown += ((Open ? 1 : 0) - shown) * Math.Min(1, Ui.Dt * 13);
            if (!Open && shown < 0.02f) { shown = 0; Win = Rectangle.Empty; dragging = false; return; }
            if (Open && shown > 0.995f) shown = 1;

            float w = Width * k, h = Height * k;
            int sw = Game.ScreenWidth, sh = Game.ScreenHeight;
            if (pos.X < 0) pos = new Vector2((sw - w) / 2f, (sh - h) / 2f);
            if (dragging && Ui.Down) pos = new Vector2(Ui.Mouse.X, Ui.Mouse.Y) - dragOff;
            else dragging = false;
            pos.X = MathHelper.Clamp(pos.X, 0, Math.Max(0, sw - w));
            pos.Y = MathHelper.Clamp(pos.Y, 0, Math.Max(0, sh - h));
            float x = (float)Math.Round(pos.X), y = (float)Math.Round(pos.Y);
            Win = new Rectangle((int)x, (int)y, (int)w, (int)h);
            Ui.Clip = Win;

            FoxVisuals.Draw.Alpha = shown;
            FoxVisuals.Draw.Zoom = 0.94f + 0.06f * shown;
            FoxVisuals.Draw.ZoomX = x + w / 2;
            FoxVisuals.Draw.ZoomY = y + h / 2;

            Window(x, y, w, h);
            Sidebar(x, y, h);
            if (Ui.Over(x + Side * k, y, w - Side * k - 70 * k, 92 * k) && Ui.Pressed) { dragging = true; dragOff = new Vector2(Ui.Mouse.X, Ui.Mouse.Y) - pos; }

            appear += (1 - appear) * Math.Min(1, Ui.Dt * 11);
            float cx = x + Side * k, cy = y + Header * k, cw = w - (Side + 22) * k, ch = h - (Header + 16) * k;
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 34, cx + 4 * k, y + 43 * k, Theme.White.Solid, Tabs[tab]);
            FoxVisuals.Draw.TextMid(15, cx + 4 * k, y + 72 * k, Theme.White.A(215), About[tab]);

            Page(cx, cy, cw, ch);

            if (Config.WinterOn && Config.GuiSnow) Winter.Cap(x + 30 * k, x + w - 30 * k, y + 1, 13 * k, 3);
            FoxVisuals.Draw.Zoom = 1;
            FoxVisuals.Draw.Alpha = 1;
        }

        static void Page(float x, float y, float w, float h)
        {
            var area = new Rectangle((int)x, (int)y, (int)w, (int)h);
            float preview = tab == CharacterTab ? 190 * k : 0;
            float max = Math.Max(0f, contentH - h);
            if (Open && area.Contains(Ui.Mouse) && Ui.Wheel != 0) scroll -= Ui.Wheel * 0.45f;
            scroll = MathHelper.Clamp(scroll, 0f, max);
            float at = Ui.Anim("menu.scroll", scroll, 18f);

            FoxVisuals.Draw.Alpha = shown * appear;
            FoxVisuals.Draw.Clip(x, y, w, h);
            Ui.Clip = area;
            Ui.X = x;
            Ui.W = w - (max > 0 ? 14 * k : 0) - preview;
            float top = y - at + (1 - appear) * 16 * k, cursor = top;
            BuildTab(ref cursor);
            Ui.End(ref cursor);
            contentH = cursor - top;
            FoxVisuals.Draw.Unclip();
            Ui.Clip = Win;

            if (max > 0)
            {
                float bx = x + w - 6 * k, th = Math.Max(30 * k, h * h / contentH), ty = y + (h - th) * (at / max);
                FoxVisuals.Draw.Round(bx, y, 4 * k, h, 2 * k, Theme.White.A(30));
                FoxVisuals.Draw.Round(bx, ty, 4 * k, th, 2 * k, Theme.Accent(0.5f).Solid);
            }

            if (tab == CharacterTab)
            {
                float pw = 178 * k, ph = Math.Min(h, 340 * k), px = x + w - pw - (max > 0 ? 14 * k : 0);
                Ui.CardBack(px, y, pw, ph);
                FoxVisuals.Draw.Glow(px + pw / 2, y + ph / 2, pw * 0.6f, Theme.Accent(0.5f).A(46));
                FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 15, px + 18 * k, y + 24 * k, Theme.Text.Solid, "Превью");
                string note = Character.Dirty ? "не сохранено" : "сохранено";
                FoxVisuals.Draw.TextCenter(14, px + pw / 2, y + ph - 20 * k, Theme.Muted.Solid, note);
                if (Config.WinterOn && Config.GuiSnow) Winter.Cap(px + 16 * k, px + pw - 16 * k, y + 1, 8 * k, 5);
                PreviewRect = new Rectangle((int)px, (int)y, (int)pw, (int)ph);
            }
            FoxVisuals.Draw.Alpha = shown;
        }

        static void Window(float x, float y, float w, float h)
        {
            float r = 44 * k;
            FoxVisuals.Draw.Shadow(x, y, w, h, r, 60 * k, 22 * k, Theme.Black.A(120));
            FoxVisuals.Draw.Glass(x, y, w, h, r, 34 * k * Theme.Bend);
            float d = Theme.Dark;
            FoxVisuals.Draw.Round(x, y, w, h, r, r, r, r, Theme.Mixed(0, 0.34f).A(132 * d), Theme.Mixed(1, 0.12f).A(150 * d), Theme.Mixed(1, 0.42f).A(150 * d), Theme.Night.A(162 * d));
            FoxVisuals.Draw.Rim(x, y, w, h, r, 1);

            float bx = x + w - 43 * k, by = y + 43 * k, b = 21 * k;
            bool over = Ui.Over(bx - b, by - b, b * 2, b * 2);
            float hot = Ui.Anim("close", over ? 1 : 0);
            FoxVisuals.Draw.Round(bx - b, by - b, b * 2, b * 2, b, Theme.White.A(26 + 40 * hot));
            FoxVisuals.Draw.Rim(bx - b, by - b, b * 2, b * 2, b, 0.6f + 0.4f * hot);
            FoxVisuals.Draw.IconAt(16, bx, by, Theme.White.A(215 + 40 * hot), Icons.Close);
            if (over && Ui.Pressed) Open = false;
        }

        static void Sidebar(float x, float y, float h)
        {
            float px = x + 12 * k, py = y + 12 * k, w = 200 * k, ph = h - 24 * k, r = 33 * k;
            FoxVisuals.Draw.RoundV(px, py, w, ph, r, Theme.White.A(24), Theme.White.A(10));
            FoxVisuals.Draw.Rim(px, py, w, ph, r, 0.5f);

            LogoAt = new Vector2(px + 48 * k, py + 46 * k);
            FoxVisuals.Draw.Glow(LogoAt.X, LogoAt.Y, 46 * k, Theme.Accent(0.4f).A(70));
            FoxVisuals.Draw.Logo(LogoAt.X, LogoAt.Y + 1.5f * k * (float)Math.Sin(Environment.TickCount / 620.0), 82 * k, 1);
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 22, px + 94 * k, LogoAt.Y - 9 * k, Theme.White.Solid, "Rera");
            FoxVisuals.Draw.TextMid(15, px + 94 * k, LogoAt.Y + 11 * k, Rgb.Mix(Theme.Accent(0), Theme.White, 0.35f).Solid, "Visual");

            float top = y + 108 * k, step = 53 * k, tx = px + 12 * k, tw = w - 24 * k, th = 45 * k;
            float place = Ui.Anim("tab", tab, 14);
            Ui.Candy(tx, top + place * step, tw, th, th / 2, 1); // the drop slides to the chosen tab
            for (int i = 0; i < Tabs.Length; i++)
            {
                float ty = top + i * step;
                bool over = Ui.Over(tx, ty, tw, th), on = tab == i;
                if (over && Ui.Pressed && !on) { tab = i; scroll = 0; appear = 0; on = true; Configs.Stop(); Profiles.Note = null; Profiles.Scan(); }
                float hot = Ui.Anim("tab hot" + i, over && !on ? 1 : 0);
                if (hot > 0.01f) FoxVisuals.Draw.Round(tx, ty, tw, th, th / 2, Theme.White.A(34 * hot));
                uint c = on ? Theme.Ink.Solid : Rgb.Mix(Theme.Muted, Theme.White, hot).Solid;
                FoxVisuals.Draw.IconAt(16, tx + 25 * k, ty + th / 2, c, TabIcons[i]);
                int size = on ? FoxVisuals.Draw.Bold + 15 : 15;
                FoxVisuals.Draw.TextMid(size, tx + 47 * k, ty + th / 2, c, Tabs[i]);
            }

            // five quick colours at the bottom, the rest live in "Настройки"
            float sx = px + w / 2 - 36 * k * 2, sy = y + h - 40 * k;
            string name = "Цвет: " + Theme.Current.Name;
            FoxVisuals.Draw.TextCenter(14, px + w / 2, sy - 28 * k, Theme.Muted.Solid, name);
            for (int q = 0; q < 5; q++, sx += 36 * k)
            {
                bool over = Ui.Over(sx - 16 * k, sy - 16 * k, 32 * k, 32 * k);
                if (over && Ui.Pressed) Config.Palette = q;
                Ui.Swatch(Theme.Palettes[q], sx, sy, 11 * k, Config.Palette == q, Ui.Anim("quick" + q, over ? 1 : 0));
            }
        }

        static void BuildTab(ref float y)
        {
            switch (tab)
            {
                case 0: Visuals(ref y); break;
                case 1: Esp(ref y); break;
                case 2: Ores(ref y); break;
                case 3: Effects(ref y); break;
                case 4: SkyTab(ref y); break;
                case 5: WinterTab(ref y); break;
                case CharacterTab: Character.Build(ref y); break;
                default: SettingsTab(ref y); break;
            }
        }

        static void Visuals(ref float y)
        {
            Ui.Header(ref y, "Свет");
            Ui.Toggle(ref y, "Полная яркость / ночное зрение", ref Config.Fullbright);
            if (Config.Fullbright) Ui.Slider(ref y, "Минимальная яркость", ref Config.LightLevel, 0.1f, 1f, "0%", "light");
            Ui.Header(ref y, "Камера");
            Ui.Toggle(ref y, "Своё приближение", ref Config.ZoomOn);
            if (Config.ZoomOn) Ui.Slider(ref y, "Приближение", ref Config.Zoom, 1f, 2f, "0.00x", "zoom");
            Ui.Toggle(ref y, "Убрать задний фон", ref Config.HideBackground);
            Ui.Header(ref y, "Курсор");
            Ui.Toggle(ref y, "Гладкий курсор", ref Config.SmoothCursor);
            Ui.Chips(ref y, new[] { "Стрелка", "Точка", "Кольцо" }, ref Config.CursorKind, "cursor");
            Ui.Toggle(ref y, "Свечение курсора", ref Config.CursorGlow);
            Ui.Toggle(ref y, "Прицел", ref Config.Crosshair);
            if (Config.Crosshair) Ui.Slider(ref y, "Размер прицела", ref Config.CrosshairSize, 6f, 40f, "0 px", "xh");
            Ui.Header(ref y, "Панели");
            Ui.Toggle(ref y, "Ватермарка и FPS", ref Config.Watermark);
            Ui.Toggle(ref y, "Позиция и глубина", ref Config.Coords);
            Ui.Toggle(ref y, "Игровое время в панели позиции", ref Config.Clock);
        }

        static void Esp(ref float y)
        {
            Ui.Header(ref y, "Главное");
            Ui.Toggle(ref y, "Включить ESP", ref Config.EspOn);
            Ui.Header(ref y, "Что рисовать");
            Ui.Toggle(ref y, "Уголки вокруг", ref Config.Boxes);
            Ui.Toggle(ref y, "Имена", ref Config.Names);
            Ui.Toggle(ref y, "Полоски здоровья", ref Config.Health);
            Ui.Toggle(ref y, "Расстояние", ref Config.Distance);
            Ui.Toggle(ref y, "Линии к целям", ref Config.Tracers);
            Ui.Toggle(ref y, "Точные хитбоксы", ref Config.Hitboxes);
            Ui.Header(ref y, "Цели");
            Ui.Toggle(ref y, "Враги и боссы", ref Config.Hostile);
            Ui.Toggle(ref y, "Жители", ref Config.Town);
            Ui.Toggle(ref y, "Зверьки", ref Config.Critters);
            Ui.Toggle(ref y, "Другие игроки", ref Config.Players);
            Ui.Toggle(ref y, "Выпавшие предметы", ref Config.Items);
            Ui.Toggle(ref y, "Вражеские снаряды", ref Config.Projectiles);
        }

        static void Ores(ref float y)
        {
            Ui.Header(ref y, "Поиск руды");
            Ui.Toggle(ref y, "Подсвечивать руду и самоцветы", ref Config.OreEsp);
            Ui.Slider(ref y, "Радиус поиска, блоков", ref Config.OreRadius, 20f, 100f, "0", "oreR");
            Ui.Toggle(ref y, "Подписи", ref Config.OreLabels);
            Ui.Toggle(ref y, "Линии к ближайшей каждого вида", ref Config.OreTracers);
            Ui.Toggle(ref y, "Панель «Рядом»", ref Config.OrePanel);
            Ui.Header(ref y, "Сокровища");
            Ui.Toggle(ref y, "Сундуки, кристаллы жизни, алтари", ref Config.Treasure);
            Ui.Label(ref y, "Читается только уже загруженная карта мира.");
        }

        static void Effects(ref float y)
        {
            Ui.Header(ref y, "Экран");
            Ui.Toggle(ref y, "Виньетка", ref Config.Vignette);
            if (Config.Vignette) Ui.Slider(ref y, "Сила виньетки", ref Config.VignetteAmount, 0.1f, 1f, "0%", "vig");
            Ui.Toggle(ref y, "Цветной оттенок", ref Config.Tint);
            if (Config.Tint)
            {
                Ui.Slider(ref y, "Цвет оттенка", ref Config.TintHue, 0f, 1f, "0%", "tinth");
                Ui.Slider(ref y, "Сила оттенка", ref Config.TintAmount, 0.02f, 0.4f, "0%", "tints");
            }
            Ui.Header(ref y, "Следы");
            Ui.Toggle(ref y, "След курсора", ref Config.CursorTrail);
            Ui.Toggle(ref y, "След игрока", ref Config.PlayerTrail);
            Ui.Header(ref y, "Поверх мира");
            Ui.Toggle(ref y, "Рамка блока под курсором", ref Config.TileSelector);
            Ui.Toggle(ref y, "Сетка блоков", ref Config.TileGrid);
            Ui.Header(ref y, "Радар");
            Ui.Toggle(ref y, "Радар (враги, игроки, предметы)", ref Config.Radar);
            if (Config.Radar)
            {
                Ui.Slider(ref y, "Дальность, блоков", ref Config.RadarRange, 20f, 150f, "0", "radr");
                Ui.Slider(ref y, "Размер радара", ref Config.RadarSize, 100f, 260f, "0 px", "rads");
            }
        }

        static void SkyTab(ref float y)
        {
            Ui.Header(ref y, "Своё небо");
            Ui.Toggle(ref y, "Включить своё небо", ref Config.SkyOn);
            int d = Ui.Stepper(ref y, "Вид", FoxSky.PresetNames[Math.Max(0, Math.Min(Config.SkyPreset, FoxSky.PresetNames.Length - 1))], "skylook");
            if (d != 0) Config.SkyPreset = (Config.SkyPreset + d + FoxSky.PresetNames.Length) % FoxSky.PresetNames.Length;
            Ui.Toggle(ref y, "Квадратные солнце, луна и облака", ref Config.SkyBlocky);
            Ui.Toggle(ref y, "Свет заката и луны на мире", ref Config.SkyTintTiles);
            Ui.Header(ref y, "Время суток (только небо)");
            Ui.Toggle(ref y, "Заморозить время неба", ref Config.SkyLockTime);
            if (Config.SkyLockTime) Ui.Slider(ref y, "Час", ref Config.SkyHour, 0f, 24f, "0.0", "skyhour");
            Ui.Header(ref y, "Ночное небо");
            Ui.Toggle(ref y, "Звёзды", ref Config.SkyStars);
            if (Config.SkyStars) Ui.Slider(ref y, "Густота звёзд", ref Config.StarAmount, 0.1f, 1f, "0%", "stars");
            Ui.Toggle(ref y, "Млечный путь", ref Config.SkyMilky);
            Ui.Toggle(ref y, "Туманности", ref Config.SkyNebula);
            Ui.Toggle(ref y, "Северное сияние", ref Config.SkyAurora);
            if (Config.SkyAurora) Ui.Slider(ref y, "Яркость сияния", ref Config.AuroraAmount, 0.1f, 1f, "0%", "aur");
            Ui.Toggle(ref y, "Падающие звёзды", ref Config.SkyShooting);
            Ui.Header(ref y, "Дневное небо");
            Ui.Toggle(ref y, "Облака", ref Config.SkyClouds);
            if (Config.SkyClouds) Ui.Slider(ref y, "Количество облаков", ref Config.CloudAmount, 0.1f, 1f, "0%", "cloud");
            Ui.Toggle(ref y, "Лучи солнца и луны", ref Config.SkyRays);
            Ui.Toggle(ref y, "Дымка у горизонта", ref Config.SkyHaze);
            Ui.Label(ref y, "Небо видно на поверхности и в главном меню.");
        }

        static void WinterTab(ref float y)
        {
            Ui.Header(ref y, "Зимний режим");
            Ui.Toggle(ref y, "Включить зиму", ref Config.WinterOn);
            Ui.Header(ref y, "Снегопад");
            Ui.Toggle(ref y, "Падающий снег (в меню и мире)", ref Config.SnowFall);
            Ui.Slider(ref y, "Количество снега", ref Config.SnowAmount, 0.05f, 1f, "0%", "snowamt");
            Ui.Slider(ref y, "Размер снежинок", ref Config.SnowSize, 0f, 1f, "0%", "snowsize");
            Ui.Slider(ref y, "Ветер", ref Config.SnowWind, -1f, 1f, "0.00", "snowwind");
            Ui.Header(ref y, "Новогодние шапки");
            Ui.Toggle(ref y, "На игроках", ref Config.HatPlayers);
            Ui.Toggle(ref y, "На жителях и монстрах", ref Config.HatNpcs);
            Ui.Header(ref y, "Украшения");
            Ui.Toggle(ref y, "Гирлянда", ref Config.Garland);
            Ui.Toggle(ref y, "Снег на меню и панелях", ref Config.GuiSnow);
            Ui.Toggle(ref y, "Иней по краям экрана", ref Config.Frost);
        }

        static void SettingsTab(ref float y)
        {
            Ui.Header(ref y, "Тема");
            Ui.Swatches(ref y, ref Config.Palette);
            Ui.Slider(ref y, "Плотность стекла", ref Config.Opacity, 0.5f, 1f, "0%", "opa");
            Ui.Header(ref y, "Клавиши");
            Ui.KeyBind(ref y, "Клавиша меню", ref Config.MenuKey);
            Ui.Label(ref y, "Insert открывает меню всегда.");
            Configs.Build(ref y);
            Ui.Header(ref y, "Прочее");
            if (Ui.Button(ref y, "Выключить все визуалы", false)) Config.DisableAll();
            Ui.Label(ref y, "Текущие настройки сохраняются сами при закрытии меню.");
            Ui.Label(ref y, "Terraria " + Main.versionNumber);
        }
    }
}
