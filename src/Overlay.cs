using System;
using System.Diagnostics;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Graphics.Light;

namespace FoxVisuals
{
    /// <summary>Per-frame glue: input, effects (light/zoom/background) and drawing of every layer.</summary>
    internal static class Overlay
    {
        static readonly Stopwatch Clock = Stopwatch.StartNew();
        static double last;
        static MouseState prevMouse;
        static KeyboardState prevKeys;
        static bool firstFrame = true;
        static int errors;
        static bool wheelGuard;
        static int guardSlot;
        static bool wasMenuOpen;
        public static float Fps = 60f;

        static readonly RasterizerState ScissorOn = new RasterizerState { CullMode = CullMode.None, ScissorTestEnable = true };
        static readonly RasterizerState ScissorOff = new RasterizerState { CullMode = CullMode.None, ScissorTestEnable = false };

        // ------------------------------------------------------------------ tick (end of every game update)
        public static void OnTick()
        {
            try
            {
                if (Payload.StopRequested) { Payload.Stop(); return; }
                if (wheelGuard && Main.myPlayer >= 0 && Main.LocalPlayer != null)
                {
                    Main.LocalPlayer.selectedItemState.Select(guardSlot);
                    wheelGuard = false;
                }
                LightHook.Ensure();
                SkyHost.Tick();
                // the game's own settings are touched only while a toggle is on, and put back afterwards
                if (!Main.gameMenu && Config.ZoomOn)
                {
                    if (zoomBefore == null) zoomBefore = Main.GameZoomTarget;
                    Main.GameZoomTarget = MathHelper.Clamp(Config.Zoom, 1f, 2f);
                }
                else RestoreZoom();
                if (Config.HideBackground)
                {
                    if (backgroundBefore == null) backgroundBefore = Main.BackgroundEnabled;
                    Main.BackgroundEnabled = false;
                }
                else RestoreBackground();
            }
            catch (Exception e) { Fail("tick", e); }
        }

        static float? zoomBefore;
        static bool? backgroundBefore;

        static void RestoreZoom()
        {
            if (zoomBefore != null) Main.GameZoomTarget = zoomBefore.Value;
            zoomBefore = null;
        }

        static void RestoreBackground()
        {
            if (backgroundBefore != null) Main.BackgroundEnabled = backgroundBefore.Value;
            backgroundBefore = null;
        }

        /// <summary>A fresh start, also after the visuals were removed and attached again.</summary>
        public static void Reset()
        {
            errors = 0;
            firstFrame = true;
            wheelGuard = wasMenuOpen = false;
            prevMouse = Mouse.GetState();
            prevKeys = Keyboard.GetState();
            last = Clock.Elapsed.TotalSeconds;
            Menu.Open = false;
            Configs.Stop();
            Profiles.Scan();
            Ui.BindingId = Ui.ActiveId = null;
        }

        /// <summary>Gives the game back the way it was.</summary>
        public static void Restore()
        {
            Step("character", () => { Character.FlushIfDirty(); Config.Save(); });
            Menu.Open = false;
            Step("zoom", RestoreZoom);
            Step("background", RestoreBackground);
            Step("cursor", CursorHider.Restore);
            Step("light", LightHook.Remove);
            Step("sky", SkyHost.Stop);
            Step("generation", Gen.Stop);
            Step("renderer", Draw.ReleaseResources);
        }

        static void Step(string what, Action action)
        {
            try { action(); }
            catch (Exception e) { Log.Write("Restore " + what + ": " + e); }
        }

        public static void OnPreDraw(GameTime gt)
        {
            // the game recolours/redraws its cursor itself, so the arrow textures are blanked instead (see CursorHider)
            try { CursorHider.Update(Config.SmoothCursor); } catch (Exception e) { Fail("cursor", e); }
        }

        // ------------------------------------------------------------------ draw (after Terraria finished its frame)
        public static void OnPostDraw(GameTime gt)
        {
            if (errors > 5) return;
            try
            {
                if (Main.instance == null || Main.spriteBatch == null || Main.showSplash) return;
                GraphicsDevice gd = Main.instance.GraphicsDevice;
                Gfx.Ensure(gd);
                Gfx.SB = Main.spriteBatch;

                double now = Clock.Elapsed.TotalSeconds;
                Ui.Dt = (float)Math.Min(0.1, Math.Max(0.0005, now - last));
                last = now;
                Fps += (1f / Ui.Dt - Fps) * 0.05f;

                ReadInput();
                Gen.Tick(now);
                UpdateTheme();

                // menu key / escape
                KeyboardState ks = Keyboard.GetState();
                bool typing = Configs.Typing || Main.drawingPlayerChat || Main.editSign || Main.editChest || Main.blockInput;
                if (!firstFrame && !typing && Ui.BindingId == null)
                {
                    // Insert always works as an emergency key, even if another key was bound
                    if ((ks.IsKeyDown((Keys)Config.MenuKey) && prevKeys.IsKeyUp((Keys)Config.MenuKey)) ||
                        (ks.IsKeyDown(Keys.Insert) && prevKeys.IsKeyUp(Keys.Insert))) Menu.Open = !Menu.Open;
                    else if (Menu.Open && ks.IsKeyDown(Keys.Escape) && prevKeys.IsKeyUp(Keys.Escape)) Menu.Open = false;
                }
                prevKeys = ks;
                if (wasMenuOpen && !Menu.Open) { Configs.Stop(); Character.FlushIfDirty(); Config.Save(); }
                if (!wasMenuOpen && Menu.Open) Profiles.Scan();
                wasMenuOpen = Menu.Open;
                if (firstFrame && Environment.GetEnvironmentVariable("FOXVIS_OPEN") == "1") Menu.Open = true;
                firstFrame = false;

                try
                {
                    // 1: everything that lives in the world and on the screen
                    BeginBatch(false, Rectangle.Empty);
                    Gfx.A = 1f;
                    if (!Main.gameMenu && Main.myPlayer >= 0 && Main.LocalPlayer != null)
                    {
                        Esp.Draw();
                        Hud.DrawWorld();
                        Winter.DrawHats();
                    }
                    Fx.DrawScreenBelow();
                    Winter.DrawBelow();
                    Fx.DrawScreenAbove();
                    Main.spriteBatch.End();

                    // 2: glass panels and the menu
                    Draw.Present(gd, () => { Draw.Backdrop(); Hud.Panels(); Menu.Paint(); });

                    // 3: sprites that sit on top of the glass
                    BeginBatch(false, Rectangle.Empty);
                    if (Menu.Open && Menu.PreviewRect != Rectangle.Empty) Character.DrawPreview(Menu.PreviewRect);
                    Winter.DrawSnow();
                    Main.spriteBatch.End();

                    // 4: cursor
                    Draw.Present(gd, Hud.Cursor);
                }
                catch (Exception inner)
                {
                    Log.Write("Overlay frame error: " + inner); errors++;
                    try { Main.spriteBatch.End(); } catch (InvalidOperationException) { }
                }
                DebugShot(gd, now);

                // keep clicks and the mouse wheel away from the game while hovering the window
                if (Menu.Visible && Menu.Win.Contains(Ui.Mouse))
                {
                    if (!Main.gameMenu && Main.LocalPlayer != null)
                    {
                        Main.LocalPlayer.mouseInterface = true;
                        if (Ui.Wheel != 0) { wheelGuard = true; guardSlot = Main.LocalPlayer.selectedItem; }
                    }
                }
            }
            catch (Exception e) { Fail("draw", e); try { Main.spriteBatch.End(); } catch { } }
        }

        static bool shotDone;
        /// <summary>Test hook: FOXVIS_SHOT=path.png [FOXVIS_SHOT_DELAY=seconds] saves the game's own back buffer (never the desktop).</summary>
        static void DebugShot(GraphicsDevice gd, double now)
        {
            if (shotDone) return;
            string path = Environment.GetEnvironmentVariable("FOXVIS_SHOT");
            if (string.IsNullOrEmpty(path)) { shotDone = true; return; }
            double delay; if (!double.TryParse(Environment.GetEnvironmentVariable("FOXVIS_SHOT_DELAY"), out delay)) delay = 12;
            if (now < delay) return;
            shotDone = true;
            try
            {
                int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
                var data = new Color[w * h];
                gd.GetBackBufferData(data);
                using (var tex = new Texture2D(gd, w, h))
                {
                    tex.SetData(data);
                    using (var fs = System.IO.File.Create(path)) tex.SaveAsPng(fs, w, h);
                }
                Log.Write("Shot saved " + path);
            }
            catch (Exception e) { Log.Write("Shot failed: " + e.Message); }
        }

        static void Fail(string where, Exception e)
        {
            errors++;
            Log.Write("Overlay " + where + " error #" + errors + ": " + e);
        }

        internal static void BeginBatch(bool scissor, Rectangle clip)
        {
            SpriteBatch sb = Main.spriteBatch;
            try { sb.End(); } catch (InvalidOperationException) { }
            if (scissor)
            {
                Viewport vp = Main.instance.GraphicsDevice.Viewport;
                int x = Math.Max(0, clip.X), y = Math.Max(0, clip.Y);
                int r = Math.Min(vp.Width, clip.Right), b = Math.Min(vp.Height, clip.Bottom);
                Main.instance.GraphicsDevice.ScissorRectangle = new Rectangle(x, y, Math.Max(1, r - x), Math.Max(1, b - y));
            }
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
                scissor ? ScissorOn : ScissorOff, null, Matrix.Identity);
        }

        static void ReadInput()
        {
            MouseState ms = Mouse.GetState();
            Ui.Mouse = new Point(ms.X, ms.Y);
            Ui.Down = ms.LeftButton == ButtonState.Pressed;
            Ui.Pressed = Ui.Down && prevMouse.LeftButton == ButtonState.Released;
            Ui.Released = !Ui.Down && prevMouse.LeftButton == ButtonState.Pressed;
            Ui.Wheel = ms.ScrollWheelValue - prevMouse.ScrollWheelValue;
            prevMouse = ms;
        }

        static void UpdateTheme()
        {
            Theme.Update(Ui.Dt);
            Rgb c = Theme.Accent(0.3f);
            Ui.Accent = new Color((int)c.R, (int)c.G, (int)c.B);
            Ui.AccentDim = Ui.Accent * 0.5f;
        }
    }

    /// <summary>
    /// Fullbright without touching game code: wraps Terraria's active lighting engine
    /// (Lighting._activeEngine) in a thin decorator that raises the minimum light level.
    /// </summary>
    internal sealed class BrightEngine : ILightingEngine
    {
        readonly ILightingEngine inner;
        public BrightEngine(ILightingEngine inner) { this.inner = inner; }
        public ILightingEngine Inner { get { return inner; } }

        public void Rebuild() { inner.Rebuild(); }
        public void AddLight(int x, int y, Vector3 color) { inner.AddLight(x, y, color); }
        public void ProcessArea(Rectangle area) { inner.ProcessArea(area); }
        public void Clear() { inner.Clear(); }

        public Vector3 GetColor(int x, int y)
        {
            Vector3 c = inner.GetColor(x, y);
            if (!Config.Fullbright) return c;
            float l = Config.LightLevel;
            return new Vector3(Math.Max(c.X, l), Math.Max(c.Y, l), Math.Max(c.Z, l));
        }
    }

    internal static class LightHook
    {
        static FieldInfo field;

        public static void Remove()
        {
            if (field == null) return;
            var wrapped = field.GetValue(null) as BrightEngine;
            if (wrapped != null) field.SetValue(null, wrapped.Inner);
        }

        public static void Ensure()
        {
            if (field == null)
                field = typeof(Lighting).GetField("_activeEngine", BindingFlags.NonPublic | BindingFlags.Static);
            if (field == null) return;
            object cur = field.GetValue(null);
            if (cur == null || cur is BrightEngine) return;
            field.SetValue(null, new BrightEngine((ILightingEngine)cur));
        }
    }
}

namespace FoxVisuals
{
    /// <summary>Blanks the game's own cursor textures (and restores them on demand) so only the smooth cursor is visible.</summary>
    internal static class CursorHider
    {
        static readonly Color[][] Backup = new Color[18][];
        static bool hidden;
        static int idle, settle;

        public static void Restore()
        {
            settle = idle = 0;
            if (!hidden) return;
            var assets = Terraria.GameContent.TextureAssets.Cursors;
            for (int i = 0; i < Backup.Length; i++)
            {
                if (Backup[i] == null) continue;
                Texture2D t = assets[i].Value;
                if (t != null && !t.IsDisposed) t.SetData(Backup[i]);
                Backup[i] = null;
            }
            hidden = false;
        }

        public static void Update(bool want)
        {
            // never touch textures while the game is still loading its content
            if (Main.showSplash || Main.instance == null || !Main.instance.IsActive && ++idle < 120) return;
            if (++settle < 30) return;                       // half a second after attaching
            var assets = Terraria.GameContent.TextureAssets.Cursors;
            if (want)
            {
                for (int i = 0; i < assets.Length && i < Backup.Length; i++)
                {
                    if (Backup[i] != null || assets[i] == null || !assets[i].IsLoaded) continue;
                    Texture2D t = assets[i].Value;
                    if (t == null || t.IsDisposed || t.Format != SurfaceFormat.Color) continue;
                    var data = new Color[t.Width * t.Height];
                    t.GetData(data);
                    Backup[i] = data;
                    t.SetData(new Color[data.Length]);
                    hidden = true;
                }
            }
            else if (hidden) Restore();
        }
    }
}
