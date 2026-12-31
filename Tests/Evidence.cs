using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace eShift.Tests
{
    /// <summary>Saves screenshots and reports in TestResults/evidence, so you can look at what the tests saw.</summary>
    internal static class Evidence
    {
        private static readonly string Folder = Directory.CreateDirectory(Path.Combine(FindTestsFolder(), "TestResults", "evidence")).FullName;

        public static void Save(string fileName, byte[] content) => File.WriteAllBytes(Path.Combine(Folder, fileName), content);

        public static void Screenshot(Form form)
        {
            using (var picture = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(picture, new Rectangle(Point.Empty, form.Size));
                picture.Save(Path.Combine(Folder, form.Name + ".png"));
            }
        }

        private static string FindTestsFolder()
        {
            var folder = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (folder.GetFiles("*.csproj").Length == 0)
                folder = folder.Parent;
            return folder.FullName;
        }
    }
}
