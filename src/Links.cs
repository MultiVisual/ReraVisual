using System;
using System.Diagnostics;
using System.IO;

namespace FoxVisuals
{
    /// <summary>Our pages, opened in the player's browser.</summary>
    static class Links
    {
        const string Discord = "https://discord.com/invite/PhByFpv6pc";
        const string Profile = "https://github.com/MultiVisual";
        const string Repository = "https://github.com/MultiVisual/ReraVisual";

        public static void OpenDiscord() { Open(Discord); }

        public static void OpenGitHub()
        {
            Open(Repository);
            Open(Profile);
        }

        /// <summary>The very first time the visuals go into a game on this PC: our Discord and GitHub profile, once.</summary>
        public static void FirstConnect()
        {
            try
            {
                string seen = Path.Combine(Config.Folder, "links_opened");
                if (File.Exists(seen)) return;
                Directory.CreateDirectory(Config.Folder);
                File.WriteAllText(seen, "");
            }
            catch (Exception e) { Log.Write("Links: " + e.Message); return; } // better never than on every start
            Open(Discord);
            Open(Profile);
        }

        static void Open(string url)
        {
            try { Process.Start(url); }
            catch (Exception e) { Log.Write("Links: " + e.Message); }
        }
    }
}
