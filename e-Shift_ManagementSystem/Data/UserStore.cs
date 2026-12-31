using System;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using e_Shift_ManagementSystem.Models;

namespace e_Shift_ManagementSystem.Data
{
    internal static class UserStore
    {
        private const int Iterations = 100000;

        public static DataTable All() => Database.Query(
            "select UId as Id, UName as Name, UPhone as Phone, UJoinDate as Joined from UsersTbl order by UId");

        public static void Add(string name, string phone, string password, DateTime joined, bool isAdmin = false) =>
            Database.Execute(
                @"insert into UsersTbl (UName, UPhone, UPassword, UJoinDate, UIsAdmin)
                  values (@name, @phone, @hash, @joined, @isAdmin)",
                ("@name", name), ("@phone", Rules.Phone(phone)), ("@hash", Hash(Rules.Password(password))),
                ("@joined", joined.Date), ("@isAdmin", isAdmin));

        /// <summary>An empty password keeps the old one.</summary>
        public static void Update(int id, string name, string phone, string password, DateTime joined) =>
            Database.InTransaction(run =>
            {
                run("update UsersTbl set UName = @name, UPhone = @phone, UJoinDate = @joined where UId = @id",
                    ("@id", id), ("@name", name), ("@phone", Rules.Phone(phone)), ("@joined", joined.Date));
                if (password != "")
                {
                    run("update UsersTbl set UPassword = @hash where UId = @id",
                        ("@id", id), ("@hash", Hash(Rules.Password(password))));
                }
            });

        public static void Delete(int id)
        {
            if (Database.Execute("delete from UsersTbl where UId = @id and UIsAdmin = 0", ("@id", id)) == 0)
                throw new UserError("The admin account cannot be removed.");
        }

        /// <summary>Returns the user, or null when the name or the password is wrong.</summary>
        public static User Login(string name, string password)
        {
            var found = Database.Query(
                "select UName, UPassword, UIsAdmin from UsersTbl where UName = @name", ("@name", name));
            if (found.Rows.Count == 0 || !Matches(password, (string)found.Rows[0]["UPassword"]))
                return null;
            return new User((string)found.Rows[0]["UName"], (bool)found.Rows[0]["UIsAdmin"]);
        }

        private static string Hash(string password)
        {
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(salt);
            return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(Derive(password, salt));
        }

        // Compares every byte, so the time it takes gives no hint about the password.
        private static bool Matches(string password, string saved)
        {
            var parts = saved.Split(':');
            var expected = Convert.FromBase64String(parts[1]);
            var actual = Derive(password, Convert.FromBase64String(parts[0]));
            return expected.Zip(actual, (a, b) => a ^ b).Sum() == 0;
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return derive.GetBytes(32);
        }
    }
}
