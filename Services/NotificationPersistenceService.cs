using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace FleetManager.Services
{
    /// <summary>
    /// Service pour persister les notifications supprimées
    /// </summary>
    public class NotificationPersistenceService
    {
        /// <summary>
        /// Déclenché après une modification des notifications applicatives (fichier à jour).
        /// Permet de rafraîchir le badge cloche sans fermer la fenêtre Notifications.
        /// </summary>
        public event Action? AppNotificationsChanged;

        private readonly object _appNotificationsSync = new();
        private readonly string _storageFilePath;
        private readonly string _appNotificationsFilePath;
        private readonly string _appNotificationSettingsFilePath;
        private HashSet<string> _deletedNotificationIds = new();
        private List<Models.DashboardAlert> _appNotifications = new();
        private AppNotificationSettings _appNotificationSettings = new();

        public NotificationPersistenceService()
        {
            // Utiliser le dossier AppData de l'utilisateur
            var appDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "FleetManager");

            // Créer le dossier s'il n'existe pas
            if (!Directory.Exists(appDataFolder))
            {
                Directory.CreateDirectory(appDataFolder);
            }

            _storageFilePath = Path.Combine(appDataFolder, "deleted_notifications.json");
            _appNotificationsFilePath = Path.Combine(appDataFolder, "app_notifications.json");
            _appNotificationSettingsFilePath = Path.Combine(appDataFolder, "app_notification_settings.json");
            LoadDeletedNotifications();
            lock (_appNotificationsSync)
            {
                LoadAppNotifications();
            }
            LoadAppNotificationSettings();
        }

        /// <summary>
        /// Charge les IDs des notifications supprimées depuis le fichier
        /// </summary>
        private void LoadDeletedNotifications()
        {
            try
            {
                if (File.Exists(_storageFilePath))
                {
                    var json = File.ReadAllText(_storageFilePath);
                    var ids = JsonSerializer.Deserialize<List<string>>(json);
                    if (ids != null)
                    {
                        _deletedNotificationIds = new HashSet<string>(ids);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement des notifications supprimées: {ex.Message}");
                _deletedNotificationIds = new HashSet<string>();
            }
        }

        /// <summary>
        /// Charge les notifications d'actions applicatives persistées.
        /// </summary>
        private void LoadAppNotifications()
        {
            try
            {
                if (!File.Exists(_appNotificationsFilePath))
                {
                    _appNotifications = new List<Models.DashboardAlert>();
                    return;
                }

                var json = File.ReadAllText(_appNotificationsFilePath);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var items = JsonSerializer.Deserialize<List<Models.DashboardAlert>>(json, options);
                _appNotifications = items ?? new List<Models.DashboardAlert>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement des notifications applicatives: {ex.Message}");
                _appNotifications = new List<Models.DashboardAlert>();
            }
        }

        /// <summary>
        /// Recharge les notifications applicatives depuis le disque (ex: après écriture par un autre flux ou processus).
        /// </summary>
        public void ReloadAppNotificationsFromDisk()
        {
            lock (_appNotificationsSync)
            {
                LoadAppNotifications();
            }
        }

        private void LoadAppNotificationSettings()
        {
            try
            {
                if (!File.Exists(_appNotificationSettingsFilePath))
                {
                    _appNotificationSettings = new AppNotificationSettings();
                    return;
                }

                var json = File.ReadAllText(_appNotificationSettingsFilePath);
                var settings = JsonSerializer.Deserialize<AppNotificationSettings>(json);
                _appNotificationSettings = settings ?? new AppNotificationSettings();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur chargement paramètres notifications: {ex.Message}");
                _appNotificationSettings = new AppNotificationSettings();
            }
        }

        /// <summary>
        /// Sauvegarde les IDs des notifications supprimées dans le fichier
        /// </summary>
        private async Task SaveDeletedNotificationsAsync()
        {
            try
            {
                var json = JsonSerializer.Serialize(_deletedNotificationIds.ToList(), new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                await File.WriteAllTextAsync(_storageFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors de la sauvegarde des notifications supprimées: {ex.Message}");
            }
        }

        /// <summary>
        /// Sauvegarde les notifications applicatives persistées.
        /// </summary>
        private async Task SaveAppNotificationsAsync()
        {
            try
            {
                string json;
                lock (_appNotificationsSync)
                {
                    json = JsonSerializer.Serialize(_appNotifications, new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });
                }

                await File.WriteAllTextAsync(_appNotificationsFilePath, json);
                AppNotificationsChanged?.Invoke();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors de la sauvegarde des notifications applicatives: {ex.Message}");
            }
        }

        private async Task SaveAppNotificationSettingsAsync()
        {
            try
            {
                var json = JsonSerializer.Serialize(_appNotificationSettings, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                await File.WriteAllTextAsync(_appNotificationSettingsFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur sauvegarde paramètres notifications: {ex.Message}");
            }
        }

        /// <summary>
        /// Obtient tous les IDs des notifications supprimées
        /// </summary>
        public HashSet<string> GetDeletedNotificationIds()
        {
            return new HashSet<string>(_deletedNotificationIds);
        }

        /// <summary>
        /// Ajoute une notification à la liste des supprimées
        /// </summary>
        public async Task MarkAsDeletedAsync(string notificationId)
        {
            if (string.IsNullOrWhiteSpace(notificationId))
                return;

            _deletedNotificationIds.Add(notificationId);
            await SaveDeletedNotificationsAsync();
        }

        /// <summary>
        /// Marque plusieurs notifications comme supprimées
        /// </summary>
        public async Task MarkMultipleAsDeletedAsync(IEnumerable<string> notificationIds)
        {
            if (notificationIds == null)
                return;

            var added = false;
            foreach (var id in notificationIds)
            {
                if (!string.IsNullOrWhiteSpace(id) && _deletedNotificationIds.Add(id))
                {
                    added = true;
                }
            }

            if (added)
            {
                await SaveDeletedNotificationsAsync();
            }
        }

        /// <summary>
        /// Vérifie si une notification est supprimée
        /// </summary>
        public bool IsDeleted(string notificationId)
        {
            return !string.IsNullOrWhiteSpace(notificationId) && _deletedNotificationIds.Contains(notificationId);
        }

        /// <summary>
        /// Supprime une notification de la liste des supprimées (pour la restaurer)
        /// </summary>
        public async Task RestoreAsync(string notificationId)
        {
            if (string.IsNullOrWhiteSpace(notificationId))
                return;

            if (_deletedNotificationIds.Remove(notificationId))
            {
                await SaveDeletedNotificationsAsync();
            }
        }

        /// <summary>
        /// Efface toutes les notifications supprimées (reset complet)
        /// </summary>
        public async Task ClearAllAsync()
        {
            _deletedNotificationIds.Clear();
            await SaveDeletedNotificationsAsync();
        }

        /// <summary>
        /// Efface toutes les données de notification persistées (fichiers AppData) après vidage de la base.
        /// </summary>
        public async Task ResetPersistedNotificationsAsync()
        {
            _deletedNotificationIds.Clear();
            lock (_appNotificationsSync)
            {
                _appNotifications.Clear();
            }
            _appNotificationSettings = new AppNotificationSettings();
            await SaveDeletedNotificationsAsync();
            await SaveAppNotificationsAsync();
            await SaveAppNotificationSettingsAsync();
        }

        /// <summary>
        /// Récupère les notifications applicatives (actions utilisateur) persistées.
        /// </summary>
        public List<Models.DashboardAlert> GetAppNotifications()
        {
            // Retourne une copie pour éviter les modifications externes.
            return _appNotifications
                .OrderByDescending(a => a.Date)
                .ToList();
        }

        /// <summary>
        /// Ajoute une notification applicative (ex: véhicule ajouté, plein enregistré, maintenance créée).
        /// </summary>
        public async Task AddAppNotificationAsync(Models.DashboardAlert alert)
        {
            if (alert == null) return;

            if (string.IsNullOrWhiteSpace(alert.Id))
            {
                alert.Id = $"App_{Guid.NewGuid():N}";
            }

            if (alert.Date == default)
            {
                alert.Date = DateTime.Now;
            }

            lock (_appNotificationsSync)
            {
                // Évite les doublons d'ID.
                if (_appNotifications.Any(a => a.Id == alert.Id))
                {
                    return;
                }

                _appNotifications.Add(alert);

                // Garde un historique raisonnable.
                const int maxItems = 300;
                if (_appNotifications.Count > maxItems)
                {
                    _appNotifications = _appNotifications
                        .OrderByDescending(a => a.Date)
                        .Take(maxItems)
                        .ToList();
                }
            }

            await SaveAppNotificationsAsync();
        }

        public AppNotificationSettings GetAppNotificationSettings()
        {
            return new AppNotificationSettings
            {
                EnableVehicleNotifications = _appNotificationSettings.EnableVehicleNotifications,
                EnableFuelNotifications = _appNotificationSettings.EnableFuelNotifications,
                EnableMaintenanceNotifications = _appNotificationSettings.EnableMaintenanceNotifications,
                EnableDeletionNotifications = _appNotificationSettings.EnableDeletionNotifications
            };
        }

        public async Task UpdateAppNotificationSettingsAsync(AppNotificationSettings settings)
        {
            if (settings == null) return;
            _appNotificationSettings = settings;
            await SaveAppNotificationSettingsAsync();
        }

        public bool ShouldNotifyVehicle(bool isDeletion) =>
            _appNotificationSettings.EnableVehicleNotifications &&
            (!isDeletion || _appNotificationSettings.EnableDeletionNotifications);

        public bool ShouldNotifyFuel() => _appNotificationSettings.EnableFuelNotifications;

        public bool ShouldNotifyMaintenance(bool isDeletion) =>
            _appNotificationSettings.EnableMaintenanceNotifications &&
            (!isDeletion || _appNotificationSettings.EnableDeletionNotifications);
    }

    public class AppNotificationSettings
    {
        public bool EnableVehicleNotifications { get; set; } = true;
        public bool EnableFuelNotifications { get; set; } = true;
        public bool EnableMaintenanceNotifications { get; set; } = true;
        public bool EnableDeletionNotifications { get; set; } = true;
    }
}

