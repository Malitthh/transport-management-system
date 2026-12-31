using System;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using Haulday.Models;

namespace Haulday.Data
{
    internal static class UserStore
    {
        private const int Iterations = 100000;

        public static DataTable All(User user)
        {
            Access.Require(user, Permission.ManageUsers);
            return Database.Query("select Id, Name, Phone, Joined, Role from Users order by Name");
        }

        public static void Add(User user, Account account)
        {
            Access.Require(user, Permission.ManageUsers);
            Insert(account);
        }

        /// <summary>One login per role, so a new reader can try them all. Called only for a new database.</summary>
        public static void AddDemoLogin(Role role, DateTime today)
        {
            var name = role.ToString().ToLowerInvariant();
            Insert(new Account(name, "0491570110", name + "123", today, role));
        }

        /// <summary>Nobody changes their own role, so there is always an admin left.</summary>
        public static void Update(User user, int id, Account account)
        {
            Access.Require(user, Permission.ManageUsers);
            if (id == user.Id && account.Role != user.Role)
                throw new UserError("You cannot change your own role. Ask another admin.");
            Database.InTransaction(run =>
            {
                run("update Users set Name = @name, Phone = @phone, Joined = @joined, Role = @role where Id = @id",
                    ("@id", id), ("@name", account.Name), ("@phone", account.Phone),
                    ("@joined", account.Joined.Date), ("@role", account.Role.ToString()));
                if (account.Password != "")
                {
                    run("update Users set PasswordHash = @hash where Id = @id",
                        ("@id", id), ("@hash", Hash(account.Password)));
                }
            });
        }

        public static void Delete(User user, int id)
        {
            Access.Require(user, Permission.ManageUsers);
            if (id == user.Id)
                throw new UserError("You cannot delete your own account. Ask another admin.");
            Database.Execute("delete from Users where Id = @id", ("@id", id));
        }

        /// <summary>Returns the user, or null when the name or the password is wrong.</summary>
        public static User Login(string name, string password)
        {
            var found = Database.Query(
                "select Id, Name, PasswordHash, Role from Users where Name = @name", ("@name", name));
            if (found.Rows.Count == 0 || !Matches(password, (string)found.Rows[0]["PasswordHash"]))
                return null;
            var row = found.Rows[0];
            return new User((int)row["Id"], (string)row["Name"], Access.ParseRole(row["Role"]));
        }

        private static void Insert(Account account) => Database.Execute(
            @"insert into Users (Name, Phone, PasswordHash, Joined, Role)
              values (@name, @phone, @hash, @joined, @role)",
            ("@name", account.Name), ("@phone", account.Phone), ("@hash", Hash(Rules.Password(account.Password))),
            ("@joined", account.Joined.Date), ("@role", account.Role.ToString()));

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
