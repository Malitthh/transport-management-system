using System;
using System.IO;

namespace Haulday.Tests.Support
{
    /// <summary>Finds the folder of the repo, so a test can read the source and the documents.</summary>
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
