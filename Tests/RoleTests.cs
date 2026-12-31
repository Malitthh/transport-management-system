using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using Haulday.Data;
using Haulday.Models;
using Haulday.Reports;
using Haulday.Tests.Support;
using Haulday.Ui;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>
    /// Who may do what. Hiding a button is only politeness; the lock is in the stores. So these tests call
    /// every store method with every role, and then look at what each role sees on the screen.
    /// </summary>
    [Trait("Risk", "R1")]
    public class RoleTests : TestDatabase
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
            ["TransportStore.InWeek"] = "Admin Dispatcher FrontDesk Accountant",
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

        private static readonly Dictionary<string, MethodInfo> Methods = typeof(Database).Assembly.GetTypes()
            .Where(type => type.Name.EndsWith("Store") || type == typeof(TransportReport))
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .ToDictionary(method => method.DeclaringType.Name + "." + method.Name);

        [Fact]
        public void Every_store_method_is_in_the_table_or_known_to_need_no_user()
        {
            var open = new[] { "UserStore.Login", "UserStore.AddDemoLogin", "VehicleStore.Read" };

            Assert.Equal(AllowedFor.Keys.Concat(open).OrderBy(name => name), Methods.Keys.OrderBy(name => name));
        }

        [Theory]
        [InlineData("Admin")]
        [InlineData("Dispatcher")]
        [InlineData("FrontDesk")]
        [InlineData("Accountant")]
        public void Store_refuses_what_the_role_may_not_do(string role)
        {
            var user = As(Access.ParseRole(role));

            Assert.All(AllowedFor, rule => Assert.True(
                rule.Value.Split(' ').Contains(role) == (Call(rule.Key, user)?.Message != Refused), rule.Key));
        }

        [Fact]
        public void Refused_change_changes_nothing()
        {
            Assert.Throws<UserError>(() => TransportStore.Add(As(Role.FrontDesk), Order()));
            Assert.Throws<UserError>(() => TransportStore.Delete(As(Role.Accountant), TransportTo("Cairns")));

            Assert.Equal(16, Count("Transports"));
        }

        [Fact]
        public void Role_that_was_taken_away_stops_working_at_once()
        {
            var stillSignedIn = As(Role.Accountant);
            Assert.Equal(9825, IncomeStore.Total(stillSignedIn));

            Database.Execute("update Users set Role = 'FrontDesk' where Id = @id", ("@id", stillSignedIn.Id));

            Assert.Equal(Refused, Assert.Throws<UserError>(() => IncomeStore.Total(stillSignedIn)).Message);
        }

        [Fact]
        public void Deleted_user_is_refused_everywhere()
        {
            var gone = As(Role.Dispatcher);
            UserStore.Delete(As(Role.Admin), gone.Id);

            Assert.All(AllowedFor.Keys, name =>
                Assert.StartsWith("Your account no longer exists", Call(name, gone).Message));
        }

        [Fact]
        public void Admin_cannot_remove_or_weaken_their_own_account()
        {
            var admin = As(Role.Admin);

            Assert.Throws<UserError>(() => UserStore.Delete(admin, admin.Id));
            Assert.Throws<UserError>(() => UserStore.Update(
                admin, admin.Id, new Account("admin", "0491570006", "", Today, Role.Accountant)));
            Assert.Contains("Admin", Column(UserStore.All(admin), "Role"));
        }

        [Theory]
        [InlineData("Admin", "Board Transports Customers Vehicles Products Income Users")]
        [InlineData("Dispatcher", "Board Transports Customers Vehicles Products")]
        [InlineData("FrontDesk", "Board Transports Customers Vehicles Products")]
        [InlineData("Accountant", "Board Transports Customers Vehicles Products Income")]
        public void Menu_shows_the_pages_of_the_role(string role, string pages) =>
            Open(role, app => Assert.Equal(
                pages.Split(' ').Concat(new[] { "Sign out" }).OrderBy(name => name),
                app.Buttons.Where(name => AllPages.Contains(name)).OrderBy(name => name)));

        [Theory]
        [InlineData("Admin", "Transports Customers Vehicles Products Users")]
        [InlineData("Dispatcher", "Transports Vehicles Products")]
        [InlineData("FrontDesk", "Customers")]
        [InlineData("Accountant", "")]
        public void Pages_that_a_role_only_reads_have_no_save_and_no_delete(string role, string canChange) =>
            Open(role, app =>
            {
                foreach (var page in new[] { "Transports", "Customers", "Vehicles", "Products" })
                {
                    app.Click(page);
                    app.OpenRow(app.Rows[0]);
                    var expected = canChange.Split(' ').Contains(page);
                    Assert.Equal(expected, app.Buttons.Contains("Save changes"));
                    Assert.Equal(expected, app.Buttons.Contains("Delete"));
                    Assert.Equal(expected, app.Buttons.Any(name => name.StartsWith("Add a ")));
                }
            });

        [Fact]
        public void Front_desk_sees_the_board_but_cannot_book() => Open("FrontDesk", app =>
        {
            Evidence.Screenshot(app, "board-front-desk");
            Assert.DoesNotContain(app.Buttons, name => name.StartsWith("Book"));
            app.Click(app.Buttons.Single(name => name.StartsWith("Brisbane to Cairns")));
            Assert.DoesNotContain("Save changes", app.Buttons);
        });

        private static readonly string[] AllPages =
        {
            "Board", "Transports", "Customers", "Vehicles", "Products", "Income", "Users", "Sign out",
        };

        private static void Open(string role, Action<AppWindow> test) =>
            AppWindow.Show(() => new MainWindow(As(Access.ParseRole(role)), Today), test);

        // The lock comes before the work, so empty values are enough to see if it opens.
        private static Exception Call(string name, User user)
        {
            var values = Methods[name].GetParameters().Skip(1).Select(parameter =>
                parameter.ParameterType == typeof(DateTime) ? Today
                : parameter.ParameterType == typeof(int) ? 1000000
                : parameter.ParameterType == typeof(string) ? "none" : (object)null);
            try
            {
                Methods[name].Invoke(null, new object[] { user }.Concat(values).ToArray());
                return null;
            }
            catch (TargetInvocationException error)
            {
                return error.InnerException;
            }
        }
    }
}
