namespace e_Shift_ManagementSystem.Data
{
    /// <summary>The numbers shown on the dashboards and side panels.</summary>
    internal static class Summary
    {
        public static string Customers => Count("CustomersTbl");
        public static string Products => Count("ProductTbl");
        public static string Vehicles => Count("VehicleTbl");
        public static string Users => Count("UsersTbl");
        public static string Transports => Count("TransportTbl");

        public static string Income =>
            "LKR " + ((long)Database.Value("select isnull(sum(cast(Amount as bigint)), 0) from TransportTbl")).ToString("N0");

        /// <summary>The customer who has paid the most in total.</summary>
        public static string BestCustomer => (string)Database.Value(
            "select top 1 CustName from TransportTbl group by CustName order by sum(cast(Amount as bigint)) desc, CustName") ?? "None yet";

        private static string Count(string table) => Database.Value($"select count(*) from {table}").ToString();
    }
}
