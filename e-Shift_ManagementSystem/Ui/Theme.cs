using System;
using System.Drawing;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>
    /// The look of the app in one place: colours, letters and spacing.
    /// Every size goes through Px, so the app stays sharp and in proportion on a screen set to 125% or 150%.
    /// </summary>
    internal static class Theme
    {
        public const int Gap = 16;

        public static readonly Color Page = Hex("#F3F6F6");
        public static readonly Color Surface = Hex("#FFFFFF");
        public static readonly Color Line = Hex("#D8E1E1");
        public static readonly Color Ink = Hex("#0F2A33");
        public static readonly Color Muted = Hex("#50656C");
        public static readonly Color Accent = Hex("#0B7A75");
        public static readonly Color OnAccent = Hex("#FFFFFF");
        public static readonly Color Highlight = Hex("#FFB703");
        public static readonly Color Selected = Hex("#E1F1EF");
        public static readonly Color Sidebar = Hex("#0F2A33");
        public static readonly Color OnSidebar = Hex("#DCE8E8");
        public static readonly Color SidebarSelected = Hex("#1D4650");
        public static readonly Color Good = Hex("#1B7A43");
        public static readonly Color Bad = Hex("#B3261E");

        public static float Scale { get; set; } = 1;

        public static void UseScreenScale()
        {
            const float normalDpi = 96;
            using (var screen = Graphics.FromHwnd(IntPtr.Zero))
                Scale = screen.DpiX / normalDpi;
        }

        public static int Px(int size) => (int)Math.Round(size * Scale);

        public static Font Font(int size, FontStyle style = FontStyle.Regular) =>
            new Font("Segoe UI", size * Scale, style, GraphicsUnit.Pixel);

        private static Color Hex(string code) => ColorTranslator.FromHtml(code);
    }
}
