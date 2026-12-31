using System.Linq;
using Haulday.Models;
using Haulday.Tests.Support;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>The board is where the dispatcher decides. What it says must be true.</summary>
    public class BoardWeekTests : EnglishTest
    {
        private string _booked;

        // The trip is on days 30 to 32. The days around it show where "busy" starts and ends.
        [Theory]
        [Trait("Risk", "R2")]
        [InlineData(29, false)]
        [InlineData(30, true)]
        [InlineData(31, true)]
        [InlineData(32, true)]
        [InlineData(33, false)]
        public void Vehicle_is_busy_from_the_first_to_the_last_day(int day, bool isBusy) =>
            Assert.Equal(isBusy, Sample.Trip(30, 32).IsOn(Sample.Monday.AddDays(day)));

        [Fact]
        [Trait("Risk", "R2")]
        public void Only_days_without_a_trip_can_be_booked()
        {
            var plan = Plan(new[] { Sample.Van(), Sample.Van("HD-302") }, Sample.Trip(8, 10));

            var week = Draw(plan, weeksAhead: 1);

            Assert.Equal(new[] { 0, 4, 5, 6 }, FreeDays(week, row: 0));
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6 }, FreeDays(week, row: 1)); // the trip is not theirs
        }

        [Fact]
        [Trait("Risk", "R2")]
        public void Day_in_the_past_cannot_be_booked() =>
            Assert.Equal(new[] { 3, 4, 5, 6 }, FreeDays(Draw(Plan(new[] { Sample.Van() })), row: 0));

        [Fact]
        [Trait("Risk", "R2")]
        public void Vehicle_in_repair_cannot_be_booked() => Assert.Empty(
            FreeDays(Draw(Plan(new[] { Sample.Van(condition: Vehicle.InRepair) })), row: 0));

        [Fact]
        [Trait("Risk", "R2")]
        public void Free_day_books_its_own_vehicle_and_day()
        {
            var week = Draw(Plan(new[] { Sample.Van(), Sample.Van("HD-302") }));

            var friday = week.Cells.Single(cell => (cell.Row, cell.Column) == (1, 4));
            friday.Book.Execute(null);

            Assert.Equal("Book HD-302 on Fri 14 May", friday.Help);
            Assert.Equal("HD-302 2027-05-14", _booked);
        }

        // Column 0 is Monday. A sign has a point only when the trip ends in this week.
        [Theory]
        [Trait("Risk", "R8")]
        [InlineData(0, 0, 0, 1, true)]
        [InlineData(1, 3, 1, 3, true)]
        [InlineData(6, 6, 6, 1, true)]
        [InlineData(-2, 1, 0, 2, true)]
        [InlineData(5, 7, 5, 2, false)]
        [InlineData(-3, 9, 0, 7, false)]
        public void Sign_covers_the_days_of_its_trip(int firstDay, int lastDay, int column, int span, bool hasPoint)
        {
            var sign = Draw(Plan(new[] { Sample.Van() }, Sample.Trip(firstDay, lastDay))).Signs.Single();

            Assert.Equal((column, span, hasPoint), (sign.Column, sign.Span, sign.HasPoint));
        }

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData(1, 2, "Done", "Quiet")]
        [InlineData(2, 3, "On the road", "Active")]
        [InlineData(3, 3, "On the road", "Active")]
        [InlineData(3, 4, "On the road", "Active")]
        [InlineData(4, 5, "Planned", "Waiting")]
        public void Sign_says_if_the_trip_is_on_the_road_today(int firstDay, int lastDay, string state, string tone)
        {
            var sign = Draw(Plan(new[] { Sample.Van() }, Sample.Trip(firstDay, lastDay))).Signs.Single();

            Assert.EndsWith(". " + state, sign.Help);
            Assert.Equal(tone, sign.Tone.ToString());
        }

        [Fact]
        [Trait("Risk", "R8")]
        public void Short_sign_leaves_out_the_customer_but_its_help_says_everything()
        {
            var week = Draw(Plan(new[] { Sample.Van(), Sample.Van("HD-302") },
                Sample.Trip(4, 4), Sample.Trip(4, 5, "HD-302")));

            Assert.Equal(("Perth", "to Bunbury"), (week.Signs[0].Title, week.Signs[0].Detail));
            Assert.Equal("Perth to Bunbury, Grace Mitchell, Boxes of clothes, 14 May. Planned", week.Signs[0].Help);
            Assert.Equal(("Perth to Bunbury", "Grace Mitchell, boxes of clothes"),
                (week.Signs[1].Title, week.Signs[1].Detail));
        }

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData(0, 3, 4)]
        [InlineData(1, 0, 7)]
        public void Repair_is_drawn_from_today_on(int weeksAhead, int column, int span)
        {
            var plan = Plan(new[] { Sample.Van(condition: Vehicle.InRepair) });

            var sign = Draw(plan, weeksAhead).Signs.Single();

            Assert.Equal(("HD-301 is in repair", column, span), (sign.Help, sign.Column, sign.Span));
            Assert.Empty(Draw(plan, weeksAhead: -1).Signs); // nobody knows if it was in repair last week
        }

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData(0, "This week")]
        [InlineData(1, "Next week")]
        [InlineData(-1, "Last week")]
        [InlineData(2, "From 24 May")]
        [InlineData(-2, "From 26 Apr")]
        public void Week_has_a_name_people_use(int weeksAhead, string name) =>
            Assert.Equal(name, Draw(Plan(new Vehicle[0]), weeksAhead).Name);

        [Fact]
        [Trait("Risk", "R8")]
        public void Today_is_marked_once_and_only_in_this_week()
        {
            var today = Assert.Single(Draw(Plan(new Vehicle[0])).Days, day => day.IsToday);

            Assert.Equal(("13", "Thu"), (today.Number, today.Name));
            Assert.DoesNotContain(Draw(Plan(new Vehicle[0]), weeksAhead: 1).Days, day => day.IsToday);
        }

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData(0, 0)]
        [InlineData(3, 0)]
        [InlineData(6, 0)]
        [InlineData(7, 7)]
        public void Sunday_belongs_to_the_monday_before_it(int day, int monday) =>
            Assert.Equal(Sample.Monday.AddDays(monday), Week.Monday(Sample.Monday.AddDays(day)));

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData(0, "2 on the road, 0 vehicles free, 1 in repair")]
        [InlineData(1, "2 on the road, 1 vehicle free, 1 in repair")]
        [InlineData(2, "2 on the road, 2 vehicles free, 1 in repair")]
        public void Line_under_the_date_counts_what_is_going_on_today(int free, string expected)
        {
            var plan = Plan(
                new[] { Sample.Van(), Sample.Van("HD-302"), Sample.Van("HD-202", Vehicle.InRepair) },
                Sample.Trip(1, 2), Sample.Trip(2, 3), Sample.Trip(3, 4, "HD-302"), Sample.Trip(4, 5));

            Assert.Equal(expected, plan.Summary(Sample.Today, free));
        }

        [Theory]
        [Trait("Risk", "R8")]
        [InlineData("HD-301", "next job Fri")]
        [InlineData("HD-302", "free all week")]
        public void Next_job_is_the_first_one_after_today(string plate, string expected)
        {
            var plan = Plan(new Vehicle[0],
                Sample.Trip(1, 1), Sample.Trip(3, 3, "HD-302"), Sample.Trip(4, 4), Sample.Trip(6, 6));

            Assert.Equal(expected, plan.NextJob(plate, Sample.Today));
        }

        private static WeekPlan Plan(Vehicle[] vehicles, params Trip[] trips) => new WeekPlan(vehicles, trips);

        private BoardWeek Draw(WeekPlan plan, int weeksAhead = 0) => new BoardWeek(
            plan, Sample.Monday.AddDays(weeksAhead * Week.Days), Sample.Today, openTrip: null,
            book: (plate, day) => new Command(() => _booked = $"{plate} {day:yyyy-MM-dd}"), open: _ => { });

        private static int[] FreeDays(BoardWeek week, int row) =>
            week.Cells.Where(cell => cell.Row == row && cell.CanBook).Select(cell => cell.Column).ToArray();
    }
}
