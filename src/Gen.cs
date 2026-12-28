using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Terraria;

namespace FoxVisuals
{
    /// <summary>
    /// World-generation helper: shows a real progress panel (percent, current step, elapsed, ETA) and gives the
    /// generator thread more CPU while a world is being created.
    /// </summary>
    internal static class Gen
    {
        static bool active;
        static readonly Stopwatch Timer = new Stopwatch();
        static double lastBoost;
        static float shown;                    // smoothed progress for the bar
        static ProcessPriorityClass savedPriority = ProcessPriorityClass.Normal;
        static int boostedThread = -1;

        public static bool Active { get { return active; } }

        public static void Stop()
        {
            if (!active) return;
            active = false;
            if (Config.GenBoost) Boost(false);
        }

        public static void Tick(double now)
        {
            bool gen = WorldGen.generatingWorld;
            if (gen && !active)
            {
                active = true; Timer.Restart(); shown = 0f; lastBoost = 0;
                if (Config.GenBoost) Boost(true);
            }
            else if (!gen && active)
            {
                active = false; Timer.Stop();
                if (Config.GenBoost) Boost(false);
            }
            if (active && Config.GenBoost && now - lastBoost > 2.0)
            {
                lastBoost = now;
                BoostThread();
            }
        }

        static void Boost(bool on)
        {
            try
            {
                Process p = Process.GetCurrentProcess();
                if (on) { savedPriority = p.PriorityClass; p.PriorityClass = ProcessPriorityClass.High; }
                else
                {
                    p.PriorityClass = savedPriority;
                    boostedThread = -1;
                }
            }
            catch (Exception e) { Log.Write("Boost: " + e.Message); }
        }

        /// <summary>Find the busiest worker thread (the generator) and run it at the highest normal priority.</summary>
        static void BoostThread()
        {
            try
            {
                int mainId = AppDomain.GetCurrentThreadId();
                ProcessThread best = null;
                double bestCpu = -1;
                foreach (ProcessThread t in Process.GetCurrentProcess().Threads)
                {
                    if (t.Id == mainId) continue;
                    double cpu;
                    try { cpu = t.TotalProcessorTime.TotalMilliseconds; } catch { continue; }
                    if (cpu > bestCpu) { bestCpu = cpu; best = t; }
                }
                if (best != null && best.Id != boostedThread)
                {
                    best.PriorityLevel = ThreadPriorityLevel.Highest;
                    boostedThread = best.Id;
                }
            }
            catch (Exception e) { Log.Write("BoostThread: " + e.Message); }
        }

        static string Fmt(double sec)
        {
            if (sec < 0 || double.IsNaN(sec) || double.IsInfinity(sec)) return "--:--";
            int s = (int)sec;
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        static string StripCodes(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("[c/", "").Replace("]", "");
        }
    }
}
