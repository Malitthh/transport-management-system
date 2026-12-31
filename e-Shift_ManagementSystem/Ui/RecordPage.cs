using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Models;
using static e_Shift_ManagementSystem.Ui.Theme;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>What makes one page different from another. RecordPage does everything they share.</summary>
    internal sealed class RecordSetup
    {
        public string Title { get; set; }
        public string Thing { get; set; }
        public string IdColumn { get; set; } = "Id";
        public string[] Columns { get; set; }
        public IReadOnlyList<Field> Fields { get; set; }
        public Func<DataTable> Load { get; set; }
        public Action Add { get; set; }
        public Action<object> Update { get; set; }
        public Action<object> Delete { get; set; }
    }

    /// <summary>A table on the left and a form on the right: search, add, change and delete.</summary>
    internal sealed class RecordPage : UserControl
    {
        // SQL Server's numbers for "this value is already used".
        private static readonly int[] DuplicateErrors = { 2601, 2627 };

        private readonly RecordSetup _setup;
        private readonly DataGridView _table = Make.Table();
        private readonly TextBox _search = Make.Input("Search");
        private readonly Label _formTitle = Make.Text("", 18, Ink, FontStyle.Bold);
        private readonly Label _status = Make.Text("", 13, Ink);
        private readonly Button _save;
        private readonly Button _delete;
        private object _id;
        private bool _loading;

        public RecordPage(RecordSetup setup)
        {
            _setup = setup;
            _save = Make.MainButton("", Save);
            _delete = Make.SideButton("Delete", Delete);
            _delete.ForeColor = Bad;
            _status.AccessibleName = "Status";
            _search.Font = Theme.Font(14);
            _search.TextChanged += (sender, e) => Filter();
            _table.SelectionChanged += (sender, e) => ShowSelected();
            Dock = DockStyle.Fill;
            BackColor = Page;

            var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(330)));
            columns.Controls.Add(Make.Card(Make.Rows((48, SearchRow()), (-1, _table))), 0, 0);
            var form = Make.Card(Form());
            form.Margin = new Padding(Px(Gap), 0, 0, 0);
            columns.Controls.Add(form, 1, 0);
            Controls.Add(Make.Rows((56, Make.Text(setup.Title, 26, Ink, FontStyle.Bold)), (-1, columns)));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Reload();
            // Windows selects the first row when the table appears. Nobody chose it, and saving would overwrite it.
            BeginInvoke(new Action(() => StartNew()));
        }

        private Control SearchRow()
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var label = Make.Text("Search", 13, Muted);
            label.Margin = new Padding(0, Px(6), Px(8), 0);
            row.Controls.Add(label, 0, 0);
            row.Controls.Add(_search, 1, 0);
            return row;
        }

        private Control Form()
        {
            var questions = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                AutoScroll = true,
                Margin = Padding.Empty,
                Padding = new Padding(0, 0, SystemInformation.VerticalScrollBarWidth, 0),
            };
            questions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            questions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            foreach (var field in _setup.Fields)
            {
                var question = Make.Rows((22, Make.Text(field.Label, 13, Muted)), (34, field.Input));
                question.Dock = DockStyle.Top;
                question.Height = Px(56);
                questions.Controls.Add(question);
                questions.SetColumnSpan(question, field.Half ? 1 : 2);
            }

            var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var clear = Make.SideButton("New", () => StartNew());
            clear.Margin = new Padding(0, 0, Px(8), 0);
            buttons.Controls.Add(clear, 0, 0);
            buttons.Controls.Add(_delete, 1, 0);

            _save.Margin = new Padding(0, 0, 0, Px(8));
            _status.AutoSize = false;
            _status.Dock = DockStyle.Fill;
            return Make.Rows((36, _formTitle), (-1, questions), (40, _status), (50, _save), (40, buttons));
        }

        private void Reload()
        {
            _loading = true;
            _table.DataSource = _setup.Load();
            foreach (DataGridViewColumn column in _table.Columns)
            {
                column.Visible = _setup.Columns.Contains(column.Name);
                column.FillWeight = column.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, true);
            }
            _loading = false;
            Filter();
            StartNew();
        }

        private void Filter()
        {
            // These characters have a meaning in a filter, so they are put in brackets to be plain text.
            var words = string.Concat(_search.Text.Trim().Select(
                c => c == '\'' ? "''" : "[]*%".Contains(c) ? $"[{c}]" : c.ToString()));
            var view = ((DataTable)_table.DataSource).DefaultView;
            _loading = true;
            view.RowFilter = string.Join(" or ", _setup.Columns.Select(
                column => $"convert([{column}], 'System.String') like '%{words}%'"));
            _table.ClearSelection();
            _loading = false;
        }

        private void StartNew(string message = "")
        {
            _id = null;
            _loading = true;
            _table.ClearSelection();
            _loading = false;
            foreach (var field in _setup.Fields)
            {
                field.Clear();
                field.Input.Enabled = true;
            }
            _formTitle.Text = "New " + _setup.Thing;
            _save.Text = _save.AccessibleName = "Save " + _setup.Thing;
            _delete.Enabled = false;
            Tell(message, Good);
        }

        private void ShowSelected()
        {
            if (_loading || _table.SelectedRows.Count == 0)
                return;
            var row = ((DataRowView)_table.SelectedRows[0].DataBoundItem).Row;
            _id = row[_setup.IdColumn];
            foreach (var field in _setup.Fields)
            {
                field.Show(field.Column == null ? null : row[field.Column]);
                field.Input.Enabled = !field.Fixed;
            }
            _formTitle.Text = "Change " + _setup.Thing;
            _save.Text = _save.AccessibleName = "Save changes";
            _delete.Enabled = true;
            Tell("", Good);
        }

        private void Save() => Try(() =>
        {
            var missing = _setup.Fields
                .Where(field => field.Text == "" && !(field.KeepWhenEmpty && _id != null))
                .Select(field => field.Label.ToLowerInvariant())
                .ToList();
            if (missing.Count > 0)
                throw new UserError("Please fill in: " + string.Join(", ", missing));

            if (_id == null)
                _setup.Add();
            else
                _setup.Update(_id);
            Finish(_id == null ? "saved" : "changed");
        });

        private void Delete() => Try(() =>
        {
            if (!Dialogs.Confirm($"Delete this {_setup.Thing}? This cannot be undone."))
                return;
            _setup.Delete(_id);
            Finish("deleted");
        });

        private void Finish(string action)
        {
            Reload();
            Tell($"The {_setup.Thing} was {action}.", Good);
        }

        private void Try(Action work)
        {
            try
            {
                work();
            }
            catch (UserError error)
            {
                Tell(error.Message, Bad);
            }
            catch (SqlException error) when (DuplicateErrors.Contains(error.Number))
            {
                Tell("That name, code or licence plate is already used.", Bad);
            }
        }

        private void Tell(string message, Color color)
        {
            _status.ForeColor = color;
            _status.Text = message;
        }
    }
}
