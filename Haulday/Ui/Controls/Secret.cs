using System.Windows;
using System.Windows.Controls;

namespace Haulday.Ui.Controls
{
    /// <summary>Lets a model read a PasswordBox. WPF leaves this out so nobody does it by accident.</summary>
    internal static class Secret
    {
        public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            "Text", typeof(string), typeof(Secret),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextChanged));

        public static string GetText(DependencyObject box) => (string)box.GetValue(TextProperty);

        public static void SetText(DependencyObject box, string value) => box.SetValue(TextProperty, value);

        private static void OnTextChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            var box = (PasswordBox)element;
            box.PasswordChanged -= OnTyped;
            // Writing the same text again would move the cursor to the start while someone types.
            if (box.Password != (string)e.NewValue)
                box.Password = (string)e.NewValue ?? "";
            box.PasswordChanged += OnTyped;
        }

        private static void OnTyped(object sender, RoutedEventArgs e)
        {
            var box = (PasswordBox)sender;
            box.SetCurrentValue(TextProperty, box.Password);
        }
    }
}
