using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FleetManager.Models;
using FleetManager.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FleetManager.ViewModels
{
    public class NotificationsViewModel : ObservableObject
    {
        private readonly StatisticsService _statisticsService;
        private readonly NotificationPersistenceService _persistenceService;
        private readonly IApplicationNavigationService _navigationService;
        private ObservableCollection<DashboardAlert> _allAlerts = new();
        private ObservableCollection<DashboardAlert> _visibleAlerts = new();
        private bool _isLoading;
        private string _statusMessage = string.Empty;

        public NotificationsViewModel(StatisticsService statisticsService, NotificationPersistenceService persistenceService, IApplicationNavigationService navigationService)
        {
            _statisticsService = statisticsService ?? throw new ArgumentNullException(nameof(statisticsService));
            _persistenceService = persistenceService ?? throw new ArgumentNullException(nameof(persistenceService));
            _navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
            
            DeleteAlertCommand = new AsyncRelayCommand<DashboardAlert>(DeleteAlertAsync);
            DeleteAllAlertsCommand = new AsyncRelayCommand(DeleteAllAlertsAsync);
            LoadAlertsCommand = new AsyncRelayCommand(LoadAlertsAsync);
            OpenNotificationCommand = new RelayCommand<DashboardAlert>(OpenNotification);
        }

        /// <summary>Permet à la fenêtre de se fermer après navigation.</summary>
        public Action? CloseWindowAction { get; set; }

        public ObservableCollection<DashboardAlert> VisibleAlerts
        {
            get => _visibleAlerts;
            set
            {
                if (SetProperty(ref _visibleAlerts, value))
                {
                    OnPropertyChanged(nameof(NotificationCount));
                    OnPropertyChanged(nameof(HasNotifications));
                    OnPropertyChanged(nameof(HasNoNotifications));
                }
            }
        }

        public int NotificationCount => VisibleAlerts?.Count ?? 0;
        public bool HasNotifications => NotificationCount > 0;
        public bool HasNoNotifications => !HasNotifications;

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ICommand DeleteAlertCommand { get; }
        public ICommand DeleteAllAlertsCommand { get; }
        public ICommand LoadAlertsCommand { get; }
        public ICommand OpenNotificationCommand { get; }

        private void OpenNotification(DashboardAlert? alert)
        {
            if (alert == null)
                return;
            if (!string.IsNullOrWhiteSpace(alert.VehicleRegistration))
            {
                _navigationService.NavigateToVehicleByRegistration(alert.VehicleRegistration);
                CloseWindowAction?.Invoke();
            }
            else
            {
                StatusMessage = "Aucune immatriculation liée à cette notification.";
            }
        }

        private async Task LoadAlertsAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Chargement des notifications...";

                // Recharger depuis le disque pour éviter un état mémoire obsolète (écritures concurrentes / autre processus).
                _persistenceService.ReloadAppNotificationsFromDisk();

                List<DashboardAlert> dashboardAlerts;
                try
                {
                    // 1) Alertes calculées (maintenance, assurance, etc.)
                    dashboardAlerts = await _statisticsService.GetDashboardAlertsAsync();
                }
                catch (Exception statsEx)
                {
                    // Important: ne pas bloquer l'affichage des notifications d'actions
                    // si les alertes statistiques échouent.
                    System.Diagnostics.Debug.WriteLine($"Erreur chargement alertes système: {statsEx.Message}");
                    dashboardAlerts = new List<DashboardAlert>();
                }

                // 2) Notifications d'actions applicatives (ajouts/modifs/suppressions) persistées.
                var appNotifications = _persistenceService.GetAppNotifications();

                var merged = dashboardAlerts
                    .Concat(appNotifications)
                    .GroupBy(a => a.Id)
                    .Select(g => g.First())
                    .OrderByDescending(a => a.Date)
                    .ToList();

                _allAlerts = new ObservableCollection<DashboardAlert>(merged);
                ApplyFilters();
                StatusMessage = HasNotifications
                    ? $"{NotificationCount} notification(s)."
                    : "Aucune notification pour le moment.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement des alertes: {ex.Message}");
                StatusMessage = $"Erreur lors du chargement: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DeleteAlertAsync(DashboardAlert? alert)
        {
            if (alert == null) return;

            // Sauvegarder la suppression de manière permanente
            await _persistenceService.MarkAsDeletedAsync(alert.Id);
            ApplyFilters();
            StatusMessage = HasNotifications
                ? $"{NotificationCount} notification(s) restante(s)."
                : "Aucune notification pour le moment.";
        }

        private async Task DeleteAllAlertsAsync()
        {
            if (_visibleAlerts.Count == 0) return;

            // Récupérer tous les IDs des alertes visibles
            var idsToDelete = _visibleAlerts.Select(a => a.Id).ToList();
            
            // Sauvegarder la suppression de manière permanente
            await _persistenceService.MarkMultipleAsDeletedAsync(idsToDelete);
            ApplyFilters();
            StatusMessage = "Toutes les notifications visibles ont été supprimées.";
        }

        private void ApplyFilters()
        {
            // Récupérer les IDs supprimés depuis le service de persistance
            var deletedIds = _persistenceService.GetDeletedNotificationIds();
            
            var filtered = _allAlerts
                .Where(alert => !deletedIds.Contains(alert.Id))
                .OrderByDescending(alert => alert.Date)
                .ToList();

            VisibleAlerts = new ObservableCollection<DashboardAlert>(filtered);
        }

        public void Initialize()
        {
            LoadAlertsCommand.Execute(null);
        }
    }
}

