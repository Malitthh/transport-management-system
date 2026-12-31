using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Haulday.Models;

namespace Haulday.Data
{
    internal static class VehicleStore
    {
        public static DataTable All(User user)
        {
            Access.Require(user, Permission.SeeWork);
            return Database.Query("select * from Vehicles order by Plate");
        }

        /// <summary>
        /// Ready vehicles without a job on these days. A transport never blocks its own vehicle, and still
        /// shows it when that vehicle went to repair afterwards.
        /// </summary>
        public static IReadOnlyList<Vehicle> FreeBetween(
            User user, DateTime pickup, DateTime delivery, int? exceptTransport = null)
        {
            Access.Require(user, Permission.SeeWork);
            return Read(Database.Query(
                @"select * from Vehicles
                  where (Condition = 'Ready' or Plate = (select Vehicle from Transports where Id = @except))
                    and not exists (
                      select 1 from Transports
                      where Vehicle = Plate and Pickup <= @delivery and Delivery >= @pickup and Id <> @except)
                  order by Plate",
                ("@pickup", pickup.Date), ("@delivery", delivery.Date), ("@except", exceptTransport ?? 0)));
        }

        public static void Add(User user, Vehicle vehicle)
        {
            Access.Require(user, Permission.ChangeFleet);
            Database.Execute(
                @"insert into Vehicles (Plate, Type, Fuel, Size, Year, Condition, Photo)
                  values (@plate, @type, @fuel, @size, @year, @condition, @photo)",
                Values(vehicle));
        }

        /// <summary>A vehicle with work ahead cannot go to repair: someone would be left waiting.</summary>
        public static void Update(User user, Vehicle vehicle, DateTime today)
        {
            Access.Require(user, Permission.ChangeFleet);
            var jobs = (int)Database.Value(
                "select count(*) from Transports where Vehicle = @plate and Delivery >= @today",
                ("@plate", vehicle.Plate), ("@today", today.Date));
            if (vehicle.Condition == Vehicle.InRepair && jobs > 0)
            {
                throw new UserError(
                    $"{vehicle.Plate} still has work ahead ({jobs}). Give it to another vehicle first.");
            }

            Database.Execute(
                @"update Vehicles set Type = @type, Fuel = @fuel, Size = @size, Year = @year,
                                      Condition = @condition, Photo = @photo
                  where Plate = @plate",
                Values(vehicle));
        }

        public static void Delete(User user, string plate)
        {
            Access.Require(user, Permission.ChangeFleet);
            Database.Execute("delete from Vehicles where Plate = @plate", ("@plate", plate));
        }

        public static IReadOnlyList<Vehicle> Read(DataTable table) => table.Rows.Cast<DataRow>()
            .Select(row => new Vehicle(
                (string)row["Plate"], (string)row["Type"], (string)row["Fuel"], (string)row["Size"],
                (int)row["Year"], (string)row["Condition"], (string)row["Photo"]))
            .ToList();

        private static (string, object)[] Values(Vehicle vehicle) => Database.Join(
            new (string, object)[0],
            ("@plate", vehicle.Plate), ("@type", vehicle.Type), ("@fuel", vehicle.Fuel),
            ("@size", vehicle.Size), ("@year", vehicle.Year), ("@condition", vehicle.Condition),
            ("@photo", vehicle.Photo));
    }
}
