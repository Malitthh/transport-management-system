using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using e_Shift_ManagementSystem.Data;
using e_Shift_ManagementSystem.Models;
using Xunit;

// The tests share one database and one screen, so they run one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace eShift.Tests.Support
{
    /// <summary>
    /// Every test starts with a fresh copy of the sample data, in its own database (eShiftTests).
    /// The app's own database is never touched.
    /// </summary>
    public abstract class TestDatabase : IDisposable
    {
        protected static readonly DateTime Day = new DateTime(2027, 5, 10);

        protected TestDatabase()
        {
            Database.ConnectionString = new SqlConnectionStringBuilder
            {
                DataSource = Environment.GetEnvironmentVariable("ESHIFT_TEST_SERVER") ?? @"(LocalDB)\MSSQLLocalDB",
                InitialCatalog = "eShiftTests",
                IntegratedSecurity = true,
                ConnectTimeout = 60,
            }.ConnectionString;
            Database.Recreate();
        }

        public virtual void Dispose() => Database.Drop();

        // A valid order that fits every vehicle. A test names only the values it cares about.
        internal static TransportOrder Order(
            string vehicle = "DEMO-1002", string customer = "Sample Customer Two", string product = "Box of books",
            int amount = 5000) =>
            new TransportOrder(customer, vehicle, product, Day, Day.AddDays(1), "Galle", "Matara", 20, amount);

        internal static string Available(string plate) => (string)VehicleStore.All().Rows.Cast<DataRow>()
            .Single(row => (string)row["Plate"] == plate)["Available"];

        internal static int IdOf(DataTable table, string column, string value) =>
            (int)table.Rows.Cast<DataRow>().Single(row => (string)row[column] == value)["Id"];
    }
}
