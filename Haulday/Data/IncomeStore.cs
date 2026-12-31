using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Haulday.Models;

namespace Haulday.Data
{
    /// <summary>Totals over all transports. A transport counts in the month of its pickup.</summary>
    internal static class IncomeStore
    {
        public static long Total(User user)
        {
            Access.Require(user, Permission.SeeIncome);
            // One amount fits in an int, but the sum of many does not.
            return (long)Database.Value("select isnull(sum(cast(Amount as bigint)), 0) from Transports");
        }

        /// <summary>The last months up to this one, oldest first. A month without work is there with zero.</summary>
        public static IReadOnlyList<(DateTime Month, long Amount)> ByMonth(User user, DateTime today, int months)
        {
            Access.Require(user, Permission.SeeIncome);
            var first = new DateTime(today.Year, today.Month, 1).AddMonths(1 - months);
            var amounts = Database.Query(
                @"select year(Pickup) as Year, month(Pickup) as Month, sum(cast(Amount as bigint)) as Amount
                  from Transports where Pickup >= @first group by year(Pickup), month(Pickup)",
                ("@first", first)).Rows.Cast<DataRow>()
                .ToDictionary(row => new DateTime((int)row["Year"], (int)row["Month"], 1), row => (long)row["Amount"]);
            return Enumerable.Range(0, months).Select(first.AddMonths)
                .Select(month => (month, amounts.TryGetValue(month, out var amount) ? amount : 0))
                .ToList();
        }

        public static IReadOnlyList<(string Name, long Amount)> BestCustomers(User user, int count)
        {
            Access.Require(user, Permission.SeeIncome);
            return Database.Query(
                @"select c.Name, sum(cast(t.Amount as bigint)) as Amount
                  from Transports t join Customers c on c.Id = t.CustomerId
                  group by c.Id, c.Name order by Amount desc, c.Name").Rows.Cast<DataRow>()
                .Take(count).Select(row => ((string)row["Name"], (long)row["Amount"])).ToList();
        }
    }
}
