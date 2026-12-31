using System;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;
using e_Shift_ManagementSystem.Ui;

namespace e_Shift_ManagementSystem
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Theme.UseScreenScale();

            try
            {
                if (args.Contains("--reset-database"))
                    Database.Recreate();
                else
                    Database.EnsureCreated();
            }
            catch (SqlException error)
            {
                MessageBox.Show(
                    "The app cannot reach SQL Server LocalDB. See \"What you need\" in the README.\n\n" + error.Message,
                    "e-Shift");
                return;
            }

            while (ShowApp())
            {
            }
        }

        /// <summary>Returns true when the user signed out and the sign-in must be shown again.</summary>
        private static bool ShowApp()
        {
            using (var login = new LoginWindow())
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return false;
                using (var main = new MainWindow(login.SignedIn))
                {
                    Application.Run(main);
                    return main.SignedOut;
                }
            }
        }
    }
}
