using System.Data;
using e_Shift_ManagementSystem.Models;

namespace e_Shift_ManagementSystem.Data
{
    internal static class CustomerStore
    {
        public static DataTable All() => Database.Query(
            @"select Cusid as Id, CusName as Name, CusPhone as Phone, CusAddress as Address, CusDob as Dob,
                     CusJoinDate as Joined, CusGender as Gender, CusRating as Rating, Cusmail as Email
              from CustomersTbl order by Cusid");

        public static void Add(Customer customer) => Database.Execute(
            @"insert into CustomersTbl
                  (CusName, CusPhone, CusAddress, CusDob, CusJoinDate, CusGender, CusRating, Cusmail)
              values (@name, @phone, @address, @dob, @joined, @gender, @rating, @email)",
            Values(customer));

        public static void Update(int id, Customer customer) => Database.Execute(
            @"update CustomersTbl set CusName = @name, CusPhone = @phone, CusAddress = @address, CusDob = @dob,
                     CusJoinDate = @joined, CusGender = @gender, CusRating = @rating, Cusmail = @email
              where Cusid = @id",
            Values(customer, ("@id", id)));

        public static void Delete(int id) =>
            Database.Execute("delete from CustomersTbl where Cusid = @id", ("@id", id));

        private static (string, object)[] Values(Customer customer, params (string, object)[] more) =>
            Database.Join(more,
                ("@name", customer.Name), ("@phone", customer.Phone), ("@address", customer.Address),
                ("@dob", customer.Born), ("@joined", customer.Joined.Date), ("@gender", customer.Gender),
                ("@rating", customer.Rating), ("@email", customer.Email));
    }
}
