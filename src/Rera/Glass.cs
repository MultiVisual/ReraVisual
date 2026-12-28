using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace FoxVisuals
{
    /// <summary>Жидкое стекло: размытая копия кадра игры, преломление у края и блики по кромке.</summary>
    static unsafe partial class Draw
    {
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnStretch(IntPtr self, IntPtr from, IntPtr fromRect, IntPtr to, IntPtr toRect, int filter);

        /// <summary>Чем рисовать кусок списка вершин. Copy: в этом месте снять новую копию кадра.</summary>
        enum Paper { Atlas, Blurred, Sharp, Copy, Logo, Clean }
        struct Segment { public int Start; public Paper Kind; public int Clip; }

        static readonly List<Segment> segments = new List<Segment>();
        // половина, четверть и две восьмых кадра; последняя нужна, только если у игры включено сглаживание
        static readonly IntPtr[] textures = new IntPtr[5], surfaces = new IntPtr[5];
        static int targetW, targetH, targetSamples = -1;
        static bool glassFailed;

        static void Use(Paper kind)
        {
            if (segments.Count > 0 && segments[segments.Count - 1].Kind == kind && segments[segments.Count - 1].Clip == clipNow) return;
            segments.Add(new Segment { Start = count, Kind = kind, Clip = clipNow });
        }

        /// <summary>Всё нарисованное раньше попадёт под стекло, которое рисуется после.</summary>
        public static void Backdrop()
        {
            if (glassFailed) return;
            segments.Add(new Segment { Start = count, Kind = Paper.Copy });
            Use(Paper.Atlas);
        }

        /// <summary>Эти текстуры мешают игре сменить разрешение, поэтому перед Reset их надо отдать.</summary>
        public static void ReleaseTargets()
        {
            for (int i = 0; i < textures.Length; i++)
            {
                Release(surfaces[i]); Release(textures[i]);
                surfaces[i] = textures[i] = IntPtr.Zero;
            }
            targetSamples = -1;
        }

        // ---- чистый кадр: мир уже готов, а интерфейса на нём ещё нет

        static IntPtr cleanTexture, cleanSurface;
        static int cleanW, cleanH, cleanFormat;
        static bool cleanFailed;

        public static void ReleaseClean()
        {
            Release(cleanSurface); Release(cleanTexture);
            cleanSurface = cleanTexture = IntPtr.Zero;
        }

        /// <summary>Запоминает то, что нарисовано сейчас. Вызывается посреди кадра игры.</summary>
        public static bool TakeClean(IntPtr dev)
        {
            if (cleanFailed) return false;
            device = dev;
            IntPtr target;
            if (Method<FnOut>(dev, 38)(dev, 0, out target) != 0 || target == IntPtr.Zero) return false;
            try
            {
                int* d = stackalloc int[8];
                if (Method<Fn1>(target, 12)(target, (IntPtr)d) != 0 || d[6] != Game.ScreenWidth || d[7] != Game.ScreenHeight) return false;
                if (cleanTexture == IntPtr.Zero || cleanW != d[6] || cleanH != d[7] || cleanFormat != d[0])
                {
                    ReleaseClean();
                    cleanW = d[6]; cleanH = d[7]; cleanFormat = d[0];
                    if (Method<FnTexture>(dev, 23)(dev, cleanW, cleanH, 1, 1, cleanFormat, 0, out cleanTexture, IntPtr.Zero) != 0
                        || Method<FnOut>(cleanTexture, 18)(cleanTexture, 0, out cleanSurface) != 0) { ReleaseClean(); cleanFailed = true; Log.Write("clean frame is not available"); return false; }
                }
                return Stretch(target, cleanSurface, 0);
            }
            finally { Release(target); }
        }

        /// <summary>Возвращает кусок чистого кадра на экран, края мягкие.</summary>
        public static void Clean(float x, float y, float w, float h, float soft)
        {
            Use(Paper.Clean);
            float[] px = { x, x + soft, x + w - soft, x + w }, py = { y, y + soft, y + h - soft, y + h };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    int[] cx = { i, i + 1, i + 1, i, i + 1, i }, cy = { j, j, j + 1, j, j + 1, j + 1 };
                    for (int n = 0; n < 6; n++)
                    {
                        bool edge = cx[n] == 0 || cx[n] == 3 && x + w < Game.ScreenWidth - 1 || cy[n] == 0 || cy[n] == 3;
                        PushGlass(px[cx[n]], py[cy[n]], 0, 0, edge ? 0x00FFFFFFu : 0xFFFFFFFFu);
                    }
                }
            Use(Paper.Atlas);
        }

        static bool Target(int i, int w, int h, int format)
        {
            if (Method<FnTexture>(device, 23)(device, Math.Max(1, w), Math.Max(1, h), 1, 1, format, 0, out textures[i], IntPtr.Zero) != 0) return false;
            return Method<FnOut>(textures[i], 18)(textures[i], 0, out surfaces[i]) == 0;
        }

        static bool Stretch(IntPtr from, IntPtr to, int filter)
        {
            return Method<FnStretch>(device, 34)(device, from, IntPtr.Zero, to, IntPtr.Zero, filter) == 0;
        }

        /// <summary>Копирует кадр, уменьшает и размывает. Вызывается вне сцены.</summary>
        static bool Capture(IntPtr back)
        {
            int* d = stackalloc int[8]; // формат, вид, назначение, память, сглаживание, качество, ширина, высота
            if (Method<Fn1>(back, 12)(back, (IntPtr)d) != 0) return false;
            int w = d[6], h = d[7];
            if (targetW != w || targetH != h || targetSamples != d[4])
            {
                ReleaseTargets();
                if (!Target(0, w / 2, h / 2, 22) || !Target(1, w / 4, h / 4, 22) || !Target(2, w / 8, h / 8, 22) || !Target(3, w / 8, h / 8, 22)
                    || d[4] != 0 && !Target(4, w, h, d[0])) { ReleaseTargets(); return false; }
                targetW = w; targetH = h; targetSamples = d[4];
            }
            IntPtr source = back;
            if (d[4] != 0)
            {
                if (!Stretch(back, surfaces[4], 0)) return false; // сглаженный кадр можно копировать только без изменения размера
                source = surfaces[4];
            }
            if (!Stretch(source, surfaces[0], 2) || !Stretch(surfaces[0], surfaces[1], 2) || !Stretch(surfaces[1], surfaces[2], 2)) return false;
            return Blur(2, 3, 1.0f) && Blur(3, 2, 1.8f) && Blur(2, 3, 2.6f) && Blur(3, 2, 1.4f);
        }

        /// <summary>Складывает четыре сдвинутые копии с равным весом.</summary>
        static bool Blur(int from, int to, float shift)
        {
            int w = Math.Max(1, targetW / 8), h = Math.Max(1, targetH / 8);
            if (Method<Fn2>(device, 37)(device, IntPtr.Zero, surfaces[to]) != 0 || Method<Fn0>(device, 41)(device) != 0) return false;
            Setup();
            Bind(textures[from], true);
            Vertex* v = stackalloc Vertex[24];
            for (int i = 0; i < 4; i++)
            {
                float du = (i % 2 == 0 ? -shift : shift) / w, dv = (i < 2 ? -shift : shift) / h;
                uint color = (uint)(255 / (i + 1)) << 24 | 0x00FFFFFF;
                for (int j = 0; j < 6; j++)
                {
                    int px = j == 1 || j == 2 || j == 4 ? 1 : 0, py = j == 2 || j == 4 || j == 5 ? 1 : 0;
                    v[i * 6 + j] = new Vertex { X = px * w - 0.5f, Y = py * h - 0.5f, W = 1, Color = color, U = px + du, V = py + dv };
                }
            }
            Method<Fn4>(device, 83)(device, (IntPtr)4, (IntPtr)8, (IntPtr)v, (IntPtr)sizeof(Vertex));
            Method<Fn0>(device, 42)(device);
            return true;
        }

        /// <summary>own: прозрачность брать только из вершин, у кадра игры в этом канале может быть что угодно.</summary>
        static void Bind(IntPtr texture, bool own)
        {
            Method<Fn2>(device, 65)(device, IntPtr.Zero, texture);
            Stage(0, 4, own ? 3 : 4);
        }

        static void Render(IntPtr back)
        {
            bool copied = false;
            Setup();
            Vertex* v = vertices;
            for (int i = 0; i < segments.Count; i++)
            {
                Segment s = segments[i];
                if (s.Kind == Paper.Copy)
                {
                    Method<Fn0>(device, 42)(device);
                    copied = Capture(back);
                    if (!copied) { glassFailed = true; Log.Write("glass is not available, plain panels are used"); }
                    Method<Fn2>(device, 37)(device, IntPtr.Zero, back);
                    if (Method<Fn0>(device, 41)(device) != 0) return;
                    Setup();
                    continue;
                }
                int end = i + 1 < segments.Count ? segments[i + 1].Start : count;
                bool glass = s.Kind == Paper.Blurred || s.Kind == Paper.Sharp;
                if (glass && !copied) continue;
                if (s.Kind == Paper.Clean && cleanTexture == IntPtr.Zero) continue;
                glass |= s.Kind == Paper.Clean;
                Bind(s.Kind == Paper.Atlas ? atlas : s.Kind == Paper.Clean ? cleanTexture : s.Kind == Paper.Logo ? logo : textures[s.Kind == Paper.Blurred ? 2 : 1], glass);
                Sampler(7, s.Kind == Paper.Logo ? 2 : 0);
                ApplyClip(s.Clip);
                for (int start = s.Start; start < end; start += 60000)
                    Method<Fn4>(device, 83)(device, (IntPtr)4, (IntPtr)(Math.Min(60000, end - start) / 3), (IntPtr)(v + start), (IntPtr)sizeof(Vertex));
            }
        }

        // ---- фигуры

        static void PushGlass(float x, float y, float shiftX, float shiftY, uint color)
        {
            int at = count;
            Push(x, y, color, 0, 0);
            vertices[at].U = (vertices[at].X + 0.5f + shiftX) / Game.ScreenWidth;
            vertices[at].V = (vertices[at].Y + 0.5f + shiftY) / Game.ScreenHeight;
        }

        /// <summary>Полоса стекла между двумя отступами внутрь. pull: насколько картинка сдвинута к середине.</summary>
        static void GlassBand(float d1, float pull1, uint c1, float d2, float pull2, uint c2)
        {
            for (int i = 0; i < outline; i++)
            {
                int j = i + 1 == outline ? 0 : i + 1;
                float ax = nx[i], ay = ny[i], bx = nx[j], by = ny[j];
                PushGlass(ox[i] - ax * d1, oy[i] - ay * d1, -ax * pull1, -ay * pull1, c1);
                PushGlass(ox[j] - bx * d1, oy[j] - by * d1, -bx * pull1, -by * pull1, c1);
                PushGlass(ox[j] - bx * d2, oy[j] - by * d2, -bx * pull2, -by * pull2, c2);
                PushGlass(ox[i] - ax * d1, oy[i] - ay * d1, -ax * pull1, -ay * pull1, c1);
                PushGlass(ox[j] - bx * d2, oy[j] - by * d2, -bx * pull2, -by * pull2, c2);
                PushGlass(ox[i] - ax * d2, oy[i] - ay * d2, -ax * pull2, -ay * pull2, c2);
            }
        }

        /// <summary>Само стекло без подкраски. У края картинка изгибается, как в толстой линзе.</summary>
        public static void Glass(float x, float y, float w, float h, float r, float bend)
        {
            r = Math.Min(r, Math.Min(w, h) / 2);
            if (glassFailed) { Round(x, y, w, h, r, Theme.Deep.A(225)); return; }
            const uint full = 0xFFFFFFFF, none = 0x00FFFFFF;
            const int rings = 6;
            bend = Math.Max(1, Math.Min(bend, Turn(r) * 0.95f));
            Outline(x, y, w, h, r, r, r, r);

            Use(Paper.Blurred);
            float mx = x + w / 2, my = y + h / 2;
            for (int i = 0; i < outline; i++)
            {
                int j = i + 1 == outline ? 0 : i + 1;
                PushGlass(mx, my, 0, 0, full);
                PushGlass(ox[i] - nx[i] * bend, oy[i] - ny[i] * bend, 0, 0, full);
                PushGlass(ox[j] - nx[j] * bend, oy[j] - ny[j] * bend, 0, 0, full);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                // второй проход чёткой копией: у самой кромки видно изогнутый кадр, дальше он тонет в размытии
                if (pass == 1) Use(Paper.Sharp);
                for (int i = 0; i < rings; i++)
                {
                    float a = i / (float)rings, b = (i + 1) / (float)rings, d1 = 0.5f + (bend - 0.5f) * a, d2 = 0.5f + (bend - 0.5f) * b;
                    float p1 = bend * 2.4f * (1 - a) * (1 - a), p2 = bend * 2.4f * (1 - b) * (1 - b);
                    uint c1 = pass == 0 ? full : (uint)(200 * (1 - a) * (1 - a)) << 24 | none, c2 = pass == 0 ? full : (uint)(200 * (1 - b) * (1 - b)) << 24 | none;
                    if (i == 0) GlassBand(-0.5f, p1, none, d1, p1, c1);
                    GlassBand(d1, p1, c1, d2, p2, c2);
                }
            }
            Use(Paper.Atlas);
        }

        static readonly float[] lit = new float[Corner * 4];

        /// <summary>Блик по кромке: ярче сверху слева и отражением снизу справа.</summary>
        public static void Rim(float x, float y, float w, float h, float r, float power)
        {
            Outline(x, y, w, h, r, r, r, r);
            for (int i = 0; i < outline; i++)
            {
                float dot = -(nx[i] * 0.55f + ny[i] * 0.835f);
                lit[i] = power * Theme.Light * (0.13f + (dot > 0 ? 0.87f : 0.5f) * (float)Math.Pow(Math.Abs(dot), 2.4));
            }
            float line = Math.Max(1, 1.3f * S), glow = Math.Min(9 * S, Math.Min(w, h) / 3);
            if (Rounding < 1) glow = Math.Min(glow, Math.Max(line + 1.5f, Turn(Math.Min(r, Math.Min(w, h) / 2))));
            LitBand(0.5f, 0, -0.5f, 1);
            LitBand(-0.5f, 1, -line, 1);
            LitBand(-line, 1, -line - 1, 0.22f);
            LitBand(-line - 1, 0.22f, -glow, 0);
        }

        static void LitBand(float from, float k1, float to, float k2)
        {
            for (int i = 0; i < outline; i++)
            {
                int j = i + 1 == outline ? 0 : i + 1;
                uint a1 = (uint)(235 * Math.Min(1, lit[i] * k1)) << 24 | 0x00FFFFFF, b1 = (uint)(235 * Math.Min(1, lit[j] * k1)) << 24 | 0x00FFFFFF;
                uint a2 = (uint)(235 * Math.Min(1, lit[i] * k2)) << 24 | 0x00FFFFFF, b2 = (uint)(235 * Math.Min(1, lit[j] * k2)) << 24 | 0x00FFFFFF;
                Quad(ox[i] + nx[i] * from, oy[i] + ny[i] * from, a1, ox[j] + nx[j] * from, oy[j] + ny[j] * from, b1,
                    ox[j] + nx[j] * to, oy[j] + ny[j] * to, b2, ox[i] + nx[i] * to, oy[i] + ny[i] * to, a2);
            }
        }
    }
}
