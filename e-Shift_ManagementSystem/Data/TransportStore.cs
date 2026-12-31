using System.Data;
using e_Shift_ManagementSystem.Models;

namespace e_Shift_ManagementSystem.Data
{
    /// <summary>Booking a transport also books its vehicle. Both are saved together or not at all.</summary>
    internal static class TransportStore
    {
        public static DataTable All() => Database.Query(
            @"select Transportid as Id, CustName as Customer, Vehicle, Products as Product, PickupDate as Pickup,
                     DeliveryDate as Delivery, PickupLocation as [From], Destination as [To], Weight, Amount
              from TransportTbl order by Transportid");

        public static void Add(TransportOrder order)
        {
            CheckSize(order);
            Database.InTransaction(run =>
            {
                Book(run, order.Vehicle);
                run(@"insert into TransportTbl (CustName, Vehicle, Products, PickupDate, DeliveryDate,
                                                PickupLocation, Destination, Weight, Amount)
                      values (@customer, @vehicle, @product, @pickup, @delivery, @from, @to, @weight, @amount)",
                    Values(order));
            });
        }

        public static void Update(int id, TransportOrder order)
        {
            CheckSize(order);
            var previous = VehicleOf(id);
            Database.InTransaction(run =>
            {
                if (order.Vehicle != previous)
                {
                    Book(run, order.Vehicle);
                    Release(run, id, previous);
                }
                run(@"update TransportTbl set CustName = @customer, Vehicle = @vehicle, Products = @product,
                             PickupDate = @pickup, DeliveryDate = @delivery, PickupLocation = @from,
                             Destination = @to, Weight = @weight, Amount = @amount
                      where Transportid = @id",
                    Values(order, ("@id", id)));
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

        private static void CheckSize(TransportOrder order)
        {
            var product = (string)Database.Value(
                "select ProSize from ProductTbl where ProName = @name", ("@name", order.Product));
            var vehicle = (string)Database.Value(
                "select VSize from VehicleTbl where VPlate = @plate", ("@plate", order.Vehicle));
            if (!Rules.Fits(product, vehicle))
                throw new UserError($"{order.Product} is {product}. It does not fit in a {vehicle} vehicle.");
        }

        private static void Book(Database.Runner run, string plate)
        {
            var booked = run(
                "update VehicleTbl set VAvailability = 'No' where VPlate = @plate and VAvailability = 'Yes'",
                ("@plate", plate));
            if (booked == 0)
                throw new UserError("That vehicle is not available.");
        }

        // A newer transport may have booked the same vehicle since; then it stays booked.
        private static void Release(Database.Runner run, int transportId, string plate) => run(
            @"update VehicleTbl set VAvailability = 'Yes' where VPlate = @plate
              and not exists (select 1 from TransportTbl where Vehicle = @plate and Transportid > @id)",
            ("@id", transportId), ("@plate", plate));

        private static (string, object)[] Values(TransportOrder order, params (string, object)[] more) =>
            Database.Join(more,
                ("@customer", order.Customer), ("@vehicle", order.Vehicle), ("@product", order.Product),
                ("@pickup", order.Pickup.Date), ("@delivery", order.Delivery), ("@from", order.From),
                ("@to", order.To), ("@weight", order.Weight), ("@amount", order.Amount));
    }
}
