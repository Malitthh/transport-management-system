using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Haulday.Tests.Support;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>Reads the colours from Theme.xaml and works out if people can read them.</summary>
    [Trait("Risk", "R6")]
    public class ThemeTests
    {
        private const double ReadableContrast = 4.5;

        private static readonly XDocument Theme =
            XDocument.Load(Path.Combine(Repo.Root, "Haulday", "Ui", "Theme.xaml"));

        [Theory]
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
        public void Colours_have_enough_contrast_to_read(string text, string background) =>
            Assert.InRange(Contrast(Colour(text), Colour(background)), ReadableContrast, 21);

        private static Color Colour(string name)
        {
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            var brush = Theme.Descendants().Single(element => (string)element.Attribute(x + "Key") == name);
            return ColorTranslator.FromHtml((string)brush.Attribute("Color"));
        }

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
