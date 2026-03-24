using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FleetManager.Models;
using FleetManager.Services;

namespace FleetManager.ViewModels
{
    public class TestFeaturesViewModel : ObservableObject
    {
        private readonly FuelPriceApiService _fuelPriceService;
        private readonly VehicleService _vehicleService;
        private readonly FleetDbContext _context;

        public TestFeaturesViewModel(
            FuelPriceApiService fuelPriceService,
            VehicleService vehicleService,
            FleetDbContext context)
        {
            _fuelPriceService = fuelPriceService;
            _vehicleService = vehicleService;
            _context = context;

            GetFuelPriceCommand = new AsyncRelayCommand(GetFuelPriceAsync);
            InsertVehicleSqlCommand = new AsyncRelayCommand(InsertVehicleSqlAsync);
            OpenApiFolderCommand = new RelayCommand(OpenApiFolder);
            OpenSwaggerCommand = new RelayCommand(OpenSwagger);

            // Valeurs par défaut pour le test
            TestImmat = $"TEST-{DateTime.Now:yyyyMMdd-HHmmss}";
            TestBrand = "Test";
            TestModel = "SQL Insert";
            TestYear = DateTime.Now.Year;
            TestVehicleType = "Voiture";

            VehicleTypes = new ObservableCollection<string>
            {
                "Voiture",
                "Camion",
                "Moto",
                "Utilitaire"
            };

            // Chemin du dossier API - corrigé pour pointer vers le bon emplacement
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            // Remonter depuis bin/Debug/net8.0-windows vers FleetManager
            var fleetManagerDir = Path.GetFullPath(Path.Combine(baseDir, "..", "..", ".."));
            var apiPath = Path.Combine(fleetManagerDir, "ParcVehiculesAPI");
            ApiFolderPath = Path.GetFullPath(apiPath);
            
            // Si le chemin n'existe pas, essayer un autre chemin
            if (!Directory.Exists(ApiFolderPath))
            {
                // Essayer depuis la racine du projet
                var projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", ".."));
                var altPath = Path.Combine(projectRoot, "FleetManager", "ParcVehiculesAPI");
                if (Directory.Exists(altPath))
                {
                    ApiFolderPath = altPath;
                }
            }
        }

        // Commandes
        public ICommand GetFuelPriceCommand { get; }
        public ICommand InsertVehicleSqlCommand { get; }
        public ICommand OpenApiFolderCommand { get; }
        public ICommand OpenSwaggerCommand { get; }

        // Propriétés pour l'API Prix du Carburant
        private string _fuelPriceResult = "Cliquez sur le bouton pour récupérer le prix du carburant.";
        public string FuelPriceResult
        {
            get => _fuelPriceResult;
            set => SetProperty(ref _fuelPriceResult, value);
        }

        private string _jsonFilePath = "";
        public string JsonFilePath
        {
            get => _jsonFilePath;
            set => SetProperty(ref _jsonFilePath, value);
        }

        // Propriétés pour l'Insertion SQL
        private string _testImmat = "";
        public string TestImmat
        {
            get => _testImmat;
            set => SetProperty(ref _testImmat, value);
        }

        private string _testBrand = "";
        public string TestBrand
        {
            get => _testBrand;
            set => SetProperty(ref _testBrand, value);
        }

        private string _testModel = "";
        public string TestModel
        {
            get => _testModel;
            set => SetProperty(ref _testModel, value);
        }

        private int _testYear = DateTime.Now.Year;
        public int TestYear
        {
            get => _testYear;
            set => SetProperty(ref _testYear, value);
        }

        private string _testVehicleType = "Voiture";
        public string TestVehicleType
        {
            get => _testVehicleType;
            set => SetProperty(ref _testVehicleType, value);
        }

        public ObservableCollection<string> VehicleTypes { get; }

        private string _sqlInsertResult = "Remplissez les champs et cliquez sur le bouton pour insérer un véhicule avec SQL paramétrée.";
        public string SqlInsertResult
        {
            get => _sqlInsertResult;
            set => SetProperty(ref _sqlInsertResult, value);
        }

        // Propriétés pour l'API Minimal
        private string _apiFolderPath = "";
        public string ApiFolderPath
        {
            get => _apiFolderPath;
            set => SetProperty(ref _apiFolderPath, value);
        }

        // Méthodes
        private async Task GetFuelPriceAsync()
        {
            try
            {
                FuelPriceResult = "Récupération en cours...";
                JsonFilePath = "";

                var (success, message, data) = await _fuelPriceService.GetFuelPricesAsync();

                if (success && data != null)
                {
                    FuelPriceResult = $"✅ Succès!\n\n" +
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

        private async Task InsertVehicleSqlAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TestImmat) || 
                    string.IsNullOrWhiteSpace(TestBrand) || 
                    string.IsNullOrWhiteSpace(TestModel))
                {
                    SqlInsertResult = "❌ Veuillez remplir tous les champs obligatoires (Immatriculation, Marque, Modèle).";
                    return;
                }

                SqlInsertResult = "Insertion en cours...";

                var vehicle = new Vehicle
                {
                    RegistrationNumber = TestImmat.ToUpper().Trim(),
                    Brand = TestBrand.Trim(),
                    Model = TestModel.Trim(),
                    Year = TestYear,
                    VehicleType = TestVehicleType,
                    FuelType = "Essence", // Valeur par défaut
                    CurrentMileage = 0,
                    TankCapacity = 50,
                    AverageFuelConsumption = 6.0m,
                    Status = "Actif",
                    CreatedAt = DateTime.Now
                };

                var (success, message, vehicleId) = await _vehicleService.InsertVehicleWithSqlAsync(vehicle);

                if (success)
                {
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

        private void OpenApiFolder()
        {
            try
            {
                if (Directory.Exists(ApiFolderPath))
                {
                    Process.Start("explorer.exe", ApiFolderPath);
                }
                else
                {
                    MessageBox.Show(
                        $"Le dossier de l'API n'existe pas à l'emplacement:\n{ApiFolderPath}\n\n" +
                        $"Assurez-vous que le projet ParcVehiculesAPI existe.",
                        "Dossier introuvable",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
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

        private void OpenSwagger()
        {
            try
            {
                // Swagger du projet ParcVehiculesAPI (généralement https://localhost:5001/swagger en dev)
                var swaggerUrl = "https://localhost:5001/swagger";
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
    }
}

