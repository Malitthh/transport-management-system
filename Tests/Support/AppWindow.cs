using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Models;
using e_Shift_ManagementSystem.Ui;
using Xunit;

namespace eShift.Tests.Support
{
    /// <summary>
    /// Uses a window like a person does: finds things by the words on the screen, types, chooses and clicks.
    /// When a control gets a new name in the code, no test changes.
    /// </summary>
    internal sealed class AppWindow
    {
        static AppWindow() => Application.EnableVisualStyles(); // as the app does when it starts

        private AppWindow(Form window) => Window = window;

        public Form Window { get; }
        public string Status => Find<Label>("Status").Text;
        public DataGridView Table => All<DataGridView>().Single();
        public IEnumerable<string> Buttons => All<Button>().Select(button => button.Text);

        public static void SignedInAs(string name, bool isAdmin, Action<AppWindow> test) =>
            Show(() => new MainWindow(new User(name, isAdmin)), test);

        public static void AsAdmin(string page, Action<AppWindow> test) => SignedInAs("admin", true, app =>
        {
            app.Click(page);
            test(app);
        });

        public static void AsStaff(string page, Action<AppWindow> test) => SignedInAs("staff", false, app =>
        {
            app.Click(page);
            test(app);
        });

        /// <summary>Windows Forms needs a special kind of thread, which the test runner does not use.</summary>
        public static void Show(Func<Form> create, Action<AppWindow> test)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using (var window = create())
                    {
                        window.Show();
                        Application.DoEvents();
                        test(new AppWindow(window));
                    }
                }
                catch (Exception error)
                {
                    failure = error;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null)
                ExceptionDispatchInfo.Capture(failure).Throw();
        }

        public void Type(string label, string text) => Find<TextBox>(label).Text = text;

        public void Pick(string label, DateTime day) => Find<DateTimePicker>(label).Value = day;

        public void Choose(string label, string choice)
        {
            Assert.Contains(choice, Choices(label));
            Find<ComboBox>(label).SelectedItem = choice;
        }

        public string[] Choices(string label) => Find<ComboBox>(label).Items.Cast<string>().ToArray();

        public string Value(string label) => Find<Control>(label).Text;

        public bool CanChange(string label) => Find<Control>(label).Enabled;

        public void Click(string button)
        {
            var target = Find<Button>(button);
            Assert.True(target.Enabled && target.Visible, $"'{button}' cannot be clicked");
            target.PerformClick();
            Application.DoEvents();
        }

        public void OpenRow(string text)
        {
            var row = Table.Rows.Cast<DataGridViewRow>()
                .Single(r => r.Cells.Cast<DataGridViewCell>().Any(cell => cell.Value.ToString() == text));
            Table.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(cell => cell.Visible);
            Application.DoEvents();
        }

        public string[] Column(string name) =>
            Table.Rows.Cast<DataGridViewRow>().Select(row => row.Cells[name].Value.ToString()).ToArray();

        public string Card(string title) => Inside(Find<Panel>(title)).OfType<Label>().Last().Text;

        public IEnumerable<T> All<T>() where T : Control => Inside(Window).OfType<T>();

        private T Find<T>(string name) where T : Control
        {
            var found = All<T>().Where(control => control.AccessibleName == name).ToList();
            Assert.True(found.Count == 1, $"Expected one {typeof(T).Name} called '{name}', found {found.Count}");
            return found[0];
        }

        private static IEnumerable<Control> Inside(Control parent) =>
            parent.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Inside(child)));
    }
}
