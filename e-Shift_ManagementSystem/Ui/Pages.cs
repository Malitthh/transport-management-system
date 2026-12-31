using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using e_Shift_ManagementSystem.Data;
using e_Shift_ManagementSystem.Models;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>The pages with records. Each one only says what is different about it.</summary>
    internal static class Pages
    {
        private static readonly string[] Sizes = { "Small", "Medium", "Large" };

        public static RecordPage Customers()
        {
            var name = Field.Line("Name", "Name");
            var email = Field.Line("E-mail", "Email");
            var phone = Field.Line("Phone", "Phone");
            var address = Field.Line("Address", "Address");
            var born = Field.Day("Date of birth", "Dob");
            var joined = Field.Day("Customer since", "Joined");
            var gender = Field.Choice("Gender", "Gender", "Female", "Male");
            var rating = Field.Choice("Rating (5 is best)", "Rating", "1", "2", "3", "4", "5");
            Pair(born, joined);
            Pair(gender, rating);
            Customer Read() => new Customer(
                name.Text, phone.Text, address.Text, born.Date, joined.Date, gender.Text, rating.Number, email.Text);

            return new RecordPage(new RecordSetup
            {
                Title = "Customers",
                Thing = "customer",
                Columns = new[] { "Name", "Phone", "Email", "Rating" },
                Fields = new[] { name, email, phone, address, born, joined, gender, rating },
                Load = CustomerStore.All,
                Add = () => CustomerStore.Add(Read()),
                Update = id => CustomerStore.Update((int)id, Read()),
                Delete = id => CustomerStore.Delete((int)id),
            });
        }

        public static RecordPage Products()
        {
            var name = Field.Line("Name", "Name");
            var code = Field.Line("Code", "Code");
            var size = Field.Choice("Size", "Size", Sizes);
            var description = Field.Line("Description", "Description");
            Pair(code, size);
            Product Read() => new Product(name.Text, code.Text, size.Text, description.Text);

            return new RecordPage(new RecordSetup
            {
                Title = "Products",
                Thing = "product",
                Columns = new[] { "Name", "Code", "Size", "Description" },
                Fields = new[] { name, code, size, description },
                Load = ProductStore.All,
                Add = () => ProductStore.Add(Read()),
                Update = id => ProductStore.Update((int)id, Read()),
                Delete = id => ProductStore.Delete((int)id),
            });
        }

        public static RecordPage Vehicles()
        {
            const int oldestYear = 1990;
            var years = Enumerable.Range(oldestYear, DateTime.Today.Year - oldestYear + 1).Reverse();
            var plate = Field.Line("Licence plate", "Plate");
            var type = Field.Choice("Type", "Type", "Van", "Small Truck", "Lorry");
            var fuel = Field.Choice("Fuel", "Fuel", "Petrol", "Diesel");
            var size = Field.Choice("Carriage size", "Size", Sizes);
            var year = Field.Choice("Year", "Year", years.Select(y => y.ToString()).ToArray());
            var available = Field.Choice("Available", "Available", "Yes", "No");
            plate.Fixed = true;
            Pair(type, fuel);
            Pair(size, year);
            Vehicle Read() =>
                new Vehicle(plate.Text, type.Text, fuel.Text, size.Text, year.Number, available.Text);

            return new RecordPage(new RecordSetup
            {
                Title = "Vehicles",
                Thing = "vehicle",
                IdColumn = "Plate",
                Columns = new[] { "Plate", "Type", "Size", "Year", "Available" },
                Fields = new[] { plate, type, fuel, size, year, available },
                Load = VehicleStore.All,
                Add = () => VehicleStore.Add(Read()),
                Update = id => VehicleStore.Update(Read()),
                Delete = id => VehicleStore.Delete((string)id),
            });
        }

        public static RecordPage Transports()
        {
            var customer = Field.ChoiceFrom("Customer", "Customer", _ => Names(CustomerStore.All(), "Name"));
            var product = Field.ChoiceFrom("Product", "Product", _ => Names(ProductStore.All(), "Name"));
            var vehicle = Field.ChoiceFrom(
                "Free vehicle", "Vehicle", current => Names(VehicleStore.AvailableOr(current), "Plate"));
            var from = Field.Line("From", "From");
            var to = Field.Line("To", "To");
            var pickup = Field.Day("Pickup", "Pickup");
            var delivery = Field.Day("Delivery", "Delivery");
            var weight = Field.Line("Weight (kg)", "Weight");
            var amount = Field.Line("Amount (LKR)", "Amount");
            Pair(from, to);
            Pair(pickup, delivery);
            Pair(weight, amount);
            TransportOrder Read() => new TransportOrder(
                customer.Text, vehicle.Text, product.Text, pickup.Date, delivery.Date,
                from.Text, to.Text, weight.Number, amount.Number);

            return new RecordPage(new RecordSetup
            {
                Title = "Transports",
                Thing = "transport",
                Columns = new[] { "Customer", "Vehicle", "Product", "Pickup", "To", "Amount" },
                Fields = new[] { customer, product, vehicle, from, to, pickup, delivery, weight, amount },
                Load = TransportStore.All,
                Add = () => TransportStore.Add(Read()),
                Update = id => TransportStore.Update((int)id, Read()),
                Delete = id => TransportStore.Delete((int)id),
            });
        }

        public static RecordPage Users()
        {
            var name = Field.Line("User name", "Name");
            var phone = Field.Line("Phone", "Phone");
            var password = Field.Secret("Password");
            var joined = Field.Day("Joined", "Joined");
            password.KeepWhenEmpty = true;

            return new RecordPage(new RecordSetup
            {
                Title = "Users",
                Thing = "user",
                Columns = new[] { "Name", "Phone", "Joined" },
                Fields = new[] { name, phone, password, joined },
                Load = UserStore.All,
                Add = () => UserStore.Add(name.Text, phone.Text, password.Input.Text, joined.Date),
                Update = id => UserStore.Update((int)id, name.Text, phone.Text, password.Input.Text, joined.Date),
                Delete = id => UserStore.Delete((int)id),
            });
        }

        private static void Pair(Field left, Field right) => left.Half = right.Half = true;

        private static IEnumerable<string> Names(DataTable table, string column) =>
            table.Rows.Cast<DataRow>().Select(row => (string)row[column]).ToList();
    }
}
