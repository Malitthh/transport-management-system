using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace e_Shift_ManagementSystem.Ui
{
    internal static class Logo
    {
        public static Icon Icon { get; } = new Icon(Read("app.ico"));

        public static PictureBox OnDark() => new PictureBox
        {
            Image = Image.FromStream(Read("logo-light.png")),
            SizeMode = PictureBoxSizeMode.Zoom,
            Dock = DockStyle.Fill,
            AccessibleName = "e-Shift Transport",
        };

        private static Stream Read(string name) => typeof(Logo).Assembly.GetManifestResourceStream(name);
    }
}
