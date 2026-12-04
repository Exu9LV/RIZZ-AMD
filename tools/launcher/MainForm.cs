using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RizzAmd
{
    internal sealed class MainForm : Form, IMessageFilter
    {
        private const int WinW = 1120;
        private const int WinH = 740;
        private const int TitleH = 54;
        private const int SideW = 252;
        private const int HeadH = 84;
        private const int FootH = 84;
        private const int ContentW = WinW - SideW;
        private const int CardX = 22;
        private const int CardW = ContentW - 44;

        private static readonly string[] DecimalKeys = { "VICTORY_AMBIENT", "VICTORY_AMBIENT_AIR", "VICTORY_AMBIENT_REFLECT", "VICTORY_FFX_SCALE", "VICTORY_RENDER_SCALE", "VICTORY_MOUSE_SENS", "VICTORY_AMBIENT_SHADE", "VICTORY_AMBIENT_RT", "VICTORY_AMBIENT_SETTLE" };
        private static readonly string[] NonPresetKeys = { "RIZZ_EXTRA_ARGS", "RIZZ_WARM_JOBS", "RIZZ_WARM_MODE" };
        private static readonly string[] NumericAutoKeys = { "VICTORY_INPLACE", "VICTORY_INPLACE_MB", "VICTORY_STAGE3_UMA_MAX_KB", "VICTORY_WINDOW_KB", "VICTORY_TEXTURE_BUDGET_MB", "VICTORY_TEXTURE_MAX", "VICTORY_HELD_LEVELS" };

        private readonly string _root;
        private readonly Dictionary<string, string> _values;
        private readonly List<RzChip> _chips = new List<RzChip>();
        private readonly List<RzNav> _navs = new List<RzNav>();

        private string _gameExe = "";
        private string _customEnv = "";
        private string _pageId = "game";

        private Panel _navHost;
        private Panel _header;
        private RzScroll _scroll;
        private Panel _page;
        private RzStatus _status;
        private Label _title;
        private Label _desc;
        private Bitmap _logo;
        private Hardware _hw;
        private int _cy;

        private RzToggle _aheadToggle;
        private RzSlider _submitSlider;
        private RzTextArea _envArea;
        private Process _warmProcess;
        private bool _launching;
        private DateTime _warmStarted = DateTime.MinValue;

        private sealed class Row
        {
            public RzRowText Label;
            public Control Editor;
            public int Height = 48;
            public bool Full;
        }

        public MainForm(string startPage)
        {
            _root = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            _values = Catalog.Defaults();

            string gameExe;
            string customEnv;
            bool consoleExplicit;
            ConfigStore.Load(_root, _values, out gameExe, out customEnv, out consoleExplicit);
            _gameExe = gameExe;
            _customEnv = customEnv;

            bool firstRun = !File.Exists(Path.Combine(_root, ConfigStore.SettingsFile));
            BuildChrome();
            if (!consoleExplicit) _values["RIZZ_CONSOLE"] = MemoryPlan.RecommendedConsole(_hw);
            string page = startPage;
            if (page == null || page.Length == 0) page = firstRun ? "system" : "game";
            Navigate(page);
        }

        // ------------------------------------------------------------- chrome
        private void BuildChrome()
        {
            SuspendLayout();
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(WinW, WinH);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Text = "RIZZ AMD Launcher";
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            _logo = Theme.Logo(34);
            _hw = Hardware.Probe();

            using (GraphicsPath path = Theme.Round(new Rectangle(0, 0, WinW, WinH), 12))
                Region = new Region(path);

            _navHost = new Panel();
            _navHost.BackColor = Theme.Sidebar;
            _navHost.Bounds = new Rectangle(0, TitleH, SideW, WinH - TitleH);
            _navHost.Paint += delegate(object s, PaintEventArgs e) { PaintNavHost(e.Graphics); };
            Controls.Add(_navHost);

            int navY = 20;
            foreach (PageDef p in Catalog.Pages)
            {
                RzNav n = new RzNav(p.Title, 224, 34);
                n.Location = new Point(14, navY);
                string id = p.Id;
                n.Click += delegate { Navigate(id); };
                _navHost.Controls.Add(n);
                _navs.Add(n);
                navY += 36;
            }

            _header = new Panel();
            _header.BackColor = Theme.Bg;
            _header.Bounds = new Rectangle(SideW, TitleH, ContentW, HeadH);
            _header.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.RowLine))
                    e.Graphics.DrawLine(p, 0, _header.Height - 1, _header.Width, _header.Height - 1);
            };
            Controls.Add(_header);

            int chipW = 96;
            int gap = 8;
            List<PresetDef> presetList = Catalog.Presets();
            int chipStart = ContentW - 22 - (presetList.Count * chipW + (presetList.Count - 1) * gap);
            int textW = Math.Max(220, chipStart - 22 - 24);

            _title = new Label();
            _title.AutoSize = false;
            _title.BackColor = Theme.Bg;
            _title.ForeColor = Theme.Text;
            _title.Font = Theme.H1;
            _title.UseMnemonic = false;
            _title.TextAlign = ContentAlignment.MiddleLeft;
            _title.Bounds = new Rectangle(22, 6, textW, 36);
            _header.Controls.Add(_title);

            _desc = new Label();
            _desc.AutoSize = false;
            _desc.BackColor = Theme.Bg;
            _desc.ForeColor = Theme.Muted;
            _desc.Font = Theme.Small;
            _desc.UseMnemonic = false;
            _desc.TextAlign = ContentAlignment.MiddleLeft;
            _desc.Bounds = new Rectangle(24, 44, textW, 18);
            _header.Controls.Add(_desc);

            int cx = chipStart;
            foreach (PresetDef preset in presetList)
            {
                RzChip chip = new RzChip(preset.Chip, chipW, 30);
                chip.Location = new Point(cx, 27);
                PresetDef captured = preset;
                chip.Click += delegate { ApplyPreset(captured); };
                _header.Controls.Add(chip);
                chip.BringToFront();
                _chips.Add(chip);
                cx += chipW + gap;
            }

            _scroll = new RzScroll();
            _scroll.Bounds = new Rectangle(SideW, TitleH + HeadH, ContentW, WinH - TitleH - HeadH - FootH);
            _page = new Panel();
            _page.BackColor = Theme.Bg;
            _page.Size = new Size(ContentW - 12, 100);
            _scroll.SetInner(_page);
            Controls.Add(_scroll);

            Panel footer = new Panel();
            footer.BackColor = Theme.Bg;
            footer.Bounds = new Rectangle(SideW, WinH - FootH, ContentW, FootH);
            footer.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.RowLine))
                    e.Graphics.DrawLine(p, 0, 0, footer.Width, 0);
            };
            Controls.Add(footer);

            _status = new RzStatus(314, 22);
            _status.Location = new Point(22, 32);
            footer.Controls.Add(_status);

            RzButton launch = new RzButton("Launch", BtnStyle.Accent, 150, 42);
            launch.Location = new Point(ContentW - 22 - 150, 21);
            launch.Click += delegate { LaunchGame(); };
            footer.Controls.Add(launch);

            RzButton warm = new RzButton("Warm Shaders", BtnStyle.Secondary, 140, 36);
            warm.Location = new Point(launch.Left - 10 - 140, 24);
            warm.Click += delegate { WarmShaders(); };
            footer.Controls.Add(warm);

            RzButton save = new RzButton("Save", BtnStyle.Ghost, 92, 36);
            save.Location = new Point(warm.Left - 8 - 92, 24);
            save.Click += delegate
            {
                if (SaveAll()) SetStatus("Settings saved to rizz_config.bat", Theme.Success);
            };
            footer.Controls.Add(save);

            RzButton reset = new RzButton("Reset", BtnStyle.Ghost, 92, 36);
            reset.Location = new Point(save.Left - 8 - 92, 24);
            reset.Click += delegate { ApplyPreset(Catalog.Presets()[0]); };
            footer.Controls.Add(reset);

            RzTitleButton min = new RzTitleButton(false, 30, 26);
            min.Location = new Point(WinW - 84, 14);
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(min);

            RzTitleButton close = new RzTitleButton(true, 30, 26);
            close.Location = new Point(WinW - 48, 14);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && e.Y < TitleH)
                {
                    ReleaseCapture();
                    SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
                }
            };

            ResumeLayout();
        }

        private void PaintNavHost(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            string cap;
            if (_hw.Warning.Length > 0) cap = _hw.Warning;
            else cap = "Windows 10/11 \u00b7 Agility SDK 1.620.2";
            Color capColor;
            if (_hw.Warning.Length > 0) capColor = _hw.WarningColor;
            else capColor = Theme.Dim;

            int top = _navHost.Height - 124;
            Rectangle card = new Rectangle(14, top, 224, 110);
            Theme.Fill(g, Color.FromArgb(20, 24, 32), card, 10);
            Theme.Edge(g, Theme.CardEdge, card, 10);
            Theme.Txt(g, "SYSTEM", Theme.Tiny, Theme.Dim, new Rectangle(28, top + 10, 190, 14));
            Theme.Txt(g, _hw.GpuName, Theme.BodyB, Theme.Text, new Rectangle(28, top + 26, 196, 20));
            string mem = (_hw.VramGb > 0 ? _hw.VramGb.ToString("0.#") + " GB VRAM" : "VRAM n/a") + "  \u00b7  " +
                         _hw.RamGb.ToString("0.#") + " GB RAM";
            Theme.Txt(g, mem, Theme.Small, Theme.Muted, new Rectangle(28, top + 48, 196, 16));
            Theme.TxtWrap(g, cap, Theme.Tiny, capColor, new Rectangle(28, top + 68, 196, 34));

            int engineTop = top - 46;
            Theme.Txt(g, "ENGINE", Theme.Tiny, Theme.Dim, new Rectangle(20, engineTop, 200, 12));
            Theme.Txt(g, Catalog.EngineVersion, Theme.Small, Theme.Muted, new Rectangle(20, engineTop + 13, 210, 16));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, ClientRectangle);

            Rectangle bar = new Rectangle(0, 0, Width, TitleH);
            using (SolidBrush b = new SolidBrush(Theme.Sidebar)) g.FillRectangle(b, bar);
            using (Pen p = new Pen(Theme.RowLine)) g.DrawLine(p, 0, TitleH - 1, Width, TitleH - 1);
            using (Pen p = new Pen(Theme.RowLine)) g.DrawLine(p, SideW, TitleH, SideW, Height - 1);

            g.DrawImage(_logo, 18, 10, 34, 34);
            Theme.Txt(g, "RIZZ AMD", Theme.BodyB, Theme.Text, new Rectangle(60, 8, 240, 20));
            Theme.Txt(g, "LAUNCHER " + Catalog.LauncherVersion, Theme.Tiny, Theme.Dim, new Rectangle(61, 28, 240, 14));

            using (Pen p = new Pen(Color.FromArgb(40, 46, 60)))
                g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            base.OnPaint(e);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        // --------------------------------------------------------------- pages
        private void Navigate(string id)
        {
            _pageId = id;
            for (int i = 0; i < _navs.Count; i++)
                _navs[i].Selected = Catalog.Pages[i].Id == id;
            PageDef def = null;
            foreach (PageDef p in Catalog.Pages) if (p.Id == id) def = p;
            if (def != null)
            {
                _title.Text = def.Title;
                _desc.Text = def.Subtitle;
            }
            RebuildPage();
            _scroll.Reset();
        }

        private void RebuildPage()
        {
            _page.SuspendLayout();
            Control[] old = new Control[_page.Controls.Count];
            _page.Controls.CopyTo(old, 0);
            _page.Controls.Clear();
            foreach (Control c in old) c.Dispose();

            _cy = 8;
            _aheadToggle = null;
            _submitSlider = null;
            _envArea = null;

            if (_pageId == "system") BuildSystemPage();
            else if (_pageId == "game") BuildGamePage();
            else if (_pageId == "controls") BuildControlsPage();
            else if (_pageId == "display") BuildDisplayPage();
            else if (_pageId == "fsr") BuildFsrPage();
            else if (_pageId == "uma") BuildUmaPage();
            else if (_pageId == "quality") BuildQualityPage();
            else if (_pageId == "pipeline") BuildPipelinePage();
            else if (_pageId == "memory") BuildMemoryPage();
            else if (_pageId == "cpu") BuildCpuPage();
            else if (_pageId == "upload") BuildUploadPage();
            else if (_pageId == "advanced") BuildAdvancedPage();
            else if (_pageId == "tools") BuildToolsPage();

            _page.Height = _cy + 6;
            _page.ResumeLayout();
            _scroll.SetContentHeight(_page.Height);
            UpdatePresetChips();
        }

        private void BuildSystemPage()
        {
            AutoPlan plan = AutoPlan.Build(_hw, _values);

            RzButton apply = new RzButton("Apply auto configuration", BtnStyle.Accent, 220, 38);
            apply.Click += delegate { ApplyAutoConfig(); };
            RzButton maxFps = new RzButton("Max FPS (no stutter)", BtnStyle.Secondary, 200, 38);
            maxFps.Click += delegate { ApplyMaxFpsPlan(); };
            RzButton rescan = new RzButton("Re-scan", BtnStyle.Ghost, 110, 38);
            rescan.Click += delegate
            {
                _hw = Hardware.Probe();
                RebuildPage();
                SetStatus("Hardware re-scanned: " + _hw.GpuName + ", " + _hw.RamGb.ToString("0.#") + " GB RAM", Theme.AccentHot);
            };
            AddTextCard("Auto configuration",
                "Recommended: " + plan.Title + "\r\n" + plan.SummaryText(), Theme.Text,
                new RzButton[] { apply, maxFps, rescan }, 0);

            List<Row> rows = new List<Row>();
            rows.Add(InfoRow("Processor", _hw.CpuName + "  \u00b7  " + _hw.PhysicalCores + "C / " + _hw.LogicalCores + "T"));
            rows.Add(InfoRow("Graphics", _hw.GpuName));
            rows.Add(InfoRow("Video memory", _hw.VramGb > 0 ? _hw.VramGb.ToString("0.#") + " GB" : "not detected"));
            rows.Add(InfoRow("System memory", _hw.RamGb.ToString("0.#") + " GB"));
            rows.Add(InfoRow("Free virtual memory", _hw.FreeVirtualGb.ToString("0.#") + " GB"));
            rows.Add(InfoRow("Pagefile", _hw.Pagefile));
            rows.Add(InfoRow("Windows", _hw.OsName));
            AddCard("Detected hardware", rows);

            bool healthy = plan.Warnings.Count == 0;
            AddTextCard(healthy ? "Checks" : "Checks \u2014 attention needed",
                plan.WarningText(), healthy ? Theme.Success : Theme.Warn, new RzButton[0], 0);
        }
        private Row InfoRow(string title, string value)
        {
            Row r = new Row();
            r.Label = new RzRowText(title, "", 400);
            r.Editor = new RzInfo(value, 350);
            r.Height = 44;
            return r;
        }

        private void AddTextCard(string title, string text, Color color, RzButton[] buttons, int minBodyHeight, Font bodyFont = null)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.BackColor = Theme.Card;
            l.ForeColor = color;
            Font f = bodyFont ?? Theme.Small;
            l.Font = f;
            l.UseMnemonic = false;
            l.Text = text;
            Size sz = TextRenderer.MeasureText(text, f, new Size(784, 2000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            int bodyH = Math.Max(minBodyHeight, sz.Height + 6);
            l.Size = new Size(784, bodyH);

            int buttonsH = buttons.Length > 0 ? 52 : 0;
            int h = 46 + bodyH + buttonsH + 12;
            RzCard card = new RzCard(title, CardW, h);
            card.Location = new Point(CardX, _cy);
            l.Location = new Point(20, 46);
            card.Controls.Add(l);
            int bx = 20;
            foreach (RzButton b in buttons)
            {
                b.Location = new Point(bx, 46 + bodyH + 8);
                b.BackColor = Theme.Card;
                card.Controls.Add(b);
                bx += b.Width + 10;
            }
            _page.Controls.Add(card);
            _cy += h + 14;
        }

        private void ApplyAutoConfig()
        {
            AutoPlan plan = AutoPlan.Build(_hw, _values);
            foreach (KeyValuePair<string, string> kv in plan.Values) _values[kv.Key] = kv.Value;
            _values["RIZZ_PROFILE"] = plan.PresetKey;
            RebuildPage();
            SetStatus("Auto applied: " + plan.Title + " \u2014 press Launch or Save", Theme.Success);
        }

        private void SetOutput(string mode, string scale)
        {
            _values["VICTORY_OUTPUT"] = mode;
            _values["VICTORY_RENDER_SCALE"] = scale;
            _values["VICTORY_UPSCALER"] = "7";
            RebuildPage();
            SetStatus("Output " + mode + " at render scale " + scale + " with FidelityFX upscaling", Theme.Success);
        }

        private void ApplyMaxFpsPlan()
        {
            PresetDef boost = null;
            foreach (PresetDef d in Catalog.Presets()) if (d.Key == "boost") boost = d;
            if (boost == null) return;
            foreach (KeyValuePair<string, string> kv in boost.Values) _values[kv.Key] = kv.Value;

            int cores = _hw.PhysicalCores > 0 ? _hw.PhysicalCores : Math.Max(2, _hw.LogicalCores / 2);
            _values["VICTORY_THIN_THREADS"] = Math.Max(3, Math.Min(8, cores - 1)).ToString();
            _values["VICTORY_OUTPUT"] = "1920x1080";
            _values["VICTORY_RENDER_SCALE"] = "0.6667";
            _values["VICTORY_UPSCALER"] = "7";
            _values["VICTORY_TEXTURE_MAX"] = "2048";
            _values["VICTORY_TEXTURE_LOOK_MS"] = "800";
            _values["VICTORY_KEEP_SHOWN"] = "3";
            _values["VICTORY_TEXTURE_AWAY_MS"] = "15000";
            _values["VICTORY_INPLACE"] = "3";
            _values["VICTORY_WINDOW_KB"] = "64";
            _values["VICTORY_TEXTURE_FILL"] = "1";
            _values["VICTORY_CARD_CPU_HEAP"] = "1";
            _values["RIZZ_FRAMEGEN"] = "0";
            _values["RIZZ_PROFILE"] = "custom";
            RebuildPage();
            SetStatus("Max FPS plan applied: 1080p, 0.7 render scale, tight budgets, filler textures on", Theme.Success);
        }
        private void BuildGamePage()
        {
            List<Row> rows = new List<Row>();

            Panel exeRow = new Panel();
            exeRow.BackColor = Theme.Card;
            exeRow.Size = new Size(300, 32);
            RzText path = new RzText(_gameExe, 218, false);
            path.Location = new Point(0, 0);
            path.Changed += delegate { _gameExe = path.Value.Trim(); };
            RzButton browse = new RzButton("Browse", BtnStyle.Secondary, 74, 32);
            browse.Location = new Point(226, 0);
            browse.Click += delegate { BrowseForGame(path); };
            exeRow.Controls.Add(path);
            exeRow.Controls.Add(browse);

            Row exe = new Row();
            exe.Label = new RzRowText("Game executable", "The unpacked game .exe. Saved to config.bat.", 455);
            exe.Editor = exeRow;
            rows.Add(exe);
            rows.Add(RowOf("RIZZ_EXTRA_ARGS"));
            rows.Add(RowOf("RIZZ_RUNTIME"));
            AddCard("Target", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_SKIP_INTRO"));
            rows.Add(RowOf("VICTORY_KBM_PC"));
            rows.Add(RowOf("RIZZ_OVERLAY"));
            rows.Add(RowOf("RIZZ_OVERLAY_POS"));
            rows.Add(RowOf("RIZZ_WARM_JOBS"));
            rows.Add(RowOf("RIZZ_WARM_MODE"));
            AddCard("Startup", rows);

            AddNoteCard("First launch",
                "The first launch compiles PSO shaders and can take 1\u20133 minutes. Later launches reuse the pipeline library in cache\\.\r\n\r\n" +
                "In game: F2 or ~ releases the mouse, F3 toggles the FPS / frame-time HUD.\r\n\r\n" +
                "Nothing here is permanent: every value is written to rizz_config.bat, and the CLI (rizz-amd.bat --help) can override it per run.");
        }

        private void BuildDisplayPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("RIZZ_FRAMEGEN"));
            rows.Add(RowOf("VICTORY_FRAMEGEN_EMA"));
            Row ahead = RowOf("VICTORY_FRAMEGEN_AHEAD");
            _aheadToggle = (RzToggle)ahead.Editor;
            rows.Add(ahead);
            Row submit = RowOf("VICTORY_SUBMIT_FRAMES");
            _submitSlider = (RzSlider)submit.Editor;
            rows.Add(submit);
            rows.Add(RowOf("VICTORY_FRAMEGEN_HUDLESS"));
            AddCard("Frame generation", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_OUTPUT"));
            rows.Add(RowOf("VICTORY_RENDER_SCALE"));
            AddCard("Resolution & scaling", rows);

            RzButton out1080 = new RzButton("1080p native", BtnStyle.Secondary, 130, 34);
            out1080.Click += delegate { SetOutput("1920x1080", "1.0"); };
            RzButton out720in = new RzButton("1080p + 720p", BtnStyle.Ghost, 130, 34);
            out720in.Click += delegate { SetOutput("1920x1080", "0.6667"); };
            RzButton out720 = new RzButton("720p output", BtnStyle.Ghost, 130, 34);
            out720.Click += delegate { SetOutput("1280x720", "1.0"); };
            AddTextCard("Resolution presets",
                "FSR4 accepts only render scale 1.0 (native) or 0.6667 (720p). For 1440p or 4K pick the output above and keep scale 1.0 with the upscaler off.",
                Theme.Text, new RzButton[] { out1080, out720in, out720 }, 0);

            rows = new List<Row>();
            rows.Add(RowOf("RIZZ_WINDOW_MODE"));
            AddCard("Window mode", rows);

            RzButton applyMode = new RzButton("Apply now", BtnStyle.Ghost, 130, 34);
            applyMode.Click += delegate
            {
                string mode = Val("RIZZ_WINDOW_MODE");
                bool ok = WindowMode.Apply(mode);
                SetStatus(ok ? "Window mode applied: " + mode : "Game window not found - start the game first.", ok ? Theme.Success : Theme.Warn);
            };
            AddTextCard("Apply window mode",
                "Apply now works while the game is running; the saved mode is applied automatically about 25 seconds after the window appears.",
                Theme.Text, new RzButton[] { applyMode }, 0);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_ALLOW_TEARING"));
            rows.Add(RowOf("VICTORY_VSYNC"));
            rows.Add(RowOf("VICTORY_FRAME_INTERVAL_MS"));
            rows.Add(RowOf("VICTORY_TITLE_FPS"));
            AddCard("Pacing & sync", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_PANEL"));
            rows.Add(RowOf("VICTORY_PANEL_POS"));
            AddCard("Overlay & input", rows);
        }

        private void BuildControlsPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("VICTORY_KBM_PC"));
            rows.Add(RowOf("VICTORY_MOUSE_SENS"));
            rows.Add(RowOf("VICTORY_MOUSE_INVERT_Y"));
            AddCard("Mouse & keyboard", rows);

            AddTextCard("Keyboard acts as the gamepad",
                "The title only understands an Xbox pad. With PC keyboard & mouse enabled, the runtime translates:\r\n\r\n" +
                "W A S D  or  I J K L  | left / right stick\r\n" +
                "Arrow keys            | D-pad\r\n" +
                "Enter, Backspace      | A / B\r\n" +
                "X, Y                  | X / Y\r\n" +
                "Q, E                  | left / right shoulder\r\n" +
                "Z, C                  | left / right trigger\r\n" +
                "Esc, Tab              | Menu / View\r\n\r\n" +
                "A real XInput pad takes over as soon as one is connected.", Theme.Text,
                new RzButton[0], 0, Theme.Mono);

            AddNoteCard("Runtime hotkeys",
                "F2 or ~   release or grab the mouse (mouse look)\r\n" +
                "F3        telemetry HUD on or off\r\n\r\n" +
                "Frame generation and FSR are read at startup, so set them in the launcher before Launch - the game has no in-game switch for them. " +
                "The full list lives in docs\\controls.md.");
        }

        private void ApplyMemorySaverPlan()
        {
            PresetDef safe = null;
            foreach (PresetDef d in Catalog.Presets()) if (d.Key == "safe") safe = d;
            if (safe == null) return;
            foreach (KeyValuePair<string, string> kv in safe.Values) _values[kv.Key] = kv.Value;
            _values["RIZZ_CONSOLE"] = "series-s";
            _values["VICTORY_SEGMENT_TIGHT"] = "80";
            _values["VICTORY_OUTPUT"] = "1920x1080";
            _values["VICTORY_RENDER_SCALE"] = "0.6667";
            _values["VICTORY_UPSCALER"] = "7";
            _values["VICTORY_TEXTURE_MAX"] = "2048";
            _values["VICTORY_TEXTURE_BUDGET_MB"] = "2048";
            _values["VICTORY_CARD_BUFFERS_MB"] = "1024";
            _values["VICTORY_INPLACE"] = "3";
            _values["VICTORY_INPLACE_MB"] = "2048";
            _values["VICTORY_WINDOW_KB"] = "64";
            _values["VICTORY_HELD_LEVELS"] = "1";
            _values["VICTORY_TEXTURE_STORE"] = "0";
            _values["VICTORY_MAP_LEAN"] = "1";
            _values["VICTORY_TEXTURE_FILL"] = "1";
            _values["VICTORY_CARD_CPU_HEAP"] = "1";
            _values["RIZZ_FRAMEGEN"] = "0";
            _values["RIZZ_PROFILE"] = "custom";
            RebuildPage();
            SetStatus("Memory saver applied: fewer texture levels, capped budgets, lean mapping", Theme.Success);
        }
        private void ApplyLowMemoryPlan(bool lowRes)
        {
            PresetDef safe = null;
            foreach (PresetDef d in Catalog.Presets()) if (d.Key == "safe") safe = d;
            if (safe == null) return;
            foreach (KeyValuePair<string, string> kv in safe.Values) _values[kv.Key] = kv.Value;
            _values["RIZZ_CONSOLE"] = "series-s";
            _values["VICTORY_SEGMENT_TIGHT"] = "80";
            _values["VICTORY_TEXTURE_KEEP_PERCENT"] = "40";
            _values["VICTORY_TEXTURE_ROOM_PERCENT"] = "65";
            _values["VICTORY_INPLACE"] = "3";
            _values["VICTORY_WINDOW_KB"] = "64";
            _values["VICTORY_UPSCALER"] = "7";
            _values["VICTORY_RENDER_SCALE"] = lowRes ? "0.5" : "0.7";
            _values["VICTORY_OUTPUT"] = lowRes ? "1280x720" : "";
            _values["RIZZ_PROFILE"] = "custom";
            RebuildPage();
            SetStatus((lowRes ? "720p" : "16 GB") + " low-memory plan applied \u2014 press Launch or Save", Theme.Success);
        }
        private void BuildFsrPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("RIZZ_CONSOLE"));
            rows.Add(RowOf("VICTORY_FSR_PC"));
            rows.Add(RowOf("VICTORY_UPSCALER"));
            rows.Add(RowOf("VICTORY_FFX_SCALE"));
            rows.Add(RowOf("VICTORY_RENDER_SCALE"));
            rows.Add(RowOf("VICTORY_FSR_4K"));
            rows.Add(RowOf("VICTORY_OUTPUT"));
            AddCard("FidelityFX Super Resolution", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_RDNA_FLOAT"));
            rows.Add(RowOf("VICTORY_SHADER_OPT"));
            rows.Add(RowOf("VICTORY_F16_NEAREST"));
            rows.Add(RowOf("VICTORY_GROUP_SYNC"));
            AddCard("RDNA shader paths", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_D3D12_ADAPTER"));
            rows.Add(RowOf("VICTORY_D3D12_DEBUG"));
            AddCard("Adapter & diagnostics", rows);

            AddNoteCard("About Vulkan",
                "This runtime renders through Direct3D 12 and has no Vulkan backend on Windows, so a Vulkan switch would do nothing. " +
                "On Linux the same binary runs through Proton/VKD3D - see launch_linux_proton.sh, which also applies the VKD3D DLL overrides.\r\n\r\n" +
                "FSR 4K additionally needs console model Series X and a 3840x2160 output mode.");
        }
        private void BuildUmaPage()
        {
            MemoryPlan plan = MemoryPlan.ForConsole(Val("RIZZ_CONSOLE"), _hw, _values);
            string recommended = MemoryPlan.RecommendedConsole(_hw) == "series-x" ? "Xbox Series X" : "Xbox Series S";

            List<RzButton> actions = new List<RzButton>();
            if (plan.ConsoleKey != MemoryPlan.RecommendedConsole(_hw))
            {
                RzButton useRecommended = new RzButton("Use recommended (" + recommended + ")", BtnStyle.Accent, 250, 38);
                useRecommended.Click += delegate
                {
                    _values["RIZZ_CONSOLE"] = MemoryPlan.RecommendedConsole(_hw);
                    ApplyMemoryPlan();
                };
                actions.Add(useRecommended);
                RzButton applySelected = new RzButton("Apply selected", BtnStyle.Ghost, 150, 38);
                applySelected.Click += delegate { ApplyMemoryPlan(); };
                actions.Add(applySelected);
            }
            else
            {
                RzButton apply = new RzButton("Apply console profile", BtnStyle.Accent, 210, 38);
                apply.Click += delegate { ApplyMemoryPlan(); };
                actions.Add(apply);
            }
            RzButton pagefile = new RzButton("Pagefile helper", BtnStyle.Ghost, 160, 38);
            pagefile.Click += delegate { PagefileHelper(); };
            actions.Add(pagefile);
            AddTextCard("Fit for this PC",
                "Recommended: " + recommended + "  \u00b7  selected: " + plan.ConsoleTitle + "\r\n" + plan.Body(), Theme.Text,
                actions.ToArray(), 0);

            RzButton ram16 = new RzButton("Apply 16 GB plan", BtnStyle.Accent, 190, 38);
            ram16.Click += delegate { ApplyLowMemoryPlan(false); };
            RzButton saver = new RzButton("Memory saver", BtnStyle.Ghost, 140, 38);
            saver.Click += delegate { ApplyMemorySaverPlan(); };
            RzButton ram720 = new RzButton("Apply 720p plan", BtnStyle.Ghost, 190, 38);
            ram720.Click += delegate { ApplyLowMemoryPlan(true); };
            AddTextCard("Low memory plans",
                "For 16 GB RAM machines and 8-12 GB cards: tight budgets, in-place memory and FidelityFX upscaling.\r\n" +
                "16 GB plan keeps 1080p output at a 0.7 render scale; 720p plan renders 1280x720 at 0.5 for the biggest win.\r\n" +
                "Memory saver caps texture levels and buffers for the smallest RAM/VRAM footprint.\r\n" +
                "Keep the pagefile at 32-48 GB on an SSD - a console has no commit limit to hit.", Theme.Text,
                new RzButton[] { ram16, saver, ram720 }, 0);

            List<Row> rows = new List<Row>();
            rows.Add(RowOf("RIZZ_CONSOLE"));
            AddCard("Console target", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_INPLACE"));
            rows.Add(RowOf("VICTORY_INPLACE_MB"));
            rows.Add(RowOf("VICTORY_STAGE3_UMA_SECTION"));
            rows.Add(RowOf("VICTORY_STAGE3_UMA_MAX_KB"));
            rows.Add(RowOf("VICTORY_WINDOW_KB"));
            rows.Add(RowOf("VICTORY_PORT_CONSTANTS"));
            rows.Add(RowOf("VICTORY_TEXTURE_BUDGET_MB"));
            AddCard("Zero-copy paths", rows);

            AddNoteCard("Memory map",
                "Xbox Series X: 16 GB unified \u2014 10 GB GPU fast (560 GB/s) + 3.5 GB GPU slow (336 GB/s) + 2.5 GB system.\r\n" +
                "Xbox Series S: 10 GB unified \u2014 8 GB GPU (224 GB/s) + 2 GB system.\r\n\r\n" +
                "A console never copies between CPU and GPU memory. On a PC the title's memory lives in system RAM and the card reads it over PCIe, " +
                "so the runtime keeps copies and refreshes them. The zero-copy switches keep that memory in place instead; the pagefile covers the commit " +
                "limit a console does not need.");
        }
        private void ApplyMemoryPlan()
        {
            MemoryPlan plan = MemoryPlan.ForConsole(Val("RIZZ_CONSOLE"), _hw, _values);
            foreach (KeyValuePair<string, string> kv in plan.Values) _values[kv.Key] = kv.Value;
            RebuildPage();
            SetStatus("Console profile applied: " + plan.ConsoleTitle + " \u2014 press Launch or Save", Theme.Success);
        }

        private static bool IsNumericAuto(string key)
        {
            foreach (string k in NumericAutoKeys) if (k == key) return true;
            return false;
        }
        private void BuildQualityPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("VICTORY_FSR_PC"));
            rows.Add(RowOf("VICTORY_AMBIENT"));
            rows.Add(RowOf("VICTORY_AMBIENT_AIR"));
            rows.Add(RowOf("VICTORY_AMBIENT_REFLECT"));
            rows.Add(RowOf("VICTORY_AMBIENT_SHADE"));
            rows.Add(RowOf("VICTORY_AMBIENT_RT"));
            rows.Add(RowOf("VICTORY_AMBIENT_SETTLE"));
            rows.Add(RowOf("VICTORY_SCALAR_SPLITS"));
            AddCard("Lighting & scalars", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_SHOW_AFTER"));
            rows.Add(RowOf("VICTORY_KEEP_SHOWN"));
            rows.Add(RowOf("VICTORY_TEXTURE_AWAY_MS"));
            rows.Add(RowOf("VICTORY_TEXTURE_NO_WAIT"));
            rows.Add(RowOf("VICTORY_TEXTURE_FILL"));
            rows.Add(RowOf("VICTORY_TEXTURE_MAX"));
            rows.Add(RowOf("VICTORY_TEXTURE_STORE"));
            rows.Add(RowOf("VICTORY_HELD_LEVELS"));
            rows.Add(RowOf("VICTORY_TEXTURE_LOOK_MS"));
            AddCard("Texture streaming", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_TEXTURE_KEEP_PERCENT"));
            rows.Add(RowOf("VICTORY_TEXTURE_ROOM_PERCENT"));
            rows.Add(RowOf("VICTORY_TEXTURE_STAGE_MB"));
            AddCard("Texture budgets (auto by default)", rows);
        }

        private void BuildPipelinePage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("VICTORY_SKIP_PIPELINES"));
            rows.Add(RowOf("VICTORY_LIBRARY"));
            rows.Add(RowOf("VICTORY_LIBRARY_STORE_LATER"));
            rows.Add(RowOf("VICTORY_LIBRARY_SAVE_S"));
            rows.Add(RowOf("VICTORY_PIPELINE_BOOK"));
            AddCard("Cache & library", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_PIPELINE_WORKERS"));
            rows.Add(RowOf("VICTORY_SCREEN_WORKERS"));
            rows.Add(RowOf("VICTORY_COMPUTE_WAIT_MS"));
            rows.Add(RowOf("VICTORY_COMPUTE_LATE_WAIT_MS"));
            rows.Add(RowOf("VICTORY_SCREEN_WAIT_MS"));
            rows.Add(RowOf("VICTORY_PIPELINE_WAIT_MS"));
            rows.Add(RowOf("VICTORY_PIPELINE_FIRST_WAIT_MS"));
            rows.Add(RowOf("VICTORY_PIPELINE_FIRST_CS_MS"));
            AddCard("Workers & waits", rows);

            rows = new List<Row>();
            Row warm = new Row();
            warm.Label = new RzRowText("Warm shaders now", "Compiles the pipelines in use before you start playing (closes the game).", 455);
            RzButton run = new RzButton("Run warm-up", BtnStyle.Secondary, 140, 32);
            run.BackColor = Theme.Card;
            run.Click += delegate { WarmShaders(); };
            warm.Editor = run;
            rows.Add(warm);
            AddCard("Warm-up", rows);
        }

        private void BuildMemoryPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("VICTORY_RESIDENCY"));
            rows.Add(RowOf("VICTORY_MAP_LEAN"));
            rows.Add(RowOf("VICTORY_SEGMENT_TIGHT"));
            rows.Add(RowOf("VICTORY_WAIT_RESIDENT"));
            rows.Add(RowOf("VICTORY_KEEP_FREED"));
            AddCard("Residency", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_SCRATCH_SPARE_MB"));
            rows.Add(RowOf("VICTORY_READ_KEEP_MB"));
            rows.Add(RowOf("VICTORY_STAGING_IDLE_MS"));
            rows.Add(RowOf("VICTORY_WINDOW_IDLE_MS"));
            rows.Add(RowOf("VICTORY_LIST_IDLE_MOST"));
            rows.Add(RowOf("VICTORY_LIST_IDLE_TRIM_S"));
            rows.Add(RowOf("VICTORY_LATE_WAIT_LISTS"));
            rows.Add(RowOf("VICTORY_BURY_LAG"));
            rows.Add(RowOf("VICTORY_SNAPSHOT_POOL"));
            AddCard("Budgets & idle", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_STAGING_MAX_MB"));
            rows.Add(RowOf("VICTORY_WINDOW_BUDGET_MB"));
            rows.Add(RowOf("VICTORY_SEND_SPARE_MB"));
            rows.Add(RowOf("VICTORY_CARD_BUFFERS_MIN_KB"));
            rows.Add(RowOf("VICTORY_CARD_BUFFERS_MB"));
            rows.Add(RowOf("VICTORY_CARD_CPU_HEAP"));
            rows.Add(RowOf("VICTORY_CARD_ROOM_FOR_TARGETS_MB"));
            AddCard("Hard budgets (auto by default)", rows);
        }

        private void BuildCpuPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("VICTORY_THIN"));
            rows.Add(RowOf("VICTORY_THIN_THREADS"));
            rows.Add(RowOf("VICTORY_LAND_THREADS"));
            rows.Add(RowOf("VICTORY_LAND_SKIP"));
            rows.Add(RowOf("VICTORY_JOIN_PARTS"));
            rows.Add(RowOf("VICTORY_HELPER_PRIORITY"));
            AddCard("Worker pool", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_LANE_CORE"));
            rows.Add(RowOf("VICTORY_STAGE3_UNPIN_AFFINITY"));
            rows.Add(RowOf("VICTORY_WIDE_BACK"));
            rows.Add(RowOf("VICTORY_WIDE_SPIN"));
            rows.Add(RowOf("VICTORY_HEAP_RECHECK"));
            AddCard("Scheduling", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_WC_NO_BACK"));
            rows.Add(RowOf("VICTORY_WC_KEEP_STORES"));
            rows.Add(RowOf("VICTORY_WC_NO_BACK_MIN_KB"));
            AddCard("Write-combine memory", rows);
        }

        private void BuildUploadPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(RowOf("VICTORY_CARD_STEPS"));
            rows.Add(RowOf("VICTORY_PLACED_ORDER"));
            rows.Add(RowOf("VICTORY_FETCH_CHECK"));
            rows.Add(RowOf("VICTORY_RELAY"));
            rows.Add(RowOf("VICTORY_RELAY_COPY"));
            rows.Add(RowOf("VICTORY_CARD_REHASH_RUNS"));
            rows.Add(RowOf("VICTORY_JOIN_COPIES"));
            rows.Add(RowOf("VICTORY_JOIN_BARRIERS"));
            AddCard("Card & relay", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_UP_QUEUE"));
            rows.Add(RowOf("VICTORY_INDIRECT_WINDOW"));
            rows.Add(RowOf("VICTORY_INDIRECT_BATCH"));
            rows.Add(RowOf("VICTORY_MAP_THREADS"));
            rows.Add(RowOf("VICTORY_CARD_AWAKE"));
            rows.Add(RowOf("VICTORY_UPLOAD_AHEAD"));
            rows.Add(RowOf("VICTORY_HOLES_ONCE"));
            rows.Add(RowOf("VICTORY_FILE_CACHE"));
            rows.Add(RowOf("VICTORY_FILL_TITLE"));
            rows.Add(RowOf("VICTORY_CLOSED_PLAN"));
            AddCard("Queues & descriptors", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_PORT_JOURNAL"));
            rows.Add(RowOf("VICTORY_PORT_GUARD"));
            rows.Add(RowOf("VICTORY_PORT_DESCRIPTORS"));
            rows.Add(RowOf("VICTORY_SWEEP_ASYNC"));
            AddCard("Ports & sweeps", rows);

            rows = new List<Row>();
            rows.Add(RowOf("VICTORY_FILE_PHYSICAL"));
            rows.Add(RowOf("VICTORY_STAGING_BAR"));
            AddCard("Driver I/O (advanced)", rows);
        }

        private void BuildAdvancedPage()
        {
            List<Row> rows = new List<Row>();
            Row env = new Row();
            env.Label = new RzRowText("Extra environment lines",
                "Raw batch lines sourced after rizz_config.bat. Example: set \"VICTORY_FOO=1\"", 784);
            RzTextArea area = new RzTextArea(_customEnv, 784, 132);
            area.Changed += delegate { _customEnv = area.Value; };
            _envArea = area;
            env.Editor = area;
            env.Full = true;
            env.Height = 12 + env.Label.Height + 8 + area.Height + 12;
            rows.Add(env);
            AddCard("Custom environment", rows);

            List<Row> cfgRows = new List<Row>();
            Row paths = new Row();
            paths.Label = new RzRowText("Files in this folder",
                "config.bat \u00b7 rizz_config.bat \u00b7 custom_env.bat \u00b7 rizz-amd.bat", 455);
            RzButton openFolder = new RzButton("Open folder", BtnStyle.Secondary, 140, 32);
            openFolder.BackColor = Theme.Card;
            openFolder.Click += delegate { OpenFolder(); };
            paths.Editor = openFolder;
            cfgRows.Add(paths);

            Row reload = new Row();
            reload.Label = new RzRowText("Reload from disk", "Re-reads the batch files, discarding unsaved edits.", 455);
            RzButton reloadBtn = new RzButton("Reload", BtnStyle.Ghost, 120, 32);
            reloadBtn.BackColor = Theme.Card;
            reloadBtn.Click += delegate { ReloadFromDisk(); };
            reload.Editor = reloadBtn;
            cfgRows.Add(reload);
            AddCard("Config files", cfgRows);

            AddNoteCard("How overrides work",
                "Precedence: engine defaults \u2192 config.bat (game path) \u2192 rizz_config.bat (this launcher) \u2192 custom_env.bat \u2192 command-line flags.\r\n\r\n" +
                "rizz-amd.bat --help lists every CLI flag; --dump prints the fully resolved environment and exits without starting the game.");
        }

        private void BuildToolsPage()
        {
            List<Row> rows = new List<Row>();
            rows.Add(ButtonRow("Warm shaders", "Compile the pipelines in use into the cache before playing.", "Run warm-up", BtnStyle.Secondary, delegate { WarmShaders(); }));
            rows.Add(ButtonRow("Verify binaries", "Checks RIZZ_AMD.exe and the runtime DLLs against SHA256SUMS.txt.", "Verify", BtnStyle.Secondary, delegate { VerifyBinaries(); }));
            rows.Add(ButtonRow("Export diagnostics", "Sanitized hardware + log report for a bug report.", "Export logs", BtnStyle.Secondary, delegate { RunBatch("collect_logs.bat", "Log collector"); }));
            AddCard("Maintenance", rows);

            rows = new List<Row>();
            rows.Add(ButtonRow("Backup saves", "Copies data\\ to saves-backup\\ with a timestamped snapshot.", "Backup", BtnStyle.Ghost, delegate { RunBatch("backup_saves.bat", "Save backup"); }));
            rows.Add(ButtonRow("Export save (ZIP)", "Packs data\\ into saves-backup\\rizz-save-<date>.zip.", "Export ZIP", BtnStyle.Secondary, delegate { ExportSave(); }));
            rows.Add(ButtonRow("Import save (ZIP)", "Restores a ZIP exported here; the current save is backed up first.", "Import ZIP", BtnStyle.Ghost, delegate { ImportSave(); }));
            rows.Add(ButtonRow("16 GB pagefile helper", "Sets C:\\pagefile.sys to 16\u201332 GB. Needs administrator approval.", "Configure", BtnStyle.Ghost, delegate { PagefileHelper(); }));
            rows.Add(ButtonRow("Copy save path", "Puts data\\<title>\\saves on the clipboard (paste it into Explorer).", "Copy", BtnStyle.Ghost, delegate { OpenSaveFolder(); }));
            rows.Add(ButtonRow("Copy logs path", "Puts logs\\ on the clipboard (last_run.log, bug reports).", "Copy", BtnStyle.Ghost, delegate { OpenLogs(); }));
            rows.Add(ButtonRow("Copy README path", "Puts README.md on the clipboard.", "Copy", BtnStyle.Ghost, delegate { OpenReadme(); }));
            AddCard("Utilities", rows);

            AddNoteCard("Troubleshooting",
                "Black screen or OOM on 8\u201312 GB VRAM? Apply the Safe preset, keep frame generation off, and set a 32\u201348 GB pagefile.\r\n\r\n" +
                "Launcher will not start? Run rizz-amd.bat --help to use the CLI path instead.\r\n\r\n" +
                "Docs: docs\\en\\running.md and docs\\en\\faq-and-troubleshooting.md.");
        }

        private Row ButtonRow(string title, string desc, string text, BtnStyle style, EventHandler handler)
        {
            Row r = new Row();
            r.Label = new RzRowText(title, desc, 455);
            RzButton b = new RzButton(text, style, 140, 32);
            b.BackColor = Theme.Card;
            b.Click += handler;
            r.Editor = b;
            return r;
        }

        // ------------------------------------------------------------- layout
        private Row RowOf(string key)
        {
            Option o = Catalog.Find(key);
            Row r = new Row();
            r.Label = new RzRowText(o.Label, o.Desc, 455);
            switch (o.Kind)
            {
                case OptKind.Toggle: r.Editor = MakeToggle(o); break;
                case OptKind.Number: r.Editor = MakeSlider(o); break;
                case OptKind.NumberAuto: r.Editor = MakeAuto(o); break;
                case OptKind.Choice: r.Editor = MakeSelect(o); break;
                default: r.Editor = MakeText(o); break;
            }
            return r;
        }

        private void AddCard(string title, List<Row> rows)
        {
            int h = 44;
            foreach (Row r in rows) h += r.Height;
            h += 14;

            RzCard card = new RzCard(title, CardW, h);
            card.Location = new Point(CardX, _cy);
            int y = 44;
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                if (i > 0)
                {
                    Panel sep = new Panel();
                    sep.BackColor = Theme.RowLine;
                    sep.Bounds = new Rectangle(20, y, CardW - 40, 1);
                    card.Controls.Add(sep);
                }
                if (r.Full)
                {
                    r.Label.Location = new Point(20, y + 12);
                    card.Controls.Add(r.Label);
                    int ey = y + 12 + r.Label.Height + 8;
                    r.Editor.Location = new Point(20, ey);
                    card.Controls.Add(r.Editor);
                }
                else
                {
                    r.Label.Location = new Point(20, y + Math.Max(0, (r.Height - r.Label.Height) / 2));
                    card.Controls.Add(r.Label);
                    r.Editor.Location = new Point(CardW - 20 - r.Editor.Width, y + (r.Height - r.Editor.Height) / 2);
                    card.Controls.Add(r.Editor);
                }
                y += r.Height;
            }
            _page.Controls.Add(card);
            _cy += h + 14;
        }

        private void AddNoteCard(string title, string text)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.BackColor = Theme.Card;
            l.ForeColor = Theme.Muted;
            l.Font = Theme.Small;
            l.UseMnemonic = false;
            Size sz = TextRenderer.MeasureText(text, Theme.Small, new Size(784, 2000), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            l.Size = new Size(784, sz.Height + 6);
            l.Text = text;

            int h = 44 + l.Height + 22;
            RzCard card = new RzCard(title, CardW, h);
            card.Location = new Point(CardX, _cy);
            l.Location = new Point(20, 46);
            card.Controls.Add(l);
            _page.Controls.Add(card);
            _cy += h + 14;
        }

        // ------------------------------------------------------------ bindings
        private string Val(string key) { return ConfigStore.Get(_values, key); }

        private void Set(string key, string value) { _values[key] = value ?? ""; }

        private RzToggle MakeToggle(Option o)
        {
            RzToggle t = new RzToggle();
            t.Checked = Val(o.Key) == "1";
            t.Changed += delegate
            {
                Set(o.Key, t.Checked ? "1" : "0");
                if (o.Key == "RIZZ_FRAMEGEN") ApplyFrameGenCoupling();
                UpdatePresetChips();
            };
            return t;
        }

        private RzSlider MakeSlider(Option o)
        {
            int def;
            if (!int.TryParse(o.Def, out def)) def = o.Min;
            int v;
            if (!int.TryParse(Val(o.Key), out v)) v = def;
            RzSlider s = new RzSlider(o.Min, o.Max, o.Step, o.Unit);
            s.Value = v;
            s.Changed += delegate { Set(o.Key, s.Value.ToString()); UpdatePresetChips(); };
            return s;
        }

        private RzText MakeText(Option o)
        {
            RzText t = new RzText(Val(o.Key), 300, o.Kind == OptKind.Hex);
            t.Changed += delegate { Set(o.Key, t.Value.Trim()); UpdatePresetChips(); };
            return t;
        }

        private RzText MakeAuto(Option o)
        {
            RzText t = new RzText(Val(o.Key), 300, false);
            t.Changed += delegate { Set(o.Key, t.Value.Trim()); UpdatePresetChips(); };
            return t;
        }

        private RzSelect MakeSelect(Option o)
        {
            RzSelect s = new RzSelect(o.Values, o.Labels, Val(o.Key), 240);
            s.Changed += delegate
            {
                Set(o.Key, s.Value);
                UpdatePresetChips();
                if (o.Key == "RIZZ_CONSOLE" && !IsDisposed && IsHandleCreated)
                    BeginInvoke((MethodInvoker)delegate { RebuildPage(); });
            };
            return s;
        }

        private void ApplyFrameGenCoupling()
        {
            bool fg = Val("RIZZ_FRAMEGEN") == "1";
            Set("VICTORY_FIDELITYFX_FRAMEGEN", fg ? "1" : "0");
            Set("VICTORY_FRAMEGEN_HUDLESS", "1");
            if (fg)
            {
                Set("VICTORY_FRAMEGEN_AHEAD", "0");
                Set("VICTORY_SUBMIT_FRAMES", "1");
            }
            if (_aheadToggle != null) _aheadToggle.Checked = Val("VICTORY_FRAMEGEN_AHEAD") == "1";
            if (_submitSlider != null)
            {
                int n;
                if (int.TryParse(Val("VICTORY_SUBMIT_FRAMES"), out n)) _submitSlider.Value = n;
            }
        }

        private void UpdatePresetChips()
        {
            string match = Catalog.MatchPreset(_values);
            List<PresetDef> presets = Catalog.Presets();
            for (int i = 0; i < _chips.Count && i < presets.Count; i++)
                _chips[i].Active = presets[i].Key == match;
        }

        private void ApplyPreset(PresetDef preset)
        {
            string extra = Val("RIZZ_EXTRA_ARGS");
            string jobs = Val("RIZZ_WARM_JOBS");
            string mode = Val("RIZZ_WARM_MODE");

            foreach (KeyValuePair<string, string> kv in preset.Values) _values[kv.Key] = kv.Value;
            _values["RIZZ_PROFILE"] = preset.Key;
            _values["RIZZ_EXTRA_ARGS"] = extra;
            _values["RIZZ_WARM_JOBS"] = jobs;
            _values["RIZZ_WARM_MODE"] = mode;

            RebuildPage();
            SetStatus("Preset applied: " + preset.Title, Theme.AccentHot);
        }

        /// <summary>Applies a preset by key (used by the --shot review mode).</summary>
        public void ApplyPresetByKey(string key)
        {
            if (key == "auto") { ApplyAutoConfig(); return; }
            foreach (PresetDef p in Catalog.Presets())
            {
                if (p.Key == key) { ApplyPreset(p); return; }
            }
        }
        // -------------------------------------------------------------- status
        private void SetStatus(string message, Color color)
        {
            _status.Message = message;
            _status.Dot = color;
            _status.Invalidate();
        }

        // -------------------------------------------------------------- saving
        private bool ValidateValues()
        {
            foreach (Option o in Catalog.All)
            {
                string v = Val(o.Key).Trim();
                if (o.Kind == OptKind.NumberAuto)
                {
                    if (v.Length == 0) continue;
                    int n;
                    if (!int.TryParse(v, out n) || n < 0)
                    {
                        SetStatus(o.Label + ": enter a whole number or leave it empty.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                }
                else if (o.Kind == OptKind.Hex)
                {
                    if (!Regex.IsMatch(v, "^[0-9a-fA-F]+(,[0-9a-fA-F]+)*$"))
                    {
                        SetStatus(o.Label + ": use hex digits, e.g. 240cb516c1af0bc3.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                }
                else if (o.Kind == OptKind.Text && IsNumericAuto(o.Key))
                {
                    if (v.Length == 0) continue;
                    int n;
                    if (!int.TryParse(v, out n) || n < 0)
                    {
                        SetStatus(o.Label + ": enter a whole number or leave it empty.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                    if (o.Key == "VICTORY_INPLACE" && n > 3)
                    {
                        SetStatus(o.Label + ": use 0 to 3.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                    if (o.Key == "VICTORY_WINDOW_KB" && (n < 16 || n > 1024))
                    {
                        SetStatus(o.Label + ": use 16 to 1024 KiB.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                }
                else if (o.Kind == OptKind.Text && IsDecimal(o.Key))
                {
                    if (v.Length == 0) continue;
                    double d;
                    if (!double.TryParse(v.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out d))
                    {
                        SetStatus(o.Label + ": enter a number such as 0.75.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                    if (o.Key == "VICTORY_MOUSE_SENS" && (d < 0.05 || d > 10.0))
                    {
                        SetStatus(o.Label + ": use 0.05 to 10.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                    if ((o.Key == "VICTORY_FFX_SCALE" || o.Key == "VICTORY_RENDER_SCALE") && (d < 0.5 || d > 1.0))
                    {
                        SetStatus(o.Label + ": expected 0.5 to 1.0.", Theme.Danger);
                        Navigate(o.Page);
                        return false;
                    }
                    _values[o.Key] = d.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            return true;
        }

        private static bool IsDecimal(string key)
        {
            foreach (string k in DecimalKeys) if (k == key) return true;
            return false;
        }

        private bool SaveAll()
        {
            if (!ValidateValues()) return false;
            ApplyFrameGenCoupling();
            string profile = Catalog.MatchPreset(_values);
            _values["RIZZ_PROFILE"] = profile.Length > 0 ? profile : "custom";
            ConfigStore.SaveGame(_root, _gameExe);
            ConfigStore.SaveSettings(_root, _values);
            ConfigStore.SaveCustomEnv(_root, _customEnv);
            return true;
        }

        private void ReloadFromDisk()
        {
            Dictionary<string, string> fresh = Catalog.Defaults();
            string gameExe;
            string customEnv;
            bool consoleExplicit;
            ConfigStore.Load(_root, fresh, out gameExe, out customEnv, out consoleExplicit);
            if (!consoleExplicit) fresh["RIZZ_CONSOLE"] = MemoryPlan.RecommendedConsole(_hw);
            _values.Clear();
            foreach (KeyValuePair<string, string> kv in fresh) _values[kv.Key] = kv.Value;
            _gameExe = gameExe;
            _customEnv = customEnv;
            RebuildPage();
            SetStatus("Reloaded config.bat and rizz_config.bat", Theme.Success);
        }

        // -------------------------------------------------------------- actions
        private void BrowseForGame(RzText box)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Select the game executable";
                dlg.Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*";
                try
                {
                    string dir = Path.GetDirectoryName(_gameExe);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) dlg.InitialDirectory = dir;
                    else dlg.InitialDirectory = _root;
                }
                catch { dlg.InitialDirectory = _root; }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _gameExe = dlg.FileName;
                if (box != null) box.Value = dlg.FileName;
                SetStatus("Target set to " + Path.GetFileName(dlg.FileName), Theme.Success);
            }
        }

        private void LaunchGame()
        {
            if (_launching)
            {
                SetStatus("Already launching the game...", Theme.Warn);
                return;
            }
            _launching = true;
            if (_gameExe.Trim().Length == 0 || !File.Exists(_gameExe))
            {
                _launching = false;
                SetStatus("Game executable not found \u2014 pick it with Browse.", Theme.Danger);
                BrowseForGame(null);
                if (_gameExe.Trim().Length == 0 || !File.Exists(_gameExe)) return;
                RebuildPage();
            }
            if (!SaveAll()) return;

            string bat = Path.Combine(_root, "rizz-amd.bat");
            if (!File.Exists(bat))
            {
                _launching = false;
                SetStatus("rizz-amd.bat is missing next to the launcher.", Theme.Danger);
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c \"\"" + bat + "\" --no-gui --no-pause --no-wait\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = _root;
                Process.Start(psi);
                StartOverlay();
                string wmode = Val("RIZZ_WINDOW_MODE");
                if (wmode.Length > 0 && wmode != "windowed")
                {
                    try
                    {
                        ProcessStartInfo wp = new ProcessStartInfo(Application.ExecutablePath, "--window " + wmode);
                        wp.UseShellExecute = false;
                        wp.CreateNoWindow = true;
                        Process.Start(wp);
                    }
                    catch { }
                }
                SetStatus("Launching " + Path.GetFileName(_gameExe) + " \u2026", Theme.Success);
                Timer t = new Timer();
                t.Interval = 800;
                t.Tick += delegate { t.Stop(); t.Dispose(); Close(); };
                t.Start();
            }
            catch (Exception ex)
            {
                _launching = false;
                SetStatus("Could not start the runtime: " + ex.Message, Theme.Danger);
            }
        }

        private void StartOverlay()
        {
            if (ConfigStore.Get(_values, "RIZZ_OVERLAY") != "1") return;
            if (OverlayForm.Describe(_values) == null) return;
            try
            {
                ProcessStartInfo op = new ProcessStartInfo(Application.ExecutablePath, "--overlay");
                op.UseShellExecute = false;
                op.CreateNoWindow = true;
                op.WorkingDirectory = _root;
                Process.Start(op);
            }
            catch { }
        }
        private void WarmShaders()
        {
            if (_warmProcess != null && !_warmProcess.HasExited)
            {
                SetStatus("Shader warm-up is already running in its console window.", Theme.Warn);
                return;
            }
            if ((DateTime.UtcNow - _warmStarted).TotalSeconds < 3)
            {
                SetStatus("Shader warm-up was just started - give it a moment.", Theme.Warn);
                return;
            }
            if (!SaveAll()) return;

            string path = Path.Combine(_root, "warm_shaders.bat");
            if (!File.Exists(path))
            {
                SetStatus("warm_shaders.bat is missing next to the launcher.", Theme.Danger);
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"\"" + path + "\"\"");
                psi.UseShellExecute = true;
                psi.WorkingDirectory = _root;
                psi.WindowStyle = ProcessWindowStyle.Normal;
                _warmProcess = Process.Start(psi);
                _warmStarted = DateTime.UtcNow;
                SetStatus("Shader warm-up started in a console window.", Theme.AccentHot);
            }
            catch (Exception ex)
            {
                SetStatus("Shader warm-up failed: " + ex.Message, Theme.Danger);
            }
        }

        private void RunBatch(string file, string label)
        {
            string path = Path.Combine(_root, file);
            if (!File.Exists(path))
            {
                SetStatus(file + " is missing next to the launcher.", Theme.Danger);
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"\"" + path + "\"\"");
                psi.UseShellExecute = true;
                psi.WorkingDirectory = _root;
                psi.WindowStyle = ProcessWindowStyle.Normal;
                Process.Start(psi);
                SetStatus(label + " started in a console window.", Theme.AccentHot);
            }
            catch (Exception ex)
            {
                SetStatus(label + " failed: " + ex.Message, Theme.Danger);
            }
        }

        private static bool GameRunning()
        {
            try { return Process.GetProcessesByName("RIZZ_AMD").Length > 0; }
            catch { return false; }
        }

        private void ExportSave()
        {
            if (GameRunning())
            {
                MessageBox.Show(this, "Close the game before exporting the save.", "Export save",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!SaveArchive.HasSaves(_root))
            {
                MessageBox.Show(this, "There is no save yet in data\\.\r\nRun the game once first, then export.",
                    "Export save", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                string file = SaveArchive.Export(_root, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                Log("exported save: " + file);
                CopyPath(file, "Save exported");
            }
            catch (Exception ex)
            {
                Log("export failed: " + ex);
                MessageBox.Show(this, "Export failed:\r\n\r\n" + ex.Message, "Export save",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ImportSave()
        {
            if (GameRunning())
            {
                MessageBox.Show(this, "Close the game before importing a save.", "Import save",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Import save archive";
                dlg.Filter = "Save archive (*.zip)|*.zip|All files (*.*)|*.*";
                string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                dlg.InitialDirectory = Directory.Exists(downloads) ? downloads : _root;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    if (SaveArchive.HasSaves(_root))
                    {
                        string backup = SaveArchive.Export(_root, "before-import-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                        Log("import backup: " + backup);
                    }
                    int files = SaveArchive.Import(_root, dlg.FileName);
                    Log("imported save: " + dlg.FileName + " (" + files + " files)");
                    SetStatus("Save imported: " + files + " files", Theme.Success);
                    MessageBox.Show(this,
                        "Imported " + files + " file(s) into\r\n" + SaveArchive.SavesRoot(_root) +
                        "\r\n\r\nStart the game and load the save.",
                        "Import save", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    Log("import failed: " + ex);
                    MessageBox.Show(this, "Import failed:\r\n\r\n" + ex.Message, "Import save",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void CopyPath(string path, string title)
        {
            try { Clipboard.SetText(path); }
            catch { }
            SetStatus(title + ": " + path, Theme.Dim);
            MessageBox.Show(this,
                title + ":\r\n\r\n" + path + "\r\n\r\nThe path is on the clipboard - paste it into Explorer's address bar.",
                title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenSaveFolder()
        {
            string dir = SaveArchive.SavesRoot(_root);
            if (!Directory.Exists(dir)) { try { Directory.CreateDirectory(dir); } catch { } }
            CopyPath(dir, "Save folder");
        }

        private void OpenLogs()
        {
            string dir = Path.Combine(_root, "logs");
            if (!Directory.Exists(dir)) { try { Directory.CreateDirectory(dir); } catch { } }
            CopyPath(dir, "Logs folder");
        }

        private void OpenFolder()
        {
            CopyPath(_root, "Launch folder");
        }

        private void OpenReadme()
        {
            string path = Path.Combine(_root, "README.md");
            if (!File.Exists(path)) { SetStatus("README.md not found.", Theme.Danger); return; }
            CopyPath(path, "README path");
        }

        private void Log(string message)
        {
            try
            {
                string dir = Path.Combine(_root, "logs");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "launcher.log"),
                    DateTime.Now.ToString("s") + "  " + message + "\r\n");
            }
            catch { }
        }
        private void PagefileHelper()
        {
            string path = Path.Combine(_root, "pagefile_16gb_ram.ps1");
            if (!File.Exists(path))
            {
                SetStatus("pagefile_16gb_ram.ps1 is missing.", Theme.Danger);
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy Bypass -File \"" + path + "\"");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.WorkingDirectory = _root;
                Process.Start(psi);
                SetStatus("Pagefile helper started \u2014 approve the Windows prompt.", Theme.Warn);
            }
            catch
            {
                SetStatus("Pagefile helper cancelled.", Theme.Dim);
            }
        }
        private void VerifyBinaries()
        {
            string sums = Path.Combine(_root, "SHA256SUMS.txt");
            if (!File.Exists(sums)) { SetStatus("SHA256SUMS.txt not found.", Theme.Danger); return; }

            int ok = 0, bad = 0, missing = 0;
            StringBuilder problems = new StringBuilder();
            string[] lines;
            try { lines = File.ReadAllLines(sums); }
            catch (Exception ex) { SetStatus("Could not read SHA256SUMS.txt: " + ex.Message, Theme.Danger); return; }

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int sp = line.IndexOf("  ");
                if (sp <= 0) continue;
                string expect = line.Substring(0, sp).Trim().ToLowerInvariant();
                string rel = line.Substring(sp + 2).Trim();
                string full = Path.Combine(_root, rel.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(full)) { missing++; problems.AppendLine("missing   " + rel); continue; }
                string actual;
                try { actual = HashFile(full); }
                catch (Exception ex) { missing++; problems.AppendLine("unreadable " + rel + " (" + ex.Message + ")"); continue; }
                if (actual == expect) ok++;
                else { bad++; problems.AppendLine("mismatch  " + rel); }
            }

            if (bad == 0 && missing == 0)
            {
                SetStatus("Checksums OK: " + ok + " files verified.", Theme.Success);
                MessageBox.Show(this, "All " + ok + " files match SHA256SUMS.txt.", "RIZZ AMD \u2014 verify",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                SetStatus("Checksums: " + ok + " OK, " + bad + " mismatched, " + missing + " missing.", Theme.Danger);
                MessageBox.Show(this, problems.ToString(), "RIZZ AMD \u2014 verification problems",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string HashFile(string path)
        {
            using (FileStream fs = File.OpenRead(path))
            using (SHA256 sha = new SHA256CryptoServiceProvider())
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ------------------------------------------------------------ form glue
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;
        private const int WM_MOUSEWHEEL = 0x020A;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == WM_MOUSEWHEEL && _scroll != null)
            {
                Point p = Cursor.Position;
                if (_scroll.RectangleToScreen(_scroll.ClientRectangle).Contains(p))
                {
                    int delta = (short)((long)m.WParam >> 16);
                    _scroll.Wheel(delta);
                    return true;
                }
            }
            return false;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Application.AddMessageFilter(this);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.RemoveMessageFilter(this);
            base.OnFormClosed(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Close();
            base.OnKeyDown(e);
        }
    }
}
