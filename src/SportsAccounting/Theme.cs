using System;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(244, 247, 251);
        public static readonly Color Card = Color.White;
        public static readonly Color Text = Color.FromArgb(23, 43, 61);
        public static readonly Color Muted = Color.FromArgb(93, 113, 133);
        public static readonly Color Sidebar = Color.FromArgb(16, 42, 67);
        public static readonly Color SidebarActive = Color.FromArgb(31, 78, 121);
        public static readonly Color SidebarHover = Color.FromArgb(27, 65, 96);
        public static readonly Color Accent = Color.FromArgb(44, 122, 123);
        public static readonly Color AccentDark = Color.FromArgb(34, 95, 96);
        public static readonly Color AccentSoft = Color.FromArgb(226, 241, 240);
        public static readonly Color Blue = Color.FromArgb(46, 93, 138);
        public static readonly Color BlueSoft = Color.FromArgb(228, 238, 247);
        public static readonly Color Gold = Color.FromArgb(213, 165, 72);
        public static readonly Color GoldSoft = Color.FromArgb(250, 239, 216);
        public static readonly Color Warm = Color.FromArgb(122, 75, 50);
        public static readonly Color Border = Color.FromArgb(216, 226, 236);
        public static readonly Color HeaderRow = Color.FromArgb(234, 241, 248);
        public static readonly Color Danger = Color.FromArgb(164, 75, 75);
        public static readonly Color DangerSoft = Color.FromArgb(248, 230, 230);
        public static readonly Color Success = Color.FromArgb(50, 116, 91);

        public static Font Font(float size, bool bold)
        {
            return new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font Semibold(float size)
        {
            return new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Color Parse(string hex)
        {
            return Color.FromArgb(
                Convert.ToInt32(hex.Substring(0, 2), 16),
                Convert.ToInt32(hex.Substring(2, 2), 16),
                Convert.ToInt32(hex.Substring(4, 2), 16));
        }
    }

    public class CardPanel : Panel
    {
        public CardPanel()
        {
            BackColor = Theme.Card;
            Padding = new Padding(12);
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Theme.Border, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }
}
