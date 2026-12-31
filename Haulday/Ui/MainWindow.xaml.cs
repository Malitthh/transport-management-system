using System;
using System.Windows;
using Haulday.Models;
using Haulday.Ui.Models;
using Microsoft.Win32;

namespace Haulday.Ui
{
    internal partial class MainWindow : Window
    {
        public MainWindow(User user, DateTime today)
        {
            InitializeComponent();
            DataContext = new MainModel(user, today, AskWhereToSave, () =>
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
