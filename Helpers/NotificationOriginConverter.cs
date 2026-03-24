using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace FleetManager.Helpers
{
    /// <summary>
    /// Convertit l'ID d'une notification en informations d'origine visuelle.
    /// - ID commençant par "App_" => action utilisateur
    /// - sinon => alerte système
    /// </summary>
    public class NotificationOriginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var id = value?.ToString() ?? string.Empty;
            var isAppNotification = id.StartsWith("App_", StringComparison.OrdinalIgnoreCase);
            var mode = parameter?.ToString() ?? "Text";

            return mode switch
            {
                "Background" => isAppNotification
                    ? (Brush)new SolidColorBrush(Color.FromRgb(219, 234, 254))  // bleu clair
                    : new SolidColorBrush(Color.FromRgb(220, 252, 231)),        // vert clair
                "Foreground" => isAppNotification
                    ? (Brush)new SolidColorBrush(Color.FromRgb(30, 64, 175))    // bleu fonce
                    : new SolidColorBrush(Color.FromRgb(22, 101, 52)),          // vert fonce
                _ => isAppNotification ? "Action utilisateur" : "Alerte systeme"
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

