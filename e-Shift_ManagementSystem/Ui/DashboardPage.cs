using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;
using e_Shift_ManagementSystem.Reports;
using static e_Shift_ManagementSystem.Ui.Theme;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>The numbers of the business. Only the admin sees money and can create the report.</summary>
    internal sealed class DashboardPage : UserControl
    {
        private const int CardRow = 108;

        private readonly Label _status = Make.Text("", 13, Good);

        public DashboardPage(bool forAdmin)
        {
            Dock = DockStyle.Fill;
            BackColor = Page;
            _status.AccessibleName = "Status";

            var numbers = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, Margin = Padding.Empty };
            for (var column = 0; column < numbers.ColumnCount; column++)
                numbers.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            if (forAdmin)
                numbers.Controls.Add(Number("Income", Summary.Income));
            var bestCustomer = Number("Best customer", Summary.BestCustomer);
            numbers.Controls.Add(bestCustomer);
            numbers.Controls.Add(Number("Free vehicles", $"{Summary.FreeVehicles} of {Summary.Vehicles}"));
            numbers.Controls.Add(Number("Transports", Summary.Transports));
            numbers.Controls.Add(Number("Customers", Summary.Customers));
            if (forAdmin)
            {
                numbers.SetColumnSpan(bestCustomer, 2);
                numbers.Controls.Add(Number("Products", Summary.Products));
                numbers.Controls.Add(Number("Users", Summary.Users));
            }

            var latest = Make.Table();
            latest.AccessibleName = "Latest transports";
            latest.DataSource = Summary.LatestTransports();
            latest.DataBindingComplete += (sender, e) => latest.ClearSelection();
            var heading = Make.Text("Latest transports", 18, Ink, FontStyle.Bold);

            Controls.Add(Make.Rows(
                (56, Header(forAdmin)),
                (forAdmin ? 2 * CardRow : CardRow, numbers),
                (32, _status),
                (-1, Make.Card(Make.Rows((40, heading), (-1, latest))))));
        }

        private Control Header(bool withReport)
        {
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(150)));
            header.Controls.Add(Make.Text("Dashboard", 26, Ink, FontStyle.Bold), 0, 0);
            if (withReport)
            {
                var create = Make.MainButton("Create PDF", CreatePdf);
                create.Dock = DockStyle.Top;
                header.Controls.Add(create, 1, 0);
            }
            return header;
        }

        private static Control Number(string title, string value)
        {
            var number = Make.Text(value, 20, Ink, FontStyle.Bold);
            number.AutoSize = false;
            number.AutoEllipsis = true; // a long name ends in dots, and shows in full when you point at it
            number.Dock = DockStyle.Fill;
            var card = Make.Card(Make.Rows((24, Make.Text(title, 13, Muted)), (34, number)));
            card.Margin = new Padding(0, 0, Px(Gap), Px(Gap));
            card.AccessibleName = title;
            return card;
        }

        private void CreatePdf()
        {
            var path = Dialogs.AskWhereToSave("transport-report.pdf");
            if (path == null)
                return;
            try
            {
                File.WriteAllBytes(path, TransportReport.CreatePdf());
                _status.ForeColor = Good;
                _status.Text = "Report saved to " + path;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                _status.ForeColor = Bad;
                _status.Text = "The report was not saved. " + error.Message;
            }
        }
    }
}
