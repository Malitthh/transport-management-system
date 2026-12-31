using e_Shift_ManagementSystem.Data;
using Microsoft.Reporting.WinForms;

namespace e_Shift_ManagementSystem.Reports
{
    internal static class TransportReport
    {
        public static byte[] CreatePdf()
        {
            var rows = Database.Query(
                @"select Transportid, CustName, Vehicle, Products,
                         convert(char(10), PickupDate, 23) as PickupDate,
                         convert(char(10), DeliveryDate, 23) as DeliveryDate,
                         PickupLocation, Destination, Weight, Amount
                  from TransportTbl order by Transportid");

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
