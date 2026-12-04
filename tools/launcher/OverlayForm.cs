using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RizzAmd
{
    /// <summary>
    /// Compact badge attached to the game window: it reads the runtime's window title
    /// ("12 native / 23 FG 76.1 ms/frame ...") and draws native FPS, generated FPS and
    /// frame time inside the telemetry panel's bottom-right corner. Click-through.
    /// </summary>
    internal sealed class OverlayForm : Form
    {
        private static readonly Regex NativeRx = new Regex(@"([\d.]+)\s+native", RegexOptions.Compiled);
        private static readonly Regex FgRx = new Regex(@"([\d.]+)\s+FG", RegexOptions.Compiled);
        private static readonly Regex MsRx = new Regex(@"([\d.]+)\s*ms/frame", RegexOptions.Compiled);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);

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
            Opacity = 0.88;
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

        /// <summary>Places the strip inside the game window, in the telemetry panel's bottom-right.</summary>
        private void PositionWindow()
        {
            int left;
            int top;
            int right;
            int bottom;

            Process game = FindGame();
            IntPtr hwnd = IntPtr.Zero;
            if (game != null)
            {
                try { hwnd = game.MainWindowHandle; }
                catch { }
            }

            RECT client;
            if (hwnd != IntPtr.Zero && GetClientRect(hwnd, out client) && client.Right > 0 && client.Bottom > 0)
            {
                POINT origin = new POINT();
                origin.X = 0;
                origin.Y = 0;
                ClientToScreen(hwnd, ref origin);
                left = origin.X;
                top = origin.Y;
                right = origin.X + client.Right;
                bottom = origin.Y + client.Bottom;
            }
            else
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                left = wa.Left;
                top = wa.Top;
                right = wa.Right;
                bottom = wa.Bottom;
            }

            int x;
            int y;
            if (_position == "top-center")
            {
                x = left + (right - left - Width) / 2;
                y = top + 8;
            }
            else if (_position == "top-left")
            {
                x = left + 8;
                y = top + 8;
            }
            else if (_position == "under-hud")
            {
                x = right - Width - 10;
                y = top + 352;
            }
            else
            {
                // inside the telemetry panel: bottom-right corner of the panel
                x = right - Width - 10;
                y = top + 326;
            }

            if (x + Width > right - 4) x = right - Width - 4;
            if (x < left + 4) x = left + 4;
            if (y + Height > bottom - 4) y = bottom - Height - 4;
            if (y < top + 4) y = top + 4;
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
            PositionWindow();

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
