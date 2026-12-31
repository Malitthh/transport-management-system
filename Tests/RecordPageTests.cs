using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Haulday.Models;
using Haulday.Tests.Support;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>
    /// A page with a list and a form. These are the app's own pages; only the four calls to the database are
    /// replaced, by a table in memory and a list of what was asked for.
    /// </summary>
    public class RecordPageTests : EnglishTest
    {
        private readonly List<string> _asked = new List<string>();

        [Fact]
        [Trait("Risk", "R7")]
        public void Page_starts_with_an_empty_form_so_nothing_is_overwritten()
        {
            var page = Products();

            Assert.Null(page.Selected);
            Assert.All(page.Fields, field => Assert.True(field.IsEmpty, field.Label));
            Assert.Equal("Save product", page.SaveText);

            Choose(page, "Fridge");
            Assert.Equal("Fridge", Text(page, "Name").Text);
            Assert.Equal("Save changes", page.SaveText);
        }

        [Fact]
        [Trait("Risk", "R7")]
        public void Delete_asks_first()
        {
            var page = Products();
            Choose(page, "Fridge");

            page.AskDelete.Execute(null);
            Assert.True(page.IsAsking);
            page.Keep.Execute(null);
            Assert.False(page.IsAsking);
            Assert.Empty(_asked);

            page.AskDelete.Execute(null);
            page.Delete.Execute(null);
            Assert.Equal(new[] { "delete 4" }, _asked);
            Assert.Equal("The product was deleted.", page.Message);
        }

        [Fact]
        [Trait("Risk", "R7")]
        public void Search_does_not_throw_away_what_was_typed()
        {
            var page = Products();
            Choose(page, "Fridge");
            Text(page, "Description").Text = "Two people needed";

            page.Words = "wardrobe";
            page.Selected = null; // the list on the screen does this when its line is gone

            Assert.Equal(new[] { "Wardrobe" }, page.Lines.Select(line => line.Title));
            Assert.Equal("Fridge", page.Selected.Title);
            Assert.Equal("Two people needed", Text(page, "Description").Text);
        }

        [Theory]
        [Trait("Risk", "R6")]
        [InlineData("chair", "Office chairs")]
        [InlineData("LARGE", "Dining table, Wardrobe")]
        [InlineData("p-005", "Boxes of books")]
        [InlineData(" upright ", "Fridge")]
        [InlineData("50% [new] 'x'", "")]
        public void Search_looks_at_everything_on_the_line(string words, string expected)
        {
            var page = Products();

            page.Words = words;

            Assert.Equal(expected, string.Join(", ", page.Lines.Select(line => line.Title)));
        }

        [Fact]
        [Trait("Risk", "R4")]
        public void Forgotten_fields_are_named_and_nothing_is_lost()
        {
            var page = Open(Pages.Customers(Sample.As("Admin")), new DataTable());
            Text(page, "Name").Text = "Half Filled";
            Text(page, "Address").Text = "   ";

            page.Save.Execute(null);

            Assert.Equal("Please fill in: e-mail, phone, address, date of birth, customer since, gender, "
                + "rating, 5 is best.", page.Message);
            Assert.True(page.IsProblem);
            Assert.Equal("Half Filled", Text(page, "Name").Text);
            Assert.Empty(_asked);
        }

        [Fact]
        [Trait("Risk", "R4")]
        public void Changed_record_is_saved_under_its_own_id_and_the_form_is_free_again()
        {
            var page = Products();
            Choose(page, "Fridge");

            page.Save.Execute(null);

            Assert.Equal(new[] { "update 4" }, _asked);
            Assert.Equal("The product was changed.", page.Message);
            Assert.False(page.IsProblem);
            Assert.Null(page.Selected);
        }

        [Fact]
        [Trait("Risk", "R7")]
        public void Refused_save_says_why_and_keeps_what_was_typed()
        {
            var page = Products(change: _ => throw new UserError("That name is already used."));
            Choose(page, "Fridge");
            Text(page, "Name").Text = "Wardrobe";

            page.Save.Execute(null);

            Assert.Equal(("That name is already used.", true), (page.Message, page.IsProblem));
            Assert.Equal("Wardrobe", Text(page, "Name").Text);
        }

        [Fact]
        [Trait("Risk", "R4")]
        public void Fault_in_the_app_is_not_shown_as_a_mistake_of_the_user()
        {
            var page = Products(change: _ => throw new InvalidOperationException());
            Choose(page, "Fridge");

            Assert.Throws<InvalidOperationException>(() => page.Save.Execute(null));
        }

        [Fact]
        [Trait("Risk", "R1")]
        public void Password_is_never_shown_and_may_stay_empty_only_for_an_old_user()
        {
            var page = Open(Pages.Users(Sample.As("Admin")), Sample.Table("Id Name Phone Joined Role",
                new object[] { 5, "charlotte", "0491570006", Sample.Today, "FrontDesk" }));

            page.Save.Execute(null);
            Assert.Contains("password", page.Message);

            Choose(page, "charlotte");
            Assert.Equal("", Text(page, "Password").Text);
            page.Save.Execute(null);
            Assert.Equal(new[] { "update 5" }, _asked);
        }

        [Fact]
        [Trait("Risk", "R1")]
        public void Role_that_only_reads_can_open_a_record_but_not_change_it()
        {
            var page = Products("Accountant");
            Assert.False(page.HasAction);
            Assert.False(page.ShowsForm);

            Choose(page, "Fridge");

            Assert.True(page.ShowsForm);
            Assert.False(page.CanDelete);
            Assert.All(page.Fields, field => Assert.False(field.CanChange, field.Label));
        }

        [Fact]
        [Trait("Risk", "R4")]
        public void Licence_plate_can_be_typed_once_and_never_changed()
        {
            var setup = Pages.Vehicles(Sample.As("Admin"), Sample.Today);
            setup.Line = row => Pages.VehicleLine(row, new HashSet<string>());
            var page = Open(setup, Sample.Table("Plate Type Fuel Size Year Condition Photo",
                new object[] { "HD-101", "Van", "Petrol", "Small", 2024, "Ready", "White van" }));
            Assert.True(Text(page, "Licence plate").CanChange);

            Choose(page, "HD-101");

            Assert.False(Text(page, "Licence plate").CanChange);
            Assert.True(page.Fields.Single(field => field.Label == "Condition").CanChange);
        }

        private RecordPage Products(string role = "Admin", Action<object> change = null) => Open(
            Pages.Products(Sample.As(role)),
            Sample.Table("Id Name Code Size Description",
                new object[] { 1, "Dining table", "P-001", "Large", "Wooden, seats six" },
                new object[] { 2, "Wardrobe", "P-002", "Large", "Two doors, taken apart" },
                new object[] { 3, "Office chairs", "P-003", "Medium", "Set of four, with wheels" },
                new object[] { 4, "Fridge", "P-004", "Medium", "Keep upright" },
                new object[] { 5, "Boxes of books", "P-005", "Small", "Sealed cartons" }),
            change);

        private RecordPage Open(RecordSetup setup, DataTable saved, Action<object> change = null)
        {
            setup.Load = () => saved;
            setup.Add = () => _asked.Add("add");
            setup.Update = change ?? (id => _asked.Add("update " + id));
            setup.Delete = id => _asked.Add("delete " + id);
            return new RecordPage(setup);
        }

        private static void Choose(RecordPage page, string title) =>
            page.Selected = page.Lines.Single(line => line.Title == title);

        private static TextField Text(RecordPage page, string label) =>
            (TextField)page.Fields.Single(field => field.Label == label);
    }
}
