using System;
using System.Collections.Generic;
using System.Linq;
using Haulday.Models;
using Haulday.Tests.Support;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>The months and the bars of the income page. Adding up the money is done by the database.</summary>
    [Trait("Risk", "R5")]
    public class IncomeTests : EnglishTest
    {
        [Theory]
        [InlineData("2027-05-13", "2026-12-01")]
        [InlineData("2027-06-30", "2027-01-01")]
        [InlineData("2027-01-31", "2026-08-01")]
        public void Six_months_end_with_this_one(string today, string first) =>
            Assert.Equal(DateTime.Parse(first), Income.FirstMonth(DateTime.Parse(today), 6));

        [Fact]
        public void Month_without_work_is_there_with_zero()
        {
            var amounts = new Dictionary<DateTime, long>
            {
                [new DateTime(2027, 1, 1)] = 575,
                [new DateTime(2027, 3, 1)] = 1570,
            };

            var months = Income.EveryMonth(new DateTime(2026, 12, 1), 4, amounts);

            Assert.Equal(
                new[] { ("2026-12", 0L), ("2027-01", 575L), ("2027-02", 0L), ("2027-03", 1570L) },
                months.Select(month => ($"{month.Month:yyyy-MM}", month.Amount)));
        }

        [Fact]
        public void Longest_bar_is_the_best_customer_and_the_others_are_compared_with_it()
        {
            var bars = Bars(4294967294, 2147483647, 0); // more than an int can hold

            Assert.Equal(new[] { 1, 0.5, 0 }, bars.Select(bar => bar.Share));
            Assert.Equal(new[] { "$4,294,967,294", "$2,147,483,647", "$0" }, bars.Select(bar => bar.Amount));
        }

        [Fact]
        public void Company_without_income_gets_empty_bars_and_no_error()
        {
            Assert.Equal(new double[] { 0, 0 }, Bars(0, 0).Select(bar => bar.Share));
            Assert.Empty(Bars());
        }

        private static IReadOnlyList<IncomeBar> Bars(params long[] amounts) =>
            IncomePage.Bars(amounts.Select(amount => ("Name", amount)).ToList(), name => name);
    }
}
