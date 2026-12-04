using System;
using System.Collections.Generic;

namespace RizzAmd
{
    internal enum OptKind { Toggle, Number, NumberAuto, Text, Hex, Choice }

    internal sealed class Option
    {
        public string Key;
        public string Page;
        public string Label;
        public string Desc;
        public OptKind Kind;
        public string Def;
        public int Min;
        public int Max;
        public int Step = 1;
        public string Unit = "";
        public string[] Values;
        public string[] Labels;
        public bool SkipWhenEmpty;
    }

    internal sealed class PageDef
    {
        public string Id;
        public string Title;
        public string Subtitle;

        public PageDef(string id, string title, string subtitle)
        {
            Id = id; Title = title; Subtitle = subtitle;
        }
    }

    internal sealed class PresetDef
    {
        public string Key;
        public string Chip;
        public string Title;
        public Dictionary<string, string> Values;
    }

    /// <summary>Every runtime knob the launcher exposes, grouped by page, plus the three presets.</summary>
    internal static class Catalog
    {
        public const string LauncherVersion = "2.0";
        public const string EngineVersion = "Wave 14 / Stage 3.8";

        public static readonly PageDef[] Pages = new PageDef[]
        {
            new PageDef("system",   "My PC",                "Detected hardware and one-click auto configuration."),
            new PageDef("game",     "Game & Launch",        "Pick the target executable and how the runtime starts."),
            new PageDef("controls", "Controls",             "Keyboard, mouse and gamepad mapping."),
            new PageDef("display",  "Display & Frame Gen",  "Frame generation, pacing, sync and on-screen overlays."),
            new PageDef("fsr",      "AMD & FSR",            "FidelityFX upscaling, FSR 4K and RDNA shader paths."),
            new PageDef("uma",      "Unified Memory",       "Xbox memory model, zero-copy paths and pagefile fit."),
            new PageDef("quality",  "Rendering Quality",    "Ambient light, texture streaming and scalar behaviour."),
            new PageDef("pipeline", "Shaders & Pipelines",  "PSO caches, shader warm-up and worker budgets."),
            new PageDef("memory",   "Memory & VRAM",        "Residency, staging budgets, idle trims and pools."),
            new PageDef("cpu",      "Threads & CPU",        "Worker threads, affinity, spinning and join parts."),
            new PageDef("upload",   "Upload & Relay",       "Copy/relay paths, descriptor ports and driver I/O."),
            new PageDef("advanced", "Advanced",             "Extra environment, config files and raw overrides."),
            new PageDef("tools",    "Tools",                "Warm shaders, backups, diagnostics and helpers.")
        };

        public static readonly List<Option> All = new List<Option>();

        private static Option Add(Option o)
        {
            All.Add(o);
            return o;
        }

        private static Option Tog(string key, string page, string label, string desc, string def)
        {
            return Add(new Option { Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.Toggle, Def = def });
        }

        private static Option Num(string key, string page, string label, string desc, string def, int min, int max, int step, string unit)
        {
            return Add(new Option { Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.Number, Def = def, Min = min, Max = max, Step = step, Unit = unit ?? "" });
        }

        private static Option Auto(string key, string page, string label, string desc)
        {
            return Add(new Option { Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.NumberAuto, Def = "", SkipWhenEmpty = true });
        }

        private static Option Tri(string key, string page, string label, string desc)
        {
            return Add(new Option
            {
                Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.Choice, Def = "",
                Values = new string[] { "", "0", "1" },
                Labels = new string[] { "Auto", "Off", "On" },
                SkipWhenEmpty = true
            });
        }

        private static Option TxtAuto(string key, string page, string label, string desc)
        {
            return Add(new Option { Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.Text, Def = "", SkipWhenEmpty = true });
        }
        private static Option Txt(string key, string page, string label, string desc, string def)
        {
            return Add(new Option { Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.Text, Def = def });
        }

        private static Option HexOpt(string key, string page, string label, string desc, string def)
        {
            return Add(new Option { Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.Hex, Def = def });
        }

        private static Option Sel(string key, string page, string label, string desc, string def, string[] values, string[] labels)
        {
            return Add(new Option { Key = key, Page = page, Label = label, Desc = desc, Kind = OptKind.Choice, Def = def, Values = values, Labels = labels, SkipWhenEmpty = (def.Length == 0) });
        }

        static Catalog()
        {
            // ---------------------------------------------------------------- game
            Txt("RIZZ_EXTRA_ARGS", "game", "Extra arguments", "Appended to the runtime command line (optional).", "");
            Txt("RIZZ_RUNTIME", "game", "Engine binary", "Path to a different runtime exe (e.g. a newer fork build). Empty = RIZZ_AMD.exe.", "");
            Tog("VICTORY_SKIP_INTRO", "game", "Skip intro videos", "Fast-forwards Bink boot clips; in-game videos play normally.", "0");
            Tog("VICTORY_KBM_PC", "controls", "PC keyboard & mouse", "Translates the keyboard into the gamepad the title expects.", "1");
            TxtAuto("VICTORY_MOUSE_SENS", "controls", "Mouse sensitivity", "Look multiplier; empty = engine default (try 0.5 to 2.0).");
            Tri("VICTORY_MOUSE_INVERT_Y", "controls", "Invert mouse Y", "Flips vertical look.");
            Tog("RIZZ_OVERLAY", "game", "Status overlay", "Small strip with FG / FSR status while the game runs.", "1");
            Sel("RIZZ_OVERLAY_POS", "game", "Overlay position", "Top left is out of the way; under the HUD keeps it next to the telemetry panel.", "top-left",
                new string[] { "top-left", "top-center", "under-hud" },
                new string[] { "Top left", "Top centre", "Under the HUD" });
            Num("RIZZ_WARM_JOBS", "game", "Shader warm-up jobs", "Parallel workers used by Warm Shaders and --warm.", "6", 1, 16, 1, "jobs");
            Sel("RIZZ_WARM_MODE", "game", "Warm-up scope", "Used = earlier runs (fast). All = every known pipeline (can take hours).", "used",
                new string[] { "used", "all" }, new string[] { "Used pipelines", "All pipelines" });

            // ------------------------------------------------------------- display
            Tog("RIZZ_FRAMEGEN", "display", "Frame generation", "FSR 3.1.6 HUD-less 2x display FPS. Off = pure native, lowest latency.", "0");
            Tog("VICTORY_FRAMEGEN_EMA", "display", "Frame-time smoothing", "EMA pacing keeps generated frames evenly spaced.", "1");
            Tog("VICTORY_FRAMEGEN_AHEAD", "display", "Look-ahead submission", "Automatically set off while frame generation is enabled.", "1");
            Num("VICTORY_SUBMIT_FRAMES", "display", "Submitted frames", "2 = native pacing, 1 = smooth FG pacing. Auto-tuned with FG.", "2", 1, 3, 1, "fr");
            Tog("VICTORY_FRAMEGEN_HUDLESS", "display", "HUD-less FG capture", "Keeps the FPS HUD out of generated frames.", "1");
            Tog("VICTORY_ALLOW_TEARING", "display", "Allow tearing", "Lets the frame rate rise past the display refresh rate.", "1");
            Tog("VICTORY_VSYNC", "display", "Vertical sync", "Forces vsync. Usually off when tearing is allowed.", "0");
            Num("VICTORY_FRAME_INTERVAL_MS", "display", "Frame interval cap", "0 = uncapped; 16 ms is about 60 FPS, 1000 ms = 1 FPS.", "0", 0, 1000, 1, "ms");
            Num("VICTORY_TITLE_FPS", "display", "Title-bar FPS refresh", "How often the window title FPS is refreshed. 0 = off.", "60", 0, 240, 5, "");
            Tog("VICTORY_PANEL", "display", "FPS / frame-time HUD", "Built-in telemetry overlay. Press F3 in game to toggle.", "1");
            Sel("VICTORY_PANEL_POS", "display", "HUD position", "Corner used by the telemetry overlay.", "top-right",
                new string[] { "top-right", "top-left", "bottom-right", "bottom-left" },
                new string[] { "Top right", "Top left", "Bottom right", "Bottom left" });

            // ----------------------------------------------------------- amd / fsr
            Sel("RIZZ_CONSOLE", "uma", "Console model", "Series X unlocks 4K FSR and a larger memory budget; Series S stays tight.", "series-s",
                new string[] { "series-s", "series-x" }, new string[] { "Series S (default)", "Series X" });
            Tog("VICTORY_FSR_PC", "fsr", "FSR upscaler", "FidelityFX Super Resolution post pass (uses the bundled fidelityfx DLLs).", "1");
            Sel("VICTORY_UPSCALER", "fsr", "Upscaler", "6 = the title's own upscaler, 7 = FidelityFX. Auto = engine default.", "",
                new string[] { "", "6", "7" }, new string[] { "Auto", "Title's own (6)", "FidelityFX (7)" });
            TxtAuto("VICTORY_FFX_SCALE", "fsr", "FidelityFX scale", "0.5 to 1.0; empty = engine default.");
            TxtAuto("VICTORY_RENDER_SCALE", "fsr", "Render scale", "0.5 to 1.0 internal render scale; empty = engine default.");
            Sel("VICTORY_FSR_4K", "fsr", "FSR 4K mode", "Quality, balanced or performance. Needs Series X and 3840x2160 output.", "0",
                new string[] { "0", "quality", "balanced", "performance" }, new string[] { "Off (0)", "Quality", "Balanced", "Performance" });
            Sel("VICTORY_OUTPUT", "fsr", "Output resolution", "Overrides the title's output mode; Auto = the title's own.", "",
                new string[] { "", "1920x1080", "2560x1440", "1280x720", "1664x936", "3840x2160" },
                new string[] { "Auto", "1920x1080", "2560x1440", "1280x720", "1664x936", "3840x2160" });
            Tri("VICTORY_RDNA_FLOAT", "fsr", "RDNA float paths", "Native RDNA float codegen in translated shaders.");
            Tri("VICTORY_SHADER_OPT", "fsr", "Shader optimisation", "Extra optimisation pass over generated shaders.");
            Tri("VICTORY_F16_NEAREST", "fsr", "FP16 nearest filtering", "Nearest sampling for FP16 textures.");
            Tri("VICTORY_GROUP_SYNC", "fsr", "Group sync", "Group-wide synchronisation in translated shaders.");
            TxtAuto("VICTORY_D3D12_ADAPTER", "fsr", "GPU adapter match", "Name substring, e.g. RX 6700 XT. Empty = default adapter.");
            Tri("VICTORY_D3D12_DEBUG", "fsr", "D3D12 debug layer", "Validation layer for diagnostics; very slow.");
            // ------------------------------------------------------------- unified memory
            TxtAuto("VICTORY_INPLACE", "uma", "In-place title memory", "0 = off, 3 = read title memory in place wherever possible. Empty = engine default.");
            TxtAuto("VICTORY_INPLACE_MB", "uma", "In-place budget", "Cap for in-place buffers in MB; empty = engine default.");
            Tri("VICTORY_STAGE3_UMA_SECTION", "uma", "Zero-copy UMA sections", "Place title sections in GPU-visible memory with no copies (UMA / ReBAR).");
            TxtAuto("VICTORY_STAGE3_UMA_MAX_KB", "uma", "UMA section limit", "Largest section placed zero-copy, in KiB; empty = engine default.");
            TxtAuto("VICTORY_WINDOW_KB", "uma", "Copy window", "Copy windows over title memory in KiB; 64 copies finer, less is moved.");
            Tri("VICTORY_PORT_CONSTANTS", "uma", "Port 1 in-place buffers", "Keep title graphics memory in place; nothing is sent up or fetched back.");
            TxtAuto("VICTORY_TEXTURE_BUDGET_MB", "uma", "Texture copy budget", "Cap for texture copies in MB; empty = engine default.");
            // ------------------------------------------------------------- quality
            Txt("VICTORY_AMBIENT", "quality", "Ambient light", "Scene ambient multiplier (float).", "0.75");
            Txt("VICTORY_AMBIENT_AIR", "quality", "Ambient light: air", "Aerial / sky ambient multiplier (float).", "1.5");
            Txt("VICTORY_AMBIENT_REFLECT", "quality", "Ambient light: reflections", "Reflection ambient multiplier (float).", "1.0");
            TxtAuto("VICTORY_AMBIENT_SHADE", "quality", "Ambient light: shade", "Shade term of the ambient stand-in; empty = engine default.");
            TxtAuto("VICTORY_AMBIENT_RT", "quality", "Ambient light: ray-traced", "Ray-traced ambient term; empty = engine default.");
            TxtAuto("VICTORY_AMBIENT_SETTLE", "quality", "Ambient settle", "Seconds for the ambient mean to settle; empty = engine default.");
            Tog("VICTORY_SCALAR_SPLITS", "quality", "Scalar splits", "Splits scalar updates across frames (experimental).", "0");
            Num("VICTORY_SHOW_AFTER", "quality", "Show after", "Frames before a streamed texture becomes visible.", "1", 0, 10, 1, "f");
            Num("VICTORY_KEEP_SHOWN", "quality", "Keep shown", "Extra frames a texture stays visible after use.", "2", 0, 16, 1, "f");
            Num("VICTORY_TEXTURE_AWAY_MS", "quality", "Texture away timeout", "How long an unused texture stays resident.", "10000", 0, 60000, 100, "ms");
            Tog("VICTORY_TEXTURE_NO_WAIT", "quality", "Never wait for textures", "Skips blocking when a texture is not ready.", "1");
            Tri("VICTORY_TEXTURE_FILL", "quality", "Fill first-use textures", "Fills a texture on first use instead of leaving it empty (helps garbled UI text).");
            TxtAuto("VICTORY_TEXTURE_MAX", "quality", "Texture size cap", "Largest texture level in pixels; empty = engine default. Try 2048 or 1024 to save VRAM.");
            Tri("VICTORY_TEXTURE_STORE", "quality", "Keep larger mips", "Keeps larger texture levels from earlier runs, so they are not re-uploaded.");
            TxtAuto("VICTORY_HELD_LEVELS", "quality", "Hold texture levels", "0 = keep whole textures; 1 = keep only the level first viewed (much less RAM).");
            Tri("VICTORY_MAP_LEAN", "memory", "Lean memory mapping", "Maps title memory with less overhead (VICTORY_MAP_LEAN).");
            Tri("VICTORY_TEXTURE_FILL", "quality", "Fill first-use textures", "Fills a texture on first use instead of leaving it empty (helps garbled UI text).");
            TxtAuto("VICTORY_TEXTURE_MAX", "quality", "Texture size cap", "Largest texture level in pixels; empty = engine default. Try 2048 or 1024 to save VRAM.");
            Tri("VICTORY_TEXTURE_STORE", "quality", "Keep larger mips", "Keeps larger texture levels from earlier runs, so they are not re-uploaded.");
            TxtAuto("VICTORY_HELD_LEVELS", "quality", "Hold texture levels", "0 = keep whole textures; 1 = keep only the level first viewed (much less RAM).");
            Tri("VICTORY_MAP_LEAN", "memory", "Lean memory mapping", "Maps title memory with less overhead (VICTORY_MAP_LEAN).");
            Num("VICTORY_TEXTURE_LOOK_MS", "quality", "Texture look-ahead", "How far ahead texture requests are inspected.", "350", 0, 5000, 10, "ms");
            Auto("VICTORY_TEXTURE_KEEP_PERCENT", "quality", "Texture keep %", "Share of the texture pool kept resident. Empty = engine default.");
            Auto("VICTORY_TEXTURE_ROOM_PERCENT", "quality", "Texture room %", "Share of VRAM reserved for textures. Empty = engine default.");
            Auto("VICTORY_TEXTURE_STAGE_MB", "quality", "Texture stage MB", "Staging budget for texture uploads. Empty = engine default.");

            // ------------------------------------------------------------ pipeline
            HexOpt("VICTORY_SKIP_PIPELINES", "pipeline", "Skip pipeline hash", "Hex id of a pipeline PSO skipped during warm-up.", "240cb516c1af0bc3");
            Tog("VICTORY_LIBRARY", "pipeline", "Pipeline library cache", "Persistently stores compiled pipelines under cache.", "1");
            Tog("VICTORY_LIBRARY_STORE_LATER", "pipeline", "Deferred cache writes", "Avoids blocking the first frame on cache writes.", "1");
            Num("VICTORY_LIBRARY_SAVE_S", "pipeline", "Library save interval", "Seconds between pipeline-library flushes.", "60", 0, 600, 5, "s");
            Tog("VICTORY_PIPELINE_BOOK", "pipeline", "Pipeline bookkeeping", "Tracks PSO usage for the library.", "1");
            Num("VICTORY_PIPELINE_WORKERS", "pipeline", "PSO worker threads", "Threads compiling pipelines in parallel.", "2", 1, 16, 1, "t");
            Num("VICTORY_SCREEN_WORKERS", "pipeline", "Screen worker threads", "Threads preparing screen-space work.", "1", 1, 8, 1, "t");
            Num("VICTORY_COMPUTE_WAIT_MS", "pipeline", "Compute wait cap", "Upper bound for waiting on compute work.", "5000", 0, 60000, 100, "ms");
            Num("VICTORY_COMPUTE_LATE_WAIT_MS", "pipeline", "Compute late wait", "Late-frame compute wait before giving up.", "400", 0, 60000, 50, "ms");
            Num("VICTORY_SCREEN_WAIT_MS", "pipeline", "Screen wait cap", "Upper bound for screen-space dependency waits.", "500", 0, 60000, 50, "ms");
            Num("VICTORY_PIPELINE_WAIT_MS", "pipeline", "Pipeline wait cap", "How long a frame may wait for a cold pipeline.", "200", 0, 60000, 25, "ms");
            Num("VICTORY_PIPELINE_FIRST_WAIT_MS", "pipeline", "First-use pipeline wait", "Grace period for a pipeline seen for the first time.", "12", 0, 60000, 1, "ms");
            Num("VICTORY_PIPELINE_FIRST_CS_MS", "pipeline", "First-use compute wait", "Grace period for a first-use compute pipeline.", "20", 0, 60000, 1, "ms");

            // -------------------------------------------------------------- memory
            Tog("VICTORY_RESIDENCY", "memory", "Auto VRAM residency", "Keeps hot resources resident and evicts cold ones.", "1");
            Num("VICTORY_SEGMENT_TIGHT", "memory", "VRAM segment tightness", "Higher = tighter allocation packing, less headroom.", "92", 50, 100, 1, "%");
            Sel("VICTORY_WAIT_RESIDENT", "memory", "Wait for residency", "Which resources block until they are resident.", "textures",
                new string[] { "textures", "all", "off" }, new string[] { "Textures only", "All resources", "Off" });
            Num("VICTORY_SCRATCH_SPARE_MB", "memory", "Scratch spare", "VRAM kept free for scratch allocations.", "128", 0, 2048, 8, "MB");
            Num("VICTORY_READ_KEEP_MB", "memory", "Read keep", "VRAM kept for read-back buffers.", "32", 0, 512, 8, "MB");
            Num("VICTORY_STAGING_IDLE_MS", "memory", "Staging idle timeout", "How long staging memory may sit idle.", "1500", 0, 60000, 50, "ms");
            Num("VICTORY_WINDOW_IDLE_MS", "memory", "Window idle timeout", "How long an idle window buffer is kept.", "2500", 0, 60000, 50, "ms");
            Tog("VICTORY_KEEP_FREED", "memory", "Keep freed blocks", "Retains freed blocks instead of returning them.", "0");
            Num("VICTORY_LIST_IDLE_MOST", "memory", "Idle list cap", "Most allocations kept in the idle list.", "512", 0, 4096, 16, "");
            Num("VICTORY_LIST_IDLE_TRIM_S", "memory", "Idle list trim", "Seconds between idle-list trims.", "60", 0, 600, 5, "s");
            Num("VICTORY_LATE_WAIT_LISTS", "memory", "Late wait lists", "Lists consulted during late-frame waits.", "256", 0, 4096, 16, "");
            Num("VICTORY_BURY_LAG", "memory", "Bury lag", "Deferred-reuse lag in frames.", "4", 0, 16, 1, "f");
            Num("VICTORY_SNAPSHOT_POOL", "memory", "Snapshot pool", "Reusable snapshots kept for the shadow pool.", "32", 0, 256, 4, "");
            Auto("VICTORY_STAGING_MAX_MB", "memory", "Staging budget", "Hard cap for staging memory. Empty = engine default.");
            Auto("VICTORY_WINDOW_BUDGET_MB", "memory", "Window budget", "Budget for window / swap-chain buffers. Empty = engine default.");
            Auto("VICTORY_SEND_SPARE_MB", "memory", "Send spare", "Spare VRAM reserved for submit/relay. Empty = engine default.");
            Auto("VICTORY_CARD_BUFFERS_MIN_KB", "memory", "Card buffers minimum", "Smallest card-buffer allocation. Empty = engine default.");
            Auto("VICTORY_CARD_BUFFERS_MB", "memory", "Card buffers MB", "Total budget for card buffers. Empty = engine default.");
            Auto("VICTORY_CARD_ROOM_FOR_TARGETS_MB", "memory", "Card room for targets", "Room reserved for render targets. Empty = engine default.");

            // ----------------------------------------------------------------- cpu
            Tog("VICTORY_THIN", "cpu", "Thin worker pool", "Uses a lean worker pool for frame assembly.", "1");
            Num("VICTORY_THIN_THREADS", "cpu", "Thin threads", "Worker threads in the thin pool.", "5", 1, 16, 1, "t");
            Num("VICTORY_LAND_THREADS", "cpu", "Land threads", "Threads finishing landed submissions.", "2", 1, 16, 1, "t");
            Tog("VICTORY_LAND_SKIP", "cpu", "Skip land pass", "Skips the land pass when nothing needs it.", "1");
            Tog("VICTORY_LANE_CORE", "cpu", "Lane / core binding", "Binds worker lanes to physical cores.", "1");
            Tog("VICTORY_STAGE3_UNPIN_AFFINITY", "cpu", "Virtualise affinity", "Balanced scheduling instead of hard pinning.", "1");
            Tog("VICTORY_WIDE_BACK", "cpu", "Wide back-pressure", "Wider submission back-pressure window.", "1");
            Num("VICTORY_WIDE_SPIN", "cpu", "Wide spin", "Spin cycles before yielding (0 = off).", "0", 0, 100, 1, "");
            Tog("VICTORY_HELPER_PRIORITY", "cpu", "Elevate helper threads", "Runs helper threads at above-normal priority.", "1");
            Num("VICTORY_JOIN_PARTS", "cpu", "Join parts", "Pieces a submission is split into.", "12", 0, 64, 1, "");
            Tog("VICTORY_HEAP_RECHECK", "cpu", "Heap recheck", "Rechecks heap state on each pass.", "0");
            Tog("VICTORY_WC_NO_BACK", "cpu", "Write-combine no-back", "Uses write-combined no-back buffers.", "1");
            Tog("VICTORY_WC_KEEP_STORES", "cpu", "Keep write-combine stores", "Keeps write-combine stores in order.", "1");
            Num("VICTORY_WC_NO_BACK_MIN_KB", "cpu", "No-back minimum", "Smallest buffer moved to no-back memory.", "256", 0, 65536, 64, "KB");

            // -------------------------------------------------------------- upload
            Num("VICTORY_CARD_STEPS", "upload", "Card steps", "Upload steps carded per submission.", "2", 0, 8, 1, "");
            Tog("VICTORY_PLACED_ORDER", "upload", "Placed order", "Keeps placed resources in declaration order.", "1");
            Tog("VICTORY_FETCH_CHECK", "upload", "Fetch check", "Validates fetched resources before use.", "1");
            Num("VICTORY_RELAY", "upload", "Relay level", "0 = off, higher = more relay batching.", "2", 0, 4, 1, "");
            Tog("VICTORY_RELAY_COPY", "upload", "Relay copy", "Routes copies through the relay queue.", "1");
            Num("VICTORY_CARD_REHASH_RUNS", "upload", "Card rehash runs", "Re-hash passes over the card table.", "1", 0, 8, 1, "");
            Tog("VICTORY_JOIN_COPIES", "upload", "Join copies", "Merges adjacent copy submissions.", "1");
            Tog("VICTORY_JOIN_BARRIERS", "upload", "Join barriers", "Merges adjacent barriers.", "1");
            Tog("VICTORY_UP_QUEUE", "upload", "Upload queue", "Queues uploads instead of submitting inline.", "1");
            Num("VICTORY_INDIRECT_WINDOW", "upload", "Indirect window", "Frames an indirect batch may span.", "0", 0, 32, 1, "f");
            Num("VICTORY_INDIRECT_BATCH", "upload", "Indirect batch", "Draws per indirect batch.", "1", 0, 64, 1, "");
            Num("VICTORY_MAP_THREADS", "upload", "Map threads", "Threads mapping upload memory.", "1", 1, 8, 1, "t");
            Tog("VICTORY_CARD_AWAKE", "upload", "Card awake", "Keeps the card table awake between frames.", "1");
            Tog("VICTORY_UPLOAD_AHEAD", "upload", "Upload ahead", "Uploads one frame ahead of submission.", "1");
            Num("VICTORY_HOLES_ONCE", "upload", "Holes once", "Hole resolution attempts per submission.", "30", 0, 256, 1, "");
            Tog("VICTORY_FILE_CACHE", "upload", "File cache", "Caches file reads used for uploads.", "1");
            Tog("VICTORY_FILL_TITLE", "upload", "Fill title constants on card", "Fills constant buffers on the card, not from the CPU (fixes stretched meshes on the RX 580 fork).", "1");
            Tog("VICTORY_CLOSED_PLAN", "upload", "Closed plan", "Uses a closed submission plan.", "1");
            Tog("VICTORY_PORT_JOURNAL", "upload", "Port journal", "Journals descriptor port changes.", "1");
            Tog("VICTORY_PORT_GUARD", "upload", "Port guard", "Guards against out-of-range descriptor ports.", "1");
            Tog("VICTORY_PORT_DESCRIPTORS", "upload", "Port descriptors", "Serves descriptors from the port table.", "1");
            Tog("VICTORY_SWEEP_ASYNC", "upload", "Async sweep", "Sweeps retired resources asynchronously.", "1");
            Tog("VICTORY_FILE_PHYSICAL", "upload", "File-backed physical", "Maps upload buffers from files. Off on Win10 / non-ReBAR.", "0");
            Tog("VICTORY_STAGING_BAR", "upload", "BAR staging", "Stages uploads through the GPU upload BAR.", "0");
        }

        // ---------------------------------------------------------------- defaults
        public static Dictionary<string, string> Defaults()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Option o in All) d[o.Key] = o.Def;
            d["RIZZ_FRAMEGEN"] = "0";
            d["RIZZ_PROFILE"] = "main-native";
            return d;
        }

        public static List<Option> ForPage(string page)
        {
            List<Option> list = new List<Option>();
            foreach (Option o in All) if (o.Page == page) list.Add(o);
            return list;
        }

        // ----------------------------------------------------------------- presets
        private static void Set(Dictionary<string, string> d, string key, string value)
        {
            d[key] = value;
        }

        private static Dictionary<string, string> MakeMain(bool fg)
        {
            Dictionary<string, string> d = Defaults();
            d["RIZZ_PROFILE"] = fg ? "main-fg" : "main-native";
            d["RIZZ_CONSOLE"] = "series-x";
            d["RIZZ_FRAMEGEN"] = fg ? "1" : "0";
            d["VICTORY_FIDELITYFX_FRAMEGEN"] = fg ? "1" : "0";
            d["VICTORY_FRAMEGEN_AHEAD"] = fg ? "0" : "1";
            d["VICTORY_SUBMIT_FRAMES"] = fg ? "1" : "2";
            d["VICTORY_VSYNC"] = "0";
            d["VICTORY_ALLOW_TEARING"] = "1";
            d["VICTORY_THIN_THREADS"] = "5";
            d["VICTORY_FILE_PHYSICAL"] = "0";
            d["VICTORY_STAGING_BAR"] = "0";
            d["VICTORY_SEGMENT_TIGHT"] = "92";
            d["VICTORY_STAGING_IDLE_MS"] = "1500";
            d["VICTORY_WINDOW_IDLE_MS"] = "2500";
            d["VICTORY_SCRATCH_SPARE_MB"] = "128";
            d["VICTORY_READ_KEEP_MB"] = "32";
            d["VICTORY_LIST_IDLE_MOST"] = "512";
            d["VICTORY_LIST_IDLE_TRIM_S"] = "60";
            d["VICTORY_LATE_WAIT_LISTS"] = "256";
            d["VICTORY_SNAPSHOT_POOL"] = "32";
            return d;
        }

        private static Dictionary<string, string> MakeBalanced()
        {
            Dictionary<string, string> d = MakeMain(false);
            d["RIZZ_PROFILE"] = "balanced";
            d["RIZZ_CONSOLE"] = "series-x";
            d["RIZZ_FRAMEGEN"] = "0";
            d["VICTORY_FIDELITYFX_FRAMEGEN"] = "0";
            d["VICTORY_SUBMIT_FRAMES"] = "2";
            d["VICTORY_OUTPUT"] = "1920x1080";
            d["VICTORY_RENDER_SCALE"] = "0.85";
            d["VICTORY_UPSCALER"] = "7";
            d["VICTORY_TEXTURE_MAX"] = "2048";
            d["VICTORY_TEXTURE_LOOK_MS"] = "1000";
            d["VICTORY_KEEP_SHOWN"] = "3";
            d["VICTORY_TEXTURE_AWAY_MS"] = "20000";
            d["VICTORY_INPLACE"] = "3";
            d["VICTORY_WINDOW_KB"] = "128";
            d["VICTORY_SEGMENT_TIGHT"] = "92";
            d["VICTORY_ALLOW_TEARING"] = "1";
            d["VICTORY_VSYNC"] = "0";
            d["VICTORY_THIN_THREADS"] = "5";
            return d;
        }
        private static Dictionary<string, string> MakeBoost()
        {
            Dictionary<string, string> d = MakeSafe();
            d["RIZZ_PROFILE"] = "boost";
            d["RIZZ_CONSOLE"] = "series-s";
            d["RIZZ_FRAMEGEN"] = "0";
            d["VICTORY_FIDELITYFX_FRAMEGEN"] = "0";
            d["VICTORY_SUBMIT_FRAMES"] = "1";
            d["VICTORY_ALLOW_TEARING"] = "1";
            d["VICTORY_VSYNC"] = "0";
            d["VICTORY_SEGMENT_TIGHT"] = "80";
            d["VICTORY_TEXTURE_KEEP_PERCENT"] = "40";
            d["VICTORY_TEXTURE_ROOM_PERCENT"] = "65";
            d["VICTORY_INPLACE"] = "3";
            d["VICTORY_WINDOW_KB"] = "64";
            d["VICTORY_RENDER_SCALE"] = "0.7";
            d["VICTORY_UPSCALER"] = "7";
            d["VICTORY_THIN_THREADS"] = "5";
            return d;
        }
        private static Dictionary<string, string> MakeSafe()
        {
            Dictionary<string, string> d = Defaults();
            d["RIZZ_PROFILE"] = "safe";
            d["RIZZ_CONSOLE"] = "series-s";
            d["RIZZ_FRAMEGEN"] = "0";
            d["VICTORY_FIDELITYFX_FRAMEGEN"] = "0";
            d["VICTORY_FRAMEGEN_AHEAD"] = "1";
            d["VICTORY_SUBMIT_FRAMES"] = "1";
            d["VICTORY_VSYNC"] = "1";
            d["VICTORY_ALLOW_TEARING"] = "0";
            d["VICTORY_THIN_THREADS"] = "4";
            d["VICTORY_FILE_PHYSICAL"] = "1";
            d["VICTORY_STAGING_BAR"] = "0";
            d["VICTORY_SEGMENT_TIGHT"] = "85";
            d["VICTORY_STAGING_IDLE_MS"] = "1000";
            d["VICTORY_WINDOW_IDLE_MS"] = "2000";
            d["VICTORY_SCRATCH_SPARE_MB"] = "32";
            d["VICTORY_READ_KEEP_MB"] = "16";
            d["VICTORY_LIST_IDLE_MOST"] = "128";
            d["VICTORY_LIST_IDLE_TRIM_S"] = "30";
            d["VICTORY_LATE_WAIT_LISTS"] = "128";
            d["VICTORY_SNAPSHOT_POOL"] = "24";
            d["VICTORY_TEXTURE_KEEP_PERCENT"] = "54";
            d["VICTORY_TEXTURE_ROOM_PERCENT"] = "74";
            d["VICTORY_TEXTURE_STAGE_MB"] = "64";
            d["VICTORY_STAGING_MAX_MB"] = "96";
            d["VICTORY_WINDOW_BUDGET_MB"] = "96";
            d["VICTORY_SEND_SPARE_MB"] = "24";
            d["VICTORY_CARD_BUFFERS_MIN_KB"] = "128";
            d["VICTORY_CARD_BUFFERS_MB"] = "768";
            d["VICTORY_CARD_ROOM_FOR_TARGETS_MB"] = "1536";
            return d;
        }

        public static List<PresetDef> Presets()
        {
            List<PresetDef> p = new List<PresetDef>();
            p.Add(new PresetDef { Key = "main-native", Chip = "Main \u00b7 Native", Title = "Main \u2014 pure native", Values = MakeMain(false) });
            p.Add(new PresetDef { Key = "main-fg", Chip = "Main \u00b7 FG 2x", Title = "Main \u2014 frame generation", Values = MakeMain(true) });
            p.Add(new PresetDef { Key = "safe", Chip = "Safe \u00b7 8\u201312 GB", Title = "Safe mode \u2014 8\u201312 GB VRAM", Values = MakeSafe() });
            p.Add(new PresetDef { Key = "boost", Chip = "Boost FPS", Title = "Boost \u2014 low FPS rescue", Values = MakeBoost() });
            p.Add(new PresetDef { Key = "balanced", Chip = "Balanced", Title = "Balanced \u2014 quality and FPS", Values = MakeBalanced() });
            return p;
        }

        private static readonly string[] TuningKeys =
        {
            "RIZZ_EXTRA_ARGS", "RIZZ_WARM_JOBS", "RIZZ_WARM_MODE",
            "VICTORY_THIN_THREADS", "VICTORY_LAND_THREADS",
            "VICTORY_INPLACE", "VICTORY_INPLACE_MB", "VICTORY_STAGE3_UMA_SECTION",
            "VICTORY_STAGE3_UMA_MAX_KB", "VICTORY_WINDOW_KB", "VICTORY_PORT_CONSTANTS",
            "VICTORY_TEXTURE_BUDGET_MB"
        };

        private static bool IsTuningKey(string key)
        {
            foreach (string k in TuningKeys) if (k == key) return true;
            return false;
        }

        public static string MatchPreset(Dictionary<string, string> values)
        {
            foreach (PresetDef p in Presets())
            {
                bool same = true;
                foreach (Option o in All)
                {
                    if (IsTuningKey(o.Key)) continue;
                    string a, b;
                    p.Values.TryGetValue(o.Key, out a);
                    values.TryGetValue(o.Key, out b);
                    if ((a ?? "") != (b ?? "")) { same = false; break; }
                }
                if (same) return p.Key;
            }
            return "";
        }

        public static Option Find(string key)
        {
            foreach (Option o in All) if (o.Key == key) return o;
            return null;
        }
    }
}
