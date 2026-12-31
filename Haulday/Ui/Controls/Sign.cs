using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Haulday.Ui.Controls
{
    /// <summary>The shape of a road direction sign: flat where it starts, pointed where it leads.</summary>
    internal sealed class Sign : Decorator
    {
        private const double Corner = 5;
        private const double LongestPoint = 15;

        public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
            nameof(Fill), typeof(Brush), typeof(Sign),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty HasPointProperty = DependencyProperty.Register(
            nameof(HasPoint), typeof(bool), typeof(Sign),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }

        /// <summary>False when the trip goes on after the last day on the board.</summary>
        public bool HasPoint { get => (bool)GetValue(HasPointProperty); set => SetValue(HasPointProperty, value); }

        protected override void OnRender(DrawingContext drawing)
        {
            var (width, height) = (RenderSize.Width, RenderSize.Height);
            var point = HasPoint ? Math.Min(LongestPoint, Math.Min(height / 3, width)) : 0;
            var corner = Math.Min(Corner, width / 2);
            var round = new Size(corner, corner);

            var shape = new StreamGeometry();
            using (var pen = shape.Open())
            {
                pen.BeginFigure(new Point(corner, 0), isFilled: true, isClosed: true);
                pen.LineTo(new Point(width - point, 0), false, false);
                pen.LineTo(new Point(width, height / 2), false, false);
                pen.LineTo(new Point(width - point, height), false, false);
                pen.LineTo(new Point(corner, height), false, false);
                pen.ArcTo(new Point(0, height - corner), round, 0, false, SweepDirection.Clockwise, false, false);
                pen.LineTo(new Point(0, corner), false, false);
                pen.ArcTo(new Point(corner, 0), round, 0, false, SweepDirection.Clockwise, false, false);
            }
            drawing.DrawGeometry(Fill, null, shape);
        }
    }
}
