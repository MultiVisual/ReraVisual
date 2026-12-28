using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework.Input;

namespace FoxVisuals
{
    /// <summary>All user-tweakable settings. Public static fields are saved automatically (FoxVisuals.cfg).</summary>
    internal static class Config
    {
        // ---- Visuals
        public static bool Fullbright = false;
        public static float LightLevel = 1f;
        public static bool ZoomOn = false;
        public static float Zoom = 1.4f;
        public static bool HideBackground = false;
        public static bool Crosshair = false;
        public static float CrosshairSize = 14f;
        public static bool CursorGlow = true;
        public static bool SmoothCursor = true;
        public static bool GenBoost = true;
        public static bool Watermark = true;
        public static bool Coords = true;

        // ---- Effects
        public static bool Vignette = false;
        public static float VignetteAmount = 0.55f;
        public static bool Tint = false;
        public static float TintHue = 0.08f;
        public static float TintAmount = 0.14f;
        public static bool CursorTrail = false;
        public static bool PlayerTrail = false;
        public static bool TileSelector = false;
        public static bool TileGrid = false;
        public static bool Radar = false;
        public static float RadarRange = 60f;
        public static float RadarSize = 150f;
        public static bool Clock = true;

        // ---- Winter
        public static bool WinterOn = false;
        public static bool SnowFall = true;
        public static float SnowAmount = 0.6f;
        public static float SnowSize = 0.5f;
        public static float SnowWind = 0.3f;
        public static bool HatPlayers = true;
        public static bool HatNpcs = true;
        public static bool Garland = true;
        public static bool GuiSnow = true;
        public static bool Frost = true;

        // ---- Sky
        public static bool SkyOn = false;
        public static int SkyPreset = 0;
        public static bool SkyBlocky = false;
        public static bool SkyStars = true;
        public static bool SkyMilky = true;
        public static bool SkyNebula = true;
        public static bool SkyAurora = true;
        public static bool SkyClouds = true;
        public static bool SkyRays = true;
        public static bool SkyShooting = true;
        public static bool SkyHaze = true;
        public static bool SkyTintTiles = true;
        public static float CloudAmount = 0.6f;
        public static float StarAmount = 0.8f;
        public static float AuroraAmount = 0.7f;
        public static bool SkyLockTime = false;
        public static float SkyHour = 18.5f;

        // ---- ESP
        public static bool EspOn = true;
        public static bool Boxes = true;
        public static bool Names = true;
        public static bool Health = true;
        public static bool Distance = true;
        public static bool Tracers = false;
        public static bool Hitboxes = false;
        public static bool Hostile = true;
        public static bool Town = true;
        public static bool Critters = false;
        public static bool Players = true;
        public static bool Items = true;
        public static bool Projectiles = true;

        // ---- Ores
        public static bool OreEsp = false;
        public static float OreRadius = 60f;
        public static bool OreLabels = true;
        public static bool OreTracers = false;
        public static bool OrePanel = true;
        public static bool Treasure = true;

        // ---- Settings
        public static int Palette = 0;
        public static int CursorKind = 2;
        public static float Opacity = 0.94f;
        public static int MenuKey = (int)Keys.Insert;

        /// <summary>%AppData%\MultiVisuals\ReraVisual: the current settings and the saved configs.</summary>
        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MultiVisuals", "ReraVisual"); }
        }

        static string PathOf { get { return Path.Combine(Folder, "ReraVisual.cfg"); } }

        static IEnumerable<FieldInfo> Fields()
        {
            foreach (FieldInfo f in typeof(Config).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (f.FieldType == typeof(bool) || f.FieldType == typeof(float) || f.FieldType == typeof(int))
                    yield return f;
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllLines(PathOf, Lines());
            }
            catch (Exception e) { Log.Write("Config save: " + e.Message); }
        }

        public static string[] Lines()
        {
            var lines = new List<string>();
            foreach (FieldInfo f in Fields())
                lines.Add(f.Name + "=" + Convert.ToString(f.GetValue(null), CultureInfo.InvariantCulture));
            return lines.ToArray();
        }

        public static void Load()
        {
            try
            {
                // settings from older versions lay next to the game: copy them over once, the old file stays
                string old = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FoxVisuals.cfg");
                if (!File.Exists(PathOf) && File.Exists(old))
                {
                    Directory.CreateDirectory(Folder);
                    File.Copy(old, PathOf);
                }
                if (File.Exists(PathOf)) Apply(File.ReadAllLines(PathOf));
            }
            catch (Exception e) { Log.Write("Config load: " + e.Message); }
        }

        public static void Apply(string[] lines)
        {
                var map = new Dictionary<string, string>();
                foreach (string line in lines)
                {
                    int i = line.IndexOf('=');
                    if (i > 0) map[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
                foreach (FieldInfo f in Fields())
                {
                    string v;
                    if (!map.TryGetValue(f.Name, out v)) continue;
                    try
                    {
                        if (f.FieldType == typeof(bool)) f.SetValue(null, bool.Parse(v));
                        else if (f.FieldType == typeof(int)) f.SetValue(null, int.Parse(v, CultureInfo.InvariantCulture));
                        else f.SetValue(null, float.Parse(v, CultureInfo.InvariantCulture));
                    }
                    catch { }
                }
        }

        /// <summary>Switch every visual off (panic button).</summary>
        public static void DisableAll()
        {
            Fullbright = false; ZoomOn = false; HideBackground = false; Crosshair = false;
            EspOn = false; OreEsp = false;
            WinterOn = false; SkyOn = false; Vignette = false; Tint = false; CursorTrail = false; PlayerTrail = false; TileSelector = false; TileGrid = false; Radar = false;
        }
    }
}
