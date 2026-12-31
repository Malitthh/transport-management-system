using System.Data;
using e_Shift_ManagementSystem.Models;

namespace e_Shift_ManagementSystem.Data
{
    internal static class ProductStore
    {
        public static DataTable All() => Database.Query(
            @"select Proid as Id, ProName as Name, ProductCode as Code, ProSize as Size, ProDescription as Description
              from ProductTbl order by Proid");

        public static void Add(Product product) => Database.Execute(
            @"insert into ProductTbl (ProName, ProductCode, ProSize, ProDescription)
              values (@name, @code, @size, @description)",
            Values(product));

        public static void Update(int id, Product product) => Database.Execute(
            @"update ProductTbl set ProName = @name, ProductCode = @code, ProSize = @size,
                     ProDescription = @description
              where Proid = @id",
            Values(product, ("@id", id)));

        public static void Delete(int id) =>
            Database.Execute("delete from ProductTbl where Proid = @id", ("@id", id));

        private static (string, object)[] Values(Product product, params (string, object)[] more) => Database.Join(more,
            ("@name", product.Name), ("@code", product.Code), ("@size", product.Size),
            ("@description", product.Description));
    }
}
