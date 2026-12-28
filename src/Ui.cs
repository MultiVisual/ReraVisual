using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace FoxVisuals
{
    /// <summary>Immediate-mode widgets in the glass style: cards, pill switches, liquid sliders.</summary>
    internal static class Ui
    {
        // ---- input snapshot (filled once per frame)
        public static Point Mouse;
        public static bool Down, Pressed, Released;
        public static int Wheel;
        public static float Dt = 1f / 60f;

        // ---- colours used by the in-world overlays (ESP, radar, effects)
        public static Color Accent = new Color(255, 150, 70);
        public static Color AccentDim = new Color(128, 70, 40);
        public static Color Bg = new Color(13, 14, 18);
        public static Color Card = new Color(25, 26, 33);
        public static Color Text = new Color(255, 250, 244);
        public static Color Dim = new Color(196, 198, 205);

        // ---- layout state of the current page
        public static float X, W;
        public static Rectangle Clip;      // visible page rect, hit testing is limited to it
        static float k { get { return FoxVisuals.Draw.S; } }

        static readonly Dictionary<string, float> Anims = new Dictionary<string, float>();
        static readonly Dictionary<string, float> Heights = new Dictionary<string, float>(); // card sizes from last frame
        static string cardId;
        static float cardTop;
        public static string ActiveId;     // slider being dragged
        public static string BindingId;    // key bind waiting for a key

        public static float Anim(string id, float target, float speed = 14f)
        {
            float v;
            if (!Anims.TryGetValue(id, out v)) v = target;
            v += (target - v) * Math.Min(1f, speed * Dt);
            if (Math.Abs(target - v) < 0.002f) v = target;
            Anims[id] = v;
            return v;
        }

        public static bool Over(float x, float y, float w, float h)
        {
            return Menu.Open && Mouse.X >= x && Mouse.Y >= y && Mouse.X < x + w && Mouse.Y < y + h && Clip.Contains(Mouse);
        }

        static float Hot(string id, bool on) { return Anim("hot " + id, on ? 1f : 0f); }

        /// <summary>Coloured glass: theme fill, a top sheen and a rim.</summary>
        public static void Candy(float x, float y, float w, float h, float r, float on)
        {
            if (on < 0.01f) return;
            FoxVisuals.Draw.Halo(x, y, w, h, r, 14 * k, Theme.Accent(0.6f).A(85 * on * Theme.Shine));
            FoxVisuals.Draw.RoundH(x, y, w, h, r, Theme.Accent(0).A(235 * on), Theme.Accent(1).A(235 * on));
            FoxVisuals.Draw.RoundV(x + 2 * k, y + 1.5f * k, w - 4 * k, h * 0.5f, Math.Min(r, h * 0.25f), Theme.White.A(90 * on), Theme.White.A(8 * on));
            FoxVisuals.Draw.Rim(x, y, w, h, r, on);
        }

        public static void CardBack(float x, float y, float w, float h)
        {
            float r = 24 * k;
            FoxVisuals.Draw.RoundV(x, y, w, h, r, Theme.Night.A(62), Theme.Night.A(44));
            FoxVisuals.Draw.RoundV(x, y, w, h, r, Theme.White.A(26), Theme.White.A(8));
            FoxVisuals.Draw.Rim(x, y, w, h, r, 0.42f);
        }

        // ------------------------------------------------------------------ cards

        public static void End(ref float y)
        {
            if (cardId == null) return;
            y += 10 * k;
            Heights[cardId] = y - cardTop;
            cardId = null;
            y += 10 * k;
        }

        public static void Header(ref float y, string title)
        {
            End(ref y);
            cardId = title;
            cardTop = y;
            float h;
            if (Heights.TryGetValue(title, out h)) CardBack(X, y, W, h);
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 17, X + 20 * k, y + 24 * k, Theme.Text.Solid, title);
            y += 44 * k;
        }

        public static void Label(ref float y, string text)
        {
            FoxVisuals.Draw.TextMid(14, X + 20 * k, y + 11 * k, Theme.Muted.Solid, Menu.Fit(14, text, W - 40 * k));
            y += 24 * k;
        }

        // ------------------------------------------------------------------ widgets

        public static bool Toggle(ref float y, string label, ref bool value, string id = null)
        {
            id = id ?? label;
            float h = 40 * k;
            bool over = Over(X, y, W, h), hit = over && Pressed;
            if (hit) value = !value;
            float on = Anim("on " + id, value ? 1f : 0f), hot = Hot(id, over);
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 15, X + 20 * k, y + 20 * k, Rgb.Mix(Theme.Text, Theme.Accent(0), hot * 0.6f).Solid, label);
            float tw = 52 * k, th = 26 * k, tx = X + W - tw - 20 * k, ty = y + 7 * k;
            FoxVisuals.Draw.Round(tx, ty, tw, th, th / 2, Theme.White.A(42 + 24 * hot));
            if (on < 0.99f) FoxVisuals.Draw.Rim(tx, ty, tw, th, th / 2, 0.4f * (1 - on));
            Candy(tx, ty, tw, th, th / 2, on);
            // the knob stretches like a drop while it moves
            float kw = (29 + 40 * on * (1 - on)) * k, kh = th - 6 * k, kx = tx + 3 * k + (tw - 6 * k - kw) * on;
            FoxVisuals.Draw.Shadow(kx, ty + 3 * k, kw, kh, kh / 2, 5 * k, 2 * k, Theme.Black.A(70));
            FoxVisuals.Draw.RoundV(kx, ty + 3 * k, kw, kh, kh / 2, Theme.White.Solid, new Rgb(234, 236, 240).Solid);
            y += h;
            return hit;
        }

        public static bool Slider(ref float y, string label, ref float value, float min, float max, string fmt = "0.00", string id = null)
        {
            id = id ?? label;
            float x = X + 20 * k, w = W - 40 * k, h = 46 * k;
            bool over = Over(x - 6 * k, y, w + 12 * k, h), changed = false;
            if (over && Pressed) ActiveId = id;
            if (ActiveId == id)
            {
                if (Down)
                {
                    float nv = min + Math.Max(0, Math.Min(1, (Mouse.X - x) / w)) * (max - min);
                    if (Math.Abs(nv - value) > 1e-5f) { value = nv; changed = true; }
                }
                else ActiveId = null;
            }
            float part = Math.Max(0, Math.Min(1, (value - min) / (max - min)));
            part = Anim("pos " + id, part, ActiveId == id ? 60 : 16);
            string vs = value.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture);
            FoxVisuals.Draw.TextMid(14, x, y + 12 * k, Theme.Muted.Solid, label);
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 15, x + w - FoxVisuals.Draw.TextWidth(FoxVisuals.Draw.Bold + 15, vs), y + 12 * k, Theme.Text.Solid, vs);
            float by = y + 29 * k, bh = 7 * k, hot = Hot(id, ActiveId == id || over);
            FoxVisuals.Draw.Round(x, by, w, bh, bh / 2, Theme.White.A(38));
            float fill = Math.Max(bh, w * part);
            FoxVisuals.Draw.Halo(x, by, fill, bh, bh / 2, 8 * k, Theme.Accent(0.4f).A(70 * Theme.Shine));
            FoxVisuals.Draw.RoundH(x, by, fill, bh, bh / 2, Theme.Accent(0).Solid, Theme.Accent(0.25f + 0.75f * part).Solid);
            float kw = (26 + 6 * hot) * k, kh = (17 + 3 * hot) * k, kx = x + (w - kw) * part, ky = by + bh / 2 - kh / 2;
            FoxVisuals.Draw.Shadow(kx, ky, kw, kh, kh / 2, 5 * k, 2 * k, Theme.Black.A(80));
            FoxVisuals.Draw.RoundV(kx, ky, kw, kh, kh / 2, Theme.White.Solid, new Rgb(234, 236, 240).Solid);
            y += 50 * k;
            return changed;
        }

        public static bool Button(ref float y, string label, bool bright = true, string id = null)
        {
            id = id ?? label;
            float x = X + 20 * k, w = W - 40 * k, h = 38 * k;
            bool over = Over(x, y, w, h);
            float hot = Hot(id, over);
            if (bright) Candy(x, y, w, h, h / 2, 0.82f + 0.18f * hot);
            else
            {
                FoxVisuals.Draw.Round(x, y, w, h, h / 2, Theme.White.A(26 + 30 * hot));
                FoxVisuals.Draw.Rim(x, y, w, h, h / 2, 0.5f + 0.4f * hot);
            }
            uint c = bright ? Theme.Ink.Solid : Theme.White.Solid;
            FoxVisuals.Draw.TextCenter(FoxVisuals.Draw.Bold + 15, x + w / 2, y + h / 2, c, label);
            y += 46 * k;
            return over && Pressed;
        }

        /// <summary>A button of any size at any place, its label centred.</summary>
        public static bool Pill(float x, float y, float w, float h, string label, bool bright, string id)
        {
            bool over = Over(x, y, w, h);
            float hot = Hot(id, over);
            if (bright) Candy(x, y, w, h, h / 2, 0.82f + 0.18f * hot);
            else
            {
                FoxVisuals.Draw.Round(x, y, w, h, h / 2, Theme.White.A(26 + 30 * hot));
                FoxVisuals.Draw.Rim(x, y, w, h, h / 2, 0.5f + 0.4f * hot);
            }
            FoxVisuals.Draw.TextCenter(FoxVisuals.Draw.Bold + 15, x + w / 2, y + h / 2, bright ? Theme.Ink.Solid : Theme.White.Solid, label);
            return over && Pressed;
        }

        /// <summary>Round palette swatches, eight in a row.</summary>
        public static void Swatches(ref float y, ref int selected)
        {
            float cell = (W - 28 * k) / 8;
            for (int i = 0; i < Theme.Palettes.Length; i++)
            {
                float cx = X + 14 * k + cell * (i % 8 + 0.5f), cy = y + (16 + i / 8 * 58) * k;
                bool over = Over(cx - cell / 2, cy - 18 * k, cell, 52 * k), on = selected == i;
                if (over && Pressed) selected = i;
                Swatch(Theme.Palettes[i], cx, cy, 13 * k, on, Hot("theme" + i, over));
                string name = Theme.Palettes[i].Name;
                FoxVisuals.Draw.TextCenter(14, cx, cy + 28 * k, on ? Theme.White.Solid : Theme.Muted.Solid, name);
            }
            y += ((Theme.Palettes.Length + 7) / 8 * 58 + 4) * k;
        }

        public static void Swatch(Palette p, float x, float y, float r, bool on, float hot)
        {
            r += 1.5f * hot * k;
            Rgb a = p.Rainbow ? Theme.Hue(0) : p.From, b = p.Rainbow ? Theme.Hue(0.25) : Rgb.Mix(p.From, p.To, 0.5f);
            Rgb c = p.Rainbow ? Theme.Hue(0.55) : p.To, d = p.Rainbow ? Theme.Hue(0.8) : b;
            if (on) FoxVisuals.Draw.Border(x - r - 4 * k, y - r - 4 * k, (r + 4 * k) * 2, (r + 4 * k) * 2, r + 4 * k, Theme.White.Solid, 2 * k);
            FoxVisuals.Draw.Round(x - r, y - r, r * 2, r * 2, r, r, r, r, a.Solid, b.Solid, c.Solid, d.Solid);
            FoxVisuals.Draw.Rim(x - r, y - r, r * 2, r * 2, r, 0.9f);
        }

        /// <summary>Row with "&lt;  value  &gt;" arrows. Returns -1 / +1 when an arrow was clicked.</summary>
        public static int Stepper(ref float y, string label, string value, string id = null)
        {
            id = id ?? label;
            float h = 40 * k, r = 14 * k;
            float next = X + W - 20 * k - r, prev = next - 180 * k, cy = y + h / 2;
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 15, X + 20 * k, cy, Theme.Text.Solid, label);
            int dir = 0;
            for (int i = 0; i < 2; i++)
            {
                float cx = i == 0 ? prev : next, d = i == 0 ? 1f : -1f;
                bool over = Over(cx - r, cy - r, r * 2, r * 2);
                float hot = Hot(id + i, over);
                FoxVisuals.Draw.Round(cx - r, cy - r, r * 2, r * 2, r, Theme.White.A(26 + 40 * hot));
                FoxVisuals.Draw.Rim(cx - r, cy - r, r * 2, r * 2, r, 0.5f + 0.4f * hot);
                FoxVisuals.Draw.Line(cx + 2.5f * d * k, cy - 5 * k, cx - 2.5f * d * k, cy, Theme.White.Solid, 2 * k);
                FoxVisuals.Draw.Line(cx - 2.5f * d * k, cy, cx + 2.5f * d * k, cy + 5 * k, Theme.White.Solid, 2 * k);
                if (over && Pressed) dir = i == 0 ? -1 : 1;
            }
            string shown = Menu.Fit(15, value, 140 * k);
            FoxVisuals.Draw.TextCenter(15, (prev + next) / 2, cy, Theme.Accent(0.2f).Solid, shown);
            y += h;
            return dir;
        }

        /// <summary>Wrapping row of selectable pills. Returns true when the selection changed.</summary>
        public static bool Chips(ref float y, string[] names, ref int selected, string id)
        {
            bool changed = false;
            float x = X + 20 * k, right = X + W - 20 * k, h = 32 * k;
            for (int i = 0; i < names.Length; i++)
            {
                float w = FoxVisuals.Draw.TextWidth(FoxVisuals.Draw.Bold + 15, names[i]) + 26 * k;
                if (x + w > right) { x = X + 20 * k; y += h + 8 * k; }
                bool over = Over(x, y, w, h);
                float on = Anim(id + "s" + i, selected == i ? 1f : 0f, 16f), hot = Hot(id + i, over);
                FoxVisuals.Draw.Round(x, y, w, h, h / 2, Theme.White.A(26 + 22 * hot));
                FoxVisuals.Draw.Rim(x, y, w, h, h / 2, 0.4f);
                Candy(x, y, w, h, h / 2, on);
                FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 15, x + 13 * k, y + h / 2, Rgb.Mix(Theme.Text, Theme.Ink, on).Solid, names[i]);
                if (over && Pressed && selected != i) { selected = i; changed = true; }
                x += w + 8 * k;
            }
            y += h + 10 * k;
            return changed;
        }

        public static void KeyBind(ref float y, string label, ref int key)
        {
            float h = 40 * k;
            bool over = Over(X, y, W, h), waiting = BindingId == label;
            string s = waiting ? "нажми клавишу…" : ((Keys)key).ToString();
            float bw = FoxVisuals.Draw.TextWidth(FoxVisuals.Draw.Bold + 15, s) + 28 * k, bh = 30 * k, bx = X + W - bw - 20 * k, by = y + 5 * k;
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 15, X + 20 * k, y + 20 * k, Theme.Text.Solid, label);
            FoxVisuals.Draw.Round(bx, by, bw, bh, bh / 2, Theme.White.A(26 + 30 * Hot(label, over)));
            FoxVisuals.Draw.Rim(bx, by, bw, bh, bh / 2, 0.5f);
            if (waiting) Candy(bx, by, bw, bh, bh / 2, 1);
            FoxVisuals.Draw.TextMid(FoxVisuals.Draw.Bold + 15, bx + 14 * k, by + bh / 2, waiting ? Theme.Ink.Solid : Theme.White.Solid, s);
            if (over && Pressed && !waiting) BindingId = label;
            else if (waiting)
            {
                foreach (Keys p in Keyboard.GetState().GetPressedKeys())
                {
                    if (p == Keys.Escape) { BindingId = null; break; }
                    // keys the game itself needs (chat, jump, inventory...) can't open the menu
                    if (p == Keys.Enter || p == Keys.Space || p == Keys.Tab || p == Keys.Back) continue;
                    key = (int)p; BindingId = null; break;
                }
            }
            y += h;
        }
    }
}
