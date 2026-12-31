using System.Data;

namespace e_Shift_ManagementSystem.Data
{
    internal static class VehicleStore
    {
        public static DataTable All() => Database.Query(
            @"select VPlate as Plate, VType as Type, VFuel as Fuel, VSize as Size, VYear as Year, VAvailability as Available
              from VehicleTbl order by VPlate");

        /// <summary>Free vehicles, plus the one a transport already uses, so it can stay chosen while editing.</summary>
        public static DataTable AvailableOr(string currentPlate) => Database.Query(
            "select VPlate as Plate from VehicleTbl where VAvailability = 'Yes' or VPlate = @current order by VPlate",
            ("@current", currentPlate));

        public static void Add(string plate, string type, string fuel, string size, int year, string available) => Database.Execute(
            @"insert into VehicleTbl (VPlate, VType, VFuel, VSize, VYear, VAvailability)
              values (@plate, @type, @fuel, @size, @year, @available)",
            ("@plate", plate), ("@type", type), ("@fuel", fuel), ("@size", size), ("@year", year), ("@available", available));

        public static void Update(string plate, string type, string fuel, string size, int year, string available)
        {
            var rows = Database.Execute(
                @"update VehicleTbl set VType = @type, VFuel = @fuel, VSize = @size, VYear = @year, VAvailability = @available
                  where VPlate = @plate",
                ("@plate", plate), ("@type", type), ("@fuel", fuel), ("@size", size), ("@year", year), ("@available", available));
            if (rows == 0)
                throw new UserError("There is no vehicle with that licence plate. Use Save to add it.");
        }

        public static void Delete(string plate)
        {
            if ((int)Database.Value("select count(*) from TransportTbl where Vehicle = @plate", ("@plate", plate)) > 0)
                throw new UserError("This vehicle is used by a transport. Delete or change the transport first.");
            Database.Execute("delete from VehicleTbl where VPlate = @plate", ("@plate", plate));
        }
    }
}
