using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Haulday.Data;
using Haulday.Models;
using Haulday.Reports;
using Haulday.Tests.Support;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>The rules that need the database: sign-in, bookings, totals and the report.</summary>
    public class DataTests : TestDatabase
    {
        [Fact]
        [Trait("Risk", "R7")]
        public void Starting_again_keeps_what_was_saved()
        {
            ProductStore.Add(As(Role.Dispatcher), new Product("Lamp", "P-100", "Small", "Desk lamp"));

            Database.EnsureCreated(Today);

            Assert.Contains("Lamp", Column(ProductStore.All(As(Role.Dispatcher)), "Name"));
        }

        [Theory]
        [Trait("Risk", "R1")]
        [InlineData("dispatcher", "wrong")]
        [InlineData("dispatcher", "DISPATCHER123")]
        [InlineData("dispatcher", "")]
        [InlineData("nobody", "dispatcher123")]
        [InlineData("dispatcher' --", "anything")]
        [InlineData("' or 1=1 --", "' or 1=1 --")]
        public void Wrong_login_is_refused(string name, string password) =>
            Assert.Null(UserStore.Login(name, password));

        [Theory]
        [Trait("Risk", "R1")]
        [InlineData("admin", "Admin")]
        [InlineData("dispatcher", "Dispatcher")]
        [InlineData("frontdesk", "FrontDesk")]
        [InlineData("accountant", "Accountant")]
        public void Login_knows_the_role(string name, string role) =>
            Assert.Equal(As(Access.ParseRole(role)), UserStore.Login(name, name + "123"));

        [Fact]
        [Trait("Risk", "R1")]
        public void Passwords_are_never_stored_as_typed()
        {
            UserStore.Add(As(Role.Admin), new Account("second", "0491570006", "admin123", Today, Role.Admin));

            var saved = Column(Database.Query("select PasswordHash from Users"), "PasswordHash");

            Assert.All(saved, value => Assert.Matches("^[A-Za-z0-9+/=]{24}:[A-Za-z0-9+/=]{44}$", value)); // salt:hash
            Assert.Equal(5, saved.Distinct().Count()); // the salt makes two equal passwords look different
        }

        [Fact]
        [Trait("Risk", "R1")]
        public void Changing_a_user_without_a_password_keeps_the_old_one()
        {
            var id = As(Role.FrontDesk).Id;
            Account With(string password) => new Account("frontdesk", "0491570006", password, Today, Role.FrontDesk);

            UserStore.Update(As(Role.Admin), id, With(""));
            Assert.NotNull(UserStore.Login("frontdesk", "frontdesk123"));

            UserStore.Update(As(Role.Admin), id, With("a-new-password"));
            Assert.NotNull(UserStore.Login("frontdesk", "a-new-password"));
            Assert.Null(UserStore.Login("frontdesk", "frontdesk123"));
        }

        // HD-302 is booked on days 30 to 32. The days before, after and around it show where "busy" starts and ends.
        [Theory]
        [Trait("Risk", "R2")]
        [InlineData(28, 29, true)]
        [InlineData(29, 30, false)]
        [InlineData(30, 32, false)]
        [InlineData(31, 31, false)]
        [InlineData(29, 33, false)]
        [InlineData(32, 33, false)]
        [InlineData(33, 34, true)]
        public void Vehicle_has_one_job_a_day(int firstDay, int lastDay, bool isFree)
        {
            var dispatcher = As(Role.Dispatcher);
            TransportStore.Add(dispatcher, Order(firstDay: 30, lastDay: 32));

            var offered = VehicleStore.FreeBetween(dispatcher, Monday.AddDays(firstDay), Monday.AddDays(lastDay));
            var order = Order(firstDay: firstDay, lastDay: lastDay);
            var error = Record.Exception(() => TransportStore.Add(dispatcher, order));

            Assert.Equal(isFree, offered.Any(vehicle => vehicle.Plate == "HD-302"));
            Assert.Equal(isFree ? null : "HD-302 already has a job on those days.", error?.Message);
        }

        [Fact]
        [Trait("Risk", "R2")]
        public async Task Two_desks_cannot_book_one_vehicle_at_the_same_moment()
        {
            const int rounds = 10;
            var dispatcher = As(Role.Dispatcher);
            var before = Count("Transports");

            for (var round = 0; round < rounds; round++)
            {
                var order = Order(firstDay: 100 + round, lastDay: 100 + round);
                using (var start = new Barrier(2))
                {
                    var desks = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
                    {
                        start.SignalAndWait();
                        return Record.Exception(() => TransportStore.Add(dispatcher, order));
                    })).ToArray();
                    var results = await Task.WhenAll(desks);
                    Assert.Single(results, error => error == null);
                    Assert.Single(results, error => error is UserError);
                }
            }

            Assert.Equal(before + rounds, Count("Transports"));
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Transport_does_not_block_its_own_vehicle()
        {
            var dispatcher = As(Role.Dispatcher);
            string[] FreeOnItsDays(int? ownTransport = null) => VehicleStore
                .FreeBetween(dispatcher, Monday.AddDays(30), Monday.AddDays(31), ownTransport)
                .Select(vehicle => vehicle.Plate).ToArray();
            TransportStore.Add(dispatcher, Order());
            var id = (int)Database.Value("select max(Id) from Transports");

            Assert.DoesNotContain("HD-302", FreeOnItsDays());
            Assert.Contains("HD-302", FreeOnItsDays(id));
            TransportStore.Update(dispatcher, id, Order(firstDay: 31, lastDay: 32)); // one day later, same vehicle
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Vehicle_in_repair_gets_no_new_work_but_its_old_work_can_be_corrected()
        {
            var dispatcher = As(Role.Dispatcher);

            var error = Assert.Throws<UserError>(() => TransportStore.Add(dispatcher, Order("HD-202")));
            Assert.Equal("HD-202 is in repair.", error.Message);

            var oldJob = TransportTo("Bendigo");
            var offered = VehicleStore.FreeBetween(dispatcher, Monday.AddDays(-55), Monday.AddDays(-54), oldJob);
            Assert.Contains("HD-202", offered.Select(vehicle => vehicle.Plate));
            TransportStore.Update(dispatcher, oldJob, Order("HD-202", -55, -54, amount: 375));
            Assert.Equal(9840, IncomeStore.Total(As(Role.Admin)));
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Vehicle_with_work_ahead_cannot_go_to_repair_or_be_deleted()
        {
            var dispatcher = As(Role.Dispatcher);
            var van = VehicleStore.Read(VehicleStore.All(dispatcher)).Single(vehicle => vehicle.Plate == "HD-301");

            var error = Assert.Throws<UserError>(
                () => VehicleStore.Update(dispatcher, van with { Condition = Vehicle.InRepair }, Today));
            Assert.Equal("HD-301 still has work ahead (2). Give it to another vehicle first.", error.Message);
            Assert.Throws<UserError>(() => VehicleStore.Delete(dispatcher, "HD-301"));
        }

        [Fact]
        [Trait("Risk", "R3")]
        public void Refused_order_books_nothing()
        {
            var error = Assert.Throws<UserError>(
                () => TransportStore.Add(As(Role.Dispatcher), Order("HD-302", product: 1)));

            Assert.Equal("Dining table (Large) does not fit in a Small vehicle.", error.Message);
            Assert.Equal(16, Count("Transports"));
        }

        [Fact]
        [Trait("Risk", "R4")]
        public void Customer_with_a_transport_cannot_be_deleted()
        {
            var error = Assert.Throws<UserError>(() => CustomerStore.Delete(As(Role.FrontDesk), 1));

            Assert.Equal("A transport still uses this. Delete or change the transport first.", error.Message);
            Assert.Equal(6, Count("Customers"));
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Income_per_month_shows_empty_months_as_zero() => Assert.Equal(
            new long[] { 0, 0, 575, 750, 1570, 6930 },
            IncomeStore.ByMonth(As(Role.Accountant), Today, 6).Select(month => month.Amount));

        [Fact]
        [Trait("Risk", "R5")]
        public void Best_customer_is_the_one_who_paid_most_in_total() => Assert.Equal(
            new[] { ("Olivia Bennett", 2450L), ("Emma Clarke", 2350L), ("Jack Turner", 2210L) },
            IncomeStore.BestCustomers(As(Role.Accountant), 3));

        [Fact]
        [Trait("Risk", "R5")]
        public void Income_works_without_any_transport()
        {
            Database.Execute("delete from Transports");

            Assert.Equal(0, IncomeStore.Total(As(Role.Accountant)));
            Assert.Empty(IncomeStore.BestCustomers(As(Role.Accountant), 5));
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Income_can_be_more_than_two_billion()
        {
            TransportStore.Add(As(Role.Dispatcher), Order(firstDay: 40, lastDay: 41, amount: int.MaxValue));
            TransportStore.Add(As(Role.Dispatcher), Order(firstDay: 42, lastDay: 43, amount: int.MaxValue));

            Assert.Equal(4294967294L + 9825, IncomeStore.Total(As(Role.Accountant)));
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Report_is_a_pdf()
        {
            var pdf = TransportReport.CreatePdf(As(Role.Accountant));

            Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
            Evidence.Save("transport-report.pdf", pdf);
        }
    }
}
