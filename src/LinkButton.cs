using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace FoxVisuals
{
    /// <summary>Discord and GitHub marks as 24x24 SVG outlines (Simple Icons, CC0). The icon font has no brand marks.</summary>
    static class Marks
    {
        public const string Discord = "M20.317 4.3698a19.7913 19.7913 0 00-4.8851-1.5152.0741.0741 0 00-.0785.0371c-.211.3753-.4447.8648-.6083 1.2495-1.8447-.2762-3.68-.2762-5.4868 0-.1636-.3933-.4058-.8742-.6177-1.2495a.077.077 0 00-.0785-.037 19.7363 19.7363 0 00-4.8852 1.515.0699.0699 0 00-.0321.0277C.5334 9.0458-.319 13.5799.0992 18.0578a.0824.0824 0 00.0312.0561c2.0528 1.5076 4.0413 2.4228 5.9929 3.0294a.0777.0777 0 00.0842-.0276c.4616-.6304.8731-1.2952 1.226-1.9942a.076.076 0 00-.0416-.1057c-.6528-.2476-1.2743-.5495-1.8722-.8923a.077.077 0 01-.0076-.1277c.1258-.0943.2517-.1923.3718-.2914a.0743.0743 0 01.0776-.0105c3.9278 1.7933 8.18 1.7933 12.0614 0a.0739.0739 0 01.0785.0095c.1202.099.246.1981.3728.2924a.077.077 0 01-.0066.1276 12.2986 12.2986 0 01-1.873.8914.0766.0766 0 00-.0407.1067c.3604.698.7719 1.3628 1.225 1.9932a.076.076 0 00.0842.0286c1.961-.6067 3.9495-1.5219 6.0023-3.0294a.077.077 0 00.0313-.0552c.5004-5.177-.8382-9.6739-3.5485-13.6604a.061.061 0 00-.0312-.0286zM8.02 15.3312c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9555-2.4189 2.157-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.9555 2.4189-2.1569 2.4189zm7.9748 0c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9554-2.4189 2.1569-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.946 2.4189-2.1568 2.4189z";
        public const string GitHub = "M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12z";

        /// <summary>Reads M m C c A a Z z, all that the two marks use. Their arcs are nearly straight, so they become lines.</summary>
        public static GraphicsPath Path(string s)
        {
            var p = new GraphicsPath();
            int i = 0;
            Action skip = () => { while (i < s.Length && (s[i] == ' ' || s[i] == ',')) i++; };
            Func<float> num = () =>
            {
                skip();
                int from = i; bool dot = false;
                if (i < s.Length && s[i] == '-') i++;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' && !dot)) { dot |= s[i] == '.'; i++; }
                return float.Parse(s.Substring(from, i - from), CultureInfo.InvariantCulture);
            };
            float x = 0, y = 0; char c = ' ';
            for (;;)
            {
                skip();
                if (i >= s.Length) return p;
                if (char.IsLetter(s[i])) c = s[i++];
                float ox = char.IsLower(c) ? x : 0, oy = char.IsLower(c) ? y : 0;
                switch (char.ToUpperInvariant(c))
                {
                    case 'Z': p.CloseFigure(); break;
                    case 'M': x = ox + num(); y = oy + num(); p.StartFigure(); break;
                    case 'C':
                        var v = new float[6];
                        for (int n = 0; n < 6; n++) v[n] = (n % 2 == 1 ? oy : ox) + num();
                        p.AddBezier(x, y, v[0], v[1], v[2], v[3], v[4], v[5]); x = v[4]; y = v[5];
                        break;
                    case 'A':
                        num(); num(); num(); skip(); i++; skip(); i++; // radii, turn and the two flags
                        float a = ox + num(), b = oy + num();
                        p.AddLine(x, y, a, b); x = a; y = b;
                        break;
                    default: return p;
                }
            }
        }
    }

    /// <summary>A tinted glass pill with a brand mark and its name, the two centred as one block.</summary>
    class LinkButton : Button
    {
        readonly string mark;
        readonly Color tint;
        readonly float k;
        public Action<Graphics> Under;
        bool hot, pressed;

        public LinkButton(string text, string mark, Color tint, float scale)
        {
            Text = text; this.mark = mark; this.tint = tint; k = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        /// <summary>Where the middle of a capital letter really lands below the drawing point.</summary>
        static float CapMiddle(Font font)
        {
            int n = (int)(font.Size * 2) + 16, top = -1, bottom = 0;
            using (var bitmap = new Bitmap(n, n))
            {
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.DrawString("\u041d", font, Brushes.White, new PointF(4, 4), StringFormat.GenericTypographic);
                }
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        if (bitmap.GetPixel(x, y).A > 100) { if (top < 0) top = y; bottom = y + 1; break; }
            }
            return top < 0 ? font.Size * 0.65f : (top + bottom) / 2f - 4;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState state = g.Save();
            g.TranslateTransform(-Left, -Top);
            Under(g); // the window shows behind the rounded corners
            g.Restore(state);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float inset = pressed ? 1.5f * k : 0, w = Width - inset * 2, h = Height - inset * 2, r = h / 2;
            using (var path = Shape.Round(inset + 0.5f, inset + 0.5f, w - 1, h - 1, r))
            using (var brush = new LinearGradientBrush(new RectangleF(0, -1, Width, Height + 2),
                Color.FromArgb(hot ? 235 : 165, tint), Color.FromArgb(hot ? 190 : 110, tint), 90f)) g.FillPath(brush, path);
            Shape.Rim(g, inset, inset, w, h, r, hot ? 230 : 130);
            if (Focused && ShowFocusCues)
                using (var path = Shape.Round(4 * k, 4 * k, Width - 8 * k, Height - 8 * k, r))
                using (var pen = new Pen(Color.White)) g.DrawPath(pen, path);

            float icon = 20 * k, gap = 9 * k, cy = Height / 2f;
            var ink = Color.FromArgb(250, 248, 244);
            using (var font = new Font("Bahnschrift", 16 * k, GraphicsUnit.Pixel))
            using (var white = new SolidBrush(ink))
            using (var shape = Marks.Path(mark))
            {
                float word = g.MeasureString(Text, font, PointF.Empty, StringFormat.GenericTypographic).Width;
                float left = (Width - icon - gap - word) / 2;
                RectangleF box;
                using (var flat = (GraphicsPath)shape.Clone()) { flat.Flatten(); box = flat.GetBounds(); }
                float scale = icon / Math.Max(box.Width, box.Height);
                using (var m = new Matrix())
                {
                    m.Translate(left + icon / 2, cy);
                    m.Scale(scale, scale);
                    m.Translate(-box.X - box.Width / 2, -box.Y - box.Height / 2);
                    shape.Transform(m);
                }
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.FillPath(white, shape);
                g.PixelOffsetMode = PixelOffsetMode.Default;
                g.DrawString(Text, font, white, new PointF((float)Math.Round(left + icon + gap), (float)Math.Round(cy - CapMiddle(font))),
                    StringFormat.GenericTypographic);
            }
        }
    }
}
