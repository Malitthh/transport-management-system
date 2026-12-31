using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Haulday.Tests.Support;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>What each page asks and says. The forms are also compared with the words in Schema.sql.</summary>
    public class PagesTests : EnglishTest
    {
        private static readonly string Schema =
            File.ReadAllText(Path.Combine(Repo.Root, "Haulday", "Data", "Schema.sql"));

        [Theory]
        [Trait("Risk", "R4")]
        [InlineData("Customers")]
        [InlineData("Products")]
        [InlineData("Vehicles")]
        [InlineData("Transports")]
        [InlineData("Users")]
        public void Every_field_reads_a_column_that_exists(string page)
        {
            var columns = Regex.Matches(TableOf(page), @"^ {4}([A-Z]\w+) ", RegexOptions.Multiline)
                .Cast<Match>().Select(column => column.Groups[1].Value);

            Assert.Subset(
                new HashSet<string>(columns),
                new HashSet<string>(FieldsOf(page).Select(field => field.Column).Where(column => column != null)));
        }

        // The database refuses any other word, and the person at the desk could do nothing about it.
        [Theory]
        [Trait("Risk", "R4")]
        [InlineData("Products", "Size")]
        [InlineData("Vehicles", "Size")]
        [InlineData("Vehicles", "Type")]
        [InlineData("Vehicles", "Condition")]
        [InlineData("Users", "Role")]
        public void Every_choice_is_a_word_the_database_accepts(string page, string column)
        {
            var accepted = Regex.Match(TableOf(page), $@"check \({column} in \((.*)\)\)").Groups[1].Value;

            Assert.Equal(
                accepted.Split(',').Select(word => word.Trim(' ', '\'')).OrderBy(word => word),
                ChoicesOf(page, column).OrderBy(word => word));
        }

        [Fact]
        [Trait("Risk", "R6")]
        public void Every_photo_that_can_be_chosen_exists() => Assert.All(ChoicesOf("Vehicles", "Photo"), name =>
            Assert.True(File.Exists(Path.Combine(Repo.Root, "Haulday", "Ui", "Photos", name + ".jpg")), name));

        [Fact]
        [Trait("Risk", "R2")]
        public void No_vehicle_is_offered_before_both_days_are_known()
        {
            var fields = FieldsOf("Transports");
            var vehicle = (ChoiceField)fields.Single(field => field.Column == "Vehicle");
            vehicle.Show(null);
            Assert.Equal("Choose the days first", vehicle.Hint);

            ((DayField)fields.Single(field => field.Column == "Pickup")).Day = Sample.Today;

            Assert.Empty(vehicle.Choices);
            Assert.Equal("Choose the days first", vehicle.Hint);
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Vehicle_that_is_no_longer_free_is_not_kept_as_the_answer()
        {
            var free = new List<string> { "HD-301", "HD-302" };
            var vehicle = new ChoiceField("Free vehicle", "Vehicle", () => free.Select(p => new Choice(p, p)));
            vehicle.Show("HD-301");

            free.Remove("HD-302");
            vehicle.Refresh();
            Assert.Equal("HD-301", vehicle.Id);

            free.Remove("HD-301");
            vehicle.Refresh();
            Assert.True(vehicle.IsEmpty);
        }

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData("In repair", "HD-301", "In repair")]
        [InlineData("Ready", "HD-301", "Free today")]
        [InlineData("Ready", "HD-302", "On the road")]
        public void Vehicle_says_what_it_is_doing_today(string condition, string freePlate, string expected)
        {
            var row = Sample.Table("Plate Type Fuel Size Year Condition Photo",
                new object[] { "HD-301", "Van", "Electric", "Small", 2024, condition, "White van" }).Rows[0];

            var line = Pages.VehicleLine(row, new HashSet<string> { freePlate });

            Assert.Equal((expected, "Van, electric, 2024"), (line.Status, line.Detail));
        }

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData(0, "13 May, Grace Mitchell, boxes of books")]
        [InlineData(1, "13 May to 14 May, Grace Mitchell, boxes of books")]
        public void One_day_trip_is_not_written_as_two_days(int moreDays, string expected)
        {
            var row = Sample.Table("Id Vehicle Pickup Delivery FromPlace ToPlace Customer Product Amount",
                new object[]
                {
                    1, "HD-301", Sample.Today, Sample.Today.AddDays(moreDays), "Perth", "Fremantle",
                    "Grace Mitchell", "Boxes of books", 1450,
                }).Rows[0];

            var line = Pages.Transports(Sample.As("Admin"), Sample.Today).Line(row);

            Assert.Equal(("Perth to Fremantle", expected), (line.Title, line.Detail));
            Assert.Equal(("On the road", "HD-301, $1,450"), (line.Status, line.Extra));
        }

        private static string TableOf(string page) => Regex.Match(
            Schema, $@"create table {page} \((.*?)^\);", RegexOptions.Singleline | RegexOptions.Multiline).Value;

        private static IReadOnlyList<Field> FieldsOf(string page)
        {
            var admin = Sample.As("Admin");
            return (page == "Customers" ? Pages.Customers(admin)
                : page == "Products" ? Pages.Products(admin)
                : page == "Vehicles" ? Pages.Vehicles(admin, Sample.Today)
                : page == "Transports" ? Pages.Transports(admin, Sample.Today)
                : Pages.Users(admin)).Fields;
        }

        private static IEnumerable<string> ChoicesOf(string page, string column)
        {
            var field = (ChoiceField)FieldsOf(page).Single(item => item.Column == column);
            field.Show(null);
            return field.Choices.Select(choice => (string)choice.Id);
        }
    }
}
