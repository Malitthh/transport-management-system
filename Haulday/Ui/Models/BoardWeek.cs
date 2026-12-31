using System;
using System.Collections.Generic;
using System.Linq;
using Haulday.Models;

namespace Haulday.Ui.Models
{
    internal sealed record BoardDay(string Number, string Name, bool IsToday);

    internal sealed record BoardVehicle(string Plate, string Type, string Photo);

    /// <summary>A trip, or a repair, drawn as a road sign across its days.</summary>
    internal sealed record BoardSign(
        int Row, int Column, int Span, string Title, string Detail, Tone Tone, bool HasPoint, bool IsOpen,
        string Help, Command Open);

    /// <summary>One vehicle on one day. Book is null when that is not possible or not allowed.</summary>
    internal sealed record BoardCell(int Row, int Column, bool IsToday, string Help, Command Book)
    {
        public bool CanBook => Book != null;
    }

    /// <summary>
    /// One week, ready to draw. It works only with the plan it is given and never asks the database, so
    /// what the board says can be checked alone.
    /// </summary>
    internal sealed class BoardWeek
    {
        private readonly DateTime _monday;
        private readonly DateTime _today;
        private readonly int? _openTrip;
        private readonly Func<string, DateTime, Command> _book;
        private readonly Action<int> _open;

        /// <param name="book">Makes the command for a free day, or null when the user may not book.</param>
        public BoardWeek(
            WeekPlan plan, DateTime monday, DateTime today, int? openTrip,
            Func<string, DateTime, Command> book, Action<int> open)
        {
            (_monday, _today, _openTrip, _book, _open) = (monday, today, openTrip, book, open);
            var days = Enumerable.Range(0, Week.Days).Select(day => monday.AddDays(day)).ToList();
            var rows = plan.Vehicles.Select((vehicle, row) => (vehicle, row)).ToList();
            var rowOf = rows.ToDictionary(item => item.vehicle.Plate, item => item.row);

            Days = days.Select(day => new BoardDay($"{day.Day}", $"{day:ddd}", day == today)).ToList();
            Vehicles = plan.Vehicles
                .Select(vehicle => new BoardVehicle(vehicle.Plate, vehicle.Type, Pages.PhotoOf(vehicle.Photo)))
                .ToList();
            Cells = rows.SelectMany(item => days.Select((day, column) =>
                CellFor(item.vehicle, item.row, day, column, plan.Trips))).ToList();
            Signs = rows.Where(item => item.vehicle.Condition == Vehicle.InRepair && days.Last() >= today)
                .Select(item => RepairSign(item.vehicle, item.row))
                .Concat(plan.Trips.Select(trip => TripSign(trip, rowOf[trip.Vehicle]))).ToList();
        }

        public IReadOnlyList<BoardDay> Days { get; }
        public IReadOnlyList<BoardVehicle> Vehicles { get; }
        public IReadOnlyList<BoardCell> Cells { get; }
        public IReadOnlyList<BoardSign> Signs { get; }

        public string Name
        {
            get
            {
                var weeks = (_monday - Week.Monday(_today)).Days / Week.Days;
                return weeks == 0 ? "This week"
                    : weeks == 1 ? "Next week"
                    : weeks == -1 ? "Last week"
                    : $"From {_monday:d MMM}";
            }
        }

        private BoardCell CellFor(Vehicle vehicle, int row, DateTime day, int column, IEnumerable<Trip> trips)
        {
            var isFree = vehicle.Condition == Vehicle.Ready && day >= _today
                && !trips.Any(trip => trip.Vehicle == vehicle.Plate && trip.IsOn(day));
            return new BoardCell(row, column, day == _today, $"Book {vehicle.Plate} on {day:ddd d MMM}",
                isFree ? _book(vehicle.Plate, day) : null);
        }

        private BoardSign TripSign(Trip trip, int row)
        {
            var (start, end) = (Math.Max(0, ColumnOf(trip.Pickup)), Math.Min(Week.Days - 1, ColumnOf(trip.Delivery)));
            var state = Trip.StateOn(trip.Pickup, trip.Delivery, _today);
            var isShort = start == end;
            return new BoardSign(
                row, start, end - start + 1, isShort ? trip.From : trip.Route,
                isShort ? "to " + trip.To : $"{trip.Customer}, {trip.Product.ToLowerInvariant()}",
                Pages.ToneOf(state), ColumnOf(trip.Delivery) < Week.Days, trip.Id == _openTrip,
                $"{trip.Route}, {trip.Customer}, {trip.Product}, {Trip.DaysOf(trip.Pickup, trip.Delivery)}. "
                    + Trip.NameOf(state),
                new Command(() => _open(trip.Id)));
        }

        private BoardSign RepairSign(Vehicle vehicle, int row)
        {
            var start = Math.Max(0, ColumnOf(_today));
            return new BoardSign(row, start, Week.Days - start, Vehicle.InRepair, "", Tone.Plain, false, false,
                $"{vehicle.Plate} is in repair", null);
        }

        private int ColumnOf(DateTime day) => (day - _monday).Days;
    }
}
