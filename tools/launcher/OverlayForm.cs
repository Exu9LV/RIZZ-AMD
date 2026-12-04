using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RizzAmd
{
    /// <summary>
    /// Compact badge under the engine HUD. While the game runs it reads the game window
    /// title (the runtime writes "11 native 93.1 ms/frame ..." and "... / 22 FG ...") and
    /// shows native FPS, generated FPS and frame time. It is click-through and closes
    /// with the game.
    /// </summary>
    internal sealed class OverlayForm : Form
    {
        private static readonly Regex NativeRx = new Regex(@"([\d.]+)\s+native", RegexOptions.Compiled);
        private static readonly Regex FgRx = new Regex(@"([\d.]+)\s+FG", RegexOptions.Compiled);
        private static readonly Regex MsRx = new Regex(@"([\d.]+)\s*ms/frame", RegexOptions.Compiled);

        private string _text;
        private readonly Timer _timer;
        private int _ticks;
        private bool _sawGame;
        private readonly bool _fgConfigured;
        private readonly string _position;

        public OverlayForm(string text, bool fgConfigured, string position)
        {
            _text = text;
            _fgConfigured = fgConfigured;
            _position = string.IsNullOrEmpty(position) ? "inside-hud" : position;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black;
            Opacity = 0.86;
            Font = Theme.Small;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            ResizeToText();

            _timer = new Timer();
            _timer.Interval = 1000;
            _timer.Tick += Tick;
            _timer.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000020; // WS_EX_TRANSPARENT: clicks pass through
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW: no Alt-Tab entry
                return cp;
            }
        }

        private void ResizeToText()
        {
            Size textSize = TextRenderer.MeasureText(_text, Theme.Small, new Size(2000, 40),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int w = Math.Max(150, textSize.Width + 26);
            if (Size.Width != w) Size = new Size(w, 21);
            PositionWindow();
        }

        private void PositionWindow()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x;
            int y;
            if (_position == "top-center")
            {
                x = wa.Left + (wa.Width - Width) / 2;
                y = wa.Top + 34;
            }
            else if (_position == "inside-hud")
            {
                x = wa.Right - Width - 8;
                y = wa.Top + 330;
            }
            else if (_position == "under-hud")
            {
                x = wa.Right - Width - 10;
                y = wa.Top + 348;
            }
            else
            {
                x = wa.Left + 8;
                y = wa.Top + 34;
            }
            Location = new Point(x, y);
        }

        private void SetText(string text)
        {
            if (text == _text) return;
            _text = text;
            ResizeToText();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Color.Black)) g.FillRectangle(b, ClientRectangle);
            using (SolidBrush dot = new SolidBrush(_fgConfigured ? Theme.Success : Theme.Dim))
                g.FillEllipse(dot, 8, Height / 2 - 2, 5, 5);
            Theme.Txt(g, _text, Theme.Small, Color.FromArgb(225, 230, 240),
                new Rectangle(19, 0, Width - 24, Height));
        }

        private void Tick(object sender, EventArgs e)
        {
            _ticks++;
            Process game = FindGame();
            if (game == null)
            {
                if (_sawGame || _ticks > 180) Close();
                return;
            }
            _sawGame = true;

            string title = "";
            try { title = game.MainWindowTitle ?? ""; }
            catch { }

            Match native = NativeRx.Match(title);
            if (!native.Success) return;
            Match fg = FgRx.Match(title);
            Match ms = MsRx.Match(title);

            string text = fg.Success
                ? "FG ON 2x  \u00b7  " + native.Groups[1].Value + " \u2192 " + fg.Groups[1].Value + " FPS"
                : "FG OFF  \u00b7  " + native.Groups[1].Value + " FPS";
            if (ms.Success) text += "  \u00b7  " + ms.Groups[1].Value + " ms";
            SetText(text);
        }

        private static Process FindGame()
        {
            Process[] all;
            try { all = Process.GetProcessesByName("RIZZ_AMD"); }
            catch { return null; }
            foreach (Process p in all)
            {
                try
                {
                    if (p.MainWindowHandle != IntPtr.Zero) return p;
                }
                catch { }
            }
            return null;
        }

        /// <summary>Fallback line before the game window exists; null when nothing is configured.</summary>
        public static string Describe(Dictionary<string, string> values)
        {
            bool fg = ConfigStore.Get(values, "RIZZ_FRAMEGEN") == "1";
            string upscaler = ConfigStore.Get(values, "VICTORY_UPSCALER");
            string scale = ConfigStore.Get(values, "VICTORY_RENDER_SCALE");
            if (scale.Length == 0) scale = ConfigStore.Get(values, "VICTORY_FFX_SCALE");

            bool scaling = upscaler == "7" || scale.Length > 0;
            if (!fg && !scaling) return null;

            string text = fg ? "FG ON 2x" : "FG OFF";
            if (scaling)
            {
                string up = upscaler == "7" ? "FSR" : "upscale";
                text += "  \u00b7  " + up + (scale.Length > 0 ? " " + scale + "x" : "");
            }
            return text;
        }

        public static bool FgConfigured(Dictionary<string, string> values)
        {
            return ConfigStore.Get(values, "RIZZ_FRAMEGEN") == "1";
        }
    }
}
