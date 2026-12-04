using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RizzAmd
{
    /// <summary>
    /// Compact badge shown under the engine HUD while the game runs: the frame generation
    /// and upscaling mode the launcher actually started. It auto-sizes to its text, sits
    /// flush under the top-right HUD, is click-through, and closes with the game.
    /// </summary>
    internal sealed class OverlayForm : Form
    {
        private readonly string _text;
        private readonly Timer _timer;
        private int _ticks;
        private bool _sawGame;

        public OverlayForm(string text)
        {
            _text = text;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black;
            Opacity = 0.86;
            Font = Theme.Small;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            Size textSize = TextRenderer.MeasureText(text, Theme.Small, new Size(2000, 40),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            Size = new Size(Math.Max(150, textSize.Width + 26), 21);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 10, wa.Top + 348);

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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Color.Black)) g.FillRectangle(b, ClientRectangle);
            using (SolidBrush dot = new SolidBrush(Theme.Accent)) g.FillEllipse(dot, 8, Height / 2 - 2, 5, 5);
            Theme.Txt(g, _text, Theme.Small, Color.FromArgb(225, 230, 240),
                new Rectangle(19, 0, Width - 24, Height));
        }

        private void Tick(object sender, EventArgs e)
        {
            _ticks++;
            bool running;
            try { running = Process.GetProcessesByName("RIZZ_AMD").Length > 0; }
            catch { running = false; }
            if (running)
            {
                _sawGame = true;
                return;
            }
            if (_sawGame || _ticks > 180) Close();
        }

        /// <summary>Compact one-line state; returns null when neither FG nor scaling is active.</summary>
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
                string up = upscaler == "7" ? "FSR" : (upscaler == "6" ? "upscale" : "FSR");
                text += "  \u00b7  " + up + (scale.Length > 0 ? " " + scale + "x" : "");
            }
            return text;
        }
    }
}
