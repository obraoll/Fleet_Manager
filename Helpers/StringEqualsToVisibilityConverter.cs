using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FleetManager.Helpers
{
    /// <summary>Visible si la chaîne (CurrentRoute) égale le ConverterParameter.</summary>
    public sealed class StringEqualsToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var a = value?.ToString() ?? string.Empty;
            var b = parameter?.ToString() ?? string.Empty;
            return string.Equals(a, b, StringComparison.Ordinal) ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
