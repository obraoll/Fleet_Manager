using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FleetManager.Models;
using FleetManager.Services;
using FleetManager.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FleetManager.ViewModels
{
    public class FeaturesViewModel : ObservableObject
    {
        private readonly FuelPriceApiService _fuelPriceService;
        private readonly VehicleService _vehicleService;
        private readonly NotificationPersistenceService _notificationPersistence;
        private readonly VehicleCsvImportService _csvImport;
        private readonly BackupService _backup;
        private readonly WebhookNotificationService _webhook;
        private readonly VehicleApiClientService _apiClient;

        // FleetDbContext n'est pas utilisé directement ici, mais on le garde pour la compatibilité
        // avec l'ancien modèle et pour d’éventuelles évolutions.
        private readonly FleetDbContext _context;

        public FeaturesViewModel(
            FuelPriceApiService fuelPriceService,
            VehicleService vehicleService,
            FleetDbContext context,
            NotificationPersistenceService notificationPersistence,
            VehicleCsvImportService csvImport,
            BackupService backup,
            WebhookNotificationService webhook,
            VehicleApiClientService apiClient)
        {
            _fuelPriceService = fuelPriceService;
            _vehicleService = vehicleService;
            _context = context;
            _notificationPersistence = notificationPersistence ?? throw new ArgumentNullException(nameof(notificationPersistence));
            _csvImport = csvImport;
            _backup = backup;
            _webhook = webhook;
            _apiClient = apiClient;

            GetFuelPriceCommand = new AsyncRelayCommand(GetFuelPriceAsync);
            InsertVehicleSqlCommand = new AsyncRelayCommand(InsertVehicleSqlAsync);

            OpenApiFolderCommand = new RelayCommand(OpenApiFolder);
            OpenSwaggerCommand = new RelayCommand(OpenSwagger);
            ImportVehiclesCsvCommand = new AsyncRelayCommand(ImportVehiclesCsvAsync);
            BackupDatabaseCommand = new AsyncRelayCommand(BackupDatabaseAsync);
            TestWebhookCommand = new AsyncRelayCommand(TestWebhookAsync);
            SyncFromParcApiCommand = new AsyncRelayCommand(SyncFromParcApiAsync);
            OpenAuditLogCommand = new RelayCommand(OpenAuditLog);

            // Valeurs par défaut "utilisables" mais pas forcément automatiques.
            Annee = DateTime.Now.Year;
            VehicleTypes = new ObservableCollection<string>
            {
                "Voiture",
                "Camion",
                "Moto",
                "Utilitaire"
            };

            VehicleType = "Voiture";

            FuelPriceResult = "Cliquez sur “Actualiser” pour récupérer le prix du carburant.";
            JsonFilePath = "";

            SqlInsertResult = "Remplissez les champs puis cliquez sur “Insérer avec SQL paramétrée”.";

            ApiFolderPath = ComputeApiFolderPath();
        }

        // -----------------------------
        // Commandes
        // -----------------------------

        public IRelayCommand GetFuelPriceCommand { get; }
        public IRelayCommand InsertVehicleSqlCommand { get; }
        public RelayCommand OpenApiFolderCommand { get; }
        public RelayCommand OpenSwaggerCommand { get; }
        public IRelayCommand ImportVehiclesCsvCommand { get; }
        public IRelayCommand BackupDatabaseCommand { get; }
        public IRelayCommand TestWebhookCommand { get; }
        public IRelayCommand SyncFromParcApiCommand { get; }
        public RelayCommand OpenAuditLogCommand { get; }

        private string _integrationMessage = "Webhook : définissez Webhooks:Url dans appsettings.json. API : ApiSettings:BaseUrl.";
        public string IntegrationMessage
        {
            get => _integrationMessage;
            set => SetProperty(ref _integrationMessage, value);
        }

        private string _parcToolsMessage = "Import CSV (même format que l’export) et sauvegarde SQLite + CSV sur le Bureau.";
        public string ParcToolsMessage
        {
            get => _parcToolsMessage;
            set => SetProperty(ref _parcToolsMessage, value);
        }

        // -----------------------------
        // Prix carburant (API)
        // -----------------------------

        private string _fuelPriceResult = string.Empty;
        public string FuelPriceResult
        {
            get => _fuelPriceResult;
            set => SetProperty(ref _fuelPriceResult, value);
        }

        private string _jsonFilePath = string.Empty;
        public string JsonFilePath
        {
            get => _jsonFilePath;
            set => SetProperty(ref _jsonFilePath, value);
        }

        private async Task GetFuelPriceAsync()
        {
            try
            {
                FuelPriceResult = "Récupération en cours...";
                JsonFilePath = "";

                var (success, message, data) = await _fuelPriceService.GetFuelPricesAsync();

                if (success && data != null)
                {
                    FuelPriceResult =
                        "✅ Succès!\n\n" +
                        $"Type de carburant: {data.PrixNom ?? "N/A"}\n" +
                        $"Prix: {data.PrixValeur ?? "N/A"} €/L\n" +
                        $"Station: {data.Adresse ?? "N/A"}\n" +
                        $"Ville: {data.Ville ?? "N/A"}\n" +
                        $"Code postal: {data.Cp ?? "N/A"}\n" +
                        $"Mise à jour: {data.PrixMaj ?? "N/A"}\n\n" +
                        $"Message: {message}";

                    var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
                    JsonFilePath = Path.Combine(appDirectory, "fuel_prices.json");
                }
                else
                {
                    FuelPriceResult = $"❌ Erreur: {message}";
                }
            }
            catch (Exception ex)
            {
                FuelPriceResult = $"❌ Exception: {ex.Message}\n\nDétails: {ex.StackTrace}";
            }
        }

        // -----------------------------
        // Insertion véhicule (SQL paramétrée)
        // -----------------------------

        private string _immatriculation = string.Empty;
        public string Immatriculation
        {
            get => _immatriculation;
            set => SetProperty(ref _immatriculation, value);
        }

        private string _marque = string.Empty;
        public string Marque
        {
            get => _marque;
            set => SetProperty(ref _marque, value);
        }

        private string _modele = string.Empty;
        public string Modele
        {
            get => _modele;
            set => SetProperty(ref _modele, value);
        }

        private int _annee;
        public int Annee
        {
            get => _annee;
            set => SetProperty(ref _annee, value);
        }

        private string _vehicleType = "Voiture";
        public string VehicleType
        {
            get => _vehicleType;
            set => SetProperty(ref _vehicleType, value);
        }

        public ObservableCollection<string> VehicleTypes { get; }

        private string _sqlInsertResult = string.Empty;
        public string SqlInsertResult
        {
            get => _sqlInsertResult;
            set => SetProperty(ref _sqlInsertResult, value);
        }

        private async Task InsertVehicleSqlAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(Immatriculation) ||
                    string.IsNullOrWhiteSpace(Marque) ||
                    string.IsNullOrWhiteSpace(Modele))
                {
                    SqlInsertResult = "❌ Veuillez remplir les champs obligatoires (Immatriculation, Marque, Modèle).";
                    return;
                }

                SqlInsertResult = "Insertion en cours...";

                var vehicle = new Vehicle
                {
                    RegistrationNumber = Immatriculation.ToUpper().Trim(),
                    Brand = Marque.Trim(),
                    Model = Modele.Trim(),
                    Year = Annee,
                    VehicleType = VehicleType,
                    FuelType = "Essence",
                    CurrentMileage = 0,
                    TankCapacity = 50,
                    AverageFuelConsumption = 6.0m,
                    Status = "Actif",
                    CreatedAt = DateTime.Now
                };

                var (success, message, vehicleId) = await _vehicleService.InsertVehicleWithSqlAsync(vehicle);

                if (success)
                {
                    // Même logique que « Ajouter un véhicule » (SQL paramétré) : notification persistante + badge.
                    try
                    {
                        if (_notificationPersistence.ShouldNotifyVehicle(isDeletion: false))
                        {
                            _notificationPersistence.ReloadAppNotificationsFromDisk();
                            await _notificationPersistence.AddAppNotificationAsync(new DashboardAlert
                            {
                                Id = $"App_VehicleCreated_{Guid.NewGuid():N}",
                                Type = AlertType.VehicleInactive,
                                Title = "Véhicule ajouté",
                                Message = $"{vehicle.RegistrationNumber} - {vehicle.Brand} {vehicle.Model} ajouté via Fonctionnalités (SQL paramétré).",
                                VehicleRegistration = vehicle.RegistrationNumber,
                                Date = DateTime.Now,
                                Priority = AlertPriority.Medium
                            });
                        }
                    }
                    catch (Exception notifEx)
                    {
                        Debug.WriteLine($"Erreur notification insertion SQL (Fonctionnalités): {notifEx.Message}");
                    }

                    SqlInsertResult = $"✅ Succès!\n\n" +
                                       $"Véhicule inséré avec l'ID: {vehicleId}\n" +
                                       $"Immatriculation: {vehicle.RegistrationNumber}\n" +
                                       $"Marque: {vehicle.Brand}\n" +
                                       $"Modèle: {vehicle.Model}\n\n" +
                                       $"Message: {message}";
                }
                else
                {
                    SqlInsertResult = $"❌ Erreur: {message}";
                }
            }
            catch (Exception ex)
            {
                SqlInsertResult = $"❌ Exception: {ex.Message}\n\nDétails: {ex.StackTrace}";
            }
        }

        // -----------------------------
        // ParcVehiculesAPI (Swagger / dossier)
        // -----------------------------

        private string _apiFolderPath = string.Empty;
        public string ApiFolderPath
        {
            get => _apiFolderPath;
            set => SetProperty(ref _apiFolderPath, value);
        }

        private static string ComputeApiFolderPath()
        {
            // Remonter depuis bin/Debug/net*/ vers le root du projet.
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var fleetManagerDir = Path.GetFullPath(Path.Combine(baseDir, "..", "..", ".."));
            var apiPath = Path.Combine(fleetManagerDir, "ParcVehiculesAPI");

            if (Directory.Exists(apiPath))
                return apiPath;

            // Fallback si la structure diffère.
            var projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", ".."));
            var altPath = Path.Combine(projectRoot, "FleetManager", "ParcVehiculesAPI");
            return Directory.Exists(altPath) ? altPath : apiPath;
        }

        private void OpenApiFolder()
        {
            try
            {
                if (Directory.Exists(ApiFolderPath))
                {
                    Process.Start("explorer.exe", ApiFolderPath);
                    return;
                }

                MessageBox.Show(
                    $"Le dossier de l'API n'existe pas à l'emplacement:\n{ApiFolderPath}\n\nAssurez-vous que le projet ParcVehiculesAPI existe.",
                    "Dossier introuvable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Erreur lors de l'ouverture du dossier:\n{ex.Message}",
                    "Erreur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async Task ImportVehiclesCsvAsync()
        {
            try
            {
                var dlg = new OpenFileDialog
                {
                    Filter = "CSV (*.csv)|*.csv",
                    Title = "Importer des véhicules"
                };
                if (dlg.ShowDialog() != true)
                    return;

                var (c, u, msg) = await _csvImport.ImportAsync(dlg.FileName, updateExisting: true);
                ParcToolsMessage = $"{msg} (créés: {c}, MAJ: {u})";
                MessageBox.Show(msg, "Import CSV", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur import CSV:\n{ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task BackupDatabaseAsync()
        {
            try
            {
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                var folder = Path.Combine(desktop, "FleetManagerBackup");
                var (okDb, msgDb) = await _backup.BackupSqliteToFolderAsync(folder);
                var (okCsv, msgCsv) = await _backup.ExportVehiclesCsvToFolderAsync(folder);
                ParcToolsMessage = $"{msgDb} | {msgCsv}";
                MessageBox.Show(
                    okDb || okCsv ? $"{msgDb}\n{msgCsv}" : "Échec sauvegarde.",
                    "Sauvegarde",
                    MessageBoxButton.OK,
                    okDb || okCsv ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur sauvegarde:\n{ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenSwagger()
        {
            try
            {
                // Swagger du projet ParcVehiculesAPI
                // D'après le launchSettings.json actuel, l'API écoute sur http://localhost:5253
                var swaggerUrl = "http://localhost:5253/swagger";

                Process.Start(new ProcessStartInfo
                {
                    FileName = swaggerUrl,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Erreur lors de l'ouverture de Swagger:\n{ex.Message}",
                    "Erreur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async Task TestWebhookAsync()
        {
            try
            {
                IntegrationMessage = "Envoi webhook en cours...";
                await _webhook.SendAsync("test", new { message = "FleetManager test", host = Environment.MachineName });
                IntegrationMessage = "Webhook envoyé (vérifiez la réception côté serveur si Webhooks:Url est défini).";
                MessageBox.Show(
                    "Événement de test envoyé (silencieux si aucune URL configurée).",
                    "Webhook",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                IntegrationMessage = ex.Message;
                MessageBox.Show(ex.Message, "Webhook", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task SyncFromParcApiAsync()
        {
            try
            {
                IntegrationMessage = "Appel API en cours...";
                var (ok, msg, vehicles) = await _apiClient.GetAllVehiclesAsync();
                IntegrationMessage = msg;
                MessageBox.Show(
                    ok && vehicles != null
                        ? $"Synchronisation lecture : {vehicles.Count} véhicule(s) retourné(s) par l'API.\n{msg}"
                        : msg,
                    "API Parc véhicules",
                    MessageBoxButton.OK,
                    ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                IntegrationMessage = ex.Message;
                MessageBox.Show(ex.Message, "API", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenAuditLog()
        {
            try
            {
                var vm = App.ServiceProvider.GetRequiredService<AuditLogViewModel>();
                var w = new AuditLogWindow(vm)
                {
                    Owner = Application.Current.MainWindow,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                w.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Audit", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

