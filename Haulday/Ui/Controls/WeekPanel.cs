using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Haulday.Models;

namespace Haulday.Ui.Controls
{
    /// <summary>Puts each child on its vehicle's row and across its days.</summary>
    internal sealed class WeekPanel : Panel
    {
        public static readonly DependencyProperty RowHeightProperty = DependencyProperty.Register(
            nameof(RowHeight), typeof(double), typeof(WeekPanel),
            new FrameworkPropertyMetadata(62.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty RowProperty = Place("Row", 0);
        public static readonly DependencyProperty ColumnProperty = Place("Column", 0);
        public static readonly DependencyProperty SpanProperty = Place("Span", 1);

        public double RowHeight
        {
            get => (double)GetValue(RowHeightProperty);
            set => SetValue(RowHeightProperty, value);
        }

        public static int GetRow(DependencyObject child) => (int)child.GetValue(RowProperty);

        public static void SetRow(DependencyObject child, int value) => child.SetValue(RowProperty, value);

        public static int GetColumn(DependencyObject child) => (int)child.GetValue(ColumnProperty);

        public static void SetColumn(DependencyObject child, int value) => child.SetValue(ColumnProperty, value);

        public static int GetSpan(DependencyObject child) => (int)child.GetValue(SpanProperty);

        public static void SetSpan(DependencyObject child, int value) => child.SetValue(SpanProperty, value);

        protected override Size MeasureOverride(Size available)
        {
            var children = InternalChildren.Cast<UIElement>().ToList();
            foreach (var child in children)
                child.Measure(new Size(available.Width / Week.Days * GetSpan(child), RowHeight));
            // The width comes from the parent; only the number of rows is ours to say.
            return new Size(0, children.Select(child => GetRow(child) + 1).DefaultIfEmpty(0).Max() * RowHeight);
        }

        protected override Size ArrangeOverride(Size size)
        {
            var day = size.Width / Week.Days;
            foreach (UIElement child in InternalChildren)
            {
                child.Arrange(new Rect(
                    GetColumn(child) * day, GetRow(child) * RowHeight, day * GetSpan(child), RowHeight));
            }
            return size;
        }

        private static DependencyProperty Place(string name, int start) => DependencyProperty.RegisterAttached(
            name, typeof(int), typeof(WeekPanel),
            new FrameworkPropertyMetadata(start, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    }
}
