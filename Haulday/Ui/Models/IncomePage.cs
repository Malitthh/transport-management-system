using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Haulday.Data;
using Haulday.Models;
using Haulday.Reports;

namespace Haulday.Ui.Models
{
    /// <summary>One bar. The longest bar has the share 1.</summary>
    internal sealed record IncomeBar(string Name, string Amount, double Share);

    internal sealed class IncomePage : Page
    {
        private const int MonthCount = 6;
        private const int CustomerCount = 5;

        private string _message = "";

        public IncomePage(User user, DateTime today, Func<string> askWhereToSave)
        {
            Headline = $"${IncomeStore.Total(user):N0}";
            Subline = "Income from all transports";
            Months = Bars(IncomeStore.ByMonth(user, today, MonthCount), month => $"{month:MMMM}");
            Customers = Bars(IncomeStore.BestCustomers(user, CustomerCount), name => name);
            ActionText = "Save as PDF";
            Action = new Command(() => Save(user, askWhereToSave()));
        }

        public IReadOnlyList<IncomeBar> Months { get; }
        public IReadOnlyList<IncomeBar> Customers { get; }
        public string Message { get => _message; private set => Set(ref _message, value); }

        private void Save(User user, string path)
        {
            if (path == null)
                return;
            try
            {
                File.WriteAllBytes(path, TransportReport.CreatePdf(user));
                Message = "The report was saved: " + path;
            }
            catch (Exception error)
                when (error is IOException || error is UnauthorizedAccessException || error is UserError)
            {
                Message = "The report was not saved. " + error.Message;
            }
        }

        private static IReadOnlyList<IncomeBar> Bars<T>(IReadOnlyList<(T Key, long Amount)> rows, Func<T, string> name)
        {
            var most = rows.Select(row => row.Amount).DefaultIfEmpty(0).Max();
            return rows.Select(row => new IncomeBar(
                name(row.Key), $"${row.Amount:N0}", most == 0 ? 0 : (double)row.Amount / most)).ToList();
        }
    }
}
