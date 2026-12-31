using System.Data;
using System.Linq;
using System.Text;
using e_Shift_ManagementSystem.Data;
using e_Shift_ManagementSystem.Models;
using e_Shift_ManagementSystem.Reports;
using eShift.Tests.Support;
using Xunit;

namespace eShift.Tests
{
    /// <summary>The rules that need the database: bookings, accounts, totals and the report.</summary>
    public class DataTests : TestDatabase
    {
        [Fact]
        [Trait("Risk", "R7")]
        public void First_run_creates_sample_data()
        {
            Assert.Equal(new[] { "3", "3", "3", "2", "1" },
                new[] { Summary.Customers, Summary.Products, Summary.Vehicles, Summary.Users, Summary.Transports });
        }

        [Fact]
        [Trait("Risk", "R7")]
        public void Starting_again_keeps_what_was_saved()
        {
            ProductStore.Add(new Product("Lamp", "P-100", "Small", "Desk lamp"));

            Database.EnsureCreated();

            Assert.Equal("4", Summary.Products);
        }

        [Theory]
        [Trait("Risk", "R1")]
        [InlineData("staff", "wrong")]
        [InlineData("staff", "STAFF123")]
        [InlineData("nobody", "staff123")]
        [InlineData("staff' --", "anything")]
        [InlineData("' or 1=1 --", "' or 1=1 --")]
        public void Wrong_login_is_refused(string name, string password) =>
            Assert.Null(UserStore.Login(name, password));

        [Theory]
        [Trait("Risk", "R1")]
        [InlineData("staff", "staff123", false)]
        [InlineData("admin", "admin123", true)]
        public void Login_knows_who_is_admin(string name, string password, bool isAdmin) =>
            Assert.Equal(new User(name, isAdmin), UserStore.Login(name, password));

        [Fact]
        [Trait("Risk", "R1")]
        public void Passwords_are_never_stored_as_typed()
        {
            UserStore.Add("second", "0110000011", "staff123", Day);

            var saved = Database.Query("select UPassword from UsersTbl")
                .Rows.Cast<DataRow>().Select(row => (string)row[0]).ToList();

            Assert.All(saved, value => Assert.Matches("^[A-Za-z0-9+/=]{24}:[A-Za-z0-9+/=]{44}$", value)); // salt:hash
            Assert.Equal(3, saved.Distinct().Count()); // the salt makes two equal passwords look different
        }

        [Fact]
        [Trait("Risk", "R1")]
        public void Changing_a_user_without_a_password_keeps_the_old_one()
        {
            var id = IdOf(UserStore.All(), "Name", "staff");

            UserStore.Update(id, "staff", "0110000010", "", Day);
            Assert.NotNull(UserStore.Login("staff", "staff123"));

            UserStore.Update(id, "staff", "0110000010", "a-new-password", Day);
            Assert.NotNull(UserStore.Login("staff", "a-new-password"));
            Assert.Null(UserStore.Login("staff", "staff123"));
        }

        [Fact]
        [Trait("Risk", "R1")]
        public void Admin_cannot_be_removed() =>
            Assert.Throws<UserError>(() => UserStore.Delete(IdOf(UserStore.All(), "Name", "admin")));

        [Fact]
        [Trait("Risk", "R2")]
        public void Booked_vehicle_cannot_be_booked_again()
        {
            TransportStore.Add(Order("DEMO-1002"));

            Assert.Equal("No", Available("DEMO-1002"));
            Assert.Throws<UserError>(() => TransportStore.Add(Order("DEMO-1002")));
            Assert.Equal("2", Summary.Transports);
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Deleting_a_transport_frees_its_vehicle()
        {
            TransportStore.Add(Order("DEMO-1002"));

            TransportStore.Delete(IdOf(TransportStore.All(), "Vehicle", "DEMO-1002"));

            Assert.Equal("Yes", Available("DEMO-1002"));
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Moving_a_transport_to_another_vehicle_frees_the_first()
        {
            TransportStore.Add(Order("DEMO-1002"));

            TransportStore.Update(IdOf(TransportStore.All(), "Vehicle", "DEMO-1002"), Order("DEMO-1003"));

            Assert.Equal("Yes", Available("DEMO-1002"));
            Assert.Equal("No", Available("DEMO-1003"));
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Deleting_an_old_transport_keeps_a_newer_booking()
        {
            var oldTransport = IdOf(TransportStore.All(), "Vehicle", "DEMO-1001");
            VehicleStore.Update(new Vehicle("DEMO-1001", "Lorry", "Diesel", "Large", 2020, "Yes"));
            TransportStore.Add(Order("DEMO-1001"));

            TransportStore.Delete(oldTransport);

            Assert.Equal("No", Available("DEMO-1001"));
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Vehicle_in_use_cannot_be_deleted() =>
            Assert.Throws<UserError>(() => VehicleStore.Delete("DEMO-1001"));

        [Fact]
        [Trait("Risk", "R3")]
        public void Refused_order_books_nothing()
        {
            var error = Assert.Throws<UserError>(
                () => TransportStore.Add(Order("DEMO-1003", product: "Dining table")));

            Assert.Equal("Dining table is Large. It does not fit in a Small vehicle.", error.Message);
            Assert.Equal("Yes", Available("DEMO-1003"));
            Assert.Equal("1", Summary.Transports);
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Best_customer_is_the_one_who_paid_most_in_total()
        {
            TransportStore.Add(Order("DEMO-1002", amount: 9000));
            TransportStore.Add(Order("DEMO-1003", amount: 9000));

            Assert.Equal("Sample Customer Two", Summary.BestCustomer); // 18,000 beats one order of 15,000
            Assert.Equal("LKR 33,000", Summary.Income);
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Totals_work_without_any_transport()
        {
            Database.Execute("delete from TransportTbl");

            Assert.Equal("None yet", Summary.BestCustomer);
            Assert.Equal("LKR 0", Summary.Income);
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Income_can_be_more_than_two_billion()
        {
            TransportStore.Add(Order("DEMO-1002", amount: int.MaxValue));
            TransportStore.Add(Order("DEMO-1003", amount: int.MaxValue));

            Assert.Equal("LKR 4,294,982,294", Summary.Income);
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Report_is_a_pdf()
        {
            var pdf = TransportReport.CreatePdf();

            Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
            Evidence.Save("transport-report.pdf", pdf);
        }
    }
}
