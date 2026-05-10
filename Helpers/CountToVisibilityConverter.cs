using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FleetManager.Helpers
{
    /// <summary>Visible si la valeur entière est strictement positive.</summary>
    public sealed class CountToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int i)
                return i > 0 ? Visibility.Visible : Visibility.Collapsed;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
