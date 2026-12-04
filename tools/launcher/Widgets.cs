using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RizzAmd
{
    internal static class Sty
    {
        public const ControlStyles Buffered =
            ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw;
    }

    // ------------------------------------------------------------------ toggle
    internal sealed class RzToggle : Control
    {
        private bool _checked;
        private bool _hover;
        public event EventHandler Changed;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        public RzToggle()
        {
            SetStyle(Sty.Buffered, true);
            Size = new Size(46, 24);
            Cursor = Cursors.Hand;
            BackColor = Theme.Card;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(1, 4, Width - 2, Height - 8);
            Color fill = _checked ? Theme.Accent : (_hover ? Color.FromArgb(52, 60, 78) : Color.FromArgb(43, 50, 66));
            Theme.Fill(g, fill, track, track.Height / 2);
            if (_checked)
                Theme.FillGrad(g, track, track.Height / 2, Theme.AccentHot, Theme.Accent);
            int knob = 14;
            int kx = _checked ? Width - 3 - knob : 3;
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                g.FillEllipse(sh, kx, 6, knob, knob);
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillEllipse(b, kx, 5, knob, knob);
        }
    }

    // ------------------------------------------------------------------ slider
    internal sealed class RzSlider : Control
    {
        private int _value;
        public int Min;
        public int Max;
        public int Step = 1;
        public string Unit = "";
        private bool _drag;
        private bool _hover;
        public event EventHandler Changed;

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Clamp(Snap(value));
                if (v == _value) return;
                _value = v;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        public RzSlider(int min, int max, int step, string unit)
        {
            SetStyle(Sty.Buffered, true);
            Min = min; Max = max; Step = Math.Max(1, step); Unit = unit ?? "";
            Size = new Size(300, 40);
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        private int Clamp(int v) { return Math.Max(Min, Math.Min(Max, v)); }
        private int Snap(int v)
        {
            if (Step <= 1) return v;
            return Min + (int)Math.Round((double)(v - Min) / Step) * Step;
        }

        private Rectangle TrackRect()
        {
            return new Rectangle(0, Height / 2 - 2, Width - 76, 5);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _drag = true;
                Capture = true;
                SetFromX(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_drag) SetFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _drag = false;
            Capture = false;
            base.OnMouseUp(e);
        }

        private void SetFromX(int x)
        {
            Rectangle t = TrackRect();
            double pct = (double)(x - t.X) / Math.Max(1, t.Width);
            if (pct < 0) pct = 0;
            if (pct > 1) pct = 1;
            Value = Min + (int)Math.Round(pct * (Max - Min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle t = TrackRect();
            Theme.Fill(g, Color.FromArgb(38, 45, 60), t, 3);
            int w = t.Width;
            if (Max > Min) w = (int)Math.Round((double)(_value - Min) / (Max - Min) * t.Width);
            if (w > 2)
            {
                Rectangle done = new Rectangle(t.X, t.Y, w, t.Height);
                Theme.FillGrad(g, done, 3, Theme.Accent, Theme.Accent2);
            }
            int cx = t.X + w;
            int cy = this.Height / 2;
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(_drag || _hover ? 70 : 38, Theme.Accent)))
                g.FillEllipse(halo, cx - 10, cy - 10, 20, 20);
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillEllipse(b, cx - 6, cy - 6, 12, 12);
            using (Pen p = new Pen(Theme.Accent, 2f))
                g.DrawEllipse(p, cx - 6, cy - 6, 12, 12);

            string val = _value.ToString() + (Unit.Length > 0 ? (Unit == "%" ? "%" : " " + Unit) : "");
            Theme.Txt(g, val, Theme.H2, _drag || _hover ? Theme.AccentHot : Theme.Text, new Rectangle(Width - 70, 0, 70, Height), TextFormatFlags.Right);
        }
    }

    // ------------------------------------------------------------- text input
    internal sealed class RzText : Control
    {
        private readonly TextBox _box;
        private bool _focus;
        public event EventHandler Changed;

        public string Value
        {
            get { return _box.Text; }
            set { if (_box.Text != value) _box.Text = value ?? ""; }
        }

        public TextBox Box { get { return _box; } }

        public RzText(string text, int width, bool mono)
        {
            SetStyle(Sty.Buffered, true);
            Size = new Size(width, 32);
            BackColor = Theme.Card;
            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Theme.Field;
            _box.ForeColor = Theme.Text;
            _box.Font = mono ? Theme.Mono : Theme.Body;
            _box.Text = text ?? "";
            _box.Location = new Point(11, 7);
            _box.Width = width - 22;
            _box.GotFocus += delegate { _focus = true; Invalidate(); };
            _box.LostFocus += delegate { _focus = false; Invalidate(); };
            _box.TextChanged += delegate { if (Changed != null) Changed(this, EventArgs.Empty); };
            Controls.Add(_box);
            Cursor = Cursors.IBeam;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _box.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, Theme.Field, r, 8);
            Color edge = _focus ? Theme.Accent : Theme.CardEdge;
            Theme.Edge(g, edge, r, 8);
        }
    }

    internal sealed class RzTextArea : Control
    {
        private readonly TextBox _box;
        private bool _focus;
        public event EventHandler Changed;

        public string Value
        {
            get { return _box.Text; }
            set { if (_box.Text != value) _box.Text = value ?? ""; }
        }

        public RzTextArea(string text, int width, int height)
        {
            SetStyle(Sty.Buffered, true);
            Size = new Size(width, height);
            BackColor = Theme.Card;
            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Theme.Field;
            _box.ForeColor = Theme.Text;
            _box.Font = Theme.Mono;
            _box.Multiline = true;
            _box.WordWrap = false;
            _box.ScrollBars = ScrollBars.None;
            _box.AcceptsReturn = true;
            _box.Text = text ?? "";
            _box.Location = new Point(11, 10);
            _box.Size = new Size(width - 22, height - 20);
            _box.GotFocus += delegate { _focus = true; Invalidate(); };
            _box.LostFocus += delegate { _focus = false; Invalidate(); };
            _box.TextChanged += delegate { if (Changed != null) Changed(this, EventArgs.Empty); };
            Controls.Add(_box);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, Theme.Field, r, 8);
            Theme.Edge(g, _focus ? Theme.Accent : Theme.CardEdge, r, 8);
        }
    }

    // -------------------------------------------------------------- select box
    internal sealed class RzSelect : Control
    {
        private readonly string[] _values;
        private readonly string[] _labels;
        private int _index;
        private bool _hover;
        private ToolStripDropDown _drop;
        public event EventHandler Changed;

        public string Value
        {
            get { return _values[_index]; }
            set
            {
                int i = Array.IndexOf(_values, value);
                if (i < 0) i = 0;
                if (i == _index) return;
                _index = i;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        public RzSelect(string[] values, string[] labels, string value, int width)
        {
            SetStyle(Sty.Buffered, true);
            _values = values;
            _labels = labels;
            Size = new Size(width, 32);
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
            TabStop = false;
            int i = Array.IndexOf(values, value);
            _index = i < 0 ? 0 : i;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) OpenDrop();
            base.OnMouseDown(e);
        }

        private void OpenDrop()
        {
            if (_drop != null && _drop.Visible) { _drop.Close(); return; }
            if (_drop != null) { _drop.Dispose(); _drop = null; }
            _drop = new ToolStripDropDown();
            _drop.Padding = new Padding(0, 4, 0, 4);
            _drop.BackColor = Color.FromArgb(26, 31, 43);
            _drop.Renderer = new DarkMenuRenderer();
            _drop.DropShadowEnabled = true;
            _drop.AutoClose = true;
            for (int i = 0; i < _values.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem item = new ToolStripMenuItem(_labels[i]);
                item.AutoSize = false;
                item.Size = new Size(Width - 2, 30);
                item.BackColor = Color.FromArgb(26, 31, 43);
                item.ForeColor = i == _index ? Theme.AccentHot : Theme.Text;
                item.Font = Theme.Body;
                item.Padding = new Padding(10, 0, 4, 0);
                item.Click += delegate
                {
                    _index = idx;
                    Invalidate();
                    if (Changed != null) Changed(this, EventArgs.Empty);
                };
                _drop.Items.Add(item);
            }
            _drop.Show(this, new Point(0, Height + 4));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, _hover ? Color.FromArgb(20, 24, 32) : Theme.Field, r, 8);
            Theme.Edge(g, _hover ? Color.FromArgb(58, 66, 85) : Theme.CardEdge, r, 8);
            Theme.Txt(g, _labels[_index], Theme.Body, Theme.Text, new Rectangle(11, 0, Width - 40, Height));
            Theme.Chevron(g, new Point(Width - 18, Height / 2), 8, Theme.Muted, false);
        }
    }

    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(26, 31, 43)))
                e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(Color.FromArgb(52, 60, 78)))
                e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected) return;
            Rectangle r = new Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(42, 49, 66)))
                e.Graphics.FillRectangle(b, r);
        }
    }

    internal sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Color.FromArgb(42, 49, 66); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(42, 49, 66); } }
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(26, 31, 43); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(26, 31, 43); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(26, 31, 43); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(26, 31, 43); } }
    }

    // ----------------------------------------------------------------- buttons
    internal enum BtnStyle { Ghost, Secondary, Accent }

    internal sealed class RzButton : Control
    {
        private BtnStyle _style;
        private bool _hover;
        private bool _press;

        public BtnStyle Style
        {
            get { return _style; }
            set { _style = value; Invalidate(); }
        }

        public RzButton(string text, BtnStyle style, int width, int height)
        {
            SetStyle(Sty.Buffered, true);
            Text = text;
            _style = style;
            Size = new Size(width, height);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = Theme.BodyB;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            _press = false;
            Invalidate();
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) base.OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fg = Theme.Text;
            if (_style == BtnStyle.Accent)
            {
                Color c1 = _hover ? Theme.AccentHot : Theme.Accent;
                Color c2 = _hover ? Color.FromArgb(255, 160, 110) : Theme.Accent2;
                Theme.FillGrad(g, r, 9, c1, c2);
                fg = Color.White;
                if (_press)
                    using (SolidBrush ov = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                        Theme.Fill(g, Color.FromArgb(40, 0, 0, 0), r, 9);
            }
            else if (_style == BtnStyle.Secondary)
            {
                Theme.Fill(g, _hover ? Color.FromArgb(40, 47, 63) : Theme.Chip, r, 9);
                Theme.Edge(g, Theme.CardEdge, r, 9);
                fg = _hover ? Color.White : Theme.Text;
            }
            else
            {
                Theme.Fill(g, _hover ? Theme.Hover : Theme.Bg, r, 9);
                Theme.Edge(g, _hover ? Color.FromArgb(52, 60, 78) : Theme.CardEdge, r, 9);
                fg = _hover ? Color.White : Theme.Muted;
            }
            Theme.Txt(g, Text, Font, fg, r, TextFormatFlags.HorizontalCenter);
        }
    }

    internal sealed class RzChip : Control
    {
        private bool _active;
        private bool _hover;

        public bool Active
        {
            get { return _active; }
            set { if (_active != value) { _active = value; Invalidate(); } }
        }

        public RzChip(string text, int width, int height)
        {
            SetStyle(Sty.Buffered, true);
            Text = text;
            Size = new Size(width, height);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = Theme.Small;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (_active)
            {
                Theme.Fill(g, Color.FromArgb(49, 25, 32), r, Height / 2);
                Theme.Edge(g, Color.FromArgb(120, Theme.Accent), r, Height / 2);
            }
            else
            {
                Theme.Fill(g, _hover ? Theme.Hover : Theme.Chip, r, Height / 2);
                Theme.Edge(g, Theme.CardEdge, r, Height / 2);
            }
            Theme.Txt(g, Text, Font, _active ? Theme.AccentHot : (_hover ? Theme.Text : Theme.Muted), r, TextFormatFlags.HorizontalCenter);
        }
    }

    // --------------------------------------------------------------- navigation
    internal sealed class RzNav : Control
    {
        private bool _selected;
        private bool _hover;

        public bool Selected
        {
            get { return _selected; }
            set { if (_selected != value) { _selected = value; Invalidate(); } }
        }

        public RzNav(string text, int width, int height)
        {
            SetStyle(Sty.Buffered, true);
            Text = text;
            Size = new Size(width, height);
            BackColor = Theme.Sidebar;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = Theme.Body;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 1, Width - 1, Height - 3);
            if (_selected)
                Theme.Fill(g, Color.FromArgb(32, 27, 36), r, 9);
            else if (_hover)
                Theme.Fill(g, Color.FromArgb(24, 28, 37), r, 9);
            if (_selected)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    Theme.Fill(g, Theme.Accent, new Rectangle(0, Height / 2 - 9, 3, 18), 2);
            }
            Theme.Txt(g, Text, _selected ? Theme.BodyB : Theme.Body,
                _selected ? Color.White : (_hover ? Theme.Text : Theme.Muted),
                new Rectangle(18, 0, Width - 30, Height));
        }
    }

    // -------------------------------------------------------------------- card
    internal sealed class RzCard : Panel
    {
        public string Title;

        public RzCard(string title, int width, int height)
        {
            SetStyle(Sty.Buffered, true);
            Title = title;
            Size = new Size(width, height);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Fill(g, Theme.Card, r, 12);
            Theme.Edge(g, Theme.CardEdge, r, 12);
            if (!string.IsNullOrEmpty(Title))
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    Theme.Fill(g, Theme.Accent, new Rectangle(18, 17, 3, 14), 2);
                Theme.Txt(g, Title, Theme.H2, Theme.Text, new Rectangle(28, 10, Width - 46, 28));
            }
        }
    }

    internal sealed class RzRowText : Control
    {
        public string Title;
        public string Desc;

        public RzRowText(string title, string desc, int width)
        {
            SetStyle(Sty.Buffered, true);
            Title = title;
            Desc = desc;
            BackColor = Theme.Card;
            Width = width;
            Height = string.IsNullOrEmpty(desc) ? 22 : 36;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (string.IsNullOrEmpty(Desc))
            {
                Theme.Txt(g, Title, Theme.BodyB, Theme.Text, new Rectangle(0, 0, Width, Height));
            }
            else
            {
                Theme.Txt(g, Title, Theme.BodyB, Theme.Text, new Rectangle(0, 1, Width, 18));
                Theme.Txt(g, Desc, Theme.Small, Theme.Muted, new Rectangle(0, 19, Width, 16));
            }
        }
    }

    internal sealed class RzInfo : Control
    {
        public string Value;

        public RzInfo(string value, int width)
        {
            SetStyle(Sty.Buffered, true);
            Value = value;
            BackColor = Theme.Card;
            Width = width;
            Height = 24;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.Txt(e.Graphics, Value, Theme.BodyB, Theme.AccentHot, new Rectangle(0, 0, Width, Height), TextFormatFlags.Right);
        }
    }

    // ------------------------------------------------------------------ scroll
    internal sealed class RzScroll : Panel
    {
        private Control _inner;
        private int _offset;
        private bool _dragging;

        public RzScroll()
        {
            SetStyle(Sty.Buffered, true);
            BackColor = Theme.Bg;
        }

        public void SetInner(Control inner)
        {
            _inner = inner;
            Controls.Add(inner);
        }

        public void SetContentHeight(int height)
        {
            if (_inner == null) return;
            _inner.Height = Math.Max(height, Height);
            Clamp();
        }

        public void Reset()
        {
            _offset = 0;
            Clamp();
        }

        public void Wheel(int delta)
        {
            ScrollBy(-(delta / 120) * 64);
        }

        public void ScrollBy(int dy)
        {
            _offset += dy;
            Clamp();
        }

        private void Clamp()
        {
            if (_inner == null) return;
            int max = Math.Max(0, _inner.Height - Height);
            _offset = Math.Max(0, Math.Min(max, _offset));
            _inner.Top = -_offset;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_inner != null) _inner.Width = Width - (IsScrollable() ? 12 : 0);
            Clamp();
        }

        private bool IsScrollable()
        {
            return _inner != null && _inner.Height > Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!IsScrollable()) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(Width - 9, 6, 5, Height - 12);
            Theme.Fill(g, Color.FromArgb(26, 31, 42), track, 2);
            int max = _inner.Height - Height;
            int thumbH = Math.Max(30, (int)((double)Height / _inner.Height * track.Height));
            int travel = track.Height - thumbH;
            int ty = track.Y + (max <= 0 ? 0 : (int)((double)_offset / max * travel));
            Theme.Fill(g, Color.FromArgb(98, 108, 132), new Rectangle(track.X, ty, track.Width, thumbH), 2);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.X >= Width - 12)
            {
                _dragging = true;
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging || _inner == null) return;
            int max = _inner.Height - Height;
            if (max <= 0) return;
            int trackH = Height - 12;
            int thumbH = Math.Max(30, (int)((double)Height / _inner.Height * trackH));
            int travel = Math.Max(1, trackH - thumbH);
            double pct = (double)(e.Y - 6 - thumbH / 2) / travel;
            _offset = (int)Math.Max(0, Math.Min(max, pct * max));
            Clamp();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            Capture = false;
            base.OnMouseUp(e);
        }
    }

    internal sealed class RzStatus : Control
    {
        public Color Dot = Theme.Success;
        public string Message = "Ready";

        public RzStatus(int width, int height)
        {
            SetStyle(Sty.Buffered, true);
            Size = new Size(width, height);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(46, Dot)))
                g.FillEllipse(halo, 0, Height / 2 - 5, 10, 10);
            using (SolidBrush b = new SolidBrush(Dot))
                g.FillEllipse(b, 2, Height / 2 - 3, 6, 6);
            Theme.Txt(g, Message, Theme.Small, Theme.Muted, new Rectangle(16, 0, Width - 16, Height));
        }
    }

    internal sealed class RzTitleButton : Control
    {
        public bool IsClose;
        private bool _hover;

        public RzTitleButton(bool close, int width, int height)
        {
            SetStyle(Sty.Buffered, true);
            IsClose = close;
            Size = new Size(width, height);
            BackColor = Theme.Sidebar;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
                Theme.Fill(g, IsClose ? Color.FromArgb(190, 43, 56) : Color.FromArgb(38, 44, 58), new Rectangle(0, 0, Width, Height), 7);
            using (Pen p = new Pen(_hover && IsClose ? Color.White : Theme.Muted, 1.4f))
            {
                int cx = Width / 2, cy = Height / 2;
                if (IsClose)
                {
                    g.DrawLine(p, cx - 4, cy - 4, cx + 4, cy + 4);
                    g.DrawLine(p, cx + 4, cy - 4, cx - 4, cy + 4);
                }
                else
                {
                    g.DrawLine(p, cx - 5, cy + 1, cx + 5, cy + 1);
                }
            }
        }
    }
}
