using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace Haulday.Tests.Support
{
    /// <summary>Saves screenshots and reports in Tests/TestResults/evidence, to show what the tests saw.</summary>
    internal static class Evidence
    {
        private static readonly string Folder =
            Directory.CreateDirectory(Path.Combine(Repo.Root, "Tests", "TestResults", "evidence")).FullName;

        public static void Save(string fileName, byte[] content) =>
            File.WriteAllBytes(Path.Combine(Folder, fileName), content);

        public static void Screenshot(AppWindow app, string name)
        {
            using (var picture = Capture(app))
                picture.Save(Path.Combine(Folder, name + ".png"), ImageFormat.Png);
        }

        /// <summary>A photo of the screen itself, so it shows what a person sees and not what WPF meant to draw.</summary>
        public static Bitmap Capture(AppWindow app)
        {
            const int oneFrameOnTheScreen = 150;
            app.Window.Topmost = true;
            app.Settle();
            Thread.Sleep(oneFrameOnTheScreen);

            var corner = app.Content.PointToScreen(new System.Windows.Point(0, 0));
            var picture = new Bitmap((int)app.Content.ActualWidth, (int)app.Content.ActualHeight);
            using (var camera = Graphics.FromImage(picture))
                camera.CopyFromScreen((int)corner.X, (int)corner.Y, 0, 0, picture.Size);
            return picture;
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
