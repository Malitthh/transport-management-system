using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Haulday.Models;

namespace Haulday.Data
{
    /// <summary>Bookings. A vehicle does one job at a time, counted in whole days.</summary>
    internal static class TransportStore
    {
        private const string TripColumns =
            @"select t.Id, t.Vehicle, t.Pickup, t.Delivery, t.FromPlace, t.ToPlace,
                     c.Name as Customer, p.Name as Product
              from Transports t join Customers c on c.Id = t.CustomerId join Products p on p.Id = t.ProductId ";

        public static DataTable All(User user)
        {
            Access.Require(user, Permission.SeeWork);
            return Database.Query(
                @"select t.*, c.Name as Customer, p.Name as Product
                  from Transports t join Customers c on c.Id = t.CustomerId join Products p on p.Id = t.ProductId
                  order by t.Pickup desc, t.Id desc");
        }

        /// <summary>Every vehicle, and each trip that touches the week, also when it started earlier.</summary>
        public static WeekPlan InWeek(User user, DateTime monday) => new WeekPlan(
            VehicleStore.Read(VehicleStore.All(user)),
            Trips(TripColumns + "where t.Pickup < @end and t.Delivery >= @start order by t.Pickup",
                ("@start", monday.Date), ("@end", monday.Date.AddDays(Week.Days))));

        public static IReadOnlyList<Trip> LeavingAfter(User user, DateTime today, int count)
        {
            Access.Require(user, Permission.SeeWork);
            return Trips(TripColumns + "where t.Pickup > @today order by t.Pickup, t.Id", ("@today", today.Date))
                .Take(count).ToList();
        }

        public static void Add(User user, TransportOrder order)
        {
            Access.Require(user, Permission.ChangeTransports);
            CheckSize(order);
            Database.InTransaction(run =>
            {
                Reserve(run, order, id: 0);
                run(@"insert into Transports (CustomerId, ProductId, Vehicle, Pickup, Delivery,
                                              FromPlace, ToPlace, Weight, Amount)
                      values (@customer, @product, @vehicle, @pickup, @delivery, @from, @to, @weight, @amount)",
                    Values(order));
            });
        }

        public static void Update(User user, int id, TransportOrder order)
        {
            Access.Require(user, Permission.ChangeTransports);
            CheckSize(order);
            Database.InTransaction(run =>
            {
                Reserve(run, order, id);
                var rows = run(
                    @"update Transports set CustomerId = @customer, ProductId = @product, Vehicle = @vehicle,
                             Pickup = @pickup, Delivery = @delivery, FromPlace = @from, ToPlace = @to,
                             Weight = @weight, Amount = @amount
                      where Id = @id",
                    Values(order, ("@id", id)));
                if (rows == 0)
                    throw new UserError("That transport no longer exists.");
            });
        }

        public static void Delete(User user, int id)
        {
            Access.Require(user, Permission.ChangeTransports);
            Database.Execute("delete from Transports where Id = @id", ("@id", id));
        }

        // Writing to the vehicle's row locks it until the booking is saved. A second desk that books the same
        // vehicle at the same moment has to wait here, and then sees the first booking.
        private static void Reserve(Database.Runner run, TransportOrder order, int id)
        {
            var values = new (string, object)[]
            {
                ("@plate", order.Vehicle), ("@pickup", order.Pickup), ("@delivery", order.Delivery), ("@id", id),
            };
            var ready = run(
                @"update Vehicles set Plate = Plate where Plate = @plate and (Condition = 'Ready' or exists (
                      select 1 from Transports where Id = @id and Vehicle = @plate))",
                values);
            if (ready == 0)
                throw new UserError($"{order.Vehicle} is in repair.");
            var free = run(
                @"update Vehicles set Plate = Plate where Plate = @plate and not exists (
                      select 1 from Transports
                      where Vehicle = @plate and Pickup <= @delivery and Delivery >= @pickup and Id <> @id)",
                values);
            if (free == 0)
                throw new UserError($"{order.Vehicle} already has a job on those days.");
        }

        private static void CheckSize(TransportOrder order)
        {
            var product = Database.Query(
                "select Name, Size from Products where Id = @id", ("@id", order.ProductId)).Rows[0];
            var vehicle = (string)Database.Value(
                "select Size from Vehicles where Plate = @plate", ("@plate", order.Vehicle));
            if (!Rules.Fits((string)product["Size"], vehicle))
                throw new UserError($"{product["Name"]} ({product["Size"]}) does not fit in a {vehicle} vehicle.");
        }

        private static IReadOnlyList<Trip> Trips(string sql, params (string, object)[] values) =>
            Database.Query(sql, values).Rows.Cast<DataRow>()
                .Select(row => new Trip(
                    (int)row["Id"], (string)row["Vehicle"], (DateTime)row["Pickup"], (DateTime)row["Delivery"],
                    (string)row["FromPlace"], (string)row["ToPlace"], (string)row["Customer"], (string)row["Product"]))
                .ToList();

        private static (string, object)[] Values(TransportOrder order, params (string, object)[] more) =>
            Database.Join(more,
                ("@customer", order.CustomerId), ("@product", order.ProductId), ("@vehicle", order.Vehicle),
                ("@pickup", order.Pickup), ("@delivery", order.Delivery), ("@from", order.From),
                ("@to", order.To), ("@weight", order.Weight), ("@amount", order.Amount));
    }
}
