using System.Data;

namespace e_Shift_ManagementSystem.Data
{
    internal static class ProductStore
    {
        public static DataTable All() => Database.Query(
            @"select Proid as Id, ProName as Name, ProductCode as Code, ProSize as Size, ProDescription as Description
              from ProductTbl order by Proid");

        public static void Add(string name, string code, string size, string description) => Database.Execute(
            "insert into ProductTbl (ProName, ProductCode, ProSize, ProDescription) values (@name, @code, @size, @description)",
            ("@name", name), ("@code", code), ("@size", size), ("@description", description));

        public static void Update(int id, string name, string code, string size, string description) => Database.Execute(
            "update ProductTbl set ProName = @name, ProductCode = @code, ProSize = @size, ProDescription = @description where Proid = @id",
            ("@id", id), ("@name", name), ("@code", code), ("@size", size), ("@description", description));

        public static void Delete(int id) => Database.Execute("delete from ProductTbl where Proid = @id", ("@id", id));
    }
}
