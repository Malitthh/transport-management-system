using System;
using System.Data;

namespace e_Shift_ManagementSystem.Data
{
    internal static class CustomerStore
    {
        public static DataTable All() => Database.Query(
            @"select Cusid as Id, CusName as Name, CusPhone as Phone, CusAddress as Address, CusDob as Dob,
                     CusJoinDate as Joined, CusGender as Gender, CusRating as Rating, Cusmail as Email
              from CustomersTbl order by Cusid");

        public static void Add(string name, string phone, string address, DateTime dob, DateTime joined, string gender, int rating, string email) =>
            Database.Execute(
                @"insert into CustomersTbl (CusName, CusPhone, CusAddress, CusDob, CusJoinDate, CusGender, CusRating, Cusmail)
                  values (@name, @phone, @address, @dob, @joined, @gender, @rating, @email)",
                ("@name", name), ("@phone", phone), ("@address", address), ("@dob", dob.Date),
                ("@joined", joined.Date), ("@gender", gender), ("@rating", rating), ("@email", email));

        public static void Update(int id, string name, string phone, string address, DateTime dob, DateTime joined, string gender, int rating, string email) =>
            Database.Execute(
                @"update CustomersTbl set CusName = @name, CusPhone = @phone, CusAddress = @address, CusDob = @dob,
                         CusJoinDate = @joined, CusGender = @gender, CusRating = @rating, Cusmail = @email
                  where Cusid = @id",
                ("@id", id), ("@name", name), ("@phone", phone), ("@address", address), ("@dob", dob.Date),
                ("@joined", joined.Date), ("@gender", gender), ("@rating", rating), ("@email", email));

        public static void Delete(int id) => Database.Execute("delete from CustomersTbl where Cusid = @id", ("@id", id));
    }
}
