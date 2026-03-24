using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using FleetManager.Models;

namespace FleetManager.Helpers
{
    /// <summary>
    /// Priorité d'alerte → couleur de bordure / accent UI.
    /// </summary>
    public class AlertPriorityBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AlertPriority priority)
            {
                var c = priority switch
                {
                    AlertPriority.Critical => Color.FromRgb(220, 38, 38),
                    AlertPriority.High => Color.FromRgb(234, 88, 12),
                    AlertPriority.Medium => Color.FromRgb(37, 99, 235),
                    AlertPriority.Low => Color.FromRgb(22, 163, 74),
                    _ => Color.FromRgb(148, 163, 184)
                };
                return new SolidColorBrush(c);
            }
            return Brushes.SlateGray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotImplementedException();
    }
}
