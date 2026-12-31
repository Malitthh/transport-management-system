using System;
using System.Collections.Generic;
using System.Linq;
using Haulday.Data;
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

    internal sealed record LeavingLine(string Day, string Route, string Customer, string Vehicle, Command Open);

    internal sealed record FreeLine(string Vehicle, string Detail, string Help, Command Book)
    {
        public bool CanBook => Book != null;
    }

    /// <summary>
    /// The week: who drives where, what leaves next, and which vehicle is still free. A trip or a new
    /// booking opens beside the week, so the dispatcher never loses sight of the plan.
    /// </summary>
    internal sealed class BoardPage : Page
    {
        private const int LeavingCount = 3;

        private readonly User _user;
        private readonly DateTime _today;
        private DateTime _monday;
        private RecordPage _form;
        private int? _openTrip;
        private string _message = "";

        public BoardPage(User user, DateTime today)
        {
            (_user, _today, _monday) = (user, today, Week.Monday(today));
            Headline = $"{today:dddd d MMMM}";
            Previous = new Command(() => ShowWeek(_monday.AddDays(-Week.Days)));
            Next = new Command(() => ShowWeek(_monday.AddDays(Week.Days)));
            ThisWeek = new Command(() => ShowWeek(Week.Monday(_today)));
            Close = new Command(() => ShowForm(null, null));
            if (user.Can(Permission.ChangeTransports))
            {
                ActionText = "Book a transport";
                Action = new Command(() => ShowForm(Pages.Transports(_user, _today), null));
            }
            Refresh();
        }

        public string WeekText { get; private set; }
        public IReadOnlyList<BoardDay> Days { get; private set; }
        public IReadOnlyList<BoardVehicle> Vehicles { get; private set; }
        public IReadOnlyList<BoardCell> Cells { get; private set; }
        public IReadOnlyList<BoardSign> Signs { get; private set; }
        public IReadOnlyList<LeavingLine> Leaving { get; private set; }
        public IReadOnlyList<FreeLine> Free { get; private set; }
        public Command Previous { get; }
        public Command Next { get; }
        public Command ThisWeek { get; }
        public Command Close { get; }

        /// <summary>The transport that is open beside the week, or null.</summary>
        public RecordPage Form { get => _form; private set => Set(ref _form, value); }
        public bool HasForm => Form != null;
        public string Message { get => _message; private set => Set(ref _message, value); }

        private void ShowForm(RecordPage form, int? trip)
        {
            if (form != null)
            {
                form.Finished = message =>
                {
                    ShowForm(null, null);
                    Refresh();
                    Message = message;
                };
            }
            Message = "";
            _openTrip = trip;
            Form = form;
            Tell(nameof(HasForm));
            ShowWeek(_monday);
        }

        private void OpenTrip(int id)
        {
            var form = Pages.Transports(_user, _today);
            form.OpenById(id);
            ShowForm(form, id);
        }

        private Command BookCommand(string plate, DateTime day) => _user.Can(Permission.ChangeTransports)
            ? new Command(() => ShowForm(Pages.BookTransport(_user, _today, plate, day), null))
            : null;

        private void Refresh()
        {
            ShowWeek(_monday);
            var plan = TransportStore.InWeek(_user, Week.Monday(_today));
            var onTheRoad = plan.Trips.Count(trip => trip.Pickup <= _today && trip.Delivery >= _today);
            var inRepair = plan.Vehicles.Count(vehicle => vehicle.Condition == Vehicle.InRepair);
            var free = VehicleStore.FreeBetween(_user, _today, _today);

            Subline = $"{onTheRoad} on the road, {free.Count} {(free.Count == 1 ? "vehicle" : "vehicles")} free, "
                + $"{inRepair} in repair";
            Leaving = TransportStore.LeavingAfter(_user, _today, LeavingCount)
                .Select(trip => new LeavingLine($"{trip.Pickup:ddd d}", RouteOf(trip), trip.Customer, trip.Vehicle,
                    new Command(() => OpenTrip(trip.Id))))
                .ToList();
            Free = free.Select(vehicle => new FreeLine(vehicle.Plate, $"{vehicle.Type}, {NextJob(vehicle, plan.Trips)}",
                $"Book {vehicle.Plate} for today", BookCommand(vehicle.Plate, _today))).ToList();
            Tell(nameof(Leaving));
            Tell(nameof(Free));
        }

        private string NextJob(Vehicle vehicle, IEnumerable<Trip> trips)
        {
            var next = trips.FirstOrDefault(trip => trip.Vehicle == vehicle.Plate && trip.Pickup > _today);
            return next == null ? "free all week" : $"next job {next.Pickup:ddd}";
        }

        private void ShowWeek(DateTime monday)
        {
            var plan = TransportStore.InWeek(_user, monday);
            var days = Enumerable.Range(0, Week.Days).Select(day => monday.AddDays(day)).ToList();
            var rows = plan.Vehicles.Select((vehicle, row) => (vehicle, row)).ToList();
            var rowOf = rows.ToDictionary(item => item.vehicle.Plate, item => item.row);

            _monday = monday;
            WeekText = NameOf(monday);
            Days = days.Select(day => new BoardDay($"{day.Day}", $"{day:ddd}", day == _today)).ToList();
            Vehicles = plan.Vehicles
                .Select(vehicle => new BoardVehicle(vehicle.Plate, vehicle.Type, Pages.PhotoOf(vehicle.Photo)))
                .ToList();
            Cells = rows.SelectMany(item => days.Select((day, column) =>
                CellFor(item.vehicle, item.row, day, column, plan.Trips))).ToList();
            Signs = rows.Where(item => item.vehicle.Condition == Vehicle.InRepair && days.Last() >= _today)
                .Select(item => RepairSign(item.vehicle, item.row))
                .Concat(plan.Trips.Select(trip => TripSign(trip, rowOf[trip.Vehicle]))).ToList();
            var changed = new[] { nameof(WeekText), nameof(Days), nameof(Vehicles), nameof(Cells), nameof(Signs) };
            foreach (var name in changed)
                Tell(name);
        }

        private BoardCell CellFor(Vehicle vehicle, int row, DateTime day, int column, IEnumerable<Trip> trips)
        {
            var isFree = vehicle.Condition == Vehicle.Ready && day >= _today && !trips.Any(trip =>
                trip.Vehicle == vehicle.Plate && trip.Pickup <= day && trip.Delivery >= day);
            return new BoardCell(row, column, day == _today, $"Book {vehicle.Plate} on {day:ddd d MMM}",
                isFree ? BookCommand(vehicle.Plate, day) : null);
        }

        private BoardSign TripSign(Trip trip, int row)
        {
            var (start, end) = (Math.Max(0, ColumnOf(trip.Pickup)), Math.Min(Week.Days - 1, ColumnOf(trip.Delivery)));
            var state = Trip.StateOn(trip.Pickup, trip.Delivery, _today);
            var isShort = start == end;
            return new BoardSign(
                row, start, end - start + 1, isShort ? trip.From : RouteOf(trip),
                isShort ? "to " + trip.To : $"{trip.Customer}, {trip.Product.ToLowerInvariant()}",
                Pages.ToneOf(state), ColumnOf(trip.Delivery) < Week.Days, trip.Id == _openTrip,
                $"{RouteOf(trip)}, {trip.Customer}, {trip.Product}, {Trip.DaysOf(trip.Pickup, trip.Delivery)}. "
                    + Trip.NameOf(state),
                new Command(() => OpenTrip(trip.Id)));
        }

        private BoardSign RepairSign(Vehicle vehicle, int row)
        {
            var start = Math.Max(0, ColumnOf(_today));
            return new BoardSign(row, start, Week.Days - start, Vehicle.InRepair, "", Tone.Plain, false, false,
                $"{vehicle.Plate} is in repair", null);
        }

        private int ColumnOf(DateTime day) => (day - _monday).Days;

        private string NameOf(DateTime monday)
        {
            var weeks = (monday - Week.Monday(_today)).Days / Week.Days;
            return weeks == 0 ? "This week"
                : weeks == 1 ? "Next week"
                : weeks == -1 ? "Last week"
                : $"From {monday:d MMM}";
        }

        private static string RouteOf(Trip trip) => $"{trip.From} to {trip.To}";
    }
}
