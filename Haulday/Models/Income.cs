using System;
using System.Collections.Generic;
using System.Linq;

namespace Haulday.Models
{
    /// <summary>Which months the income page shows.</summary>
    internal static class Income
    {
        /// <summary>The first day of the oldest month, when this month is the last one.</summary>
        public static DateTime FirstMonth(DateTime today, int months) =>
            new DateTime(today.Year, today.Month, 1).AddMonths(1 - months);

        /// <summary>Oldest first. A month without work is there with zero.</summary>
        public static IReadOnlyList<(DateTime Month, long Amount)> EveryMonth(
            DateTime first, int months, IReadOnlyDictionary<DateTime, long> amounts) =>
            Enumerable.Range(0, months).Select(first.AddMonths)
                .Select(month => (month, amounts.TryGetValue(month, out var amount) ? amount : 0))
                .ToList();
    }
}
