using System;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using Haulday.Data;
using Haulday.Models;
using Haulday.Tests.Support;
using Haulday.Ui;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>The board is where the dispatcher decides. What it says must be true, at a glance.</summary>
    public class BoardTests : TestDatabase
    {
        private const string OrangeMeansOnTheRoad = "#FFF47A20";

        [Fact]
        [Trait("Risk", "R8")]
        public void Board_says_what_is_going_on_today() => Open(app =>
        {
            Evidence.Screenshot(app, "board");
            Assert.Contains("Thursday 13 May", app.Texts);
            Assert.Contains("3 on the road, 2 vehicles free, 1 in repair", app.Texts);
            Assert.Contains("Box truck, next job Fri", app.Texts);
            Assert.Contains("Van, free all week", app.Texts);
        });

        [Fact]
        [Trait("Risk", "R8")]
        public void Orange_is_only_used_for_trips_on_the_road() => Open(app => Assert.Equal(
            new[] { "Brisbane to Cairns", "Newcastle to Sydney", "Perth to Fremantle" },
            app.All<Button>().Where(button => button.Background?.ToString() == OrangeMeansOnTheRoad)
                .Select(button => AppWindow.NameOf(button).Split(',')[0]).OrderBy(name => name)));

        [Fact]
        [Trait("Risk", "R8")]
        public void Trip_that_started_last_week_is_still_on_this_weeks_board()
        {
            TransportStore.Add(As(Role.Dispatcher), Order(firstDay: -2, lastDay: 1));

            var sign = new BoardPage(As(Role.Dispatcher), Today).Signs
                .Single(item => item.Title == "Sydney to Newcastle" && item.Row == 5);

            Assert.Equal((0, 2), (sign.Column, sign.Span));
        }

        [Fact]
        [Trait("Risk", "R8")]
        public void Repair_is_drawn_from_today_and_not_in_the_past() => Open(app =>
        {
            Assert.Contains("HD-202 is in repair", app.Buttons);
            app.Click("Previous week");
            Assert.Contains("Last week", app.Texts);
            Assert.DoesNotContain("HD-202 is in repair", app.Buttons);
            Assert.DoesNotContain(app.Buttons, name => name.StartsWith("Book HD-") && !name.EndsWith("today"));
            app.Click("Today");
            Assert.Contains("HD-202 is in repair", app.Buttons);
        });

        [Fact]
        [Trait("Risk", "R2")]
        public void Free_day_becomes_a_booking_without_leaving_the_board() => Open(app =>
        {
            app.Click("Book HD-302 on Fri 14 May");
            Assert.Equal("2027-05-14", app.Value("Pickup"));
            Assert.StartsWith("HD-302,", app.Value("Free vehicle"));

            app.Choose("Customer", "Grace Mitchell");
            app.Choose("Product", "Boxes of clothes");
            app.Type("From", "Perth");
            app.Type("To", "Geraldton");
            app.Type("Weight in kg", "20");
            app.Type("Price in $", "410");
            app.Click("Save transport");

            Assert.Equal("The transport was saved.", app.Status);
            Assert.Contains(app.Buttons, name => name.StartsWith("Perth to Geraldton, Grace Mitchell"));
            Assert.DoesNotContain("Book HD-302 on Fri 14 May", app.Buttons);
            Assert.Contains("Van, next job Fri", app.Texts);
        });

        [Fact]
        [Trait("Risk", "R2")]
        public void Trip_opens_beside_the_board_and_can_be_moved() => Open(app =>
        {
            app.Click(app.Buttons.Single(name => name.StartsWith("Melbourne to Adelaide, Liam")));
            Evidence.Screenshot(app, "board-trip");
            Assert.Contains("3 on the road, 2 vehicles free, 1 in repair", app.Texts); // the board is still there

            app.Pick("Pickup", new DateTime(2027, 5, 16));
            Assert.Equal("2027-05-16", app.Value("Delivery")); // the end moves along with the start
            Assert.StartsWith("HD-201,", app.Value("Free vehicle"));
            app.Click("Save changes");

            Assert.Equal("The transport was changed.", app.Status);
            Assert.Contains("Book HD-201 on Fri 14 May", app.Buttons);
        });

        [Fact]
        [Trait("Risk", "R7")]
        public void Closing_the_form_changes_nothing() => Open(app =>
        {
            app.Click(app.Buttons.Single(name => name.StartsWith("Brisbane to Cairns")));
            app.Type("Price in $", "1");
            app.Click("Close");

            Assert.Contains("Free today", app.Texts);
            Assert.Equal(9825, IncomeStore.Total(As(Role.Admin)));
        });

        [Fact]
        [Trait("Risk", "R6")]
        public void Every_vehicle_has_its_own_photo_and_no_photo_is_cut() => Open(app =>
        {
            const double photoShape = 1.6;

            Assert.Equal(6, Column(VehicleStore.All(As(Role.Admin)), "Photo").Distinct().Count());
            foreach (var page in new[] { "Board", "Vehicles" })
            {
                app.Click(page);
                var photos = app.All<Border>().Where(border => border.Background is ImageBrush).ToList();
                Assert.Equal(6, photos.Count);
                Assert.All(photos, photo =>
                    Assert.Equal(photoShape, photo.ActualWidth / photo.ActualHeight, precision: 1));
            }
            app.OpenRow("HD-301");
            var large = app.All<Image>().Single(image => image.ActualWidth > 0);
            Assert.Equal(photoShape, large.ActualWidth / large.ActualHeight, precision: 1);
        });

        private static void Open(Action<AppWindow> test) =>
            AppWindow.Show(() => new MainWindow(As(Role.Dispatcher), Today), test);
    }
}
