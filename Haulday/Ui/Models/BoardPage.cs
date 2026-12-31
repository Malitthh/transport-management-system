using System;
using System.Collections.Generic;
using System.Linq;
using Haulday.Data;
using Haulday.Models;

namespace Haulday.Ui.Models
{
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
                Action = new Command(() => ShowForm(new RecordPage(Pages.Transports(_user, _today)), null));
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
            var form = new RecordPage(Pages.Transports(_user, _today));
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
            var free = VehicleStore.FreeBetween(_user, _today, _today);

            Subline = plan.Summary(_today, free.Count);
            Leaving = TransportStore.LeavingAfter(_user, _today, LeavingCount)
                .Select(trip => new LeavingLine($"{trip.Pickup:ddd d}", trip.Route, trip.Customer, trip.Vehicle,
                    new Command(() => OpenTrip(trip.Id))))
                .ToList();
            Free = free.Select(vehicle => new FreeLine(
                vehicle.Plate, $"{vehicle.Type}, {plan.NextJob(vehicle.Plate, _today)}",
                $"Book {vehicle.Plate} for today", BookCommand(vehicle.Plate, _today))).ToList();
            Tell(nameof(Leaving));
            Tell(nameof(Free));
        }

        private void ShowWeek(DateTime monday)
        {
            var week = new BoardWeek(
                TransportStore.InWeek(_user, monday), monday, _today, _openTrip, BookCommand, OpenTrip);
            _monday = monday;
            WeekText = week.Name;
            Days = week.Days;
            Vehicles = week.Vehicles;
            Cells = week.Cells;
            Signs = week.Signs;
            var changed = new[] { nameof(WeekText), nameof(Days), nameof(Vehicles), nameof(Cells), nameof(Signs) };
            foreach (var name in changed)
                Tell(name);
        }
    }
}
