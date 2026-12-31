using System.Data;
using Haulday.Models;

namespace Haulday.Data
{
    internal static class ProductStore
    {
        public static DataTable All(User user)
        {
            Access.Require(user, Permission.SeeWork);
            return Database.Query("select * from Products order by Code");
        }

        public static void Add(User user, Product product)
        {
            Access.Require(user, Permission.ChangeFleet);
            Database.Execute(
                "insert into Products (Name, Code, Size, Description) values (@name, @code, @size, @description)",
                Values(product));
        }

        public static void Update(User user, int id, Product product)
        {
            Access.Require(user, Permission.ChangeFleet);
            Database.Execute(
                @"update Products set Name = @name, Code = @code, Size = @size, Description = @description
                  where Id = @id",
                Values(product, ("@id", id)));
        }

        public static void Delete(User user, int id)
        {
            Access.Require(user, Permission.ChangeFleet);
            Database.Execute("delete from Products where Id = @id", ("@id", id));
        }

        private static (string, object)[] Values(Product product, params (string, object)[] more) => Database.Join(more,
            ("@name", product.Name), ("@code", product.Code), ("@size", product.Size),
            ("@description", product.Description));
    }
}
