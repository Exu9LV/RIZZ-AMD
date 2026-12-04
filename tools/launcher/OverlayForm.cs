using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RizzAmd
{
    /// <summary>
    /// Small click-through strip shown while the game runs: what frame generation and
    /// upscaling the launcher actually started the runtime with. It closes itself when
    /// the RIZZ_AMD process exits (or after three minutes if it never appears).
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
            BackColor = Color.FromArgb(10, 12, 17);
            Opacity = 0.88;
            Size = new Size(392, 26);
            Font = Theme.Small;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 12, wa.Top + 352);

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
            using (SolidBrush b = new SolidBrush(Color.FromArgb(10, 12, 17))) g.FillRectangle(b, ClientRectangle);
            using (Pen p = new Pen(Color.FromArgb(58, 66, 85))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            using (SolidBrush dot = new SolidBrush(Theme.Accent)) g.FillEllipse(dot, 9, Height / 2 - 3, 6, 6);
            Theme.Txt(g, _text, Theme.Small, Theme.Text, new Rectangle(22, 0, Width - 30, Height));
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

        public static string Describe(Dictionary<string, string> values)
        {
            bool fg = ConfigStore.Get(values, "RIZZ_FRAMEGEN") == "1";
            string upscaler = ConfigStore.Get(values, "VICTORY_UPSCALER");
            string scale = ConfigStore.Get(values, "VICTORY_RENDER_SCALE");
            if (scale.Length == 0) scale = ConfigStore.Get(values, "VICTORY_FFX_SCALE");

            string fsr;
            if (upscaler == "7") fsr = "FidelityFX";
            else if (upscaler == "6") fsr = "title";
            else fsr = "auto";
            string scaleText = scale.Length > 0 ? " " + scale + "x" : "";

            return "RIZZ AMD  \u00b7  FG " + (fg ? "ON (2x)" : "OFF") +
                   "  \u00b7  FSR " + fsr + scaleText + "  \u00b7  F3 HUD";
        }
    }
}
