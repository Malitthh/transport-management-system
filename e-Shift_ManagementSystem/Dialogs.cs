using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    /// <summary>Everything that interrupts the user. The tests replace the two functions, so no window blocks them.</summary>
    internal static class Dialogs
    {
        public static Action<string> Show { get; set; } = message => MessageBox.Show(message, "e-Shift");

        public static Func<string, string> AskWhereToSave { get; set; } = fileName =>
        {
            using (var dialog = new SaveFileDialog { FileName = fileName, Filter = "PDF file|*.pdf" })
                return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        };

        /// <summary>Runs a button's work and turns problems into messages.</summary>
        public static void Try(Action work)
        {
            try
            {
                work();
            }
            catch (UserError error)
            {
                Show(error.Message);
            }
            catch (SqlException error) when (error.Number == 2627 || error.Number == 2601)
            {
                Show("That name, code or licence plate is already used.");
            }
            catch (SqlException error)
            {
                Show("The database refused this: " + error.Message);
            }
        }

        public static void RequireAll(params Control[] fields)
        {
            foreach (var field in fields)
                if (field.Text.Trim() == "" || field is ComboBox box && box.SelectedIndex == -1)
                    throw new UserError("Missing information");
        }
    }
}
