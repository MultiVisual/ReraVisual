using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace FoxVisuals
{
    /// <summary>
    /// The part that lives inside Terraria: ReraVisual.exe loads a copy of itself into the running game and calls Start.
    /// It only subscribes to the game's public events, so it can be switched off again without leaving anything behind.
    /// </summary>
    internal static class Payload
    {
        public static bool Active;
        static EventWaitHandle on, off;

        /// <summary>1: visuals are on, 2: the game is still loading, 3: failed (see FoxVisuals.log).</summary>
        static int Start(string argument)
        {
            try
            {
                if (Terraria.Main.instance == null) return 2;
                Bind();
                return Attach();
            }
            catch (Exception e) { Log.Write("Attach failed: " + e); return 3; }
        }

        static bool bound;

        /// <summary>
        /// Terraria keeps ReLogic inside its own exe and loads it on request, a new copy every time it is asked.
        /// Our code has to get the very copy the game uses, so our answer goes ahead of the game's.
        /// </summary>
        static void Bind()
        {
            if (bound) return;
            Assembly reLogic = typeof(Terraria.GameContent.TextureAssets).GetField("Cursors").FieldType.GetElementType().GetGenericTypeDefinition().Assembly;
            ResolveEventHandler mine = (s, e) => new AssemblyName(e.Name).Name == "ReLogic" ? reLogic : null;
            FieldInfo field = typeof(AppDomain).GetField("_AssemblyResolve", BindingFlags.NonPublic | BindingFlags.Instance);
            var others = (ResolveEventHandler)field.GetValue(AppDomain.CurrentDomain);
            field.SetValue(AppDomain.CurrentDomain, (ResolveEventHandler)Delegate.Combine(mine, others));
            bound = true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int Attach()
        {
            if (Terraria.Program.SavePath == null || Terraria.Main.instance == null || Terraria.Main.showSplash) return 2;
            if (Active) return 1;
            int pid = Process.GetCurrentProcess().Id;

            // another build of the visuals is running in this game: switch it off first
            EventWaitHandle other;
            if (EventWaitHandle.TryOpenExisting(Signals.On(pid), out other))
            {
                other.Dispose();
                using (var stop = new EventWaitHandle(false, EventResetMode.ManualReset, Signals.Off(pid))) stop.Set();
                for (int i = 0; i < 100 && Signals.Exists(Signals.On(pid)); i++) Thread.Sleep(50);
                if (Signals.Exists(Signals.On(pid))) return 3;
            }

            Config.Load();
            off = new EventWaitHandle(false, EventResetMode.ManualReset, Signals.Off(pid));
            off.Reset();
            on = new EventWaitHandle(true, EventResetMode.ManualReset, Signals.On(pid));
            Overlay.Reset();
            Active = true;
            Terraria.Main.OnPreDraw += Overlay.OnPreDraw;
            Terraria.Main.OnPostDraw += Overlay.OnPostDraw;
            Terraria.Main.OnTickForThirdPartySoftwareOnly += Overlay.OnTick;
            Log.Write("Attached to Terraria " + Terraria.Main.versionNumber);
            return 1;
        }

        public static bool StopRequested { get { return off != null && off.WaitOne(0); } }

        /// <summary>Runs on the game's own thread.</summary>
        public static void Stop()
        {
            if (!Active) return;
            Active = false;
            Terraria.Main.OnPreDraw -= Overlay.OnPreDraw;
            Terraria.Main.OnPostDraw -= Overlay.OnPostDraw;
            Terraria.Main.OnTickForThirdPartySoftwareOnly -= Overlay.OnTick;
            Overlay.Restore();
            off.Dispose(); off = null;
            on.Dispose(); on = null;
            Log.Write("Detached");
        }
    }

    internal static class Log
    {
        static readonly object Gate = new object();
        public static void Write(string s)
        {
            try
            {
                lock (Gate)
                    File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FoxVisuals.log"),
                        DateTime.Now.ToString("HH:mm:ss ") + s + Environment.NewLine);
            }
            catch { }
        }
    }
}
