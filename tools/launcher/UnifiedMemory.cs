using System;
using System.Collections.Generic;

namespace RizzAmd
{
    /// <summary>
    /// Fits the Xbox unified-memory model onto the detected PC: which console the title
    /// should see, which budget preset fits, and the zero-copy switches that remove the
    /// RAM/VRAM copies a console never has to make.
    /// </summary>
    internal sealed class MemoryPlan
    {
        public string ConsoleKey = "series-s";
        public string ConsoleTitle = "Xbox Series S";
        public double TotalGb;
        public double GpuPoolGb;
        public double FastGb;
        public double SlowGb;
        public double SystemGb;
        public bool Fits;
        public bool RamOk;
        public string PresetKey = "safe";
        public string PresetTitle = "Safe";
        public Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<string> Notes = new List<string>();
        public List<string> Warnings = new List<string>();

        private static readonly string[] KeepPersonal =
        {
            "RIZZ_EXTRA_ARGS", "RIZZ_WARM_MODE", "VICTORY_SKIP_INTRO",
            "VICTORY_KBM_PC", "VICTORY_PANEL", "VICTORY_PANEL_POS"
        };

        public static string RecommendedConsole(Hardware hw)
        {
            bool canSeriesX = hw.VramGb >= 10.0 && (hw.RamGb <= 0 || hw.RamGb >= 15.0);
            return canSeriesX ? "series-x" : "series-s";
        }

        public static MemoryPlan ForConsole(string key, Hardware hw, Dictionary<string, string> current)
        {
            MemoryPlan p = new MemoryPlan();
            bool x = string.Equals(key, "series-x", StringComparison.OrdinalIgnoreCase);
            p.ConsoleKey = x ? "series-x" : "series-s";
            p.ConsoleTitle = x ? "Xbox Series X" : "Xbox Series S";
            p.TotalGb = x ? 16.0 : 10.0;
            p.GpuPoolGb = x ? 13.5 : 8.0;
            p.FastGb = x ? 10.0 : 8.0;
            p.SlowGb = x ? 3.5 : 0.0;
            p.SystemGb = x ? 2.5 : 2.0;
            p.Fits = hw.VramGb >= (x ? 10.0 : 7.5);
            p.RamOk = hw.RamGb <= 0 || hw.RamGb >= 15.0;
            p.PresetKey = (p.Fits && p.RamOk) ? "main-native" : "safe";

            PresetDef preset = null;
            foreach (PresetDef d in Catalog.Presets())
                if (d.Key == p.PresetKey) preset = d;
            if (preset != null)
            {
                foreach (KeyValuePair<string, string> kv in preset.Values) p.Values[kv.Key] = kv.Value;
                p.PresetTitle = preset.Title;
            }
            p.Values["RIZZ_CONSOLE"] = p.ConsoleKey;
            p.Values["RIZZ_PROFILE"] = p.PresetKey;

            // Console-like zero-copy: read the title's memory in place and copy in fine windows.
            p.Values["VICTORY_INPLACE"] = "3";
            p.Values["VICTORY_WINDOW_KB"] = (hw.VramGb > 0 && hw.VramGb < 10.0) ? "64" : "256";

            foreach (string k in KeepPersonal)
            {
                string v;
                if (current != null && current.TryGetValue(k, out v)) p.Values[k] = v;
            }

            p.Notes.Add("Title sees: " + p.ConsoleTitle + " \u2014 " + p.TotalGb.ToString("0.#") + " GB total");
            p.Notes.Add("GPU pool: " + p.GpuPoolGb.ToString("0.#") + " GB" +
                        (x ? " (10 GB fast + 3.5 GB slow)" : "") +
                        " \u00b7 system reserve: " + p.SystemGb.ToString("0.#") + " GB");
            p.Notes.Add("Budget profile: " + p.PresetTitle);
            p.Notes.Add("Zero-copy: in-place title memory (VICTORY_INPLACE=3), " +
                        p.Values["VICTORY_WINDOW_KB"] + " KiB copy windows");
            p.Notes.Add("Pagefile: " + hw.Pagefile + (hw.PagefileMaxMb > 0 && hw.PagefileMaxMb < 32768 ? " \u2014 32 GB or more recommended" : ""));
            if (hw.IsIntegrated) p.Notes.Add("Integrated GPU: memory is already unified \u2014 the zero-copy paths matter most here.");

            if (!p.Fits)
                p.Warnings.Add("VRAM (" + hw.VramGb.ToString("0.#") + " GB) is below the console GPU pool (" +
                               p.GpuPoolGb.ToString("0.#") + " GB): part of the title's memory streams through system RAM.");
            if (!p.RamOk)
                p.Warnings.Add("Only " + hw.RamGb.ToString("0.#") + " GB RAM \u2014 16 GB is the console-class target; close background apps.");
            if (hw.PagefileMaxMb > 0 && hw.PagefileMaxMb < 32768)
                p.Warnings.Add("Pagefile is " + hw.PagefileMaxMb + " MB \u2014 set it to 32 GB or more on the fastest SSD.");
            if (!hw.IsAmd) p.Warnings.Add("Non-AMD GPU \u2014 these paths are tuned for RDNA2+.");

            return p;
        }

        public static MemoryPlan Build(Hardware hw, Dictionary<string, string> current)
        {
            return ForConsole(RecommendedConsole(hw), hw, current);
        }

        public string Body()
        {
            List<string> lines = new List<string>(Notes);
            if (Warnings.Count > 0)
            {
                lines.Add("");
                foreach (string w in Warnings) lines.Add("[!] " + w);
            }
            return string.Join("\r\n", lines.ToArray());
        }
    }
}
