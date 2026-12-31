using System;
using System.Windows;
using Haulday.Models;
using Haulday.Ui.Models;
using Microsoft.Win32;

namespace Haulday.Ui
{
    internal partial class MainWindow : Window
    {
        /// <param name="askWhereToSave">Returns a path, or null to stop. Tests give their own answer.</param>
        public MainWindow(User user, DateTime today, Func<string> askWhereToSave = null)
        {
            InitializeComponent();
            DataContext = new MainModel(user, today, askWhereToSave ?? AskWhereToSave, () =>
            {
                SignedOut = true;
                Close();
            });
        }

        public bool SignedOut { get; private set; }

        private string AskWhereToSave()
        {
            var dialog = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "haulday-income.pdf" };
            return dialog.ShowDialog(this) == true ? dialog.FileName : null;
        }
    }
}
