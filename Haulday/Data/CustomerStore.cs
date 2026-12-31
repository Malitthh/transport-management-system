using System.Data;
using Haulday.Models;

namespace Haulday.Data
{
    internal static class CustomerStore
    {
        public static DataTable All(User user)
        {
            Access.Require(user, Permission.SeeWork);
            return Database.Query("select * from Customers order by Name, Id");
        }

        public static void Add(User user, Customer customer)
        {
            Access.Require(user, Permission.ChangeCustomers);
            Database.Execute(
                @"insert into Customers (Name, Phone, Address, Born, Joined, Gender, Rating, Email)
                  values (@name, @phone, @address, @born, @joined, @gender, @rating, @email)",
                Values(customer));
        }

        public static void Update(User user, int id, Customer customer)
        {
            Access.Require(user, Permission.ChangeCustomers);
            Database.Execute(
                @"update Customers set Name = @name, Phone = @phone, Address = @address, Born = @born,
                         Joined = @joined, Gender = @gender, Rating = @rating, Email = @email
                  where Id = @id",
                Values(customer, ("@id", id)));
        }

        public static void Delete(User user, int id)
        {
            Access.Require(user, Permission.ChangeCustomers);
            Database.Execute("delete from Customers where Id = @id", ("@id", id));
        }

        private static (string, object)[] Values(Customer customer, params (string, object)[] more) =>
            Database.Join(more,
                ("@name", customer.Name), ("@phone", customer.Phone), ("@address", customer.Address),
                ("@born", customer.Born), ("@joined", customer.Joined.Date), ("@gender", customer.Gender),
                ("@rating", customer.Rating), ("@email", customer.Email));
    }
}
