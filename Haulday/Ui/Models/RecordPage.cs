using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Haulday.Models;

namespace Haulday.Ui.Models
{
    internal enum Tone { Plain, Active, Waiting, Quiet, Good }

    /// <summary>One line of a list. The dot before the status has the colour of its tone.</summary>
    internal sealed record RecordLine(
        object Id, DataRow Data, string Title, string Detail, string Status, Tone Tone, string Extra,
        string Photo = null)
    {
        public bool HasPhoto => Photo != null;

        public bool Contains(string words) => new[] { Title, Detail, Status, Extra }
            .Any(text => text?.IndexOf(words, StringComparison.CurrentCultureIgnoreCase) >= 0);
    }

    /// <summary>What makes one page different from another. RecordPage does everything they share.</summary>
    internal sealed class RecordSetup
    {
        public string Title { get; set; }
        public string Thing { get; set; }
        public string SearchHint { get; set; }
        public bool CanChange { get; set; }
        public IReadOnlyList<Field> Fields { get; set; }
        public Func<DataTable> Load { get; set; }
        public Func<DataRow, RecordLine> Line { get; set; }

        /// <summary>Called before a record is shown, with its id, or null for a new one.</summary>
        public Action<object> Opening { get; set; } = _ => { };
        public Action Add { get; set; }
        public Action<object> Update { get; set; }
        public Action<object> Delete { get; set; }
    }

    /// <summary>
    /// A list and a form: search, add, change and delete. The board uses the same form without the list.
    /// </summary>
    internal sealed class RecordPage : Page
    {
        private readonly RecordSetup _setup;
        private IReadOnlyList<RecordLine> _all = new RecordLine[0];
        private IReadOnlyList<RecordLine> _lines;
        private RecordLine _selected;
        private string _words = "";
        private string _message = "";
        private bool _isProblem;
        private bool _isAsking;

        public RecordPage(RecordSetup setup)
        {
            _setup = setup;
            Headline = setup.Title;
            Save = new Command(() => Try(SaveRecord));
            AskDelete = new Command(() => IsAsking = true);
            Keep = new Command(() => IsAsking = false);
            Delete = new Command(() => Try(DeleteRecord));
            if (setup.CanChange)
            {
                ActionText = "Add a " + setup.Thing;
                Action = new Command(StartNew);
            }
            Reload();
            StartNew();
        }

        /// <summary>Called with a message after a record was saved, changed or deleted.</summary>
        public Action<string> Finished { get; set; } = _ => { };

        public IReadOnlyList<Field> Fields => _setup.Fields;
        public IReadOnlyList<RecordLine> Lines { get => _lines; private set => Set(ref _lines, value); }
        public Command Save { get; }
        public Command AskDelete { get; }
        public Command Keep { get; }
        public Command Delete { get; }

        public string Words
        {
            get => _words;
            set
            {
                Set(ref _words, value);
                Filter();
            }
        }

        /// <summary>The chosen line, or null for a new record.</summary>
        public RecordLine Selected
        {
            get => _selected;
            set
            {
                // The list lets go of its line when a search hides it. The form must keep what was typed.
                if (value != null)
                    Try(() => Open(value));
            }
        }

        public bool CanChange => _setup.CanChange;
        public bool CanDelete => CanChange && _selected != null && !IsAsking;
        public bool ShowsForm => CanChange || _selected != null;
        public string FormTitle => _selected == null ? "New " + _setup.Thing : _selected.Title;
        public string Photo => _selected?.Photo;
        public string SearchHint => _setup.SearchHint;
        public string EmptyText => $"Choose a {_setup.Thing} to see the details.";
        public string SaveText => _selected == null ? "Save " + _setup.Thing : "Save changes";
        public string Message { get => _message; private set => Set(ref _message, value); }
        public bool IsProblem { get => _isProblem; private set => Set(ref _isProblem, value); }

        /// <summary>True while the form asks if the record should really go.</summary>
        public bool IsAsking
        {
            get => _isAsking;
            private set
            {
                Set(ref _isAsking, value);
                Tell(nameof(CanDelete));
            }
        }

        public void OpenById(object id) => Open(_all.Single(line => Equals(line.Id, id)));

        private void Open(RecordLine line)
        {
            _setup.Opening(line?.Id);
            _selected = line;
            foreach (var field in Fields)
            {
                field.Show(line == null || field.Column == null ? null : line.Data[field.Column]);
                field.CanChange = CanChange && !(field.IsFixed && line != null);
            }
            IsAsking = false;
            Say("");
            foreach (var name in new[] { nameof(Selected), nameof(CanDelete), nameof(ShowsForm), nameof(FormTitle),
                                         nameof(Photo), nameof(SaveText) })
            {
                Tell(name);
            }
        }

        private void StartNew() => Open(null);

        private void SaveRecord()
        {
            var isNew = _selected == null;
            var missing = Fields.Where(field => field.IsEmpty && (isNew || !field.KeepsWhenEmpty))
                .Select(field => field.Label.ToLowerInvariant()).ToList();
            if (missing.Count > 0)
                throw new UserError("Please fill in: " + string.Join(", ", missing) + ".");

            if (isNew)
                _setup.Add();
            else
                _setup.Update(_selected.Id);
            Finish(isNew ? "saved" : "changed");
        }

        private void DeleteRecord()
        {
            _setup.Delete(_selected.Id);
            Finish("deleted");
        }

        private void Finish(string action)
        {
            Reload();
            StartNew();
            Say($"The {_setup.Thing} was {action}.");
            Finished(Message);
        }

        private void Reload()
        {
            _all = _setup.Load().Rows.Cast<DataRow>().Select(_setup.Line).ToList();
            Subline = _all.Count == 1 ? $"1 {_setup.Thing}" : $"{_all.Count} {_setup.Thing}s";
            Filter();
        }

        private void Filter() => Lines = _all.Where(line => line.Contains(Words.Trim())).ToList();

        private void Try(Action work)
        {
            try
            {
                work();
            }
            catch (UserError error)
            {
                IsAsking = false;
                Say(error.Message, isProblem: true);
            }
        }

        private void Say(string message, bool isProblem = false)
        {
            IsProblem = isProblem;
            Message = message;
        }
    }
}
