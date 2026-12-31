using System;
using System.Data.SqlClient;
using e_Shift_ManagementSystem.Data;
using Xunit;

// The tests share one database and one screen, so they run one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace eShift.Tests
{
    /// <summary>
    /// Every test starts with a fresh copy of the sample data, in its own database (eShiftTests).
    /// The app's own database is never touched.
    /// </summary>
    public abstract class TestDatabase : IDisposable
    {
        protected TestDatabase()
        {
            var server = Environment.GetEnvironmentVariable("ESHIFT_TEST_SERVER") ?? @"(LocalDB)\MSSQLLocalDB";
            Database.ConnectionString = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = "eShiftTests",
                IntegratedSecurity = true,
                ConnectTimeout = 60,
            }.ConnectionString;
            Database.Recreate();
        }

        public virtual void Dispose() => Database.Drop();
    }
}
