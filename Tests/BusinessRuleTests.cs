using System;
using Haulday.Models;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>The rules alone, without a database or a window. They run in a moment.</summary>
    [Trait("Category", "Rules")]
    public class BusinessRuleTests
    {
        private static readonly DateTime Day = new DateTime(2027, 5, 10);

        [Theory]
        [Trait("Risk", "R3")]
        [InlineData("Small", "Small", true)]
        [InlineData("Small", "Medium", true)]
        [InlineData("Small", "Large", true)]
        [InlineData("Medium", "Small", false)]
        [InlineData("Medium", "Medium", true)]
        [InlineData("Medium", "Large", true)]
        [InlineData("Large", "Small", false)]
        [InlineData("Large", "Medium", false)]
        [InlineData("Large", "Large", true)]
        public void Product_fits_a_vehicle_of_its_size_or_bigger(string product, string vehicle, bool fits) =>
            Assert.Equal(fits, Rules.Fits(product, vehicle));

        [Theory]
        [Trait("Risk", "R3")]
        [InlineData(1, true)]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        public void Weight_and_amount_start_at_one(int value, bool accepted)
        {
            AssertRule(accepted, () => Order(weight: value));
            AssertRule(accepted, () => Order(amount: value));
        }

        [Theory]
        [Trait("Risk", "R3")]
        [InlineData(0, true)]
        [InlineData(1, true)]
        [InlineData(-1, false)]
        public void Delivery_is_on_the_pickup_day_or_later(int days, bool accepted) =>
            AssertRule(accepted, () => Order(deliveryAfterDays: days));

        [Theory]
        [Trait("Risk", "R4")]
        [InlineData("12345678", false)]
        [InlineData("123456789", true)]
        [InlineData("+61491570006", true)]
        [InlineData("123456789012345", true)]
        [InlineData("1234567890123456", false)]
        [InlineData("0491-570-006", false)]
        [InlineData("call me", false)]
        public void Phone_has_9_to_15_digits(string phone, bool accepted) =>
            AssertRule(accepted, () => NewCustomer(phone: phone));

        [Theory]
        [Trait("Risk", "R4")]
        [InlineData("a@b.au", true)]
        [InlineData(" name@example.com ", true)]
        [InlineData("name.example.com", false)]
        [InlineData("name@example", false)]
        [InlineData("two@@example.com", false)]
        public void Email_looks_like_an_address(string email, bool accepted) =>
            AssertRule(accepted, () => NewCustomer(email: email));

        [Theory]
        [Trait("Risk", "R4")]
        [InlineData(-1, true)]
        [InlineData(0, false)]
        [InlineData(1, false)]
        public void Birth_date_is_before_today(int daysFromToday, bool accepted) =>
            AssertRule(accepted, () => NewCustomer(born: DateTime.Today.AddDays(daysFromToday)));

        [Theory]
        [Trait("Risk", "R1")]
        [InlineData("1234567", false)]
        [InlineData("12345678", true)]
        public void Password_has_at_least_8_characters(string password, bool accepted) =>
            AssertRule(accepted, () => Rules.Password(password));

        [Fact]
        [Trait("Risk", "R3")]
        public void Product_that_is_too_big_is_explained()
        {
            var error = Assert.Throws<UserError>(() => Rules.CheckSize("Dining table", "Large", "Small"));

            Assert.Equal("Dining table (Large) does not fit in a Small vehicle.", error.Message);
            Rules.CheckSize("Dining table", "Large", "Large");
        }

        [Theory]
        [Trait("Risk", "R3")]
        [InlineData("20", null)]
        [InlineData(" 20 ", null)]
        [InlineData("heavy", "Weight must be a whole number above zero")]
        [InlineData("12.5", "Weight must be a whole number above zero")]
        [InlineData("99999999999", "Weight must be a whole number above zero")]
        public void Weight_that_is_not_a_whole_number_is_explained(string typed, string expected)
        {
            var field = new TextField("Weight in kg", "Weight") { Text = typed };

            Assert.Equal(expected, Record.Exception(() => { Order(weight: field.Number); })?.Message);
        }

        [Theory]
        [Trait("Risk", "R2")]
        [InlineData(Vehicle.InRepair, 0, null)]
        [InlineData(Vehicle.InRepair, 1, "HD-301 still has work ahead (1). Give it to another vehicle first.")]
        [InlineData(Vehicle.Ready, 1, null)]
        public void Vehicle_with_work_ahead_cannot_go_to_repair(string condition, int jobsAhead, string expected)
        {
            var van = new Vehicle("HD-301", "Van", "Electric", "Small", 2024, condition, "White van");

            Assert.Equal(expected, Record.Exception(() => Rules.CheckRepair(van, jobsAhead))?.Message);
        }

        private static void AssertRule(bool accepted, Func<object> create)
        {
            var error = Record.Exception(() => { create(); });
            if (accepted)
                Assert.Null(error);
            else
                Assert.IsType<UserError>(error);
        }

        private static TransportOrder Order(int weight = 10, int amount = 100, int deliveryAfterDays = 1) =>
            new TransportOrder(1, 1, "HD-101", Day, Day.AddDays(deliveryAfterDays), "A", "B",
                weight, amount);

        private static Customer NewCustomer(
            string phone = "0491570006", string email = "name@example.com", DateTime? born = null) =>
            new Customer("Name", phone, "Address", born ?? new DateTime(1990, 1, 1), Day, "Female", 3, email);
    }
}
