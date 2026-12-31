using System;
using System.Data;
using System.Linq;
using System.Text;
using e_Shift_ManagementSystem;
using e_Shift_ManagementSystem.Data;
using Xunit;

namespace eShift.Tests
{
    public class DataTests : TestDatabase
    {
        private static readonly DateTime Day = new DateTime(2027, 5, 10);

        [Fact]
        public void First_run_creates_sample_data()
        {
            Assert.Equal(new[] { "3", "3", "3", "2", "1" },
                new[] { Summary.Customers, Summary.Products, Summary.Vehicles, Summary.Users, Summary.Transports });
        }

        [Fact]
        public void Second_run_keeps_what_was_saved()
        {
            ProductStore.Add("Lamp", "P-100", "Small", "Desk lamp");

            Database.EnsureCreated();

            Assert.Equal("4", Summary.Products);
        }

        [Theory]
        [InlineData("staff", "staff123", true)]
        [InlineData("staff", "wrong", false)]
        [InlineData("nobody", "staff123", false)]
        [InlineData("' or 1=1 --", "' or 1=1 --", false)]
        public void Only_the_right_password_logs_in(string name, string password, bool expected) =>
            Assert.Equal(expected, UserStore.CanLogin(name, password));

        [Fact]
        public void Passwords_are_never_stored_as_typed()
        {
            var saved = Database.Query("select UPassword from UsersTbl").Rows.Cast<DataRow>().Select(r => (string)r[0]).ToList();

            Assert.Equal(2, saved.Count);
            Assert.All(saved, value => Assert.Matches("^[A-Za-z0-9+/=]{24}:[A-Za-z0-9+/=]{44}$", value)); // salt:hash
            Assert.DoesNotContain("admin123", saved);
            Assert.DoesNotContain("staff123", saved);
        }

        [Fact]
        public void Changing_a_user_without_a_password_keeps_the_old_one()
        {
            var id = Id(UserStore.All(), "Name", "staff");

            UserStore.Update(id, "staff", "0110000010", "", Day);
            Assert.True(UserStore.CanLogin("staff", "staff123"));

            UserStore.Update(id, "staff", "0110000010", "changed", Day);
            Assert.True(UserStore.CanLogin("staff", "changed"));
            Assert.False(UserStore.CanLogin("staff", "staff123"));
        }

        [Fact]
        public void Admin_cannot_be_removed() =>
            Assert.Throws<UserError>(() => UserStore.Delete(Id(UserStore.All(), "Name", "admin")));

        [Fact]
        public void Booking_makes_the_vehicle_busy_and_deleting_frees_it()
        {
            Book("DEMO-1002");
            Assert.Equal("No", Available("DEMO-1002"));
            Assert.Throws<UserError>(() => Book("DEMO-1002"));
            Assert.Equal("2", Summary.Transports);

            TransportStore.Delete(Id(TransportStore.All(), "Vehicle", "DEMO-1002"));
            Assert.Equal("Yes", Available("DEMO-1002"));
        }

        [Fact]
        public void Moving_a_transport_to_another_vehicle_frees_the_first()
        {
            Book("DEMO-1002");
            var id = Id(TransportStore.All(), "Vehicle", "DEMO-1002");

            TransportStore.Update(id, "Sample Customer Two", "DEMO-1003", "Office chair", Day, Day, "Galle", "Matara", 20, 4000);

            Assert.Equal("Yes", Available("DEMO-1002"));
            Assert.Equal("No", Available("DEMO-1003"));
        }

        [Fact]
        public void Deleting_an_old_transport_keeps_a_newer_booking()
        {
            VehicleStore.Update("DEMO-1001", "Lorry", "Diesel", "Large", 2020, "Yes"); // the first delivery is done
            Book("DEMO-1001");

            TransportStore.Delete(TransportStore.All().Rows.Cast<DataRow>().Min(r => (int)r["Id"]));

            Assert.Equal("No", Available("DEMO-1001"));
        }

        [Fact]
        public void Delivery_cannot_be_before_pickup()
        {
            Assert.Throws<UserError>(() => TransportStore.Add("Sample Customer One", "DEMO-1002", "Office chair",
                Day, Day.AddDays(-1), "Galle", "Kandy", 10, 100));
            Assert.Equal("Yes", Available("DEMO-1002"));
        }

        [Fact]
        public void Vehicle_in_use_cannot_be_deleted() =>
            Assert.Throws<UserError>(() => VehicleStore.Delete("DEMO-1001"));

        [Fact]
        public void Best_customer_is_the_one_who_paid_most_in_total()
        {
            Book("DEMO-1002", "Sample Customer Two", 9000);
            Book("DEMO-1003", "Sample Customer Two", 9000);

            Assert.Equal("Sample Customer Two", Summary.BestCustomer); // 18,000 beats one booking of 15,000
            Assert.Equal("LKR 33,000", Summary.Income);
        }

        [Fact]
        public void Summary_works_without_any_transport()
        {
            Database.Execute("delete from TransportTbl");

            Assert.Equal("None yet", Summary.BestCustomer);
            Assert.Equal("LKR 0", Summary.Income);
        }

        [Fact]
        public void Report_is_a_pdf()
        {
            var pdf = TransportReport.CreatePdf();

            Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
            Evidence.Save("transport-report.pdf", pdf);
        }

        private static void Book(string vehicle, string customer = "Sample Customer Two", int amount = 5000) =>
            TransportStore.Add(customer, vehicle, "Office chair", Day, Day.AddDays(1), "Galle", "Matara", 20, amount);

        private static string Available(string plate) => (string)VehicleStore.All().Rows.Cast<DataRow>()
            .Single(r => (string)r["Plate"] == plate)["Available"];

        private static int Id(DataTable table, string column, string value) =>
            (int)table.Rows.Cast<DataRow>().Single(r => (string)r[column] == value)["Id"];
    }
}
