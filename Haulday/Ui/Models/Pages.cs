using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Haulday.Data;
using Haulday.Models;

namespace Haulday.Ui.Models
{
    /// <summary>The pages with records. Each one only says what is different about it.</summary>
    internal static class Pages
    {
        private static readonly object[] Sizes = { "Small", "Medium", "Large" };

        private static readonly object[] VehiclePhotos =
        {
            "White van", "White van with windows", "White box truck", "Box truck with a red cab",
            "White semi-trailer", "Red semi-trailer",
        };

        public static RecordPage Customers(User user)
        {
            var name = new TextField("Name", "Name");
            var email = new TextField("E-mail", "Email");
            var phone = new TextField("Phone", "Phone");
            var address = new TextField("Address", "Address");
            var born = new DayField("Date of birth", "Born");
            var joined = new DayField("Customer since", "Joined");
            var gender = new ChoiceField("Gender", "Gender", "Female", "Male", "Other");
            var rating = new ChoiceField("Rating, 5 is best", "Rating", 1, 2, 3, 4, 5);
            SideBySide(born, joined, gender, rating);
            Customer Read() => new Customer(
                name.Words, phone.Words, address.Words, born.Date, joined.Date, (string)gender.Id, (int)rating.Id,
                email.Words);

            return new RecordPage(new RecordSetup
            {
                Title = "Customers",
                Thing = "customer",
                SearchHint = "Search by name, address or phone",
                CanChange = user.Can(Permission.ChangeCustomers),
                Fields = new Field[] { name, email, phone, address, born, joined, gender, rating },
                Load = () => CustomerStore.All(user),
                Line = row => new RecordLine(row["Id"], row, (string)row["Name"], (string)row["Address"],
                    (string)row["Phone"], Tone.Plain, $"Rated {row["Rating"]} of 5"),
                Add = () => CustomerStore.Add(user, Read()),
                Update = id => CustomerStore.Update(user, (int)id, Read()),
                Delete = id => CustomerStore.Delete(user, (int)id),
            });
        }

        public static RecordPage Products(User user)
        {
            var name = new TextField("Name", "Name");
            var code = new TextField("Code", "Code");
            var size = new ChoiceField("Size", "Size", Sizes);
            var description = new TextField("Description", "Description");
            SideBySide(code, size);
            Product Read() => new Product(name.Words, code.Words, (string)size.Id, description.Words);

            return new RecordPage(new RecordSetup
            {
                Title = "Products",
                Thing = "product",
                SearchHint = "Search by name, code or size",
                CanChange = user.Can(Permission.ChangeFleet),
                Fields = new Field[] { name, code, size, description },
                Load = () => ProductStore.All(user),
                Line = row => new RecordLine(row["Id"], row, (string)row["Name"], (string)row["Description"],
                    (string)row["Code"], Tone.Plain, (string)row["Size"]),
                Add = () => ProductStore.Add(user, Read()),
                Update = id => ProductStore.Update(user, (int)id, Read()),
                Delete = id => ProductStore.Delete(user, (int)id),
            });
        }

        public static RecordPage Vehicles(User user, DateTime today)
        {
            const int oldestYear = 1990;
            var years = Enumerable.Range(oldestYear, today.Year - oldestYear + 1).Reverse().Cast<object>();
            var plate = new TextField("Licence plate", "Plate") { IsFixed = true };
            var type = new ChoiceField("Type", "Type", "Van", "Box truck", "Semi-trailer");
            var fuel = new ChoiceField("Fuel", "Fuel", "Petrol", "Diesel", "Electric");
            var size = new ChoiceField("Carries up to", "Size", Sizes);
            var year = new ChoiceField("Year", "Year", years.ToArray());
            var condition = new ChoiceField("Condition", "Condition", Vehicle.Ready, Vehicle.InRepair);
            var photo = new ChoiceField("Photo", "Photo", VehiclePhotos);
            SideBySide(type, fuel, size, year);
            ISet<string> free = null;
            Vehicle Read() => new Vehicle(
                plate.Words, (string)type.Id, (string)fuel.Id, (string)size.Id, (int)year.Id, (string)condition.Id,
                (string)photo.Id);

            return new RecordPage(new RecordSetup
            {
                Title = "Vehicles",
                Thing = "vehicle",
                SearchHint = "Search by plate, type or fuel",
                CanChange = user.Can(Permission.ChangeFleet),
                Fields = new Field[] { plate, type, fuel, size, year, condition, photo },
                Load = () =>
                {
                    free = new HashSet<string>(VehicleStore.FreeBetween(user, today, today).Select(v => v.Plate));
                    return VehicleStore.All(user);
                },
                Line = row => VehicleLine(row, free),
                Add = () => VehicleStore.Add(user, Read()),
                Update = id => VehicleStore.Update(user, Read(), today),
                Delete = id => VehicleStore.Delete(user, (string)id),
            });
        }

        public static RecordPage Transports(User user, DateTime today)
        {
            object current = null;
            var customer = new ChoiceField("Customer", "CustomerId", () => Choices(CustomerStore.All(user), "Phone"));
            var product = new ChoiceField("Product", "ProductId", () => Choices(ProductStore.All(user), "Size"));
            var pickup = new DayField("Pickup", "Pickup");
            var delivery = new DayField("Delivery", "Delivery");
            var vehicle = new ChoiceField("Free vehicle", "Vehicle", FreeVehicles)
            {
                NothingText = "Choose the days first",
            };
            var from = new TextField("From", "FromPlace");
            var to = new TextField("To", "ToPlace");
            var weight = new TextField("Weight in kg", "Weight");
            var amount = new TextField("Price in $", "Amount");
            SideBySide(pickup, delivery, from, to, weight, amount);

            IEnumerable<Choice> FreeVehicles() => pickup.IsEmpty || delivery.IsEmpty
                ? new Choice[0]
                : VehicleStore.FreeBetween(user, pickup.Date, delivery.Date, (int?)current)
                    .Select(vehicle => new Choice(
                        vehicle.Plate, vehicle.Plate + $", {vehicle.Type}, {vehicle.Size}".ToLowerInvariant()));

            void DaysChanged()
            {
                vehicle.NothingText = pickup.IsEmpty || delivery.IsEmpty
                    ? "Choose the days first"
                    : "No vehicle is free on those days";
                vehicle.Refresh();
            }

            pickup.PropertyChanged += (sender, e) =>
            {
                // Moving the pickup past the delivery almost always means the whole trip moves.
                if (!pickup.IsEmpty && !delivery.IsEmpty && delivery.Date < pickup.Date)
                    delivery.Day = pickup.Date;
                DaysChanged();
            };
            delivery.PropertyChanged += (sender, e) => DaysChanged();
            TransportOrder Read() => new TransportOrder(
                (int)customer.Id, (int)product.Id, (string)vehicle.Id, pickup.Date, delivery.Date,
                from.Words, to.Words, weight.Number, amount.Number);

            return new RecordPage(new RecordSetup
            {
                Title = "Transports",
                Thing = "transport",
                SearchHint = "Search by place, customer or vehicle",
                CanChange = user.Can(Permission.ChangeTransports),
                Fields = new Field[] { customer, product, pickup, delivery, vehicle, from, to, weight, amount },
                Load = () => TransportStore.All(user),
                Line = row => TransportLine(row, today),
                Opening = id => current = id,
                Add = () => TransportStore.Add(user, Read()),
                Update = id => TransportStore.Update(user, (int)id, Read()),
                Delete = id => TransportStore.Delete(user, (int)id),
            });
        }

        /// <summary>A new transport that already knows the vehicle and the day.</summary>
        public static RecordPage BookTransport(User user, DateTime today, string plate, DateTime day)
        {
            var page = Transports(user, today);
            page.Fields.OfType<DayField>().ToList().ForEach(field => field.Day = day);
            page.Fields.Single(field => field.Column == "Vehicle").Show(plate);
            return page;
        }

        public static RecordPage Users(User user)
        {
            var name = new TextField("User name", "Name");
            var phone = new TextField("Phone", "Phone");
            var password = new SecretField("Password") { KeepsWhenEmpty = true };
            var joined = new DayField("Joined", "Joined");
            var role = new ChoiceField(
                "Role", "Role", () => Roles.All.Select(r => new Choice(r.ToString(), Roles.NameOf(r))));
            Account Read() => new Account(
                name.Words, phone.Words, password.Text, joined.Date, Access.ParseRole(role.Id));

            return new RecordPage(new RecordSetup
            {
                Title = "Users",
                Thing = "user",
                SearchHint = "Search by name or role",
                CanChange = user.Can(Permission.ManageUsers),
                Fields = new Field[] { name, role, phone, password, joined },
                Load = () => UserStore.All(user),
                Line = row => new RecordLine(row["Id"], row, (string)row["Name"],
                    Roles.NameOf(Access.ParseRole(row["Role"])), (string)row["Phone"], Tone.Plain,
                    $"Joined {row["Joined"]:d MMM yyyy}"),
                Add = () => UserStore.Add(user, Read()),
                Update = id => UserStore.Update(user, (int)id, Read()),
                Delete = id => UserStore.Delete(user, (int)id),
            });
        }

        private static RecordLine TransportLine(DataRow row, DateTime today)
        {
            var (pickup, delivery) = ((DateTime)row["Pickup"], (DateTime)row["Delivery"]);
            var product = row["Product"].ToString().ToLowerInvariant();
            var state = Trip.StateOn(pickup, delivery, today);
            return new RecordLine(row["Id"], row, $"{row["FromPlace"]} to {row["ToPlace"]}",
                $"{Trip.DaysOf(pickup, delivery)}, {row["Customer"]}, {product}",
                Trip.NameOf(state), ToneOf(state), $"{row["Vehicle"]}, ${row["Amount"]:N0}");
        }

        private static RecordLine VehicleLine(DataRow row, ISet<string> free)
        {
            var plate = (string)row["Plate"];
            var (status, tone) = (string)row["Condition"] == Vehicle.InRepair ? (Vehicle.InRepair, Tone.Quiet)
                : free.Contains(plate) ? ("Free today", Tone.Good)
                : (Trip.NameOf(TripState.OnTheRoad), Tone.Active);
            return new RecordLine(
                plate, row, plate, $"{row["Type"]}, {row["Fuel"].ToString().ToLowerInvariant()}, {row["Year"]}",
                status, tone, $"Carries {row["Size"].ToString().ToLowerInvariant()}", PhotoOf((string)row["Photo"]));
        }

        public static string PhotoOf(string name) =>
            $"pack://application:,,,/Haulday;component/Ui/Photos/{name}.jpg";

        public static Tone ToneOf(TripState state) =>
            state == TripState.OnTheRoad ? Tone.Active : state == TripState.Planned ? Tone.Waiting : Tone.Quiet;

        // Two people can have the same name, so the second column is shown as well.
        private static IEnumerable<Choice> Choices(DataTable table, string more) => table.Rows.Cast<DataRow>()
            .Select(row => new Choice(row["Id"], $"{row["Name"]}, {row[more].ToString().ToLowerInvariant()}"));

        private static void SideBySide(params Field[] fields) => fields.ToList().ForEach(field => field.IsHalf = true);
    }
}
