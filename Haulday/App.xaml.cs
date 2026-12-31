using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Haulday.Data;
using Haulday.Models;
using Haulday.Ui;

namespace Haulday
{
    internal partial class App : Application
    {
        // Without this line WPF shows every date the American way, whatever Windows is set to.
        static App() => FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += ExplainProblem;
            if (PrepareDatabase(startAgain: e.Args.Contains("--reset-database")))
            {
                while (ShowApp())
                {
                }
            }
            Shutdown();
        }

        /// <summary>Problems a user can meet are explained. Anything else is a bug and may stop the app.</summary>
        private static void ExplainProblem(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            if (!(e.Exception is UserError || e.Exception is SqlException))
                return;
            MessageBox.Show(e.Exception.Message, "Haulday");
            e.Handled = true;
        }

        private static bool PrepareDatabase(bool startAgain)
        {
            try
            {
                if (startAgain)
                    Database.Recreate(DateTime.Today);
                else
                    Database.EnsureCreated(DateTime.Today);
                return true;
            }
            catch (SqlException error)
            {
                MessageBox.Show(
                    "Haulday cannot reach SQL Server LocalDB. See \"What you need\" in the README.\n\n" + error.Message,
                    "Haulday");
                return false;
            }
        }

        /// <summary>Returns true when the user signed out and the sign-in must be shown again.</summary>
        private static bool ShowApp()
        {
            var login = new LoginWindow();
            login.ShowDialog();
            if (login.SignedIn == null)
                return false;

            var main = new MainWindow(login.SignedIn, DateTime.Today);
            main.ShowDialog();
            return main.SignedOut;
        }
    }
}
