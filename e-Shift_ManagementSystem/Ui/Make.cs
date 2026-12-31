using System;
using System.Drawing;
using System.Windows.Forms;
using static e_Shift_ManagementSystem.Ui.Theme;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>Small building blocks, so a button or a table looks the same on every page.</summary>
    internal static class Make
    {
        public static Label Text(string text, int size, Color color, FontStyle style = FontStyle.Regular) => new Label
        {
            Text = text,
            Font = Theme.Font(size, style),
            ForeColor = color,
            AutoSize = true,
            UseMnemonic = false,
            Margin = Padding.Empty,
        };

        public static TextBox Input(string label) => new TextBox
        {
            AccessibleName = label,
            BorderStyle = BorderStyle.FixedSingle,
            Dock = DockStyle.Top,
        };

        public static Button MainButton(string text, Action click) => Button(text, click, Accent, OnAccent, 0);

        public static Button SideButton(string text, Action click) => Button(text, click, Surface, Ink, 1);

        public static Button MenuItem(string text, Action click)
        {
            var item = Button(text, click, Sidebar, OnSidebar, 0);
            item.TextAlign = ContentAlignment.MiddleLeft;
            item.Padding = new Padding(Px(Gap), 0, 0, 0);
            item.Margin = new Padding(0, 0, 0, Px(4));
            item.FlatAppearance.MouseOverBackColor = SidebarSelected;
            item.Paint += (sender, e) =>
            {
                if (item.BackColor == SidebarSelected)
                {
                    using (var brush = new SolidBrush(Highlight))
                        e.Graphics.FillRectangle(brush, 0, 0, Px(4), item.Height);
                }
            };
            return item;
        }

        public static DataGridView Table()
        {
            var table = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                StandardTab = true, // Tab leaves the table instead of walking through every cell
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Surface,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = Px(40),
                EnableHeadersVisualStyles = false,
                GridColor = Line,
            };
            table.RowTemplate.Height = Px(38);
            table.DefaultCellStyle = CellStyle(Surface, Ink, FontStyle.Regular);
            table.ColumnHeadersDefaultCellStyle = CellStyle(Surface, Muted, FontStyle.Bold);
            return table;
        }

        public static Panel Card(Control content)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Surface,
                Padding = new Padding(Px(Gap)),
                Margin = Padding.Empty,
            };
            card.Paint += (sender, e) => ControlPaint.DrawBorder(
                e.Graphics, card.ClientRectangle, Line, ButtonBorderStyle.Solid);
            card.Resize += (sender, e) => card.Invalidate();
            card.Controls.Add(content);
            return card;
        }

        /// <summary>A layout with one entry per row. A height of 0 means "as high as needed", -1 "the rest".</summary>
        public static TableLayoutPanel Rows(params (int Height, Control Content)[] rows)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (var (height, content) in rows)
            {
                layout.RowStyles.Add(height == 0 ? new RowStyle(SizeType.AutoSize)
                    : height < 0 ? new RowStyle(SizeType.Percent, 100)
                    : new RowStyle(SizeType.Absolute, Px(height)));
                layout.Controls.Add(content, 0, layout.RowStyles.Count - 1);
            }
            layout.RowCount = rows.Length;
            return layout;
        }

        private static Button Button(string text, Action click, Color back, Color fore, int border)
        {
            var button = new Button
            {
                Text = text,
                AccessibleName = text,
                Dock = DockStyle.Fill,
                Height = Px(40),
                FlatStyle = FlatStyle.Flat,
                Font = Theme.Font(14, FontStyle.Bold),
                BackColor = back,
                ForeColor = fore,
                UseMnemonic = false,
                Cursor = Cursors.Hand,
                Margin = Padding.Empty,
            };
            button.FlatAppearance.BorderSize = border;
            button.FlatAppearance.BorderColor = Line;
            button.Click += (sender, e) => click();
            return button;
        }

        private static DataGridViewCellStyle CellStyle(Color back, Color fore, FontStyle style) =>
            new DataGridViewCellStyle
            {
                BackColor = back,
                ForeColor = fore,
                SelectionBackColor = style == FontStyle.Bold ? back : Selected,
                SelectionForeColor = fore,
                Font = Theme.Font(13, style),
                Padding = new Padding(Px(6), 0, 0, 0),
            };
    }
}
