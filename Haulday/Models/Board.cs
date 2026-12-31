using System;
using System.Collections.Generic;

namespace Haulday.Models
{
    internal enum TripState { Done, OnTheRoad, Planned }

    /// <summary>One transport as the board shows it.</summary>
    internal sealed record Trip(
        int Id, string Vehicle, DateTime Pickup, DateTime Delivery, string From, string To,
        string Customer, string Product)
    {
        public static TripState StateOn(DateTime pickup, DateTime delivery, DateTime today) =>
            delivery < today ? TripState.Done : pickup > today ? TripState.Planned : TripState.OnTheRoad;

        public static string NameOf(TripState state) =>
            state == TripState.OnTheRoad ? "On the road" : state.ToString();

        public static string DaysOf(DateTime pickup, DateTime delivery) =>
            pickup == delivery ? $"{pickup:d MMM}" : $"{pickup:d MMM} to {delivery:d MMM}";
    }

    internal sealed record WeekPlan(IReadOnlyList<Vehicle> Vehicles, IReadOnlyList<Trip> Trips);

    internal static class Week
    {
        public const int Days = 7;

        // DayOfWeek starts on Sunday, so Sunday (0) belongs to the Monday six days before it.
        public static DateTime Monday(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % Days));
    }
}
