using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace FoxVisuals
{
    struct Rgb
    {
        public float R, G, B;
        public Rgb(float r, float g, float b) { R = r; G = g; B = b; }

        public static Rgb Mix(Rgb a, Rgb b, float t)
        {
            return new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        public uint A(float alpha)
        {
            uint a = (uint)Math.Max(0, Math.Min(255, alpha));
            return a << 24 | (uint)R << 16 | (uint)G << 8 | (uint)B;
        }

        public static Rgb operator *(Rgb c, float k)
        {
            return new Rgb(Math.Min(255, c.R * k), Math.Min(255, c.G * k), Math.Min(255, c.B * k));
        }

        public uint Solid { get { return A(255); } }
    }

    /// <summary>Рисует фигуры и текст через Direct3D 9 одним пакетом треугольников.</summary>
    static unsafe partial class Draw
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex { public float X, Y, Z, W; public uint Color; public float U, V; }

        class Glyph { public float U0, V0, U1, V1, W, H, Advance, Left, Right, Top, Bottom; }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn0(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn1(IntPtr self, IntPtr a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn2(IntPtr self, IntPtr a, IntPtr b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn3(IntPtr self, IntPtr a, IntPtr b, IntPtr c);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fn4(IntPtr self, IntPtr a, IntPtr b, IntPtr c, IntPtr d);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnOut(IntPtr self, int a, out IntPtr result);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnBackBuffer(IntPtr self, int chain, int index, int type, out IntPtr result);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnTexture(IntPtr self, int w, int h, int levels, int usage, int format, int pool, out IntPtr texture, IntPtr shared);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnLock(IntPtr self, int level, int* locked, IntPtr rect, int flags);

        // Функции одного и того же адреса превращаем в делегат один раз.
        static readonly Dictionary<IntPtr, Delegate> cache = new Dictionary<IntPtr, Delegate>();

        static T Method<T>(IntPtr obj, int index) where T : class
        {
            IntPtr address = ((IntPtr**)obj)[0][index];
            Delegate d;
            if (!cache.TryGetValue(address, out d) || !(d is T))
            {
                d = Marshal.GetDelegateForFunctionPointer(address, typeof(T));
                cache[address] = d;
            }
            return d as T;
        }

        /// <summary>Прибавка к размеру: жирный текст и значки.</summary>
        public const int Bold = 1000, Icon = 2000;
        static readonly int[] FontSizes = { 14, 15, 17, Bold + 15, Bold + 17, Bold + 22, Bold + 34, Icon + 16, Icon + 20, Icon + 26 };
        static int atlasSize;
        static PrivateFontCollection iconFont;
        static readonly Dictionary<int, Dictionary<char, Glyph>> fonts = new Dictionary<int, Dictionary<char, Glyph>>();
        static IntPtr device, atlas;
        static float atlasScale;
        static int capacity = 60000, count;
        static Vertex* vertices = (Vertex*)Marshal.AllocHGlobal(60000 * sizeof(Vertex));
        static float White { get { return 2.5f / atlasSize; } }

        /// <summary>Общая прозрачность и масштаб, нужны для плавного появления.</summary>
        public static float Alpha = 1, Zoom = 1, ZoomX, ZoomY;

        /// <summary>Масштаб интерфейса от высоты экрана.</summary>
        public static float S = 1;

        // ---- кадр

        static void State(int state, int value) { Method<Fn2>(device, 57)(device, (IntPtr)state, (IntPtr)value); }
        static void Stage(int stage, int type, int value) { Method<Fn3>(device, 67)(device, (IntPtr)stage, (IntPtr)type, (IntPtr)value); }
        static void Sampler(int type, int value) { Method<Fn3>(device, 69)(device, IntPtr.Zero, (IntPtr)type, (IntPtr)value); }
        static void Release(IntPtr obj) { if (obj != IntPtr.Zero) Method<Fn0>(obj, 2)(obj); }

        /// <summary>Рисует кадр поверх игры и возвращает все состояния Direct3D как были.</summary>
        public static void Frame(IntPtr dev, Action paint)
        {
            device = dev;
            if (Method<Fn0>(dev, 3)(dev) != 0) { ReleaseTargets(); return; } // устройство потеряно, например игра свёрнута
            S = Math.Max(0.8f, Math.Min(2.2f, Game.ScreenHeight / 1080f));
            S = Math.Max(0.6f, Math.Min(S, Math.Min((Game.ScreenWidth - 16) / 860f, (Game.ScreenHeight - 16) / 640f)));
            if (atlas == IntPtr.Zero || atlasScale != S) BuildAtlas();
            if (atlas == IntPtr.Zero) return;
            if (logo == IntPtr.Zero && !logoTried) { logoTried = true; LoadLogo(); }

            count = 0;
            segments.Clear();
            Use(Paper.Atlas);
            Alpha = Zoom = 1;
            paint();
            if (count == 0) return;

            IntPtr block, target, back, depth = IntPtr.Zero;
            if (Method<FnOut>(dev, 59)(dev, 1, out block) != 0) return;
            Method<FnOut>(dev, 38)(dev, 0, out target);
            Method<Fn1>(dev, 40)(dev, (IntPtr)(&depth));
            Method<Fn1>(dev, 39)(dev, IntPtr.Zero); // глубина от игры может не подойти к нашим текстурам
            if (Method<FnBackBuffer>(dev, 18)(dev, 0, 0, 0, out back) == 0)
            {
                Method<Fn2>(dev, 37)(dev, IntPtr.Zero, back);
                if (Method<Fn0>(dev, 41)(dev) == 0)
                {
                    Render(back);
                    Method<Fn0>(dev, 42)(dev);
                }
            }
            if (target != IntPtr.Zero) Method<Fn2>(dev, 37)(dev, IntPtr.Zero, target);
            if (depth != IntPtr.Zero) Method<Fn1>(dev, 39)(dev, depth);
            Method<Fn0>(block, 5)(block); // после смены цели, потому что она сбрасывает область вывода
            Release(block);
            Release(target);
            Release(back);
            Release(depth);
        }

        static void Setup()
        {
            Method<Fn1>(device, 92)(device, IntPtr.Zero);
            Method<Fn1>(device, 107)(device, IntPtr.Zero);
            Method<Fn1>(device, 89)(device, (IntPtr)0x144);
            Method<Fn2>(device, 65)(device, IntPtr.Zero, atlas);
            State(7, 0); State(8, 3); State(9, 2); State(14, 0); State(15, 0); State(19, 5); State(20, 6); State(22, 1);
            State(27, 1); State(28, 0); State(52, 0); State(137, 0); State(152, 0); State(168, 15); State(171, 1);
            State(174, 0); State(194, 0); State(206, 0);
            Stage(0, 1, 4); Stage(0, 2, 2); Stage(0, 3, 0); Stage(0, 4, 4); Stage(0, 5, 2); Stage(0, 6, 0); Stage(0, 11, 0); Stage(0, 24, 0);
            Stage(1, 1, 1); Stage(1, 4, 1);
            Sampler(1, 3); Sampler(2, 3); Sampler(5, 2); Sampler(6, 2); Sampler(7, 0); Sampler(11, 0);
        }

        public static void ReleaseResources()
        {
            Release(atlas);
            atlas = IntPtr.Zero;
            ReleaseTargets();
            Release(logo);
            logo = IntPtr.Zero;
            logoTried = false;
            glassFailed = false;
        }

        // ---- шрифт

        static void BuildAtlas()
        {
            ReleaseResources();
            fonts.Clear();
            var chars = new List<char>();
            for (char c = ' '; c <= '~'; c++) chars.Add(c);
            for (char c = 'А'; c <= 'я'; c++) chars.Add(c);
            foreach (char c in "ЁёІіЇїЄєҐґ«»…") chars.Add(c);
            LoadIcons();
            if (S > 0.9f) atlasSize = 2048;
            else atlasSize = 1024;

            using (var bitmap = new Bitmap(atlasSize, atlasSize, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bitmap))
            using (var format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.FillRectangle(Brushes.White, 0, 0, 6, 6); // белое пятно для фигур без текстуры
                int x = 8, y = 0, line = 0;
                foreach (int size in FontSizes)
                {
                    var glyphs = new Dictionary<char, Glyph>();
                    using (var font = MakeFont(size))
                        foreach (char c in size > Icon ? (IEnumerable<char>)Icons.All : chars)
                        {
                            SizeF m = g.MeasureString(c.ToString(), font, PointF.Empty, format);
                            int w = (int)Math.Ceiling(m.Width) + 4, h = (int)Math.Ceiling(m.Height) + 2;
                            if (x + w > atlasSize) { x = 0; y += line + 5; line = 0; }
                            if (y < 8 && x < 8) x = 8;
                            line = Math.Max(line, h);
                            g.DrawString(c.ToString(), font, Brushes.White, x + 2, y, format);
                            glyphs[c] = new Glyph
                            {
                                U0 = x / (float)atlasSize, V0 = y / (float)atlasSize,
                                U1 = (x + w) / (float)atlasSize, V1 = (y + h) / (float)atlasSize,
                                W = w, H = h, Advance = m.Width
                            };
                            x += w + 1;
                        }
                    fonts[size] = glyphs;
                }
                g.Flush();
                Measure(bitmap);
                if (y + line > atlasSize) Log.Write("font texture is too small: " + (y + line));
                Upload(bitmap);
            }
            atlasScale = S;
        }

        static readonly Dictionary<int, float> capMiddle = new Dictionary<int, float>();

        /// <summary>
        /// Finds the painted part of every glyph. The font's line box has uneven empty space above and below the letters,
        /// so centring by it leaves text and icons off centre; the painted pixels do not.
        /// </summary>
        static void Measure(Bitmap bitmap)
        {
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, atlasSize, atlasSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            foreach (int size in FontSizes)
                foreach (char c in new List<char>(fonts[size].Keys))
                {
                    Glyph g = fonts[size][c];
                    int x0 = (int)Math.Round(g.U0 * atlasSize), y0 = (int)Math.Round(g.V0 * atlasSize);
                    int left = (int)g.W, right = 0, top = (int)g.H, bottom = 0;
                    for (int y = 0; y < g.H && y0 + y < atlasSize; y++)
                    {
                        uint* row = (uint*)((byte*)data.Scan0 + (y0 + y) * data.Stride) + x0;
                        for (int x = 0; x < g.W && x0 + x < atlasSize; x++)
                        {
                            if (row[x] >> 24 < 96) continue;
                            left = Math.Min(left, x); right = Math.Max(right, x + 1);
                            top = Math.Min(top, y); bottom = Math.Max(bottom, y + 1);
                        }
                    }
                    g.Left = left; g.Right = right; g.Top = top; g.Bottom = bottom;
                    fonts[size][c] = g;
                }
            bitmap.UnlockBits(data);
            capMiddle.Clear();
            foreach (int size in FontSizes)
                if (size < Icon) capMiddle[size] = (fonts[size]['Н'].Top + fonts[size]['Н'].Bottom) / 2;
        }

        /// <summary>Text whose capital letters are centred on the height cy.</summary>
        public static void TextMid(int size, float x, float cy, uint color, string text)
        {
            Text(size, x, cy - capMiddle[size], color, text);
        }

        /// <summary>Text centred on a point, both ways.</summary>
        public static void TextCenter(int size, float cx, float cy, uint color, string text)
        {
            TextMid(size, cx - TextWidth(size, text) / 2, cy, color, text);
        }

        static void LoadIcons()
        {
            if (iconFont != null) return;
            using (var stream = typeof(Draw).Assembly.GetManifestResourceStream("icons.ttf"))
            {
                var data = new byte[stream.Length];
                stream.Read(data, 0, data.Length);
                IntPtr memory = Marshal.AllocHGlobal(data.Length); // должна жить, пока живёт шрифт
                Marshal.Copy(data, 0, memory, data.Length);
                iconFont = new PrivateFontCollection();
                iconFont.AddMemoryFont(memory, data.Length);
            }
        }

        static Font MakeFont(int size)
        {
            float pixels = size % 1000 * S;
            if (size > Icon) return new Font(iconFont.Families[0], pixels, GraphicsUnit.Pixel);
            string name = size > Bold ? "Bahnschrift SemiBold" : "Bahnschrift";
            var font = new Font(name, pixels, GraphicsUnit.Pixel);
            if (font.Name == name) return font;
            font.Dispose();
            return new Font("Segoe UI", pixels, size > Bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        static void Upload(Bitmap bitmap)
        {
            IntPtr texture;
            // 21: A8R8G8B8, 1: управляемая память, переживает смену разрешения
            if (Method<FnTexture>(device, 23)(device, atlasSize, atlasSize, 1, 0, 21, 1, out texture, IntPtr.Zero) != 0)
            {
                Log.Write("font texture was not created");
                return;
            }
            int* locked = stackalloc int[2];
            if (Method<FnLock>(texture, 19)(texture, 0, locked, IntPtr.Zero, 0) != 0) { Release(texture); return; }
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, atlasSize, atlasSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < atlasSize; y++)
            {
                uint* from = (uint*)((byte*)data.Scan0 + y * data.Stride);
                uint* to = (uint*)((byte*)locked[1] + y * locked[0]);
                for (int x = 0; x < atlasSize; x++) to[x] = from[x] | 0x00FFFFFF;
            }
            bitmap.UnlockBits(data);
            Method<Fn1>(texture, 20)(texture, IntPtr.Zero);
            atlas = texture;
        }

        public static float TextWidth(int size, string text)
        {
            float w = 0;
            foreach (char c in text) { Glyph g; if (fonts[size].TryGetValue(c, out g)) w += g.Advance; }
            return w;
        }

        public static void Text(int size, float x, float y, uint color, string text)
        {
            float px = x;
            float py = (float)Math.Round(y);
            foreach (char c in text)
            {
                Glyph g;
                if (!fonts[size].TryGetValue(c, out g)) continue;
                float gx = (float)Math.Round(px) - 2;
                Push(gx, py, color, g.U0, g.V0); Push(gx + g.W, py, color, g.U1, g.V0); Push(gx + g.W, py + g.H, color, g.U1, g.V1);
                Push(gx, py, color, g.U0, g.V0); Push(gx + g.W, py + g.H, color, g.U1, g.V1); Push(gx, py + g.H, color, g.U0, g.V1);
                px += g.Advance;
            }
        }

        // ---- фигуры

        static void Push(float x, float y, uint color, float u, float v)
        {
            if (count == capacity)
            {
                capacity *= 2;
                vertices = (Vertex*)Marshal.ReAllocHGlobal((IntPtr)vertices, (IntPtr)(capacity * sizeof(Vertex)));
            }
            if (Zoom != 1) { x = (x - ZoomX) * Zoom + ZoomX; y = (y - ZoomY) * Zoom + ZoomY; }
            if (Alpha < 1) color = (uint)((color >> 24) * Alpha) << 24 | color & 0x00FFFFFF;
            // сдвиг на полпикселя нужен Direct3D 9, чтобы текст не размывался
            Vertex* p = vertices + count++;
            p->X = x - 0.5f; p->Y = y - 0.5f; p->Z = 0; p->W = 1; p->Color = color; p->U = u; p->V = v;
        }

        public static void Triangle(float x1, float y1, uint c1, float x2, float y2, uint c2, float x3, float y3, uint c3)
        {
            Push(x1, y1, c1, White, White); Push(x2, y2, c2, White, White); Push(x3, y3, c3, White, White);
        }

        public static void Quad(float x1, float y1, uint c1, float x2, float y2, uint c2, float x3, float y3, uint c3, float x4, float y4, uint c4)
        {
            Triangle(x1, y1, c1, x2, y2, c2, x3, y3, c3);
            Triangle(x1, y1, c1, x3, y3, c3, x4, y4, c4);
        }

        public static void Rect(float x, float y, float w, float h, uint c) { Gradient(x, y, w, h, c, c, c, c); }

        /// <summary>Цвета углов по часовой стрелке от левого верхнего.</summary>
        public static void Gradient(float x, float y, float w, float h, uint a, uint b, uint c, uint d)
        {
            Quad(x, y, a, x + w, y, b, x + w, y + h, c, x, y + h, d);
        }

        public static void Line(float x1, float y1, float x2, float y2, uint color, float width)
        {
            float dx = x2 - x1, dy = y2 - y1, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            float nx = -dy / len, ny = dx / len, inner = Math.Max(0, width / 2 - 0.5f), outer = inner + 1;
            uint clear = color & 0x00FFFFFF;
            // непрозрачная середина и мягкий край в один пиксель с каждой стороны
            Quad(x1 + nx * outer, y1 + ny * outer, clear, x2 + nx * outer, y2 + ny * outer, clear, x2 + nx * inner, y2 + ny * inner, color, x1 + nx * inner, y1 + ny * inner, color);
            if (inner > 0) Quad(x1 + nx * inner, y1 + ny * inner, color, x2 + nx * inner, y2 + ny * inner, color, x2 - nx * inner, y2 - ny * inner, color, x1 - nx * inner, y1 - ny * inner, color);
            Quad(x1 - nx * inner, y1 - ny * inner, color, x2 - nx * inner, y2 - ny * inner, color, x2 - nx * outer, y2 - ny * outer, clear, x1 - nx * outer, y1 - ny * outer, clear);
        }

        public static void Disc(float x, float y, float r, uint color)
        {
            int n = r < 6 ? 14 : r < 14 ? 22 : 40;
            uint clear = color & 0x00FFFFFF;
            float pc = 1, ps = 0, r2 = r + 1;
            for (int i = 1; i <= n; i++)
            {
                float c = (float)Math.Cos(i * 2 * Math.PI / n), s = (float)Math.Sin(i * 2 * Math.PI / n);
                Triangle(x, y, color, x + pc * r, y + ps * r, color, x + c * r, y + s * r, color);
                Quad(x + pc * r, y + ps * r, color, x + pc * r2, y + ps * r2, clear, x + c * r2, y + s * r2, clear, x + c * r, y + s * r, color);
                pc = c; ps = s;
            }
        }

        public static void Circle(float x, float y, float r, uint color, float width)
        {
            const int n = 40;
            float px = x + r, py = y;
            for (int i = 1; i <= n; i++)
            {
                float qx = x + r * (float)Math.Cos(i * 2 * Math.PI / n), qy = y + r * (float)Math.Sin(i * 2 * Math.PI / n);
                Line(px, py, qx, qy, color, width);
                px = qx; py = qy;
            }
        }

        /// <summary>Значок по центру точки.</summary>
        public static void IconAt(int size, float x, float y, uint color, char icon)
        {
            Glyph g = fonts[Icon + size][icon];
            Text(Icon + size, x + 2 - (g.Left + g.Right) / 2, y - (g.Top + g.Bottom) / 2, color, icon.ToString());
        }

        // Контур скруглённого прямоугольника: точки и направления наружу.
        const int Corner = 9;
        static readonly float[][] cosines = { Table(false, 4), Table(false, 6), Table(false, Corner) }, sines = { Table(true, 4), Table(true, 6), Table(true, Corner) };
        static int outline; // сколько точек в текущем контуре
        static readonly float[] ox = new float[Corner * 4], oy = new float[Corner * 4], nx = new float[Corner * 4], ny = new float[Corner * 4];

        static float[] Table(bool sine, int corner)
        {
            var t = new float[corner * 4];
            for (int k = 0; k < t.Length; k++)
            {
                double a = Math.PI + k / corner * Math.PI / 2 + k % corner * Math.PI / 2 / (corner - 1);
                t[k] = (float)(sine ? Math.Sin(a) : Math.Cos(a));
            }
            return t;
        }

        /// <summary>Насколько скруглять углы, 1: как задумано.</summary>
        public static float Rounding = 1;
        public static float Turn(float r) { return Rounding >= 1 ? r : Math.Max(Math.Min(r, 2 * S), r * Rounding); }

        static void Outline(float x, float y, float w, float h, float tl, float tr, float br, float bl)
        {
            if (Rounding < 1) { float side = Math.Min(w, h) / 2; tl = Turn(Math.Min(tl, side)); tr = Turn(Math.Min(tr, side)); br = Turn(Math.Min(br, side)); bl = Turn(Math.Min(bl, side)); }
            float most = Math.Min(Math.Max(Math.Max(tl, tr), Math.Max(br, bl)), Math.Min(w, h) / 2);
            int kind = most < 8 ? 0 : most < 22 ? 1 : 2, corner = kind == 0 ? 4 : kind == 1 ? 6 : Corner;
            float[] cos = cosines[kind], sin = sines[kind];
            outline = corner * 4;
            for (int q = 0; q < 4; q++)
            {
                float r = q == 0 ? tl : q == 1 ? tr : q == 2 ? br : bl;
                r = Math.Max(0.5f, Math.Min(r, Math.Min(w, h) / 2));
                float cx = q == 0 || q == 3 ? x + r : x + w - r, cy = q < 2 ? y + r : y + h - r;
                for (int i = 0; i < corner; i++)
                {
                    int k = q * corner + i;
                    nx[k] = cos[k]; ny[k] = sin[k];
                    ox[k] = cx + nx[k] * r; oy[k] = cy + ny[k] * r;
                }
            }
        }

        static uint Blend(uint a, uint b, float t)
        {
            uint result = 0;
            for (int s = 0; s < 32; s += 8)
            {
                float p = a >> s & 255, q = b >> s & 255;
                result |= (uint)(p + (q - p) * t) << s;
            }
            return result;
        }

        /// <summary>Полоса вдоль контура: от сдвига from до сдвига to.</summary>
        static void Band(float from, uint c1, float to, uint c2)
        {
            for (int i = 0; i < outline; i++)
            {
                int j = (i + 1) % outline;
                Quad(ox[i] + nx[i] * from, oy[i] + ny[i] * from, c1, ox[j] + nx[j] * from, oy[j] + ny[j] * from, c1,
                    ox[j] + nx[j] * to, oy[j] + ny[j] * to, c2, ox[i] + nx[i] * to, oy[i] + ny[i] * to, c2);
            }
        }

        static uint ColorAt(int i, float x, float y, float w, float h, uint a, uint b, uint c, uint d)
        {
            float u = Math.Max(0, Math.Min(1, (ox[i] - x) / w)), v = Math.Max(0, Math.Min(1, (oy[i] - y) / h));
            return Blend(Blend(a, b, u), Blend(d, c, u), v);
        }

        /// <summary>Скруглённый прямоугольник, цвета углов по часовой стрелке от левого верхнего.</summary>
        public static void Round(float x, float y, float w, float h, float tl, float tr, float br, float bl, uint a, uint b, uint c, uint d)
        {
            if (w <= 0 || h <= 0) return;
            Outline(x, y, w, h, tl, tr, br, bl);
            bool plain = a == b && b == c && c == d;
            float mx = x + w / 2, my = y + h / 2;
            uint middle = plain ? a : Blend(Blend(a, b, 0.5f), Blend(d, c, 0.5f), 0.5f);
            uint first = plain ? a : ColorAt(0, x, y, w, h, a, b, c, d), p = first;
            for (int i = 0; i < outline; i++)
            {
                int j = (i + 1) % outline;
                uint q = plain ? a : j == 0 ? first : ColorAt(j, x, y, w, h, a, b, c, d);
                Triangle(mx, my, middle, ox[i] - nx[i] * 0.5f, oy[i] - ny[i] * 0.5f, p, ox[j] - nx[j] * 0.5f, oy[j] - ny[j] * 0.5f, q);
                Quad(ox[i] - nx[i] * 0.5f, oy[i] - ny[i] * 0.5f, p, ox[j] - nx[j] * 0.5f, oy[j] - ny[j] * 0.5f, q,
                    ox[j] + nx[j] * 0.5f, oy[j] + ny[j] * 0.5f, q & 0x00FFFFFF, ox[i] + nx[i] * 0.5f, oy[i] + ny[i] * 0.5f, p & 0x00FFFFFF);
                p = q;
            }
        }

        public static void Round(float x, float y, float w, float h, float r, uint c) { Round(x, y, w, h, r, r, r, r, c, c, c, c); }
        public static void RoundH(float x, float y, float w, float h, float r, uint left, uint right) { Round(x, y, w, h, r, r, r, r, left, right, right, left); }
        public static void RoundV(float x, float y, float w, float h, float r, uint top, uint bottom) { Round(x, y, w, h, r, r, r, r, top, top, bottom, bottom); }

        public static void Border(float x, float y, float w, float h, float r, uint c, float width)
        {
            Outline(x, y, w, h, r, r, r, r);
            float half = Math.Max(0.5f, width / 2);
            Band(-half - 0.5f, c & 0x00FFFFFF, -half + 0.5f, c);
            if (half > 0.5f) Band(-half + 0.5f, c, half - 0.5f, c);
            Band(half - 0.5f, c, half + 0.5f, c & 0x00FFFFFF);
        }

        /// <summary>Тень: начинается от самого края и вытянута вниз.</summary>
        public static void Shadow(float x, float y, float w, float h, float r, float spread, float drop, uint c)
        {
            Outline(x, y, w, h, r, r, r, r);
            int steps = spread < 12 ? 3 : spread < 30 ? 5 : 8;
            for (int s = 0; s < steps; s++)
            {
                float p = s / (float)steps, q = (s + 1) / (float)steps;
                uint c1 = Fade(c, (1 - p) * (1 - p)), c2 = Fade(c, (1 - q) * (1 - q));
                for (int i = 0; i < outline; i++)
                {
                    int j = i + 1 == outline ? 0 : i + 1;
                    float e = spread + drop * ny[i], f = spread + drop * ny[j];
                    Quad(ox[i] + nx[i] * e * p, oy[i] + ny[i] * e * p, c1, ox[j] + nx[j] * f * p, oy[j] + ny[j] * f * p, c1,
                        ox[j] + nx[j] * f * q, oy[j] + ny[j] * f * q, c2, ox[i] + nx[i] * e * q, oy[i] + ny[i] * e * q, c2);
                }
            }
        }

        /// <summary>Мягкая тень или свечение вокруг скруглённого прямоугольника.</summary>
        public static void Halo(float x, float y, float w, float h, float r, float spread, uint c)
        {
            Outline(x, y, w, h, r, r, r, r);
            int steps = spread < 16 ? 4 : 6;
            for (int i = 0; i < steps; i++)
            {
                float p = i / (float)steps, q = (i + 1) / (float)steps;
                Band(spread * p, Fade(c, (1 - p) * (1 - p)), spread * q, Fade(c, (1 - q) * (1 - q)));
            }
        }

        public static void Glow(float x, float y, float r, uint c) { Halo(x - 0.5f, y - 0.5f, 1, 1, 0.5f, r, c); }

        public static uint Fade(uint c, float k) { return (uint)((c >> 24) * k) << 24 | c & 0x00FFFFFF; }
    }
}
