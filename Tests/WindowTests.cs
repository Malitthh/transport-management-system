using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using e_Shift_ManagementSystem;
using e_Shift_ManagementSystem.Data;
using Xunit;

namespace eShift.Tests
{
    /// <summary>Opens the real windows, types into them and clicks their buttons.</summary>
    public class WindowTests : TestDatabase
    {
        private readonly List<string> _messages = new List<string>();

        public WindowTests() => Dialogs.Show = _messages.Add;

        [Theory]
        [InlineData(typeof(Login))]
        [InlineData(typeof(AdminLogin))]
        [InlineData(typeof(Customers))]
        [InlineData(typeof(CustomerDashboard))]
        [InlineData(typeof(Dashboard))]
        [InlineData(typeof(Products))]
        [InlineData(typeof(Vehicles))]
        [InlineData(typeof(Transport))]
        [InlineData(typeof(Users))]
        public void Window_opens(Type type) => OnScreen(() =>
        {
            Open((Form)Activator.CreateInstance(type));
            Evidence.Screenshot(Navigator.Current);
            Assert.Empty(_messages);
        });

        [Fact]
        public void Login_opens_the_customers_window() => OnScreen(() =>
        {
            Open(new Login());
            Type("UNameTb", "staff");
            Type("PasswordTb", "staff123");
            Click("LoginBtn");

            Assert.IsType<Customers>(Navigator.Current);
        });

        [Fact]
        public void Wrong_password_stays_on_login() => OnScreen(() =>
        {
            Open(new Login());
            Type("UNameTb", "staff");
            Type("PasswordTb", "wrong");
            Click("LoginBtn");

            Assert.IsType<Login>(Navigator.Current);
            Assert.Equal("Wrong user name or password", Assert.Single(_messages));
        });

        [Fact]
        public void Admin_login_opens_the_users_window() => OnScreen(() =>
        {
            Open(new AdminLogin());
            Type("PasswordTb", "admin123");
            Click("LoginBtn");

            Assert.IsType<Users>(Navigator.Current);
            Assert.DoesNotContain("Password", Columns("UserDGV"));
        });

        [Fact]
        public void Customer_can_be_added_changed_and_deleted() => OnScreen(() =>
        {
            Open(new Customers());
            Type("CustomerNameTb", "New Customer");
            Type("CustomerEmailTb", "new@example.com");
            Type("CustomerPhoneTb", "0110000004");
            Type("CustomerAddressTb", "4 Example Road");
            Choose("GenderCb", "Male");
            Choose("RatingCb", "3");
            Click("SaveBtn");
            Assert.Equal("New Customer", Cell("CustomerDGV", 3, "Name"));

            SelectRow("CustomerDGV", 3);
            Type("CustomerNameTb", "Changed Customer");
            Click("EditBtn");
            Assert.Equal("Changed Customer", Cell("CustomerDGV", 3, "Name"));

            SelectRow("CustomerDGV", 3);
            Click("DeleteBtn");
            Assert.Equal(3, Grid("CustomerDGV").RowCount);
            Assert.Equal(new[] { "Customer saved", "Customer updated", "Customer deleted" }, _messages);
        });

        [Fact]
        public void Product_can_be_added_changed_and_deleted() => OnScreen(() =>
        {
            Open(new Products());
            Type("ProductNameTb", "Lamp");
            Type("ProductIDTb", "P-004");
            Choose("ProductSizeCb", "Small");
            Type("ProductDescriptionTb", "Desk lamp");
            Click("SaveBtn");
            Assert.Equal("4", Find("PLbl").Text);

            SelectRow("ProductsDGV", 3);
            Choose("ProductSizeCb", "Medium");
            Click("EditBtn");
            Assert.Equal("Medium", Cell("ProductsDGV", 3, "Size"));

            SelectRow("ProductsDGV", 3);
            Click("DeleteBtn");
            Assert.Equal("3", Find("PLbl").Text);
        });

        [Fact]
        public void Same_licence_plate_is_refused() => OnScreen(() =>
        {
            Open(new Vehicles());
            SelectRow("VehicleDGV", 0);
            Click("SaveBtn");

            Assert.Equal("That name, code or licence plate is already used.", Assert.Single(_messages));
            Assert.Equal(3, Grid("VehicleDGV").RowCount);
        });

        [Fact]
        public void User_can_be_added_and_can_then_log_in() => OnScreen(() =>
        {
            Open(new Users());
            Type("UserNameTb", "newuser");
            Type("UserPhoneTb", "0110000011");
            Type("PasswordTb", "new-password");
            Click("SaveBtn");

            Assert.Equal("User saved", Assert.Single(_messages));
            Assert.True(UserStore.CanLogin("newuser", "new-password"));
        });

        [Fact]
        public void Transport_can_be_created_changed_and_deleted() => OnScreen(() =>
        {
            Open(new Transport());
            Choose("CusCb", "Sample Customer Two");
            Choose("VehiCb", "DEMO-1002");
            Choose("ProductCb", "Office chair");
            Type("PickupTb", "Galle");
            Type("DestinationTb", "Matara");
            Type("WeightTb", "20");
            Type("AmountTb", "5000");
            Click("SaveBtn");
            Assert.Equal("LKR 20,000", Find("SumIncomeLbl").Text);
            Assert.Equal(new[] { "DEMO-1003" }, Items("VehiCb")); // the booked one is no longer offered

            SelectRow("TransportDGV", 1);
            Assert.Equal("DEMO-1002", Find("VehiCb").Text);
            Type("AmountTb", "6000");
            Click("EditBtn");
            Assert.Equal("LKR 21,000", Find("SumIncomeLbl").Text);

            SelectRow("TransportDGV", 1);
            Click("DeleteBtn");
            Assert.Equal(new[] { "DEMO-1002", "DEMO-1003" }, Items("VehiCb"));
            Assert.Equal(new[] { "Transport created", "Transport updated", "Transport deleted" }, _messages);
        });

        [Fact]
        public void Transport_refuses_missing_and_wrong_values() => OnScreen(() =>
        {
            Open(new Transport());
            Click("SaveBtn");
            SelectRow("TransportDGV", 0);
            Type("WeightTb", "heavy");
            Click("EditBtn");

            Assert.Equal(new[] { "Missing information", "Weight must be a whole number above zero" }, _messages);
        });

        [Fact]
        public void Create_pdf_button_saves_the_report() => OnScreen(() =>
        {
            var path = Path.GetTempFileName();
            Dialogs.AskWhereToSave = _ => path;
            Open(new Dashboard());
            Click("PdfCreateBtn");

            Assert.StartsWith("Report saved", Assert.Single(_messages));
            Assert.True(new FileInfo(path).Length > 1000);
            File.Delete(path);
        });

        private static void Open(Form form) => Navigator.Go(form);

        private static Control Find(string name) => Navigator.Current.Controls.Find(name, searchAllChildren: true).Single();

        private static void Type(string name, string text) => Find(name).Text = text;

        private static void Click(string name) => ((Button)Find(name)).PerformClick();

        private static void Choose(string name, string item)
        {
            var box = (ComboBox)Find(name);
            box.SelectedIndex = box.FindStringExact(item);
            Assert.True(box.SelectedIndex >= 0, $"{name} has no choice called {item}");
        }

        private static string[] Items(string name)
        {
            var box = (ComboBox)Find(name);
            return box.Items.Cast<object>().Select(box.GetItemText).ToArray();
        }

        private static DataGridView Grid(string name) => (DataGridView)Find(name);

        private static object Cell(string grid, int row, string column) => Grid(grid).Rows[row].Cells[column].Value;

        private static IEnumerable<string> Columns(string grid) => Grid(grid).Columns.Cast<DataGridViewColumn>().Select(c => c.Name);

        /// <summary>Does what a click on the row does: selects it and raises the grid's CellClick event.</summary>
        private static void SelectRow(string name, int row)
        {
            var grid = Grid(name);
            grid.Rows[row].Selected = true;
            typeof(DataGridView)
                .GetMethod("OnCellClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(grid, new object[] { new DataGridViewCellEventArgs(0, row) });
        }

        /// <summary>Windows Forms needs a special kind of thread, which the test runner does not use by itself.</summary>
        private static void OnScreen(Action test)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    test();
                }
                catch (Exception error)
                {
                    failure = error;
                }
                finally
                {
                    Navigator.Current?.Dispose();
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null)
                ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
