using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FoxVisuals
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool first;
            using (var one = new Mutex(true, "Local\\ReraVisual_window", out first))
            {
                if (!first) return;
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.Run(new MainWindow());
                GC.KeepAlive(one);
            }
        }

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    }

    /// <summary>Rounded shapes for the launcher window.</summary>
    static class Shape
    {
        public static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(r * 2, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Glass edge: brighter at the top left and bottom right.</summary>
        public static void Rim(Graphics g, float x, float y, float w, float h, float r, int power)
        {
            using (var path = Round(x + 0.5f, y + 0.5f, w - 1, h - 1, r))
            using (var brush = new LinearGradientBrush(new RectangleF(x - 1, y - 1, w + 2, h + 2), Color.White, Color.White, 55f))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Color.FromArgb(power, 255, 255, 255), Color.FromArgb(power / 6, 255, 255, 255), Color.FromArgb(power / 8, 255, 255, 255), Color.FromArgb(power / 2, 255, 255, 255) },
                    Positions = new[] { 0f, 0.4f, 0.7f, 1f }
                };
                using (var pen = new Pen(brush, 1.3f)) g.DrawPath(pen, path);
            }
        }
    }

    class GlassButton : Button
    {
        public Color From, To, Ink;
        public Action<Graphics> Under;
        bool hot, pressed;

        public GlassButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState state = g.Save();
            g.TranslateTransform(-Left, -Top);
            Under(g); // the window shows behind the rounded corners
            g.Restore(state);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float inset = pressed && Enabled ? 2 : 0, w = Width - inset * 2, h = Height - inset * 2, r = h / 2;
            Color a = Enabled ? From : Color.FromArgb(34, 255, 255, 255), b = Enabled ? To : a;
            using (var path = Shape.Round(inset + 0.5f, inset + 0.5f, w - 1, h - 1, r))
            using (var brush = new LinearGradientBrush(new RectangleF(0, 0, Width, Height), a, b, 0f)) g.FillPath(brush, path);
            using (var path = Shape.Round(inset + r * 0.42f, inset + 2, w - r * 0.84f, h * 0.46f, h * 0.23f))
            using (var brush = new LinearGradientBrush(new RectangleF(0, inset, Width, h * 0.5f + 2), Color.FromArgb(hot && Enabled ? 120 : 76, 255, 255, 255), Color.FromArgb(6, 255, 255, 255), 90f))
                if (Enabled) g.FillPath(brush, path);
            Shape.Rim(g, inset, inset, w, h, r, Enabled ? 220 : 90);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Ink : Color.FromArgb(150, 152, 160),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>The window: warm blurred lights, a glass card, the logo and a button that attaches or removes the visuals, and our links.</summary>
    class MainWindow : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        static readonly Color Back = Color.FromArgb(17, 18, 22), Ink = Color.FromArgb(250, 248, 244), Muted = Color.FromArgb(196, 198, 205),
            Sun = Color.FromArgb(255, 176, 58), Dusk = Color.FromArgb(255, 56, 124);

        readonly float k;
        readonly Font big, normal, small;
        readonly Image logo;
        readonly GlassButton button = new GlassButton();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1000 };
        int game;
        bool connected, busy, closing, quit;
        string error;

        public MainWindow()
        {
            using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
            big = MakeFont(30); normal = MakeFont(19); small = MakeFont(15);
            Text = "Rera Visual";
            logo = Image.FromStream(typeof(MainWindow).Assembly.GetManifestResourceStream("logo.png")); // the image needs the stream alive
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(P(460), P(424));
            BackColor = Back;
            DoubleBuffered = true;

            button.SetBounds(P(40), P(334), P(380), P(50));
            button.Under = Scenery;
            button.Font = normal;
            button.Click += OnButton;
            Controls.Add(button);

            // our links: two pills of one size above the main button, together as wide as it is
            AddLink(new LinkButton("Discord", Marks.Discord, Color.FromArgb(88, 101, 242), k), P(40), Links.OpenDiscord);
            AddLink(new LinkButton("GitHub", Marks.GitHub, Color.FromArgb(62, 66, 78), k), P(234), Links.OpenGitHub);

            timer.Tick += delegate { RefreshState(); };
            timer.Start();
            RefreshState();
        }

        void AddLink(LinkButton link, int x, Action open)
        {
            link.SetBounds(x, P(284), P(186), P(40));
            link.Under = Scenery;
            link.Click += delegate { open(); };
            Controls.Add(link);
        }

        void RefreshState()
        {
            if (busy) return;
            int pid = Injector.FindGame();
            if (pid != game) error = null;
            game = pid;
            connected = pid != 0 && Injector.IsConnected(pid);
            button.Enabled = pid != 0;
            button.Text = connected ? "Убрать визуалы из игры" : "Подключить к игре";
            button.From = connected ? Color.FromArgb(56, 255, 255, 255) : Sun;
            button.To = connected ? button.From : Dusk;
            button.Ink = connected ? Ink : Color.FromArgb(38, 18, 14);
            Invalidate(true);
        }

        async void OnButton(object sender, EventArgs e)
        {
            int pid = game;
            bool leave = connected;
            busy = true;
            error = null;
            button.Enabled = false;
            button.Text = leave ? "Убираю…" : "Подключаю…";
            try
            {
                await Task.Run(() => { if (leave) Injector.Disconnect(pid); else Injector.Connect(pid, Application.ExecutablePath); });
            }
            catch (UserError x) { error = x.Message; }
            catch (Exception x) { error = "Непредвиденная ошибка: " + x.Message; }
            busy = false;
            RefreshState();
            if (!leave && error == null) Links.FirstConnect();
            if (closing) Close(); // the window was closed while connecting
        }

        /// <summary>Closing the window takes the visuals out of the game first.</summary>
        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (quit || e.CloseReason == CloseReason.WindowsShutDown) return;
            if (busy) { e.Cancel = closing = true; return; }
            int pid = Injector.FindGame();
            if (pid == 0 || !Injector.IsConnected(pid)) return;
            e.Cancel = busy = true;
            button.Enabled = false;
            button.Text = "Убираю визуалы…";
            try { await Task.Run(() => Injector.Disconnect(pid)); }
            catch (UserError) { /* the game is stuck: close anyway, the visuals leave on its next tick */ }
            quit = true;
            Close();
        }

        int P(float value) { return (int)Math.Round(value * k); }

        Font MakeFont(float size)
        {
            var font = new Font("Bahnschrift", size * k, GraphicsUnit.Pixel);
            return font.Name == "Bahnschrift" ? font : new Font("Segoe UI", size * k, GraphicsUnit.Pixel);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int on = 1;
            DwmSetWindowAttribute(Handle, 20, ref on, 4); // dark title bar, ignored by old Windows
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); }

        /// <summary>Window background: a warm sunset blurred into spots of light and a glass card.</summary>
        void Scenery(Graphics g)
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(Back)) g.FillRectangle(brush, 0, 0, w, h);
            Light(g, w * 0.86f, h * 0.05f, w * 0.62f, Color.FromArgb(235, 255, 150, 48));
            Light(g, w * 0.08f, h * 0.30f, w * 0.52f, Color.FromArgb(200, 238, 44, 96));
            Light(g, w * 0.92f, h * 1.02f, w * 0.60f, Color.FromArgb(170, 240, 60, 72));
            Light(g, w * 0.30f, h * 1.10f, w * 0.40f, Color.FromArgb(120, 255, 170, 60));
            float x = P(18), y = P(156), cw = w - P(36), ch = h - P(174), r = P(34);
            for (int i = 6; i > 0; i--)
                using (var path = Shape.Round(x - i, y - i + P(3), cw + i * 2, ch + i * 2, r + i))
                using (var shade = new SolidBrush(Color.FromArgb(9, 0, 0, 0))) g.FillPath(shade, path);
            using (var path = Shape.Round(x, y, cw, ch, r))
            using (var glass = new LinearGradientBrush(new RectangleF(x, y, cw, ch), Color.FromArgb(158, 22, 22, 27), Color.FromArgb(188, 13, 14, 18), 90f)) g.FillPath(glass, path);
            Shape.Rim(g, x, y, cw, ch, r, 210);
        }

        static void Light(Graphics g, float x, float y, float r, Color color)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x - r, y - r, r * 2, r * 2);
                using (var brush = new PathGradientBrush(path) { CenterColor = color, SurroundColors = new[] { Color.FromArgb(0, color) } })
                {
                    brush.SetSigmaBellShape(1f);
                    g.FillPath(brush, path);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Scenery(g);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(logo, P(24), P(8), P(132) * logo.Width / logo.Height, P(132));
            g.PixelOffsetMode = PixelOffsetMode.Default;
            Write(g, "Rera Visual", big, Color.White, P(164), P(40), P(280), P(44));
            Write(g, "Визуалы для Terraria 1.4.6.2", small, Color.FromArgb(255, 238, 226), P(166), P(80), P(280), P(24));

            Color dot = game == 0 ? Color.FromArgb(150, 152, 160) : connected ? Color.FromArgb(150, 214, 110) : Sun;
            using (var brush = new SolidBrush(dot)) g.FillEllipse(brush, P(42), P(185), P(11), P(11));
            Write(g, game == 0 ? "Игра не запущена" : connected ? "Визуалы в игре" : "Игра найдена", normal, Ink, P(62), P(178), P(360), P(28));
            Write(g, error ?? (game == 0 ? "Запусти Terraria как обычно и дождись главного меню. Программа найдёт её сама."
                    : connected ? "Insert или своя клавиша открывает меню. Кнопка ниже убирает визуалы, игра продолжает работать. Если закрыть это окно, они тоже уберутся."
                    : "Дождись главного меню и нажми кнопку: визуалы подключатся к уже запущенной игре."),
                small, error != null ? Color.FromArgb(255, 150, 130) : Muted, P(42), P(216), P(378), P(64));
        }

        static void Write(Graphics g, string text, Font font, Color color, int x, int y, int w, int h)
        {
            TextRenderer.DrawText(g, text, font, new Rectangle(x, y, w, h), color, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }
}
