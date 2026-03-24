using System;

namespace FleetManager.Services
{
    /// <summary>
    /// Point d'entrée léger pour la navigation globale (ex. depuis les notifications).
    /// </summary>
    public interface IApplicationNavigationService
    {
        void RegisterHandler(Action<string?>? handler);
        void RegisterViewNavigation(Action<string?>? handler);
        void NavigateToVehicleByRegistration(string? registration);
        void NavigateToView(string? viewName);
    }

    public sealed class ApplicationNavigationService : IApplicationNavigationService
    {
        private Action<string?>? _handler;
        private Action<string?>? _viewHandler;

        public void RegisterHandler(Action<string?>? handler)
        {
            _handler = handler;
        }

        public void RegisterViewNavigation(Action<string?>? handler)
        {
            _viewHandler = handler;
        }

        public void NavigateToVehicleByRegistration(string? registration)
        {
            if (string.IsNullOrWhiteSpace(registration))
                return;
            _handler?.Invoke(registration.Trim());
        }

        public void NavigateToView(string? viewName)
        {
            if (string.IsNullOrWhiteSpace(viewName))
                return;
            _viewHandler?.Invoke(viewName.Trim());
        }
    }
}
