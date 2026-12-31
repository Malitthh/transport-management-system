using System.Data;
using e_Shift_ManagementSystem.Models;

namespace e_Shift_ManagementSystem.Data
{
    internal static class VehicleStore
    {
        public static DataTable All() => Database.Query(
            @"select VPlate as Plate, VType as Type, VFuel as Fuel, VSize as Size, VYear as Year,
                     VAvailability as Available
              from VehicleTbl order by VPlate");

        /// <summary>Free vehicles, plus the one a transport already uses, so it stays a choice while editing.</summary>
        public static DataTable AvailableOr(string currentPlate) => Database.Query(
            @"select VPlate as Plate from VehicleTbl
              where VAvailability = 'Yes' or VPlate = @current order by VPlate",
            ("@current", currentPlate));

        public static void Add(Vehicle vehicle) => Database.Execute(
            @"insert into VehicleTbl (VPlate, VType, VFuel, VSize, VYear, VAvailability)
              values (@plate, @type, @fuel, @size, @year, @available)",
            Values(vehicle));

        public static void Update(Vehicle vehicle)
        {
            var rows = Database.Execute(
                @"update VehicleTbl set VType = @type, VFuel = @fuel, VSize = @size, VYear = @year,
                         VAvailability = @available
                  where VPlate = @plate",
                Values(vehicle));
            if (rows == 0)
                throw new UserError("There is no vehicle with that licence plate. Use Save to add it.");
        }

        public static void Delete(string plate)
        {
            var transports = (int)Database.Value(
                "select count(*) from TransportTbl where Vehicle = @plate", ("@plate", plate));
            if (transports > 0)
                throw new UserError("This vehicle is used by a transport. Delete or change the transport first.");
            Database.Execute("delete from VehicleTbl where VPlate = @plate", ("@plate", plate));
        }

        private static (string, object)[] Values(Vehicle vehicle) => Database.Join(
            new (string, object)[0],
            ("@plate", vehicle.Plate), ("@type", vehicle.Type), ("@fuel", vehicle.Fuel),
            ("@size", vehicle.Size), ("@year", vehicle.Year), ("@available", vehicle.Available));
    }
}
