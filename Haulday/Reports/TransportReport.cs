using Haulday.Data;
using Haulday.Models;
using Microsoft.Reporting.WinForms;

namespace Haulday.Reports
{
    internal static class TransportReport
    {
        public static byte[] CreatePdf(User user)
        {
            Access.Require(user, Permission.SeeIncome);
            var rows = Database.Query(
                @"select t.Id as Transportid, c.Name as CustName, t.Vehicle, p.Name as Products,
                         convert(char(10), t.Pickup, 23) as PickupDate,
                         convert(char(10), t.Delivery, 23) as DeliveryDate,
                         t.FromPlace as PickupLocation, t.ToPlace as Destination, t.Weight, t.Amount
                  from Transports t join Customers c on c.Id = t.CustomerId join Products p on p.Id = t.ProductId
                  order by t.Pickup, t.Id");

            using (var report = new LocalReport())
            using (var definition = typeof(TransportReport).Assembly.GetManifestResourceStream("TransportReport.rdlc"))
            {
                report.LoadReportDefinition(definition);
                report.DataSources.Add(new ReportDataSource("DataSet1", rows));
                return report.Render("PDF");
            }
        }
    }
}
