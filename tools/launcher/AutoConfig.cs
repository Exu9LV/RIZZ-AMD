using System;
using System.Collections.Generic;

namespace RizzAmd
{
    /// <summary>Turns the detected hardware into a concrete, tuned set of settings.</summary>
    internal sealed class AutoPlan
    {
        public string PresetKey = "safe";
        public string Title = "Safe";
        public Dictionary<string, string> Values;
        public List<string> Notes = new List<string>();
        public List<string> Warnings = new List<string>();

        private static readonly string[] KeepPersonal =
        {
            "RIZZ_EXTRA_ARGS", "RIZZ_WARM_MODE", "RIZZ_CONSOLE", "VICTORY_SKIP_INTRO",
            "VICTORY_KBM_PC", "VICTORY_PANEL", "VICTORY_PANEL_POS"
        };

        public static AutoPlan Build(Hardware hw, Dictionary<string, string> current)
        {
            AutoPlan plan = new AutoPlan();
            plan.Values = Catalog.Defaults();

            bool known = hw.VramGb > 0;
            bool bigVram = hw.VramGb >= 11.5;
            bool midVram = hw.VramGb >= 7.5 && hw.VramGb < 11.5;
            bool lowVram = known && hw.VramGb < 7.5;
            bool ramOk = hw.RamGb <= 0 || hw.RamGb >= 15.0;

            string presetKey = (bigVram && ramOk) ? "main-native" : "safe";
            PresetDef chosen = null;
            foreach (PresetDef pd in Catalog.Presets())
                if (pd.Key == presetKey) chosen = pd;
            if (chosen != null)
            {
                foreach (KeyValuePair<string, string> kv in chosen.Values) plan.Values[kv.Key] = kv.Value;
                plan.Title = chosen.Title;
            }
            plan.PresetKey = presetKey;

            int cores = hw.PhysicalCores > 0 ? hw.PhysicalCores : Math.Max(2, hw.LogicalCores / 2);
            int thin = Math.Max(3, Math.Min(8, cores - 1));
            int land = cores >= 8 ? 3 : 2;
            plan.Values["VICTORY_THIN_THREADS"] = thin.ToString();
            plan.Values["VICTORY_LAND_THREADS"] = land.ToString();
            plan.Values["RIZZ_WARM_JOBS"] = Math.Max(2, Math.Min(16, cores)).ToString();

            if (bigVram) plan.Values["VICTORY_SEGMENT_TIGHT"] = "92";
            else if (midVram) plan.Values["VICTORY_SEGMENT_TIGHT"] = "85";
            else plan.Values["VICTORY_SEGMENT_TIGHT"] = "80";

            foreach (string key in KeepPersonal)
            {
                string v;
                if (current != null && current.TryGetValue(key, out v)) plan.Values[key] = v;
            }

            string vramText = known ? hw.VramGb.ToString("0.#") + " GB VRAM" : "VRAM unknown";
            plan.Notes.Add("Profile: " + plan.Title + " \u2014 " + (bigVram ? vramText + ", standard budgets" : vramText + ", tight budgets"));
            plan.Notes.Add("Workers: " + thin + " thin / " + land + " land threads \u2014 " + cores + " physical cores (" + hw.LogicalCores + " logical)");
            plan.Notes.Add("Shader warm-up: " + plan.Values["RIZZ_WARM_JOBS"] + " jobs");
            plan.Notes.Add(bigVram
                ? "Frame generation stays off for the lowest latency; turn it on under Display for 2x display FPS."
                : "Frame generation stays off and budgets are tightened for stability.");
            plan.Notes.Add("Your game path and personal toggles (intro skip, HUD, input) are kept.");

            if (!hw.IsAmd && !hw.GpuName.StartsWith("Unknown")) plan.Warnings.Add("Non-AMD GPU detected \u2014 RIZZ AMD targets RDNA2+, results are unsupported.");
            if (lowVram) plan.Warnings.Add("Less than 8 GB VRAM: expect a black screen or out-of-memory errors.");
            if (hw.RamGb > 0 && hw.RamGb < 15.0) plan.Warnings.Add("Only " + hw.RamGb.ToString("0.#") + " GB RAM \u2014 16 GB is the target; Safe budgets applied.");
            if (hw.FreeVirtualGb > 0 && hw.FreeVirtualGb < 12.0) plan.Warnings.Add("Low free virtual memory (" + hw.FreeVirtualGb.ToString("0.#") + " GB) \u2014 run the 16 GB pagefile helper.");
            if (cores < 6) plan.Warnings.Add("Fewer than 6 physical cores \u2014 expect lower frame rates.");

            return plan;
        }

        public string SummaryText()
        {
            List<string> lines = new List<string>(Notes);
            return string.Join("\r\n", lines.ToArray());
        }

        public string WarningText()
        {
            if (Warnings.Count == 0) return "All checks passed for this machine.";
            return string.Join("\r\n", Warnings.ToArray());
        }
    }
}
