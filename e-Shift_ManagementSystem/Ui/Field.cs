using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using static e_Shift_ManagementSystem.Ui.Theme;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>
    /// One question in a form: its label, its input and the table column it belongs to.
    /// A page lists its fields, and RecordPage fills, clears and checks them the same way everywhere.
    /// </summary>
    internal sealed class Field
    {
        private readonly Func<string, IEnumerable<string>> _choices;

        private Field(string label, string column, Control input, Func<string, IEnumerable<string>> choices = null)
        {
            Label = label;
            Column = column;
            Input = input;
            _choices = choices;
            input.AccessibleName = label;
            input.Font = Theme.Font(14);
            input.Dock = DockStyle.Top;
            input.Margin = new Padding(0, 0, Px(8), 0);
        }

        public string Label { get; }
        public string Column { get; }
        public Control Input { get; }
        public string Text => Input.Text.Trim();
        public DateTime Date => ((DateTimePicker)Input).Value.Date;

        // Text that is not a number becomes 0. The model refuses 0 with a clear message.
        public int Number => int.TryParse(Text, out var number) ? number : 0;

        /// <summary>Takes half the width, so two short fields share a row.</summary>
        public bool Half { get; set; }

        /// <summary>Part of the record's identity, so it cannot change after saving.</summary>
        public bool Fixed { get; set; }

        /// <summary>May stay empty while changing a record, such as a password.</summary>
        public bool KeepWhenEmpty { get; set; }

        public static Field Line(string label, string column) => new Field(label, column, Make.Input(label));

        public static Field Secret(string label)
        {
            var input = Make.Input(label);
            input.UseSystemPasswordChar = true;
            return new Field(label, null, input);
        }

        public static Field Day(string label, string column) =>
            new Field(label, column, new DateTimePicker { Format = DateTimePickerFormat.Short });

        public static Field Choice(string label, string column, params string[] choices) =>
            ChoiceFrom(label, column, _ => choices);

        /// <summary>The choices are read again each time, and get the current value so they can include it.</summary>
        public static Field ChoiceFrom(string label, string column, Func<string, IEnumerable<string>> choices) =>
            new Field(label, column, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, choices);

        public void Clear() => Show(null);

        public void Show(object value)
        {
            switch (Input)
            {
                case DateTimePicker day:
                    day.Value = value as DateTime? ?? DateTime.Today;
                    break;
                case ComboBox box:
                    var text = value?.ToString() ?? "";
                    box.Items.Clear();
                    box.Items.AddRange(_choices(text).Cast<object>().ToArray());
                    box.SelectedIndex = box.Items.IndexOf(text);
                    break;
                default:
                    Input.Text = value?.ToString() ?? "";
                    break;
            }
        }
    }
}
