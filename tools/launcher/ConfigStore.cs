using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RizzAmd
{
    /// <summary>Reads and writes the three small batch files the runtime bootstrap consumes.</summary>
    internal static class ConfigStore
    {
        public const string GameFile = "config.bat";
        public const string SettingsFile = "rizz_config.bat";
        public const string CustomEnvFile = "custom_env.bat";
        private const string CustomEnvMarker = "REM ===== custom environment (edit in launcher) =====";

        private static readonly Regex SetLine =
            new Regex("^\\s*set\\s+\"([A-Za-z0-9_]+)=(.*)\"\\s*$", RegexOptions.Compiled);

        public static string Get(Dictionary<string, string> values, string key)
        {
            string v;
            if (values != null && values.TryGetValue(key, out v)) return v ?? "";
            return "";
        }

        public static void Load(string root, Dictionary<string, string> values, out string gameExe, out string customEnv, out bool consoleExplicit)
        {
            gameExe = "";
            customEnv = "";
            consoleExplicit = false;

            string game = Path.Combine(root, GameFile);
            string gameDir = "";
            if (File.Exists(game))
            {
                foreach (string line in SafeLines(game))
                {
                    Match m = SetLine.Match(line);
                    if (!m.Success) continue;
                    string k = m.Groups[1].Value.ToUpperInvariant();
                    string v = m.Groups[2].Value;
                    if (k == "GAME_DIR") gameDir = v;
                    else if (k == "GAME_EXE") gameExe = v;
                }
            }
            if (gameExe.IndexOf("%GAME_DIR%", StringComparison.OrdinalIgnoreCase) >= 0)
                gameExe = gameExe.Replace("%GAME_DIR%", gameDir);

            string settings = Path.Combine(root, SettingsFile);
            if (File.Exists(settings))
            {
                foreach (string line in SafeLines(settings))
                {
                    Match m = SetLine.Match(line);
                    if (!m.Success) continue;
                    string k = m.Groups[1].Value;
                    Option o = Catalog.Find(k);
                    if (o != null || k.StartsWith("RIZZ_", StringComparison.OrdinalIgnoreCase))
                    {
                        values[k] = m.Groups[2].Value;
                        if (string.Equals(k, "RIZZ_CONSOLE", StringComparison.OrdinalIgnoreCase)) consoleExplicit = true;
                    }
                }
            }

            customEnv = LoadCustomEnv(Path.Combine(root, CustomEnvFile));
        }

        private static string[] SafeLines(string path)
        {
            try { return File.ReadAllLines(path, Encoding.UTF8); }
            catch { return new string[0]; }
        }

        public static string LoadCustomEnv(string path)
        {
            if (!File.Exists(path)) return "";
            string[] lines;
            try { lines = File.ReadAllLines(path, Encoding.UTF8); }
            catch { return ""; }
            int start = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].IndexOf(CustomEnvMarker, StringComparison.Ordinal) >= 0) { start = i + 1; break; }
            }
            if (start < 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = start; i < lines.Length; i++)
            {
                if (i > start) sb.Append("\r\n");
                sb.Append(lines[i]);
            }
            return sb.ToString();
        }

        public static void SaveGame(string root, string exe)
        {
            string dir = "";
            string name = "";
            try
            {
                dir = Path.GetDirectoryName(exe) ?? "";
                name = Path.GetFileName(exe) ?? "";
            }
            catch { }

            List<string> lines = new List<string>();
            lines.Add("@echo off");
            lines.Add("REM ============================================================================");
            lines.Add("REM  RIZZ AMD - game target (written by the launcher)");
            lines.Add("REM  You can edit GAME_DIR / GAME_EXE by hand; the launcher re-reads them.");
            lines.Add("REM ============================================================================");
            lines.Add("");
            lines.Add("set \"GAME_DIR=" + Escape(dir) + "\"");
            lines.Add("set \"GAME_EXE=%GAME_DIR%\\" + Escape(name) + "\"");
            Write(Path.Combine(root, GameFile), lines);
        }

        public static void SaveSettings(string root, Dictionary<string, string> values)
        {
            bool fg = Get(values, "RIZZ_FRAMEGEN") == "1";
            values["VICTORY_FRAMEGEN_HUDLESS"] = "1";
            values["VICTORY_FIDELITYFX_FRAMEGEN"] = fg ? "1" : "0";
            if (fg)
            {
                values["VICTORY_FRAMEGEN_AHEAD"] = "0";
                values["VICTORY_SUBMIT_FRAMES"] = "1";
            }

            string profile = Get(values, "RIZZ_PROFILE");
            if (profile.Length == 0) profile = Catalog.MatchPreset(values);
            if (profile.Length == 0) profile = "custom";

            List<string> lines = new List<string>();
            lines.Add("@echo off");
            lines.Add("REM ============================================================================");
            lines.Add("REM  RIZZ AMD - launcher settings (generated by rizz-amd.exe " + Catalog.LauncherVersion + ")");
            lines.Add("REM  The launcher rewrites this file on every save; use custom_env.bat for extras.");
            lines.Add("REM ============================================================================");
            lines.Add("");
            lines.Add("set \"RIZZ_LAUNCHER=" + Catalog.LauncherVersion + "\"");
            lines.Add("set \"RIZZ_PROFILE=" + Escape(profile) + "\"");
            lines.Add("");
            foreach (Option o in Catalog.All)
            {
                string v = Get(values, o.Key);
                if (o.SkipWhenEmpty && v.Trim().Length == 0) continue;
                lines.Add("set \"" + o.Key + "=" + Escape(v) + "\"");
            }
            lines.Add("");
            lines.Add("set \"VICTORY_FIDELITYFX_FRAMEGEN=" + (fg ? "1" : "0") + "\"");
            Write(Path.Combine(root, SettingsFile), lines);
        }

        public static void SaveCustomEnv(string root, string content)
        {
            List<string> lines = new List<string>();
            lines.Add("@echo off");
            lines.Add("REM ============================================================================");
            lines.Add("REM  RIZZ AMD - extra environment (advanced, optional)");
            lines.Add("REM  Plain batch lines, e.g. set \"NAME=value\". Sourced after rizz_config.bat.");
            lines.Add("REM ============================================================================");
            lines.Add(CustomEnvMarker);
            if (!string.IsNullOrEmpty(content))
            {
                foreach (string l in content.Replace("\r\n", "\n").Split('\n'))
                    lines.Add(l.TrimEnd('\r'));
            }
            Write(Path.Combine(root, CustomEnvFile), lines);
        }

        private static void Write(string path, List<string> lines)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string l in lines) sb.Append(l).Append("\r\n");
            try { File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false)); }
            catch { }
        }

        /// <summary>Batch-safe value: quotes become apostrophes, percent signs are doubled.</summary>
        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\"", "'").Replace("%", "%%");
        }
    }
}
