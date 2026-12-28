// The Rera look: the glass renderer's companions (theme, icons, logo, clipping).
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;

namespace FoxVisuals
{
    static class Game
    {
        public static int ScreenWidth = 1280, ScreenHeight = 720;
    }

    static class Icons
    {
        public const char Person = '\uf007', Target = '\uf05b', Panels = '\uf009', Eye = '\uf06e', Snow = '\uf2dc', Moon = '\uf186',
            Magic = '\uf0d0', Star = '\uf005', Close = '\uf00d', Up = '\uf077', DownArrow = '\uf078', Disk = '\uf0c7', Undo = '\uf0e2', Bolt = '\uf0e7';

        public static readonly char[] All = { Person, Target, Panels, Eye, Snow, Moon, Magic, Star, Close, Up, DownArrow, Disk, Undo, Bolt };
    }

    static class RgbXna
    {
        public static Microsoft.Xna.Framework.Color Xna(this Rgb c) { return new Microsoft.Xna.Framework.Color((int)c.R, (int)c.G, (int)c.B); }
    }

    class Palette
    {
        public string Name;
        public Rgb From, To;
        public bool Rainbow;
    }

    static class Theme
    {
        public static readonly Rgb Text = new Rgb(255, 250, 244), Muted = new Rgb(216, 217, 222), Black = new Rgb(0, 0, 0);
        public static readonly Rgb Night = new Rgb(13, 14, 18), White = new Rgb(255, 255, 255);

        public static readonly Palette[] Palettes =
        {
            Make("Закат", 255, 176, 58, 255, 56, 124), Make("Агава", 206, 255, 84, 18, 196, 146), Make("Лёд", 236, 246, 255, 104, 160, 255),
            new Palette { Name = "Радуга", Rainbow = true },
            Make("Сакура", 255, 214, 232, 255, 104, 172), Make("Океан", 96, 240, 255, 24, 104, 255), Make("Огонь", 255, 226, 70, 255, 48, 20), Make("Изумруд", 150, 255, 176, 0, 176, 92),
            Make("Аметист", 226, 170, 255, 122, 66, 255), Make("Золото", 255, 238, 160, 226, 152, 30), Make("Неон", 40, 246, 255, 255, 40, 214), Make("Мята", 224, 255, 240, 96, 226, 196),
            Make("Кровь", 255, 104, 92, 176, 10, 34), Make("Серебро", 255, 255, 255, 150, 160, 178), Make("Космос", 126, 132, 255, 232, 78, 200),
        };

        static Palette Make(string name, int r, int g, int b, int r2, int g2, int b2)
        {
            return new Palette { Name = name, From = new Rgb(r, g, b), To = new Rgb(r2, g2, b2) };
        }

        static float phase;
        public static float Dark = 1, Bend = 1, Light = 1, Shine = 1;

        public static Palette Current { get { return Palettes[Math.Max(0, Math.Min(Palettes.Length - 1, Config.Palette))]; } }

        public static void Update(float dt)
        {
            phase = (phase + dt) % 6000;
            Dark = 0.35f + 0.65f * Config.Opacity * 1.06f;
        }

        public static Rgb Deep { get { return Rgb.Mix(new Rgb(15, 16, 20), Accent(1), 0.05f); } }

        /// <summary>Text on top of the bright fill: white on dark colours.</summary>
        public static Rgb Ink
        {
            get
            {
                Rgb c = Accent(0.5f);
                return c.R * 0.3f + c.G * 0.59f + c.B * 0.11f < 88 ? White : new Rgb(28, 20, 22);
            }
        }

        public static Rgb Hue(double h) { return new Rgb(Channel(h, 5), Channel(h, 3), Channel(h, 1)); }

        static float Channel(double h, int offset)
        {
            double k = (offset + h * 6) % 6;
            return (float)(255 * (1 - 0.65 * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k)))));
        }

        public static Rgb Accent(float t)
        {
            Palette now = Current;
            return now.Rainbow ? Hue((t + phase * 0.15) % 1) : Rgb.Mix(now.From, now.To, t);
        }

        public static Rgb Mixed(float t, float share) { return Rgb.Mix(Night, Accent(t), Math.Min(1, share)); }

        /// <summary>Glass panel: shadow, blurred game frame, a light tint and a rim highlight.</summary>
        public static void Glass(float x, float y, float w, float h, float r)
        {
            float k = Draw.S;
            Draw.Shadow(x, y, w, h, r, 20 * k, 8 * k, Black.A(80));
            Draw.Glass(x, y, w, h, r, 20 * k * Bend);
            Draw.Round(x, y, w, h, r, r, r, r, Mixed(0, 0.3f).A(112 * Dark), Night.A(128 * Dark), Night.A(140 * Dark), Mixed(1, 0.34f).A(124 * Dark));
            Draw.Rim(x, y, w, h, r, 0.85f);
        }
    }

    static unsafe partial class Draw
    {
        // ---- logo
        static IntPtr logo;
        static bool logoTried;
        static float logoRatio = 1;

        static void LoadLogo()
        {
            using (var stream = typeof(Draw).Assembly.GetManifestResourceStream("logo.png"))
            using (var bitmap = new Bitmap(stream))
            {
                int w = bitmap.Width, h = bitmap.Height;
                logoRatio = w / (float)h;
                if (Method<FnTexture>(device, 23)(device, w, h, 0, 0x400, 21, 1, out logo, IntPtr.Zero) != 0) { logo = IntPtr.Zero; return; }
                int* locked = stackalloc int[2];
                if (Method<FnLock>(logo, 19)(logo, 0, locked, IntPtr.Zero, 0) != 0) { Release(logo); logo = IntPtr.Zero; return; }
                BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                for (int y = 0; y < h; y++)
                {
                    uint* from = (uint*)((byte*)data.Scan0 + y * data.Stride), to = (uint*)((byte*)locked[1] + y * locked[0]);
                    for (int x = 0; x < w; x++) to[x] = from[x] >> 24 < 8 ? 0x00B8BEC8 : from[x]; // no dark fringe
                }
                bitmap.UnlockBits(data);
                Method<Fn1>(logo, 20)(logo, IntPtr.Zero);
            }
        }

        /// <summary>Logo of height h centred on the point.</summary>
        public static void Logo(float x, float y, float h, float alpha)
        {
            if (logo == IntPtr.Zero) return;
            float w = h * logoRatio;
            uint c = (uint)(255 * alpha) << 24 | 0x00FFFFFF;
            x -= w / 2; y -= h / 2;
            Use(Paper.Logo);
            Push(x, y, c, 0, 0); Push(x + w, y, c, 1, 0); Push(x + w, y + h, c, 1, 1);
            Push(x, y, c, 0, 0); Push(x + w, y + h, c, 1, 1); Push(x, y + h, c, 0, 1);
            Use(Paper.Atlas);
        }

        // ---- clipping (the scrolling menu page)
        [StructLayout(LayoutKind.Sequential)]
        struct Box { public int Left, Top, Right, Bottom; }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnRect(IntPtr self, ref Box rect);

        static readonly System.Collections.Generic.List<Box> boxes = new System.Collections.Generic.List<Box>();
        static int clipNow = -1;

        public static void Clip(float x, float y, float w, float h)
        {
            float x2 = x + w, y2 = y + h;
            if (Zoom != 1)
            {
                x = (x - ZoomX) * Zoom + ZoomX; y = (y - ZoomY) * Zoom + ZoomY;
                x2 = (x2 - ZoomX) * Zoom + ZoomX; y2 = (y2 - ZoomY) * Zoom + ZoomY;
            }
            var b = new Box { Left = Math.Max(0, (int)x), Top = Math.Max(0, (int)y), Right = Math.Min(Game.ScreenWidth, (int)x2), Bottom = Math.Min(Game.ScreenHeight, (int)y2) };
            if (b.Right < b.Left) b.Right = b.Left;
            if (b.Bottom < b.Top) b.Bottom = b.Top;
            boxes.Add(b);
            clipNow = boxes.Count - 1;
            Use(Paper.Atlas);
        }

        public static void Unclip() { clipNow = -1; Use(Paper.Atlas); }

        static void ApplyClip(int clip)
        {
            State(174, clip >= 0 ? 1 : 0);
            if (clip < 0) return;
            Box b = boxes[clip];
            Method<FnRect>(device, 75)(device, ref b);
        }

        // ---- XNA glue
        static IntPtr xnaDevice;
        static GraphicsDevice hooked;

        /// <summary>Draws one layer with the glass renderer. Call with no SpriteBatch open.</summary>
        public static void Present(GraphicsDevice gd, Action paint)
        {
            if (!ReferenceEquals(hooked, gd))
            {
                hooked = gd;
                // default-pool render targets must be gone before the device is reset
                gd.DeviceResetting += (s, e) => ReleaseResources();
            }
            FieldInfo field = typeof(GraphicsDevice).GetField("pComPtr", BindingFlags.NonPublic | BindingFlags.Instance);
            IntPtr dev = (IntPtr)Pointer.Unbox(field.GetValue(gd));
            if (dev == IntPtr.Zero) return;
            if (dev != xnaDevice) { if (xnaDevice != IntPtr.Zero) ReleaseResources(); xnaDevice = dev; }

            Game.ScreenWidth = gd.PresentationParameters.BackBufferWidth;
            Game.ScreenHeight = gd.PresentationParameters.BackBufferHeight;
            boxes.Clear();
            clipNow = -1;

            // XNA is inside BeginScene here, the renderer opens its own scene
            bool ended = Method<Fn0>(dev, 42)(dev) == 0;
            try { Frame(dev, paint); }
            finally { if (ended) Method<Fn0>(dev, 41)(dev); }
        }
    }
}
