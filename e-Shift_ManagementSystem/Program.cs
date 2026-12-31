using System;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                if (args.Contains("--reset-database"))
                    Database.Recreate();
                else
                    Database.EnsureCreated();
            }
            catch (SqlException error)
            {
                Dialogs.Show("The app cannot reach SQL Server LocalDB. See \"What you need\" in the README.\n\n" + error.Message);
                return;
            }

            Application.Run(Navigator.Start(new Login()));
        }
    }
}
