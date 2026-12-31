using System;
using System.Collections.Generic;
using System.Linq;

namespace Haulday.Ui.Models
{
    /// <summary>
    /// One question in a form. A page lists its fields, and RecordPage fills, clears and checks them the same
    /// way everywhere. How each kind looks is decided in Forms.xaml.
    /// </summary>
    internal abstract class Field : Observable
    {
        private bool _canChange = true;

        protected Field(string label, string column) => (Label, Column) = (label, column);

        public string Label { get; }

        /// <summary>The database column to show, or null when the value is never read back.</summary>
        public string Column { get; }

        /// <summary>Part of the record's identity, so it cannot change after saving.</summary>
        public bool IsFixed { get; set; }

        /// <summary>May stay empty while changing a record, such as a password.</summary>
        public bool KeepsWhenEmpty { get; set; }

        /// <summary>Takes half the width, so two short fields share a row.</summary>
        public bool IsHalf { get; set; }

        public bool CanChange { get => _canChange; set => Set(ref _canChange, value); }
        public abstract bool IsEmpty { get; }

        /// <summary>Shows a value from the database. Null clears the field.</summary>
        public abstract void Show(object value);
    }

    internal class TextField : Field
    {
        private string _text = "";

        public TextField(string label, string column) : base(label, column) { }

        public string Text { get => _text; set => Set(ref _text, value); }
        public string Words => Text.Trim();

        // Text that is not a number becomes 0. The model refuses 0 with a clear message.
        public int Number => int.TryParse(Words, out var number) ? number : 0;
        public override bool IsEmpty => Words == "";
        public override void Show(object value) => Text = value?.ToString() ?? "";
    }

    internal sealed class SecretField : TextField
    {
        public SecretField(string label) : base(label, null) { }
    }

    internal sealed class DayField : Field
    {
        private DateTime? _day;

        public DayField(string label, string column) : base(label, column) { }

        public DateTime? Day { get => _day; set => Set(ref _day, value); }
        public DateTime Date => _day ?? default;
        public override bool IsEmpty => _day == null;
        public override void Show(object value) => Day = (DateTime?)value;
    }

    internal sealed record Choice(object Id, string Text);

    internal sealed class ChoiceField : Field
    {
        private readonly Func<IEnumerable<Choice>> _read;
        private IReadOnlyList<Choice> _choices = new Choice[0];
        private Choice _selected;

        /// <summary>The choices are read again each time, because someone may have added one meanwhile.</summary>
        public ChoiceField(string label, string column, Func<IEnumerable<Choice>> read)
            : base(label, column) => _read = read;

        public ChoiceField(string label, string column, params object[] choices)
            : this(label, column, () => choices.Select(choice => new Choice(choice, choice.ToString()))) { }

        public IReadOnlyList<Choice> Choices { get => _choices; private set => Set(ref _choices, value); }
        public Choice Selected { get => _selected; set => Set(ref _selected, value); }

        /// <summary>Shown in the empty box when there is nothing to choose from.</summary>
        public string NothingText { get; set; } = "Nothing to choose";
        public string Hint => Choices.Count == 0 ? NothingText : "";
        public object Id => Selected?.Id;
        public override bool IsEmpty => Selected == null;

        public override void Show(object value)
        {
            Choices = _read().ToList();
            Selected = Choices.FirstOrDefault(choice => Equals(choice.Id, value));
            Tell(nameof(Hint));
        }

        /// <summary>Reads the choices again and keeps the answer if it is still one of them.</summary>
        public void Refresh() => Show(Id);
    }
}
