using System;
using System.Collections.Generic;
using System.Linq;

namespace Haulday.Models
{
    internal enum TripState { Done, OnTheRoad, Planned }

    /// <summary>One transport as the board shows it.</summary>
    internal sealed record Trip(
        int Id, string Vehicle, DateTime Pickup, DateTime Delivery, string From, string To,
        string Customer, string Product)
    {
        public string Route => $"{From} to {To}";

        /// <summary>The first and the last day both count: a vehicle has one job a day.</summary>
        public bool IsOn(DateTime day) => Pickup <= day && Delivery >= day;

        public static TripState StateOn(DateTime pickup, DateTime delivery, DateTime today) =>
            delivery < today ? TripState.Done : pickup > today ? TripState.Planned : TripState.OnTheRoad;

        public static string NameOf(TripState state) =>
            state == TripState.OnTheRoad ? "On the road" : state.ToString();

        public static string DaysOf(DateTime pickup, DateTime delivery) =>
            pickup == delivery ? $"{pickup:d MMM}" : $"{pickup:d MMM} to {delivery:d MMM}";
    }

    /// <summary>Every vehicle, and the trips of one week in the order of their pickup.</summary>
    internal sealed record WeekPlan(IReadOnlyList<Vehicle> Vehicles, IReadOnlyList<Trip> Trips)
    {
        public string Summary(DateTime today, int free)
        {
            var onTheRoad = Trips.Count(trip => trip.IsOn(today));
            var inRepair = Vehicles.Count(vehicle => vehicle.Condition == Vehicle.InRepair);
            return $"{onTheRoad} on the road, {free} {(free == 1 ? "vehicle" : "vehicles")} free, "
                + $"{inRepair} in repair";
        }

        public string NextJob(string plate, DateTime today)
        {
            var next = Trips.FirstOrDefault(trip => trip.Vehicle == plate && trip.Pickup > today);
            return next == null ? "free all week" : $"next job {next.Pickup:ddd}";
        }
    }

    internal static class Week
    {
        public const int Days = 7;

        // DayOfWeek starts on Sunday, so Sunday (0) belongs to the Monday six days before it.
        public static DateTime Monday(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % Days));
    }
}
