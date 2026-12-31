using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace eShift.Tests.Support
{
    /// <summary>Saves screenshots and reports in Tests/TestResults/evidence, to show what the tests saw.</summary>
    internal static class Evidence
    {
        private static readonly string Folder =
            Directory.CreateDirectory(Path.Combine(Repo.Root, "Tests", "TestResults", "evidence")).FullName;

        public static void Save(string fileName, byte[] content) =>
            File.WriteAllBytes(Path.Combine(Folder, fileName), content);

        public static void Screenshot(Form form, string name)
        {
            using (var picture = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(picture, new Rectangle(Point.Empty, form.Size));
                picture.Save(Path.Combine(Folder, name + ".png"));
            }
        }
    }

    internal static class Repo
    {
        public static string Root { get; } = Find();

        private static string Find()
        {
            var folder = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (folder != null && folder.GetFiles("*.sln").Length == 0)
                folder = folder.Parent;
            return folder?.FullName ?? throw new DirectoryNotFoundException("No .sln file above the tests");
        }
    }
}
