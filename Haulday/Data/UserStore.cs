using System;
using System.Data;
using Haulday.Models;

namespace Haulday.Data
{
    internal static class UserStore
    {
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

        public static void Update(User user, int id, Account account)
        {
            Access.Require(user, Permission.ManageUsers);
            Rules.CheckRoleChange(user, id, account.Role);
            Database.InTransaction(run =>
            {
                run("update Users set Name = @name, Phone = @phone, Joined = @joined, Role = @role where Id = @id",
                    ("@id", id), ("@name", account.Name), ("@phone", account.Phone),
                    ("@joined", account.Joined.Date), ("@role", account.Role.ToString()));
                if (account.Password != "")
                {
                    run("update Users set PasswordHash = @hash where Id = @id",
                        ("@id", id), ("@hash", PasswordHash.Create(account.Password)));
                }
            });
        }

        public static void Delete(User user, int id)
        {
            Access.Require(user, Permission.ManageUsers);
            Rules.CheckAccountDelete(user, id);
            Database.Execute("delete from Users where Id = @id", ("@id", id));
        }

        /// <summary>Returns the user, or null when the name or the password is wrong.</summary>
        public static User Login(string name, string password)
        {
            var found = Database.Query(
                "select Id, Name, PasswordHash, Role from Users where Name = @name", ("@name", name));
            if (found.Rows.Count == 0 || !PasswordHash.Matches(password, (string)found.Rows[0]["PasswordHash"]))
                return null;
            var row = found.Rows[0];
            return new User((int)row["Id"], (string)row["Name"], Access.ParseRole(row["Role"]));
        }

        private static void Insert(Account account) => Database.Execute(
            @"insert into Users (Name, Phone, PasswordHash, Joined, Role)
              values (@name, @phone, @hash, @joined, @role)",
            ("@name", account.Name), ("@phone", account.Phone),
            ("@hash", PasswordHash.Create(Rules.Password(account.Password))),
            ("@joined", account.Joined.Date), ("@role", account.Role.ToString()));
    }
}
