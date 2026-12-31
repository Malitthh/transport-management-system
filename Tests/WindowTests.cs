using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;
using e_Shift_ManagementSystem.Ui;
using eShift.Tests.Support;
using Xunit;

namespace eShift.Tests
{
    /// <summary>Opens the real windows, types into them and clicks their buttons.</summary>
    public class WindowTests : TestDatabase
    {
        private const double ReadableContrast = 4.5;

        public WindowTests() => Dialogs.Confirm = _ => true;

        public override void Dispose()
        {
            Theme.Scale = 1;
            base.Dispose();
        }

        [Fact]
        [Trait("Risk", "R1")]
        public void Sign_in_refuses_a_wrong_password_and_accepts_the_right_one() =>
            AppWindow.Show(() => new LoginWindow(), app =>
            {
                Evidence.Screenshot(app.Window, "sign-in");
                app.Type("User name", "staff");
                app.Type("Password", "wrong");
                app.Click("Sign in");
                Assert.Equal("Wrong user name or password", app.Status);
                Assert.Equal("", app.Value("Password"));

                app.Type("Password", "staff123");
                app.Click("Sign in");
                Assert.Equal("staff", ((LoginWindow)app.Window).SignedIn.Name);
            });

        [Fact]
        [Trait("Risk", "R1")]
        public void Staff_do_not_see_admin_pages_or_money() => AppWindow.AsStaff("Dashboard", app =>
        {
            Evidence.Screenshot(app.Window, "staff-dashboard");
            Assert.Equal(new[] { "Customers", "Dashboard", "Sign out" }, app.Buttons);
            Assert.DoesNotContain("Income", app.All<Panel>().Select(card => card.AccessibleName));
        });

        [Theory]
        [Trait("Risk", "R6")]
        [InlineData("Dashboard", true)]
        [InlineData("Transports", true)]
        [InlineData("Vehicles", true)]
        [InlineData("Products", true)]
        [InlineData("Users", true)]
        [InlineData("Customers", false)]
        public void Every_page_opens_and_fits_the_smallest_window(string page, bool isAdmin) =>
            AppWindow.SignedInAs("tester", isAdmin, app =>
            {
                app.Click(page);
                Evidence.Screenshot(app.Window, page.ToLowerInvariant());

                app.Window.Size = app.Window.MinimumSize;
                Application.DoEvents();
                Evidence.Screenshot(app.Window, page.ToLowerInvariant() + "-smallest");
                var mustFit = app.All<Control>().Where(control => control is Button || control is TextBox
                    || control is ComboBox || control is DateTimePicker);
                Assert.All(mustFit, control => Assert.True(IsWhole(control), control.AccessibleName));
            });

        [Fact]
        [Trait("Risk", "R6")]
        public void Text_and_buttons_grow_with_the_screen_setting()
        {
            var normal = HeightOfSaveButton();
            Theme.Scale = 1.25f;

            Assert.Equal(1.25, (double)HeightOfSaveButton() / normal, precision: 1);
        }

        [Fact]
        [Trait("Risk", "R6")]
        public void Text_is_readable_on_its_background()
        {
            var pairs = new[]
            {
                (Theme.Ink, Theme.Surface), (Theme.Ink, Theme.Page), (Theme.Ink, Theme.Selected),
                (Theme.Muted, Theme.Surface), (Theme.Muted, Theme.Page), (Theme.OnAccent, Theme.Accent),
                (Theme.OnSidebar, Theme.Sidebar), (Theme.OnSidebar, Theme.SidebarSelected),
                (Theme.Good, Theme.Surface), (Theme.Good, Theme.Page), (Theme.Bad, Theme.Surface),
            };

            Assert.All(pairs, pair => Assert.True(Contrast(pair.Item1, pair.Item2) >= ReadableContrast, $"{pair}"));
        }

        [Fact]
        [Trait("Risk", "R4")]
        public void Customer_can_be_added_changed_and_deleted() => AppWindow.AsStaff("Customers", app =>
        {
            app.Type("Name", "New Customer");
            app.Type("E-mail", "new@example.com");
            app.Type("Phone", "0110000004");
            app.Type("Address", "4 Example Road");
            app.Pick("Date of birth", new DateTime(1995, 2, 28));
            app.Choose("Gender", "Male");
            app.Choose("Rating (5 is best)", "3");
            app.Click("Save customer");
            Assert.Equal("The customer was saved.", app.Status);

            app.OpenRow("New Customer");
            Assert.Equal("4 Example Road", app.Value("Address"));
            app.Type("Name", "Changed Customer");
            app.Click("Save changes");
            Assert.Contains("Changed Customer", app.Column("Name"));
            Assert.DoesNotContain("New Customer", app.Column("Name"));

            app.OpenRow("Changed Customer");
            app.Click("Delete");
            Assert.Equal("The customer was deleted.", app.Status);
            Assert.Equal("3", Summary.Customers);
        });

        [Fact]
        [Trait("Risk", "R4")]
        public void Forgotten_fields_are_named_and_nothing_is_lost() => AppWindow.AsStaff("Customers", app =>
        {
            app.Type("Name", "Half Filled");
            app.Click("Save customer");

            Assert.Equal("Please fill in: e-mail, phone, address, gender, rating (5 is best)", app.Status);
            Assert.Equal("Half Filled", app.Value("Name"));
            Assert.Equal("3", Summary.Customers);
        });

        [Fact]
        [Trait("Risk", "R7")]
        public void Page_starts_with_an_empty_form_so_nothing_is_overwritten() =>
            AppWindow.AsStaff("Customers", app =>
            {
                Assert.Empty(app.Table.SelectedRows);
                Assert.Equal("", app.Value("Name"));
                Assert.Contains("Save customer", app.Buttons);
            });

        [Fact]
        [Trait("Risk", "R7")]
        public void Delete_asks_first() => AppWindow.AsAdmin("Products", app =>
        {
            Dialogs.Confirm = _ => false;
            app.OpenRow("Office chair");
            app.Click("Delete");

            Assert.Equal("3", Summary.Products);
        });

        [Theory]
        [Trait("Risk", "R6")]
        [InlineData("chair", new[] { "Office chair" })]
        [InlineData("LARGE", new[] { "Dining table" })]
        [InlineData("50% [new] 'x'", new string[0])]
        [InlineData("", new[] { "Dining table", "Office chair", "Box of books" })]
        public void Search_looks_in_every_column(string words, string[] expected) =>
            AppWindow.AsAdmin("Products", app =>
            {
                app.Type("Search", words);

                Assert.Equal(expected, app.Column("Name"));
            });

        [Fact]
        [Trait("Risk", "R2")]
        public void Licence_plate_is_unique_and_cannot_change() => AppWindow.AsAdmin("Vehicles", app =>
        {
            app.OpenRow("DEMO-1001");
            Assert.False(app.CanChange("Licence plate"));

            app.Click("New");
            app.Type("Licence plate", "DEMO-1001");
            app.Choose("Type", "Van");
            app.Choose("Fuel", "Petrol");
            app.Choose("Carriage size", "Small");
            app.Choose("Year", "2024");
            app.Choose("Available", "Yes");
            app.Click("Save vehicle");
            Assert.Equal("That name, code or licence plate is already used.", app.Status);
            Assert.Equal("3", Summary.Vehicles);
        });

        [Fact]
        [Trait("Risk", "R1")]
        public void New_user_can_sign_in_and_no_password_is_shown() => AppWindow.AsAdmin("Users", app =>
        {
            app.Type("User name", "newuser");
            app.Type("Phone", "0110000011");
            app.Type("Password", "new-password");
            app.Click("Save user");

            Assert.NotNull(UserStore.Login("newuser", "new-password"));
            app.OpenRow("newuser");
            Assert.Equal("", app.Value("Password"));
            Assert.DoesNotContain(
                app.Table.Columns.Cast<DataGridViewColumn>(), column => column.Name.Contains("Password"));
        });

        [Fact]
        [Trait("Risk", "R2")]
        public void Transport_from_order_to_free_vehicle_again() => AppWindow.AsAdmin("Transports", app =>
        {
            app.Choose("Customer", "Sample Customer Two");
            app.Choose("Product", "Office chair");
            app.Choose("Free vehicle", "DEMO-1002");
            app.Type("From", "Galle");
            app.Type("To", "Matara");
            app.Type("Weight (kg)", "20");
            app.Type("Amount (LKR)", "5000");
            app.Click("Save transport");
            Assert.Equal("The transport was saved.", app.Status);
            Assert.Equal(new[] { "DEMO-1003" }, app.Choices("Free vehicle")); // the booked one is gone

            app.OpenRow("Matara");
            Assert.Equal("DEMO-1002", app.Value("Free vehicle"));
            app.Type("Amount (LKR)", "6000");
            app.Click("Save changes");
            Assert.Equal("LKR 21,000", Summary.Income);

            app.OpenRow("Matara");
            app.Click("Delete");
            Assert.Equal(new[] { "DEMO-1002", "DEMO-1003" }, app.Choices("Free vehicle"));
        });

        [Fact]
        [Trait("Risk", "R3")]
        public void Impossible_transport_is_explained() => AppWindow.AsAdmin("Transports", app =>
        {
            app.OpenRow("Kandy");
            app.Type("Weight (kg)", "heavy");
            app.Click("Save changes");

            Assert.Equal("Weight must be a whole number above zero", app.Status);
        });

        [Fact]
        [Trait("Risk", "R5")]
        public void Dashboard_shows_the_totals_and_saves_the_report() => AppWindow.AsAdmin("Dashboard", app =>
        {
            Assert.Equal("LKR 15,000", app.Card("Income"));
            Assert.Equal("2 of 3", app.Card("Free vehicles"));
            Assert.Equal("Sample Customer One", app.Card("Best customer"));

            var path = Path.GetTempFileName();
            Dialogs.AskWhereToSave = _ => path;
            app.Click("Create PDF");
            Assert.Equal("Report saved to " + path, app.Status);
            Assert.StartsWith("%PDF", File.ReadAllText(path));
            File.Delete(path);
        });

        [Fact]
        [Trait("Risk", "R5")]
        public void Report_that_cannot_be_saved_says_so() => AppWindow.AsAdmin("Dashboard", app =>
        {
            Dialogs.AskWhereToSave = _ => Path.Combine(Path.GetTempPath(), "no-such-folder", "report.pdf");
            app.Click("Create PDF");

            Assert.StartsWith("The report was not saved.", app.Status);
        });

        // A control is cut off when it is outside any of the panels around it, not only outside the window.
        private static bool IsWhole(Control control)
        {
            var area = control.RectangleToScreen(control.ClientRectangle);
            for (var around = control.Parent; around != null; around = around.Parent)
            {
                if (!around.RectangleToScreen(around.ClientRectangle).Contains(area))
                    return false;
            }
            return true;
        }

        private static int HeightOfSaveButton()
        {
            var height = 0;
            AppWindow.AsAdmin("Products", app =>
            {
                height = app.All<Button>().Single(button => button.Text == "Save product").Height;
                Evidence.Screenshot(app.Window, $"products-{Theme.Scale:P0}".Replace(" ", ""));
            });
            return height;
        }

        // The formula of the web accessibility guidelines (WCAG 2.2, 1.4.3).
        private static double Contrast(Color one, Color two)
        {
            var light = new[] { Luminance(one), Luminance(two) }.OrderByDescending(value => value).ToArray();
            return (light[0] + 0.05) / (light[1] + 0.05);
        }

        private static double Luminance(Color color)
        {
            double Part(byte value)
            {
                var part = value / 255.0;
                return part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Part(color.R) + 0.7152 * Part(color.G) + 0.0722 * Part(color.B);
        }
    }
}
