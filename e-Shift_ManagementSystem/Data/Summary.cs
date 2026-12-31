using System.Data;

namespace e_Shift_ManagementSystem.Data
{
    /// <summary>The numbers shown on the dashboard.</summary>
    internal static class Summary
    {
        public static string Customers => Count("CustomersTbl");
        public static string Products => Count("ProductTbl");
        public static string Vehicles => Count("VehicleTbl");
        public static string Users => Count("UsersTbl");
        public static string Transports => Count("TransportTbl");

        public static string Income =>
            $"LKR {Database.Value("select isnull(sum(cast(Amount as bigint)), 0) from TransportTbl"):N0}";

        /// <summary>The customer who has paid the most in total.</summary>
        public static string BestCustomer => (string)Database.Value(
            @"select top 1 CustName from TransportTbl
              group by CustName order by sum(cast(Amount as bigint)) desc, CustName") ?? "None yet";

        public static string FreeVehicles =>
            Database.Value("select count(*) from VehicleTbl where VAvailability = 'Yes'").ToString();

        public static DataTable LatestTransports() => Database.Query(
            @"select top 10 CustName as Customer, Vehicle, PickupLocation as [From], Destination as [To],
                     PickupDate as Pickup, DeliveryDate as Delivery
              from TransportTbl order by Transportid desc");

        private static string Count(string table) => Database.Value($"select count(*) from {table}").ToString();
    }
}
