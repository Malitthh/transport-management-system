using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Haulday.Data;
using Haulday.Models;
using Haulday.Reports;
using Haulday.Tests.Support;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>
    /// Who may do what. Hiding a button is only politeness; the lock is the first line of every store method.
    /// These tests read that line in the source, and then ask the lock itself with every role.
    /// </summary>
    [Trait("Risk", "R1")]
    public class AccessTests
    {
        private const string Refused = "Your role does not allow this. Ask an admin.";

        // Written out on purpose. Reading it from the app's own table would only prove that the app equals itself.
        private static readonly Dictionary<string, string> AllowedFor = new Dictionary<string, string>
        {
            ["CustomerStore.All"] = "Admin Dispatcher FrontDesk Accountant",
            ["CustomerStore.Add"] = "Admin FrontDesk",
            ["CustomerStore.Update"] = "Admin FrontDesk",
            ["CustomerStore.Delete"] = "Admin FrontDesk",
            ["ProductStore.All"] = "Admin Dispatcher FrontDesk Accountant",
            ["ProductStore.Add"] = "Admin Dispatcher",
            ["ProductStore.Update"] = "Admin Dispatcher",
            ["ProductStore.Delete"] = "Admin Dispatcher",
            ["VehicleStore.All"] = "Admin Dispatcher FrontDesk Accountant",
            ["VehicleStore.FreeBetween"] = "Admin Dispatcher FrontDesk Accountant",
            ["VehicleStore.Add"] = "Admin Dispatcher",
            ["VehicleStore.Update"] = "Admin Dispatcher",
            ["VehicleStore.Delete"] = "Admin Dispatcher",
            ["TransportStore.All"] = "Admin Dispatcher FrontDesk Accountant",
            ["TransportStore.LeavingAfter"] = "Admin Dispatcher FrontDesk Accountant",
            ["TransportStore.Add"] = "Admin Dispatcher",
            ["TransportStore.Update"] = "Admin Dispatcher",
            ["TransportStore.Delete"] = "Admin Dispatcher",
            ["IncomeStore.Total"] = "Admin Accountant",
            ["IncomeStore.ByMonth"] = "Admin Accountant",
            ["IncomeStore.BestCustomers"] = "Admin Accountant",
            ["TransportReport.CreatePdf"] = "Admin Accountant",
            ["UserStore.All"] = "Admin",
            ["UserStore.Add"] = "Admin",
            ["UserStore.Update"] = "Admin",
            ["UserStore.Delete"] = "Admin",
        };

        // InWeek asks through VehicleStore.All. The other three need no user, or work before there is one.
        private static readonly string[] AskNothingThemselves =
        {
            "TransportStore.InWeek", "UserStore.Login", "UserStore.AddDemoLogin", "VehicleStore.Read",
        };

        private static readonly Dictionary<string, Permission> AskedFor = ReadFirstLines();

        [Fact]
        public void Every_store_method_asks_for_permission_in_its_first_line()
        {
            var methods = typeof(Access).Assembly.GetTypes()
                .Where(type => type.Name.EndsWith("Store") || type == typeof(TransportReport))
                .SelectMany(type => type.GetMethods(
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Select(method => method.DeclaringType.Name + "." + method.Name);

            Assert.Equal(Sorted(methods), Sorted(AllowedFor.Keys.Concat(AskNothingThemselves)));
            Assert.Equal(Sorted(AllowedFor.Keys), Sorted(AskedFor.Keys));
        }

        [Theory]
        [InlineData("Admin")]
        [InlineData("Dispatcher")]
        [InlineData("FrontDesk")]
        [InlineData("Accountant")]
        public void Lock_opens_only_for_the_roles_in_the_table(string role) => Assert.All(AllowedFor, rule =>
        {
            var error = Record.Exception(() => Access.Check(role, AskedFor[rule.Key]));

            Assert.True((rule.Value.Split(' ').Contains(role) ? null : Refused) == error?.Message, rule.Key);
        });

        [Fact]
        public void Deleted_account_is_refused()
        {
            var error = Assert.Throws<UserError>(() => Access.Check(null, Permission.SeeWork));

            Assert.Equal("Your account no longer exists. Ask an admin.", error.Message);
        }

        [Theory]
        [InlineData("Admin", "Board Transports Customers Vehicles Products Income Users")]
        [InlineData("Dispatcher", "Board Transports Customers Vehicles Products")]
        [InlineData("FrontDesk", "Board Transports Customers Vehicles Products")]
        [InlineData("Accountant", "Board Transports Customers Vehicles Products Income")]
        public void Menu_has_only_the_pages_of_the_role(string role, string pages) => Assert.Equal(
            pages.Split(' '),
            MainModel.PagesFor(Sample.As(role), Sample.Today, () => null).Select(page => page.Title));

        [Theory]
        [InlineData("Admin", "Transports Customers Vehicles Products Users")]
        [InlineData("Dispatcher", "Transports Vehicles Products")]
        [InlineData("FrontDesk", "Customers")]
        [InlineData("Accountant", "")]
        public void Page_can_be_changed_only_by_the_roles_that_may_save(string role, string canChange)
        {
            var user = Sample.As(role);
            var pages = new[]
            {
                Pages.Transports(user, Sample.Today), Pages.Customers(user), Pages.Vehicles(user, Sample.Today),
                Pages.Products(user), Pages.Users(user),
            };

            Assert.Equal(canChange, string.Join(" ", pages.Where(page => page.CanChange).Select(page => page.Title)));
        }

        // The person who is signed in has the id 1.
        [Theory]
        [InlineData(1, "Accountant", "You cannot change your own role. Ask another admin.")]
        [InlineData(1, "Admin", null)]
        [InlineData(2, "Accountant", null)]
        public void Admin_cannot_take_away_their_own_role(int id, string newRole, string expected)
        {
            var error = Record.Exception(
                () => Rules.CheckRoleChange(Sample.As("Admin"), id, Access.ParseRole(newRole)));

            Assert.Equal(expected, error?.Message);
        }

        [Theory]
        [InlineData(1, "You cannot delete your own account. Ask another admin.")]
        [InlineData(2, null)]
        public void Admin_cannot_delete_their_own_account(int id, string expected)
        {
            var error = Record.Exception(() => Rules.CheckAccountDelete(Sample.As("Admin"), id));

            Assert.Equal(expected, error?.Message);
        }

        private static IEnumerable<string> Sorted(IEnumerable<string> names) =>
            names.OrderBy(name => name, StringComparer.Ordinal);

        private static Dictionary<string, Permission> ReadFirstLines()
        {
            const string method = @"public static [^\n]* (\w+)\(\s*User user[^{;]*\{";
            const string firstLine = @"\s*Access\.Require\(user, Permission\.(\w+)\);";
            var app = Path.Combine(Repo.Root, "Haulday");
            return Directory.GetFiles(Path.Combine(app, "Data"), "*Store.cs")
                .Concat(new[] { Path.Combine(app, "Reports", "TransportReport.cs") })
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), method + firstLine).Cast<Match>()
                    .Select(match => (
                        Name: Path.GetFileNameWithoutExtension(file) + "." + match.Groups[1].Value,
                        Permission: (Permission)Enum.Parse(typeof(Permission), match.Groups[2].Value))))
                .ToDictionary(found => found.Name, found => found.Permission);
        }
    }
}
