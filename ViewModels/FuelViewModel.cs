using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Input;
using FleetManager.Helpers;
using FleetManager.Models;
using FleetManager.Services;
using FleetManager.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace FleetManager.ViewModels
{
    public class FuelViewModel : BaseViewModel
    {
        private readonly FuelService _fuelService;
        private readonly VehicleService _vehicleService;
        private readonly FuelPriceApiService _fuelPriceService;
        private readonly AuthenticationService _authService;
        private readonly IServiceProvider _serviceProvider;
        private readonly FleetActivityNotifier _fleetActivityNotifier;
        private readonly FuelBulkCsvImportService _fuelCsvImport;
        private ObservableCollection<FuelRecord> _fuelRecords = new();
        private ObservableCollection<FuelRecord> _allFuelRecords = new(); // Tous les enregistrements (non filtrés)
        private ObservableCollection<Vehicle> _vehicles = new();
        private Vehicle? _selectedVehicle;
        private FuelRecord? _selectedFuelRecord;
        private string _searchText = string.Empty;

        private string _fuelPriceResult = "Ouvrez la section « Prix de référence (API) » puis Actualiser, ou consultez l’aperçu des pleins ci-dessus.";
        private string _fuelPriceHighlight = "Prix référence : —";
        private string _jsonFilePath = "";
        private string _fuelPriceSummaryCompact = "Prix (API gouv) : non chargé";
        private bool _fuelPriceBannerIsWarning = true;
        private string _fuelListSummary = "Chargement…";

        public FuelViewModel(
            FuelService fuelService,
            VehicleService vehicleService,
            FuelPriceApiService fuelPriceService,
            AuthenticationService authService,
            IServiceProvider serviceProvider,
            FleetActivityNotifier fleetActivityNotifier,
            FuelBulkCsvImportService fuelCsvImport)
        {
            _fuelService = fuelService;
            _vehicleService = vehicleService;
            _fuelPriceService = fuelPriceService;
            _authService = authService;
            _serviceProvider = serviceProvider;
            _fleetActivityNotifier = fleetActivityNotifier;
            _fuelCsvImport = fuelCsvImport;
            LoadDataCommand = new AsyncRelayCommand(LoadDataAsync);
            AddFuelRecordCommand = new AsyncRelayCommand(AddFuelRecordAsync);
            EditFuelRecordCommand = new AsyncRelayCommand(EditFuelRecordAsync);
            DeleteFuelRecordCommand = new AsyncRelayCommand(DeleteFuelRecordAsync);
            ResetFiltersCommand = new AsyncRelayCommand(ResetFiltersAsync);
            GetFuelPriceCommand = new AsyncRelayCommand(GetFuelPriceAsync);
            ImportFuelCsvCommand = new AsyncRelayCommand(ImportFuelCsvAsync);

            JsonFilePath = fuelPriceService.JsonFilePath;

            // Charger les données au démarrage
            _ = LoadDataAsync(null);
        }

        public ObservableCollection<FuelRecord> FuelRecords
        {
            get => _fuelRecords;
            set
            {
                if (SetProperty(ref _fuelRecords, value))
                    OnPropertyChanged(nameof(HasFuelRecords));
            }
        }

        /// <summary>Liste filtrée non vide (aperçu des pleins).</summary>
        public bool HasFuelRecords => _fuelRecords != null && _fuelRecords.Count > 0;

        public ObservableCollection<Vehicle> Vehicles
        {
            get => _vehicles;
            set => SetProperty(ref _vehicles, value);
        }

        public Vehicle? SelectedVehicle
        {
            get => _selectedVehicle;
            set
            {
                if (SetProperty(ref _selectedVehicle, value))
                {
                    _ = ApplyFiltersAsync();
                }
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    _ = ApplyFiltersAsync();
                }
            }
        }

        public FuelRecord? SelectedFuelRecord
        {
            get => _selectedFuelRecord;
            set => SetProperty(ref _selectedFuelRecord, value);
        }

        public ICommand LoadDataCommand { get; }
        public AsyncRelayCommand AddFuelRecordCommand { get; }
        public AsyncRelayCommand EditFuelRecordCommand { get; }
        public AsyncRelayCommand DeleteFuelRecordCommand { get; }
        public AsyncRelayCommand ResetFiltersCommand { get; }
        public AsyncRelayCommand GetFuelPriceCommand { get; }
        public AsyncRelayCommand ImportFuelCsvCommand { get; }

        public string FuelPriceResult
        {
            get => _fuelPriceResult;
            set => SetProperty(ref _fuelPriceResult, value);
        }

        public string FuelPriceHighlight
        {
            get => _fuelPriceHighlight;
            set => SetProperty(ref _fuelPriceHighlight, value);
        }

        public string JsonFilePath
        {
            get => _jsonFilePath;
            set => SetProperty(ref _jsonFilePath, value);
        }

        /// <summary>Résumé une ligne pour l’en-tête repliable (API).</summary>
        public string FuelPriceSummaryCompact
        {
            get => _fuelPriceSummaryCompact;
            set => SetProperty(ref _fuelPriceSummaryCompact, value);
        }

        /// <summary>Vrai si le prix n’est pas fiable (bannière orange).</summary>
        public bool FuelPriceBannerIsWarning
        {
            get => _fuelPriceBannerIsWarning;
            set => SetProperty(ref _fuelPriceBannerIsWarning, value);
        }

        /// <summary>Résumé du nombre de pleins (base / affichés) pour diagnostiquer une liste vide.</summary>
        public string FuelListSummary
        {
            get => _fuelListSummary;
            set => SetProperty(ref _fuelListSummary, value);
        }
        private async Task AddFuelRecordAsync(object? parameter)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("=== OUVERTURE FENÊTRE AJOUT PLEIN ===");

                // Créer le ViewModel pour l'ajout
                var addFuelRecordViewModel = new AddFuelRecordViewModel(_fuelService, _vehicleService, _authService);

                // Créer et afficher la fenêtre
                var addFuelRecordWindow = new AddFuelRecordWindow(addFuelRecordViewModel);

                // Afficher en mode modal
                System.Diagnostics.Debug.WriteLine("Affichage de la fenêtre d'ajout de plein...");
                var result = addFuelRecordWindow.ShowDialog();
                System.Diagnostics.Debug.WriteLine($"Fenêtre fermée avec résultat: {result}");

                // Si l'ajout a réussi, recharger la liste
                if (result == true)
                {
                    System.Diagnostics.Debug.WriteLine("Plein ajouté - Rechargement de la liste");
                    await LoadDataAsync(null);
                    _fleetActivityNotifier.NotifyFleetActivityChanged();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EXCEPTION dans AddFuelRecordAsync: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                MessageBox.Show($"Erreur lors de l'ouverture de la fenêtre d'ajout:\n\n{ex.Message}\n\nDétails: {ex.InnerException?.Message}",
                    "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task EditFuelRecordAsync(object? parameter)
        {
            if (parameter is not FuelRecord fuelRecord)
                return;

            try
            {
                System.Diagnostics.Debug.WriteLine("=== OUVERTURE FENÊTRE ÉDITION PLEIN ===");

                // Créer le ViewModel pour l'édition
                var editFuelRecordViewModel = new AddFuelRecordViewModel(_fuelService, _vehicleService, _authService, fuelRecord);

                // Créer et afficher la fenêtre
                var editFuelRecordWindow = new AddFuelRecordWindow(editFuelRecordViewModel);

                // Afficher en mode modal
                System.Diagnostics.Debug.WriteLine("Affichage de la fenêtre d'édition de plein...");
                var result = editFuelRecordWindow.ShowDialog();
                System.Diagnostics.Debug.WriteLine($"Fenêtre fermée avec résultat: {result}");

                // Si la modification a réussi, recharger la liste
                if (result == true)
                {
                    System.Diagnostics.Debug.WriteLine("Plein modifié - Rechargement de la liste");
                    await LoadDataAsync(null);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EXCEPTION dans EditFuelRecordAsync: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                MessageBox.Show($"Erreur lors de la modification du plein:\n\n{ex.Message}", 
                    "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadDataAsync(object? parameter)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("Chargement des données carburant...");

                var fuelRecords = await _fuelService.GetAllFuelRecordsAsync();
                void ApplyData()
                {
                    _allFuelRecords = new ObservableCollection<FuelRecord>(fuelRecords);
                    System.Diagnostics.Debug.WriteLine($"{fuelRecords.Count} enregistrements carburant chargés");
                }

                var app = Application.Current;
                if (app?.Dispatcher != null && !app.Dispatcher.CheckAccess())
                    app.Dispatcher.Invoke(ApplyData, DispatcherPriority.DataBind);
                else
                    ApplyData();

                var vehicles = await _vehicleService.GetAllVehiclesAsync();
                void ApplyVehicles()
                {
                    Vehicles = new ObservableCollection<Vehicle>(vehicles);
                    System.Diagnostics.Debug.WriteLine($"{vehicles.Count} véhicules chargés");
                }

                if (app?.Dispatcher != null && !app.Dispatcher.CheckAccess())
                    app.Dispatcher.Invoke(ApplyVehicles, DispatcherPriority.DataBind);
                else
                    ApplyVehicles();

                await ApplyFiltersAsync();

                var cached = await _fuelPriceService.ReadFuelPricesFromJsonAsync();
                if (cached != null)
                    ApplyFuelPriceDisplay(cached, apiMessage: null, fromLiveRequest: false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur chargement données: {ex.Message}");
                MessageBox.Show($"Erreur lors du chargement des données: {ex.Message}",
                    "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Task ApplyFiltersAsync()
        {
            try
            {
                IEnumerable<FuelRecord> filtered = _allFuelRecords;

                if (SelectedVehicle != null)
                    filtered = filtered.Where(f => f.VehicleId == SelectedVehicle.VehicleId);

                var q = (SearchText ?? string.Empty).Trim();
                if (q.Length > 0)
                {
                    var search = q.ToLowerInvariant();
                    filtered = filtered.Where(f =>
                        (f.Vehicle?.RegistrationNumber?.ToLowerInvariant().Contains(search) ?? false) ||
                        (f.Vehicle?.Brand?.ToLowerInvariant().Contains(search) ?? false) ||
                        (f.Vehicle?.Model?.ToLowerInvariant().Contains(search) ?? false) ||
                        (f.Station?.ToLowerInvariant().Contains(search) ?? false) ||
                        (f.FuelType?.ToLowerInvariant().Contains(search) ?? false));
                }

                FuelRecords = new ObservableCollection<FuelRecord>(filtered.OrderByDescending(f => f.RefuelDate).ToList());
                UpdateFuelListSummary();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors du filtrage: {ex.Message}");
            }

            return Task.CompletedTask;
        }

        private void UpdateFuelListSummary()
        {
            var total = _allFuelRecords?.Count ?? 0;
            var visible = _fuelRecords?.Count ?? 0;
            if (total == 0)
            {
                FuelListSummary =
                    "0 plein en base — le fichier SQLite utilisé est à côté de l’exécutable (voir pied de fenêtre). " +
                    "Si vos données sont ailleurs, copiez fleet_manager.db dans ce dossier ou importez à nouveau.";
                return;
            }

            FuelListSummary = visible == total
                ? $"{visible} plein(s)"
                : $"{visible} plein(s) affiché(s) sur {total} (filtres actifs)";
        }

        /// <summary>Réinitialise filtres et recharge depuis la base (même logique que la vue Entretien).</summary>
        private async Task ResetFiltersAsync(object? parameter)
        {
            SelectedVehicle = null;
            SearchText = string.Empty;
            await LoadDataAsync(null);
        }

        private async Task GetFuelPriceAsync(object? parameter)
        {
            try
            {
                FuelPriceResult = "Récupération en cours...";
                FuelPriceHighlight = "Prix référence : chargement...";
                JsonFilePath = "";

                var (success, message, data) = await _fuelPriceService.GetFuelPricesAsync();

                if (success && data != null)
                {
                    ApplyFuelPriceDisplay(data, message, fromLiveRequest: true);
                    JsonFilePath = _fuelPriceService.JsonFilePath;
                }
                else
                {
                    FuelPriceBannerIsWarning = true;
                    FuelPriceHighlight = "Prix référence : indisponible";
                    FuelPriceSummaryCompact = "Prix (API gouv) : erreur";
                    FuelPriceResult = $"❌ {message}";
                }
            }
            catch (Exception ex)
            {
                FuelPriceBannerIsWarning = true;
                FuelPriceHighlight = "Prix référence : erreur";
                FuelPriceSummaryCompact = "Prix (API gouv) : erreur";
                FuelPriceResult = $"❌ Exception: {ex.Message}\n\nDétails: {ex.StackTrace}";
            }
        }

        private void ApplyFuelPriceDisplay(FuelPriceData data, string? apiMessage, bool fromLiveRequest)
        {
            var missing = FuelPriceData.IsPriceValueMissing(data.PrixValeur);
            FuelPriceBannerIsWarning = missing;

            var raw = data.PrixValeur?.Trim() ?? "";
            var display = string.IsNullOrWhiteSpace(raw) ? "—" : raw;
            if (decimal.TryParse(
                    raw.Replace(",", "."),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out var parsedPrice))
            {
                display = parsedPrice.ToString("F3", CultureInfo.GetCultureInfo("fr-FR"));
            }

            FuelPriceHighlight = missing
                ? "Prix référence : données incomplètes ou non numériques"
                : $"Prix référence : {display} €/L ({data.PrixNom ?? "carburant"})";

            var ville = string.IsNullOrWhiteSpace(data.Ville) ? "" : $" — {data.Ville}";
            FuelPriceSummaryCompact = missing
                ? "Prix (API gouv) : non disponible"
                : $"Prix (API gouv) : ~{display} €/L{ville}";

            var disponibles = data.CarburantsDisponiblesDisplay;
            var statutLigne = missing
                ? "⚠ Données partielles (le flux ne fournit pas de prix exploitable dans ce format)."
                : "✓ Prix exploitable";

            FuelPriceResult =
                $"{statutLigne}\n\n" +
                $"Carburant affiché: {data.PrixNom ?? "N/A"}\n" +
                $"Prix: {display} €/L\n" +
                $"Carburants disponibles (station): {disponibles}\n" +
                $"Adresse: {data.Adresse ?? "N/A"}\n" +
                $"Ville: {data.Ville ?? "N/A"}\n" +
                $"Code postal: {data.Cp ?? "N/A"}\n" +
                $"Mise à jour prix: {data.PrixMaj ?? "N/A"}\n" +
                (apiMessage != null ? $"\n{apiMessage}" : "");

            if (!fromLiveRequest && !missing)
                FuelPriceResult = "Dernière valeur enregistrée localement (fichier JSON).\n\n" + FuelPriceResult;
        }

        private async Task ImportFuelCsvAsync(object? parameter)
        {
            try
            {
                var dlg = new OpenFileDialog
                {
                    Filter = "CSV pleins carburant (*.csv)|*.csv|Tous les fichiers (*.*)|*.*",
                    Title = "Importer des pleins (CSV)"
                };
                if (dlg.ShowDialog() != true)
                    return;

                var (imported, skipped, msg) = await _fuelCsvImport.ImportAsync(dlg.FileName);
                MessageBox.Show(
                    msg,
                    imported > 0 ? "Import carburant" : "Import carburant",
                    MessageBoxButton.OK,
                    imported > 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);

                if (imported > 0)
                {
                    await LoadDataAsync(null);
                    _fleetActivityNotifier.NotifyFleetActivityChanged();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Import impossible :\n{ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task DeleteFuelRecordAsync(object? parameter)
        {
            if (parameter is not FuelRecord record) return;

            var result = MessageBox.Show(
                "Voulez-vous vraiment supprimer cet enregistrement ?",
                "Confirmation",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var (success, message) = await _fuelService.DeleteFuelRecordAsync(record.FuelRecordId);
                if (success)
                {
                    await LoadDataAsync(null);
                    _fleetActivityNotifier.NotifyFleetActivityChanged();
                }
                else
                {
                    MessageBox.Show(message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

    }
}
