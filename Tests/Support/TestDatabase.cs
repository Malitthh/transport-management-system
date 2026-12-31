using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Haulday.Data;
using Haulday.Models;
using Xunit;

// The tests share one database and one screen, so they run one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Haulday.Tests.Support
{
    /// <summary>
    /// Every test starts with a fresh copy of the sample data, in its own database (HauldayTests).
    /// The app's own database is never touched. "Today" is always the same Thursday, so no test depends on
    /// the calendar.
    /// </summary>
    public abstract class TestDatabase : IDisposable
    {
        protected static readonly DateTime Today = new DateTime(2027, 5, 13);
        protected static readonly DateTime Monday = new DateTime(2027, 5, 10);

        protected TestDatabase()
        {
            Database.ConnectionString = Connection;
            Database.Recreate(Today);
        }

        protected static string Connection { get; } = new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("HAULDAY_TEST_SERVER") ?? @"(LocalDB)\MSSQLLocalDB",
            InitialCatalog = "HauldayTests",
            IntegratedSecurity = true,
            ConnectTimeout = 60,
        }.ConnectionString;

        public virtual void Dispose() => Database.Drop();

        internal static User As(Role role)
        {
            var name = role.ToString().ToLowerInvariant();
            var id = (int)Database.Value("select Id from Users where Name = @name", ("@name", name));
            return new User(id, name, role);
        }

        // A valid order that fits every vehicle, far after the sample data. A test names only what it cares about.
        internal static TransportOrder Order(
            string vehicle = "HD-302", int firstDay = 30, int lastDay = 31, int product = 5, int amount = 500) =>
            new TransportOrder(1, product, vehicle, Monday.AddDays(firstDay), Monday.AddDays(lastDay),
                "Sydney", "Newcastle", 20, amount);

        internal static int Count(string table) => (int)Database.Value($"select count(*) from {table}");

        internal static int TransportTo(string place) =>
            (int)Database.Value("select Id from Transports where ToPlace = @place", ("@place", place));

        internal static string[] Column(DataTable table, string name) =>
            table.Rows.Cast<DataRow>().Select(row => row[name].ToString()).ToArray();
    }
}
