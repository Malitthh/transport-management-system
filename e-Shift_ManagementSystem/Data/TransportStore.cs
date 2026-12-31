using System;
using System.Data;

namespace e_Shift_ManagementSystem.Data
{
    /// <summary>Booking a transport also books its vehicle. Both are saved together or not at all.</summary>
    internal static class TransportStore
    {
        public static DataTable All() => Database.Query(
            @"select Transportid as Id, CustName as Customer, Vehicle, Products as Product, PickupDate as Pickup,
                     DeliveryDate as Delivery, PickupLocation as [From], Destination as [To], Weight, Amount
              from TransportTbl order by Transportid");

        public static void Add(string customer, string vehicle, string product, DateTime pickup, DateTime delivery, string from, string to, int weight, int amount)
        {
            CheckDates(pickup, delivery);
            Database.InTransaction(run =>
            {
                Book(run, vehicle);
                run(@"insert into TransportTbl (CustName, Vehicle, Products, PickupDate, DeliveryDate, PickupLocation, Destination, Weight, Amount)
                      values (@customer, @vehicle, @product, @pickup, @delivery, @from, @to, @weight, @amount)",
                    ("@customer", customer), ("@vehicle", vehicle), ("@product", product), ("@pickup", pickup.Date),
                    ("@delivery", delivery.Date), ("@from", from), ("@to", to), ("@weight", weight), ("@amount", amount));
            });
        }

        public static void Update(int id, string customer, string vehicle, string product, DateTime pickup, DateTime delivery, string from, string to, int weight, int amount)
        {
            CheckDates(pickup, delivery);
            var previous = VehicleOf(id);
            Database.InTransaction(run =>
            {
                if (vehicle != previous)
                {
                    Book(run, vehicle);
                    Release(run, id, previous);
                }
                run(@"update TransportTbl set CustName = @customer, Vehicle = @vehicle, Products = @product, PickupDate = @pickup,
                             DeliveryDate = @delivery, PickupLocation = @from, Destination = @to, Weight = @weight, Amount = @amount
                      where Transportid = @id",
                    ("@id", id), ("@customer", customer), ("@vehicle", vehicle), ("@product", product), ("@pickup", pickup.Date),
                    ("@delivery", delivery.Date), ("@from", from), ("@to", to), ("@weight", weight), ("@amount", amount));
            });
        }

        public static void Delete(int id)
        {
            var vehicle = VehicleOf(id);
            Database.InTransaction(run =>
            {
                run("delete from TransportTbl where Transportid = @id", ("@id", id));
                Release(run, id, vehicle);
            });
        }

        private static string VehicleOf(int id) =>
            (string)Database.Value("select Vehicle from TransportTbl where Transportid = @id", ("@id", id))
            ?? throw new UserError("That transport no longer exists.");

        private static void Book(Database.Runner run, string plate)
        {
            if (run("update VehicleTbl set VAvailability = 'No' where VPlate = @plate and VAvailability = 'Yes'", ("@plate", plate)) == 0)
                throw new UserError("That vehicle is not available.");
        }

        // A newer transport may have booked the same vehicle since; then it stays booked.
        private static void Release(Database.Runner run, int transportId, string plate) => run(
            @"update VehicleTbl set VAvailability = 'Yes' where VPlate = @plate
              and not exists (select 1 from TransportTbl where Vehicle = @plate and Transportid > @id)",
            ("@id", transportId), ("@plate", plate));

        private static void CheckDates(DateTime pickup, DateTime delivery)
        {
            if (delivery.Date < pickup.Date)
                throw new UserError("The delivery date cannot be before the pickup date.");
        }
    }
}
