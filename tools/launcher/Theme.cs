using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RizzAmd
{
    /// <summary>Central colour palette, fonts and GDI+ helpers for the RIZZ AMD launcher.</summary>
    internal static class Theme
    {
        public static readonly Color Bg        = Color.FromArgb(11, 13, 18);
        public static readonly Color Sidebar   = Color.FromArgb(16, 19, 26);
        public static readonly Color Card      = Color.FromArgb(22, 26, 35);
        public static readonly Color CardEdge  = Color.FromArgb(35, 41, 55);
        public static readonly Color RowLine   = Color.FromArgb(29, 34, 46);
        public static readonly Color Text      = Color.FromArgb(233, 237, 245);
        public static readonly Color Muted     = Color.FromArgb(138, 147, 166);
        public static readonly Color Dim       = Color.FromArgb(99, 108, 127);
        public static readonly Color Accent    = Color.FromArgb(255, 78, 96);
        public static readonly Color AccentHot = Color.FromArgb(255, 110, 124);
        public static readonly Color Accent2   = Color.FromArgb(255, 141, 88);
        public static readonly Color Field     = Color.FromArgb(13, 16, 22);
        public static readonly Color Chip      = Color.FromArgb(27, 32, 45);
        public static readonly Color Hover     = Color.FromArgb(34, 40, 54);
        public static readonly Color Success   = Color.FromArgb(86, 214, 138);
        public static readonly Color Warn      = Color.FromArgb(247, 190, 85);
        public static readonly Color Danger    = Color.FromArgb(248, 113, 113);

        public static readonly Font H1    = new Font("Segoe UI Semibold", 18f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font H2    = new Font("Segoe UI Semibold", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Body  = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font BodyB = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Small = new Font("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Tiny  = new Font("Segoe UI", 7.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Mono  = new Font("Consolas", 8.5f, FontStyle.Regular, GraphicsUnit.Point);

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = Math.Max(2, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            if (d % 2 == 1) d--;
            GraphicsPath p = new GraphicsPath();
            if (d <= 0)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, Color color, Rectangle r, int radius)
        {
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void FillGrad(Graphics g, Rectangle r, int radius, Color c1, Color c2)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), c1, c2, 0f))
            {
                g.FillPath(b, p);
            }
        }

        public static void Edge(Graphics g, Color color, Rectangle r, int radius)
        {
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(color, 1f))
                g.DrawPath(pen, p);
        }

        public static void EdgeRect(Graphics g, Color color, Rectangle r)
        {
            using (Pen pen = new Pen(color, 1f))
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
        }

        public static void Txt(Graphics g, string text, Font font, Color color, Rectangle r)
        {
            Txt(g, text, font, color, r, TextFormatFlags.Left);
        }

        public static void Txt(Graphics g, string text, Font font, Color color, Rectangle r, TextFormatFlags align)
        {
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | align;
            TextRenderer.DrawText(g, text == null ? string.Empty : text, font, r, color, f);
        }

        public static void TxtWrap(Graphics g, string text, Font font, Color color, Rectangle r)
        {
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, text == null ? string.Empty : text, font, r, color, f);
        }

        /// <summary>Draws the RIZZ AMD mark: a rounded gradient square with a white R.</summary>
        public static Bitmap Logo(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);
                Rectangle r = new Rectangle(0, 0, size, size);
                FillGrad(g, r, Math.Max(4, size / 4), Accent, Accent2);
                using (GraphicsPath p = Round(r, Math.Max(4, size / 4)))
                using (Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255), Math.Max(1f, size / 34f)))
                    g.DrawPath(pen, p);
                using (Font f = new Font("Segoe UI", size * 0.56f, FontStyle.Bold, GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g, "R", f, r, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            return bmp;
        }

        /// <summary>Chevron used by select controls.</summary>
        public static void Chevron(Graphics g, Point center, int width, Color color, bool up)
        {
            using (Pen pen = new Pen(color, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                int half = width / 2;
                int dy = up ? -2 : 2;
                g.DrawLines(pen, new Point[]
                {
                    new Point(center.X - half, center.Y - dy),
                    new Point(center.X, center.Y + dy),
                    new Point(center.X + half, center.Y - dy)
                });
            }
        }
    }
}
