using System;
using System.Windows.Forms;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>Everything that interrupts the user. Tests replace these functions, so nothing blocks them.</summary>
    internal static class Dialogs
    {
        public static Func<string, bool> Confirm { get; set; } = question =>
            MessageBox.Show(question, "e-Shift", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        public static Func<string, string> AskWhereToSave { get; set; } = fileName =>
        {
            using (var dialog = new SaveFileDialog { FileName = fileName, Filter = "PDF file|*.pdf" })
                return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        };
    }
}
