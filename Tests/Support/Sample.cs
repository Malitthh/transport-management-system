using System;
using System.Data;
using System.Globalization;
using Haulday.Models;

namespace Haulday.Tests.Support
{
    /// <summary>
    /// Small pieces of a transport company, made in memory. "Today" is always the same Thursday, so no test
    /// depends on the calendar.
    /// </summary>
    internal static class Sample
    {
        public static readonly DateTime Today = new DateTime(2027, 5, 13);
        public static readonly DateTime Monday = new DateTime(2027, 5, 10);

        public static User As(string role) =>
            new User(1, role.ToLowerInvariant(), (Role)Enum.Parse(typeof(Role), role));

        public static Vehicle Van(string plate = "HD-301", string condition = Vehicle.Ready) =>
            new Vehicle(plate, "Van", "Electric", "Small", 2024, condition, "White van");

        // The days are counted from Monday, so day 3 is today.
        public static Trip Trip(int firstDay, int lastDay, string vehicle = "HD-301") => new Trip(
            7, vehicle, Monday.AddDays(firstDay), Monday.AddDays(lastDay), "Perth", "Bunbury", "Grace Mitchell",
            "Boxes of clothes");

        /// <summary>What a store would give back: the names of the columns, then the values row by row.</summary>
        public static DataTable Table(string columns, params object[][] rows)
        {
            var table = new DataTable();
            foreach (var column in columns.Split(' '))
                table.Columns.Add(column, typeof(object));
            foreach (var row in rows)
                table.Rows.Add(row);
            return table;
        }
    }

    /// <summary>For tests that read dates or money. The app writes them the way Windows is set.</summary>
    public abstract class EnglishTest
    {
        protected EnglishTest() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
    }
}
