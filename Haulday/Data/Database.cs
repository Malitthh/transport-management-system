using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using Haulday.Models;

namespace Haulday.Data
{
    /// <summary>The only place that opens a connection. Values always go in as parameters.</summary>
    internal static class Database
    {
        private const int StillUsed = 547;

        // Two SQL Server numbers with one meaning: this value is already used.
        private static readonly int[] Duplicate = { 2601, 2627 };

        /// <summary>HAULDAY_DATABASE wins over App.config, so several desks can share one SQL Server.</summary>
        public static string ConnectionString { get; set; } =
            Environment.GetEnvironmentVariable("HAULDAY_DATABASE") ??
            ConfigurationManager.ConnectionStrings["Haulday"]?.ConnectionString;

        private static string Name => new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;

        /// <summary>Creates the database with sample data the first time the app runs.</summary>
        public static void EnsureCreated(DateTime today)
        {
            using (var master = OpenMaster())
            using (var find = new SqlCommand("select db_id(@name)", master))
            {
                find.Parameters.AddWithValue("@name", Name);
                if (find.ExecuteScalar() != DBNull.Value)
                    return;
                RunOn(master, $"create database [{Name}]");
            }

            try
            {
                Execute(ReadScript("Schema.sql"));
                Execute(ReadScript("SampleData.sql"), ("@monday", Week.Monday(today)));
                foreach (var role in Roles.All)
                    UserStore.AddDemoLogin(role, today);
            }
            catch
            {
                Drop(); // never leave a half-built database behind
                throw;
            }
        }

        /// <summary>Throws everything away and starts again with the sample data.</summary>
        public static void Recreate(DateTime today)
        {
            Drop();
            EnsureCreated(today);
        }

        public static void Drop()
        {
            SqlConnection.ClearAllPools();
            using (var master = OpenMaster())
            {
                RunOn(master, $@"if db_id('{Name}') is not null
                                 begin
                                     alter database [{Name}] set single_user with rollback immediate;
                                     drop database [{Name}];
                                 end");
            }
        }

        public static DataTable Query(string sql, params (string Name, object Value)[] values)
        {
            using (var connection = Open())
            using (var command = Command(connection, null, sql, values))
            using (var reader = command.ExecuteReader())
            {
                var table = new DataTable();
                table.Load(reader);
                return table;
            }
        }

        public static int Execute(string sql, params (string Name, object Value)[] values)
        {
            var rows = 0;
            InTransaction(run => rows = run(sql, values));
            return rows;
        }

        /// <summary>Returns the first value, or null when there is no row or the value is null.</summary>
        public static object Value(string sql, params (string Name, object Value)[] values)
        {
            using (var connection = Open())
            using (var command = Command(connection, null, sql, values))
            {
                var value = command.ExecuteScalar();
                return value == DBNull.Value ? null : value;
            }
        }

        public delegate int Runner(string sql, params (string Name, object Value)[] values);

        /// <summary>Runs several commands so that either all of them are saved or none.</summary>
        public static void InTransaction(Action<Runner> work)
        {
            using (var connection = Open())
            using (var transaction = connection.BeginTransaction())
            {
                work((sql, values) =>
                {
                    using (var command = Command(connection, transaction, sql, values))
                        return Run(command);
                });
                transaction.Commit();
            }
        }

        public static (string, object)[] Join((string, object)[] first, params (string, object)[] second) =>
            first.Concat(second).ToArray();

        // Turns the two errors a person can solve into words. Any other error is a fault in the app and stays loud.
        private static int Run(SqlCommand command)
        {
            try
            {
                return command.ExecuteNonQuery();
            }
            catch (SqlException error) when (Duplicate.Contains(error.Number))
            {
                throw new UserError("That name, code or licence plate is already used.");
            }
            catch (SqlException error) when (error.Number == StillUsed && command.CommandText.StartsWith("delete"))
            {
                throw new UserError("A transport still uses this. Delete or change the transport first.");
            }
        }

        private static SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        private static SqlConnection OpenMaster()
        {
            var connection = new SqlConnection(
                new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" }.ConnectionString);
            connection.Open();
            return connection;
        }

        private static SqlCommand Command(
            SqlConnection connection, SqlTransaction transaction, string sql, (string Name, object Value)[] values)
        {
            var command = new SqlCommand(sql, connection, transaction);
            foreach (var (name, value) in values)
                command.Parameters.AddWithValue(name, value);
            return command;
        }

        private static void RunOn(SqlConnection connection, string sql)
        {
            using (var command = new SqlCommand(sql, connection))
                command.ExecuteNonQuery();
        }

        private static string ReadScript(string name)
        {
            using (var reader = new StreamReader(typeof(Database).Assembly.GetManifestResourceStream(name)))
                return reader.ReadToEnd();
        }
    }
}
