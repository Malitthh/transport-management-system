using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Haulday.Data;
using Haulday.Models;
using Haulday.Tests.Support;
using Haulday.Ui;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>Opens the real windows, types into them and clicks their buttons.</summary>
    public class WindowTests : TestDatabase
    {
        private const double ReadableContrast = 4.5;

        public static TheoryData<string> AllPages => new TheoryData<string>
        {
            "Board", "Transports", "Customers", "Vehicles", "Products", "Income", "Users",
        };

        [Fact]
        [Trait("Risk", "R1")]
        public void Sign_in_refuses_a_wrong_password_and_accepts_the_right_one() =>
            AppWindow.Show(() => new LoginWindow(), app =>
            {
                Evidence.Screenshot(app, "sign-in");
                var focused = (FrameworkElement)FocusManager.GetFocusedElement(app.Window);
                Assert.Equal("User name", AppWindow.NameOf(focused));

                app.Type("User name", "dispatcher");
                app.Type("Password", "wrong");
                app.Click("Sign in");
                Assert.Equal("Wrong user name or password.", app.Status);
                Assert.Equal("", app.Value("Password"));

                app.Type("Password", "dispatcher123");
                app.Click("Sign in");
                Assert.Equal(As(Role.Dispatcher), ((LoginWindow)app.Window).SignedIn);
            });

        [Theory]
        [Trait("Risk", "R6")]
        [MemberData(nameof(AllPages))]
        public void Page_shows_everything_whole(string page) => Open(page, app =>
        {
            Evidence.Screenshot(app, page.ToLowerInvariant());
            Assert.All(app.All<TextBlock>().Where(text => !IsOnASign(text)), AssertTextIsWhole);
            Assert.All(Controls(app), AssertIsInside);

            app.Resize(app.Window.MinWidth, app.Window.MinHeight);
            Evidence.Screenshot(app, page.ToLowerInvariant() + "-smallest");
            Assert.All(Controls(app), AssertIsInside);
        });

        [Fact]
        [Trait("Risk", "R6")]
        public void Every_input_has_an_edge_that_can_be_seen()
        {
            AppWindow.Show(() => new LoginWindow(), AssertInputsHaveAnEdge);
            Open("Users", AssertInputsHaveAnEdge);
        }

        [Theory]
        [Trait("Risk", "R6")]
        [MemberData(nameof(AllPages))]
        public void Everything_that_can_be_used_has_a_name_for_screen_readers(string page) => Open(page, app =>
            Assert.All(Controls(app), control => Assert.NotEqual("", AppWindow.NameOf(control))));

        [Theory]
        [Trait("Risk", "R6")]
        [InlineData("Ink", "Paper")]
        [InlineData("Ink", "Tint")]
        [InlineData("Muted", "Paper")]
        [InlineData("Muted", "Tint")]
        [InlineData("Paper", "Blue")]
        [InlineData("Paper", "DeepBlue")]
        [InlineData("OnBlue", "Blue")]
        [InlineData("Blue", "Paper")]
        [InlineData("Blue", "Tint")]
        [InlineData("Red", "Paper")]
        [InlineData("Ink", "Orange")]
        [InlineData("Ink", "Planned")]
        [InlineData("DoneInk", "Done")]
        public void Text_is_readable_on_its_background(string text, string background) => Open("Board", app =>
            Assert.InRange(Contrast(Colour(text), Colour(background)), ReadableContrast, 21));

        [Fact]
        [Trait("Risk", "R4")]
        public void Customer_can_be_added_changed_and_deleted() => Open("Customers", app =>
        {
            app.Type("Name", "Sophie Harris");
            app.Type("E-mail", "sophie@example.com");
            app.Type("Phone", "0491570006");
            app.Type("Address", "7 Example Street, Hobart TAS");
            app.Pick("Date of birth", new DateTime(1995, 2, 28));
            app.Pick("Customer since", Today);
            app.Choose("Gender", "Female");
            app.Choose("Rating, 5 is best", "3");
            app.Click("Save customer");
            Assert.Equal("The customer was saved.", app.Status);

            app.OpenRow("Sophie Harris");
            Assert.Equal("7 Example Street, Hobart TAS", app.Value("Address"));
            Assert.Equal("1995-02-28", app.Value("Date of birth"));
            app.Type("Name", "Sophie Harris-Lee");
            app.Click("Save changes");
            Assert.Contains("Sophie Harris-Lee", app.Rows);
            Assert.DoesNotContain("Sophie Harris", app.Rows);

            app.OpenRow("Sophie Harris-Lee");
            app.Click("Delete");
            app.Click("Yes, delete");
            Assert.Equal("The customer was deleted.", app.Status);
            Assert.Equal(6, Count("Customers"));
        });

        [Fact]
        [Trait("Risk", "R4")]
        public void Forgotten_fields_are_named_and_nothing_is_lost() => Open("Customers", app =>
        {
            app.Type("Name", "Half Filled");
            app.Click("Save customer");

            Assert.Equal("Please fill in: e-mail, phone, address, date of birth, customer since, gender, "
                + "rating, 5 is best.", app.Status);
            Assert.Equal("Half Filled", app.Value("Name"));
            Assert.Equal(6, Count("Customers"));
        });

        [Fact]
        [Trait("Risk", "R7")]
        public void Page_starts_with_an_empty_form_so_nothing_is_overwritten() => Open("Customers", app =>
        {
            Assert.Null(app.List.SelectedItem);
            Assert.Equal("", app.Value("Name"));

            app.OpenRow(app.Rows[0]); // the first row must open too, right after the page
            Assert.Equal(app.Rows[0], app.Value("Name"));
        });

        [Fact]
        [Trait("Risk", "R7")]
        public void Delete_asks_first() => Open("Products", app =>
        {
            app.Click("Add a product");
            app.OpenRow("Fridge");
            app.Click("Delete");
            app.Click("Keep it");

            Assert.Contains("Delete", app.Buttons);
            Assert.Equal(6, Count("Products"));
        });

        [Fact]
        [Trait("Risk", "R7")]
        public void Search_does_not_throw_away_what_was_typed() => Open("Products", app =>
        {
            app.OpenRow("Fridge");
            app.Type("Description", "Two people needed");
            app.Type("Search", "wardrobe");

            Assert.Equal(new[] { "Wardrobe" }, app.Rows);
            Assert.Equal("Two people needed", app.Value("Description"));
        });

        [Theory]
        [Trait("Risk", "R6")]
        [InlineData("chair", new[] { "Office chairs" })]
        [InlineData("LARGE", new[] { "Dining table", "Wardrobe" })]
        [InlineData("p-005", new[] { "Boxes of books" })]
        [InlineData("50% [new] 'x'", new string[0])]
        public void Search_looks_at_everything_on_the_line(string words, string[] expected) => Open("Products", app =>
        {
            app.Type("Search", words);

            Assert.Equal(expected, app.Rows);
        });

        [Fact]
        [Trait("Risk", "R4")]
        public void Licence_plate_is_unique_and_cannot_change() => Open("Vehicles", app =>
        {
            app.OpenRow("HD-101");
            Assert.False(app.CanChange("Licence plate"));

            app.Click("Add a vehicle");
            app.Type("Licence plate", "HD-101");
            app.Choose("Type", "Van");
            app.Choose("Fuel", "Petrol");
            app.Choose("Carries up to", "Small");
            app.Choose("Year", "2024");
            app.Choose("Condition", "Ready");
            app.Choose("Photo", "White van");
            app.Click("Save vehicle");
            Assert.Equal("That name, code or licence plate is already used.", app.Status);
            Assert.Equal(6, Count("Vehicles"));
        });

        [Fact]
        [Trait("Risk", "R1")]
        public void New_user_can_sign_in_and_no_password_is_shown() => Open("Users", app =>
        {
            app.Type("User name", "charlotte");
            app.Choose("Role", "Front desk");
            app.Type("Phone", "0491570006");
            app.Type("Password", "new-password");
            app.Pick("Joined", Today);
            app.Click("Save user");

            Assert.Equal(Role.FrontDesk, UserStore.Login("charlotte", "new-password").Role);
            app.OpenRow("charlotte");
            Assert.Equal("", app.Value("Password"));
        });

        [Fact]
        [Trait("Risk", "R3")]
        public void Impossible_transport_is_explained() => Open("Transports", app =>
        {
            app.OpenRow("Brisbane to Cairns");
            app.Type("Weight in kg", "heavy");
            app.Click("Save changes");

            Assert.Equal("Weight must be a whole number above zero", app.Status);
        });

        [Fact]
        [Trait("Risk", "R8")]
        public void One_day_trip_is_not_written_as_two_days() => Open("Transports", app =>
        {
            Assert.Contains("13 May, Grace Mitchell, boxes of books", app.Texts);
            Assert.Contains("13 May to 14 May, Jack Turner, dining table", app.Texts);
        });

        [Fact]
        [Trait("Risk", "R2")]
        public void Only_vehicles_that_are_free_can_be_chosen() => Open("Transports", app =>
        {
            Assert.Contains("Choose the days first", app.Texts);
            app.Pick("Pickup", Today);
            app.Pick("Delivery", Today);

            Assert.Equal(new[] { "HD-201, box truck, medium", "HD-302, van, small" }, app.Choices("Free vehicle"));
        });

        [Fact]
        [Trait("Risk", "R5")]
        public void Income_page_shows_the_totals_and_saves_the_report()
        {
            var path = Path.Combine(Path.GetTempPath(), "haulday-test.pdf");
            Open("Income", app =>
            {
                Assert.Contains("$9,825", app.Texts);
                Assert.Contains("$2,450", app.Texts);
                app.Click("Save as PDF");
                Assert.Equal("The report was saved: " + path, app.Status);
            }, path);

            Assert.StartsWith("%PDF", File.ReadAllText(path));
            File.Delete(path);
        }

        [Fact]
        [Trait("Risk", "R5")]
        public void Report_that_cannot_be_saved_says_so() => Open("Income", app =>
        {
            app.Click("Save as PDF");

            Assert.StartsWith("The report was not saved.", app.Status);
        }, Path.Combine(Path.GetTempPath(), "no-such-folder", "report.pdf"));

        private static void Open(string page, Action<AppWindow> test, string reportPath = null) =>
            AppWindow.Show(() => new MainWindow(As(Role.Admin), Today, () => reportPath), app =>
            {
                app.Click(page);
                test(app);
            });

        private static IEnumerable<Control> Controls(AppWindow app) =>
            app.All<Control>().Where(control => control is Button || IsInput(control));

        // The text inside a date field has no edge of its own. The date field around it has one.
        private static bool IsInput(Control control) =>
            control is PasswordBox || control is ComboBox || control is DatePicker
            || (control is TextBox && !(control is DatePickerTextBox));

        // Looks at the real pixels: a line across the left side of the input must meet something darker than paper.
        private static void AssertInputsHaveAnEdge(AppWindow app)
        {
            const float paper = 0.9f;
            using (var picture = Evidence.Capture(app))
            {
                Assert.All(app.All<Control>().Where(IsInput), input =>
                {
                    var side = input.TranslatePoint(new Point(0, input.ActualHeight / 2), app.Content);
                    var shades = Enumerable.Range((int)side.X, 4)
                        .Select(x => picture.GetPixel(x, (int)side.Y).GetBrightness());
                    Assert.True(shades.Min() < paper, $"'{AppWindow.NameOf(input)}' has no visible edge");
                });
            }
        }

        private static bool IsOnASign(DependencyObject element) =>
            AppWindow.Around(element).Any(around => around.GetType().Name == "Sign");

        private static void AssertTextIsWhole(TextBlock text)
        {
            var needed = new FormattedText(
                text.Text, CultureInfo.CurrentCulture, text.FlowDirection,
                new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize,
                Brushes.Black, pixelsPerDip: 1).WidthIncludingTrailingWhitespace;
            Assert.True(text.TextWrapping != TextWrapping.NoWrap || text.ActualWidth >= needed - 1,
                $"'{text.Text}' needs {needed:F0} and has {text.ActualWidth:F0}");
        }

        // Inside a scrolling area a control may be below the edge, but never cut at the side.
        private static void AssertIsInside(FrameworkElement control)
        {
            const double rounding = 1;
            var canScroll = false;
            foreach (var around in AppWindow.Around(control).Skip(1).OfType<FrameworkElement>())
            {
                canScroll |= around is ScrollContentPresenter;
                var area = control.TransformToAncestor(around).TransformBounds(new Rect(control.RenderSize));
                var fits = area.Left >= -rounding && area.Right <= around.ActualWidth + rounding
                    && (canScroll || (area.Top >= -rounding && area.Bottom <= around.ActualHeight + rounding));
                Assert.True(fits || around is ItemsControl || around is Panel,
                    $"'{AppWindow.NameOf(control)}' at {area} is outside {around.GetType().Name} {around.RenderSize}");
            }
        }

        private static Color Colour(string name) => ((SolidColorBrush)Application.Current.FindResource(name)).Color;

        // The formula of the web accessibility guidelines (WCAG 2.2, 1.4.3).
        private static double Contrast(Color one, Color two)
        {
            var light = new[] { Luminance(one), Luminance(two) }.OrderByDescending(value => value).ToArray();
            return (light[0] + 0.05) / (light[1] + 0.05);
        }

        private static double Luminance(Color color)
        {
            double Part(byte value)
            {
                var part = value / 255.0;
                return part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Part(color.R) + 0.7152 * Part(color.G) + 0.0722 * Part(color.B);
        }
    }
}
