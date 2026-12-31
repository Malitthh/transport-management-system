using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests.Support
{
    /// <summary>
    /// Uses a window like a person does: finds things by the words on the screen, types, chooses and clicks.
    /// A button that is covered or out of reach cannot be clicked here either.
    /// </summary>
    internal sealed class AppWindow
    {
        private static Exception _failure;
        private static readonly Dispatcher Screen = StartScreen();

        private AppWindow(Window window) => Window = window;

        public Window Window { get; }
        public FrameworkElement Content => (FrameworkElement)VisualTreeHelper.GetChild(Window, 0);

        /// <summary>What a screen reader would say by itself: the message after saving, or a problem.</summary>
        public string Status => string.Join(" ", All<TextBlock>()
            .Where(text => AutomationProperties.GetLiveSetting(text) != AutomationLiveSetting.Off)
            .Select(text => text.Text).Where(text => text != ""));

        public string[] Buttons => All<Button>().Select(NameOf).ToArray();
        public string[] Texts => All<TextBlock>().Select(text => text.Text).ToArray();
        public ListBox List => All<ListBox>().Single();
        public string[] Rows => List.Items.Cast<RecordLine>().Select(line => line.Title).ToArray();

        /// <summary>Opens the window on the screen thread. A failure there fails the test here.</summary>
        public static void Show(Func<Window> create, Action<AppWindow> test) => Screen.Invoke(() =>
        {
            var window = create();
            window.Show();
            try
            {
                var app = new AppWindow(window);
                app.Settle();
                test(app);
            }
            finally
            {
                window.Close();
            }
        });

        public void Type(string label, string text)
        {
            var box = Find<Control>(label, control => control is TextBox || control is PasswordBox);
            Assert.True(box.IsEnabled, $"'{label}' cannot be changed");
            if (box is PasswordBox secret)
                secret.Password = text;
            else
                ((TextBox)box).Text = text;
            Settle();
        }

        public void Pick(string label, DateTime day)
        {
            Find<DatePicker>(label).SelectedDate = day;
            Settle();
        }

        public void Choose(string label, string choice)
        {
            var found = Find<ComboBox>(label).Items.Cast<Choice>()
                .SingleOrDefault(item => item.Text == choice || item.Text.StartsWith(choice + ","));
            Assert.True(found != null, $"'{label}' has no '{choice}', only: {string.Join("; ", Choices(label))}");
            Find<ComboBox>(label).SelectedItem = found;
            Settle();
        }

        public string[] Choices(string label) =>
            Find<ComboBox>(label).Items.Cast<Choice>().Select(choice => choice.Text).ToArray();

        public string Value(string label)
        {
            var box = Find<Control>(label, control => control is TextBox || control is PasswordBox
                || control is ComboBox || control is DatePicker);
            return box is TextBox text ? text.Text
                : box is PasswordBox secret ? secret.Password
                : box is DatePicker date ? date.SelectedDate?.ToString("yyyy-MM-dd") ?? ""
                : (((ComboBox)box).SelectedItem as Choice)?.Text ?? "";
        }

        public bool CanChange(string label) => Find<Control>(label, control => !(control is Button)).IsEnabled;

        public void Click(string name)
        {
            var button = Find<Button>(name);
            button.BringIntoView();
            Settle();
            Assert.True(button.IsEnabled, $"'{name}' is switched off");

            var middle = button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight / 2), Window);
            var hit = Window.InputHitTest(middle) as DependencyObject;
            Assert.True(hit != null && Around(hit).Contains(button), $"'{name}' is covered by {hit}");

            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            Settle();
        }

        public void OpenRow(string title)
        {
            var line = List.Items.Cast<RecordLine>().First(item => item.Title == title);
            List.ScrollIntoView(line);
            List.SelectedItem = line;
            Settle();
        }

        public void Resize(double width, double height)
        {
            (Window.Width, Window.Height) = (width, height);
            Settle();
        }

        /// <summary>Everything of this kind that a person can see now.</summary>
        public IEnumerable<T> All<T>() where T : FrameworkElement =>
            Inside(Window).OfType<T>().Where(element => element.IsVisible);

        public static IEnumerable<DependencyObject> Around(DependencyObject element)
        {
            for (; element != null; element = VisualTreeHelper.GetParent(element))
                yield return element;
        }

        public static string NameOf(FrameworkElement element) => AutomationProperties.GetName(element) is var name
            && name != "" ? name : (element as ContentControl)?.Content as string ?? "";

        private T Find<T>(string name, Func<T, bool> fits = null) where T : FrameworkElement
        {
            // The parts inside a control carry its name too. The control itself is the outermost one.
            var found = All<T>().Where(element => NameOf(element) == name && (fits == null || fits(element))).ToList();
            found = found.Where(element => !Around(element).Skip(1).Intersect(found).Any()).ToList();
            Assert.True(found.Count == 1, $"Expected one {typeof(T).Name} called '{name}', found {found.Count}");
            return found[0];
        }

        private static IEnumerable<DependencyObject> Inside(DependencyObject parent) =>
            Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent))
                .Select(index => VisualTreeHelper.GetChild(parent, index))
                .SelectMany(child => new[] { child }.Concat(Inside(child)));

        // Lets the app finish what it was doing, such as showing a new page.
        public void Settle()
        {
            Screen.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            var failure = Interlocked.Exchange(ref _failure, null);
            if (failure != null)
                ExceptionDispatchInfo.Capture(failure).Throw();
        }

        // WPF allows one App per process, on one special kind of thread. All tests share it.
        private static Dispatcher StartScreen()
        {
            Dispatcher screen = null;
            var ready = new ManualResetEventSlim();
            var thread = new Thread(() =>
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("en-AU");
                new App { ShutdownMode = ShutdownMode.OnExplicitShutdown }.InitializeComponent();
                screen = Dispatcher.CurrentDispatcher;
                screen.UnhandledException += (sender, e) => (_failure, e.Handled) = (e.Exception, true);
                ready.Set();
                Dispatcher.Run();
            })
            { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            ready.Wait();
            return screen;
        }
    }
}
