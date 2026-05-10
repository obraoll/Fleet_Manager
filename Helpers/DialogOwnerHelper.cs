using System.Linq;
using System.Windows;
using FleetManager.Views;

namespace FleetManager.Helpers
{
    /// <summary>
    /// WPF n’accepte pas <see cref="Window.Owner"/> si la fenêtre parente n’a pas été affichée (Show).
    /// <see cref="Application.Current.MainWindow"/> peut encore référencer la fenêtre de login fermée ou un état incohérent.
    /// </summary>
    public static class DialogOwnerHelper
    {
        /// <summary>
        /// Retourne la fenêtre principale de l’app (FleetManager) si elle est chargée et visible.
        /// </summary>
        public static Window? TryGetMainApplicationWindow()
        {
            if (Application.Current == null)
                return null;

            return Application.Current.Windows.OfType<MainWindow>()
                .FirstOrDefault(w => w.IsLoaded && w.IsVisible);
        }

        public static void SetDialogOwner(Window dialog)
        {
            var owner = TryGetMainApplicationWindow();
            if (owner != null)
            {
                dialog.Owner = owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
        }
    }
}
