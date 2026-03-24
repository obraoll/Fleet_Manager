using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FleetManager.Helpers;
using FleetManager.Models;
using FleetManager.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace FleetManager.ViewModels
{
    public class AddVehicleViewModel : BaseViewModel
    {
        private readonly VehicleService _vehicleService;
        private readonly VehicleApiClientService? _apiClientService;
        private readonly AuthenticationService _authService;
        private readonly NotificationPersistenceService _notificationPersistence;
        private readonly bool _useApi;
        private const string ModeApi = "API REST";
        private const string ModeSql = "SQL paramétré";
        private const string ModeClassic = "Méthode classique";

        // Propriétés du véhicule
        private string _registrationNumber = string.Empty;
        private string _brand = string.Empty;
        private string _model = string.Empty;
        private int _year = DateTime.Now.Year;
        private string _vehicleType = "Berline";
        private string _fuelType = "Essence";
        private double _currentMileage;
        private double _fuelTankCapacity = 50;
        private double _averageFuelConsumption = 7;
        private DateTime _acquisitionDate = DateTime.Now;
        private decimal _purchasePrice;
        private string _status = "Actif";
        private string _description = string.Empty;
        private string? _selectedImagePath;
        private System.Windows.Media.Imaging.BitmapImage? _selectedImagePreview;

        private string _insertionMode = ModeClassic;
        public ObservableCollection<string> InsertionModes { get; } = new ObservableCollection<string>
        {
            ModeApi,
            ModeSql,
            ModeClassic
        };

        // Propriétés de validation
        private string _validationMessage = string.Empty;
        private bool _hasValidationError;
        private bool _canSave = true;

        public AddVehicleViewModel(
            VehicleService vehicleService, 
            AuthenticationService authService,
            NotificationPersistenceService notificationPersistence,
            VehicleApiClientService? apiClientService = null)
        {
            _vehicleService = vehicleService;
            _authService = authService;
            _notificationPersistence = notificationPersistence ?? throw new ArgumentNullException(nameof(notificationPersistence));
            _apiClientService = apiClientService;
            
            // Utiliser l'API si le service est disponible, sinon utiliser la méthode classique
            _useApi = _apiClientService != null;
            _insertionMode = _useApi ? ModeApi : ModeClassic;

            // Initialiser les commandes
            SaveCommand = new AsyncRelayCommand(SaveVehicleAsync, CanExecuteSave);
            CancelCommand = new RelayCommand(param => CancelAdd(param as Window));
            SelectImageCommand = new RelayCommand(_ => SelectImage());
            RemoveImageCommand = new RelayCommand(_ => RemoveImage());

            // Validation en temps réel
            PropertyChanged += OnPropertyChanged;
        }

        #region Propriétés du véhicule

        public string RegistrationNumber
        {
            get => _registrationNumber;
            set
            {
                SetProperty(ref _registrationNumber, value);
                ValidateForm();
            }
        }

        public string Brand
        {
            get => _brand;
            set
            {
                SetProperty(ref _brand, value);
                ValidateForm();
            }
        }

        public string Model
        {
            get => _model;
            set
            {
                SetProperty(ref _model, value);
                ValidateForm();
            }
        }

        public int Year
        {
            get => _year;
            set
            {
                SetProperty(ref _year, value);
                ValidateForm();
            }
        }

        // VIN supprimé du modèle Vehicle, donc propriété non utilisée

        public string VehicleType
        {
            get => _vehicleType;
            set => SetProperty(ref _vehicleType, value);
        }

        public string FuelType
        {
            get => _fuelType;
            set => SetProperty(ref _fuelType, value);
        }

        public double CurrentMileage
        {
            get => _currentMileage;
            set => SetProperty(ref _currentMileage, value);
        }

        public double FuelTankCapacity
        {
            get => _fuelTankCapacity;
            set => SetProperty(ref _fuelTankCapacity, value);
        }

        public double AverageFuelConsumption
        {
            get => _averageFuelConsumption;
            set => SetProperty(ref _averageFuelConsumption, value);
        }

        public DateTime AcquisitionDate
        {
            get => _acquisitionDate;
            set => SetProperty(ref _acquisitionDate, value);
        }

        public decimal PurchasePrice
        {
            get => _purchasePrice;
            set => SetProperty(ref _purchasePrice, value);
        }

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public string InsertionMode
        {
            get => _insertionMode;
            set
            {
                if (SetProperty(ref _insertionMode, value))
                {
                    ValidateForm();
                }
            }
        }

        public string Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        }

        public string? SelectedImagePath
        {
            get => _selectedImagePath;
            set
            {
                if (SetProperty(ref _selectedImagePath, value))
                {
                    UpdateImagePreview();
                }
            }
        }

        public System.Windows.Media.Imaging.BitmapImage? SelectedImagePreview
        {
            get => _selectedImagePreview;
            set => SetProperty(ref _selectedImagePreview, value);
        }

        private void UpdateImagePreview()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SelectedImagePath) || !System.IO.File.Exists(SelectedImagePath))
                {
                    SelectedImagePreview = null;
                    return;
                }

                var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(SelectedImagePath, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                SelectedImagePreview = bitmap;
            }
            catch
            {
                SelectedImagePreview = null;
            }
        }

        #endregion

        #region Propriétés de validation

        public string ValidationMessage
        {
            get => _validationMessage;
            set => SetProperty(ref _validationMessage, value);
        }

        public bool HasValidationError
        {
            get => _hasValidationError;
            set => SetProperty(ref _hasValidationError, value);
        }

        public bool CanSave
        {
            get => _canSave;
            set => SetProperty(ref _canSave, value);
        }

        #endregion

        #region Commandes

        public AsyncRelayCommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand SelectImageCommand { get; }
        public ICommand RemoveImageCommand { get; }

        #endregion

        #region Méthodes

        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ValidationMessage) &&
                e.PropertyName != nameof(HasValidationError) &&
                e.PropertyName != nameof(CanSave))
            {
                ValidateForm();
            }
        }

        private void ValidateForm()
        {
            var errors = new List<string>();

            // Validation des champs obligatoires
            if (string.IsNullOrWhiteSpace(RegistrationNumber))
                errors.Add("L'immatriculation est obligatoire");

            if (string.IsNullOrWhiteSpace(Brand))
                errors.Add("La marque est obligatoire");

            if (string.IsNullOrWhiteSpace(Model))
                errors.Add("Le modèle est obligatoire");

            if (Year < 1900 || Year > DateTime.Now.Year + 1)
                errors.Add("L'année doit être comprise entre 1900 et " + (DateTime.Now.Year + 1));

            // Validation du format de l'immatriculation (français)
            if (!string.IsNullOrWhiteSpace(RegistrationNumber))
            {
                var regexPattern = @"^[A-Z]{2}-\d{3}-[A-Z]{2}$|^\d{3,4}\s?[A-Z]{1,3}\s?\d{2}$";
                if (!System.Text.RegularExpressions.Regex.IsMatch(RegistrationNumber.ToUpper(), regexPattern))
                {
                    errors.Add("Format d'immatriculation invalide (ex: AB-123-CD ou 123 AB 45)");
                }
            }

            // VIN validation removed (VIN property no longer exists)

            // Validation des valeurs numériques
            if (CurrentMileage < 0)
                errors.Add("Le kilométrage ne peut pas être négatif");

            if (FuelTankCapacity <= 0)
                errors.Add("La capacité du réservoir doit être positive");

            if (AverageFuelConsumption <= 0)
                errors.Add("La consommation moyenne doit être positive");

            if (PurchasePrice < 0)
                errors.Add("Le prix d'achat ne peut pas être négatif");

            // Validation du mode d'insertion
            if (string.Equals(InsertionMode, ModeApi, StringComparison.Ordinal))
            {
                if (_apiClientService == null)
                {
                    errors.Add("Mode API REST indisponible : le service API n'est pas configuré.");
                }
            }

            // Mettre à jour l'état de validation
            HasValidationError = errors.Count > 0;
            ValidationMessage = string.Join("\n", errors);
            CanSave = !HasValidationError;

            // Notifier le changement pour la commande
            SaveCommand.RaiseCanExecuteChanged();
        }

        private bool CanExecuteSave(object? parameter)
        {
            return CanSave && !string.IsNullOrWhiteSpace(RegistrationNumber) &&
                   !string.IsNullOrWhiteSpace(Brand) && !string.IsNullOrWhiteSpace(Model);
        }

        private void SelectImage()
        {
            var openDialog = new OpenFileDialog
            {
                Title = "Sélectionner une image du véhicule",
                Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Tous les fichiers|*.*",
                FilterIndex = 1
            };

            if (openDialog.ShowDialog() == true)
            {
                SelectedImagePath = openDialog.FileName;
            }
        }

        private void RemoveImage()
        {
            SelectedImagePath = null;
            SelectedImagePreview = null;
        }

        private async Task SaveVehicleAsync(object? parameter)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("=== AJOUT VÉHICULE DÉMARRÉ ===");

                // Validation finale
                ValidateForm();
                if (HasValidationError)
                {
                    MessageBox.Show("Veuillez corriger les erreurs avant de continuer.",
                        "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Si une image a été sélectionnée, la sauvegarder temporairement pour obtenir le VehicleId
                string? tempImagePath = null;
                if (!string.IsNullOrWhiteSpace(SelectedImagePath))
                {
                    // On va sauvegarder l'image après avoir créé le véhicule (pour avoir l'ID)
                    tempImagePath = SelectedImagePath;
                }
                // Si SelectedImagePath est null, on ne mettra pas d'image (ImagePath restera null)

                // Créer l'objet véhicule
                var vehicle = new Vehicle
                {
                    RegistrationNumber = RegistrationNumber.ToUpper().Trim(),
                    Brand = Brand.Trim(),
                    Model = Model.Trim(),
                    Year = Year,
                    VehicleType = VehicleType,
                    FuelType = FuelType,
                    CurrentMileage = (decimal)CurrentMileage,
                    TankCapacity = (decimal)FuelTankCapacity,
                    AverageFuelConsumption = (decimal)AverageFuelConsumption,
                    PurchaseDate = AcquisitionDate,
                    PurchasePrice = PurchasePrice,
                    Status = Status,
                    Notes = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                    CreatedAt = DateTime.Now
                };

                System.Diagnostics.Debug.WriteLine($"Création véhicule: {vehicle.RegistrationNumber} - {vehicle.Brand} {vehicle.Model}");
                System.Diagnostics.Debug.WriteLine($"Mode d'insertion: {InsertionMode}");

                bool success = false;
                string message = string.Empty;
                int? vehicleId = null;

                // Sélection du mode d'insertion
                if (string.Equals(InsertionMode, ModeApi, StringComparison.Ordinal))
                {
                    System.Diagnostics.Debug.WriteLine("Ajout via API REST...");
                    if (_apiClientService == null)
                    {
                        success = false;
                        message = "Mode API REST sélectionné mais service API non disponible.";
                    }
                    else
                    {
                        var (apiSuccess, apiMessage, apiVehicleId) = await _apiClientService.CreateVehicleAsync(vehicle);
                        success = apiSuccess;
                        message = apiMessage;
                        vehicleId = apiVehicleId;

                        if (success && vehicleId.HasValue)
                        {
                            vehicle.VehicleId = vehicleId.Value;
                        }
                    }
                }
                else if (string.Equals(InsertionMode, ModeSql, StringComparison.Ordinal))
                {
                    System.Diagnostics.Debug.WriteLine("Ajout via SQL paramétrée...");
                    var (sqlSuccess, sqlMessage, sqlVehicleId) = await _vehicleService.InsertVehicleWithSqlAsync(vehicle);
                    success = sqlSuccess;
                    message = sqlMessage;
                    vehicleId = sqlVehicleId;

                    if (success && vehicleId.HasValue)
                    {
                        vehicle.VehicleId = vehicleId.Value;
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Ajout via méthode classique...");
                    var (classicSuccess, classicMessage) = await _vehicleService.AddVehicleAsync(vehicle);
                    success = classicSuccess;
                    message = classicMessage;
                    vehicleId = vehicle.VehicleId;
                }

                if (success)
                {
                    // Si une image a été sélectionnée, la sauvegarder maintenant qu'on a l'ID
                    if (!string.IsNullOrWhiteSpace(tempImagePath) && vehicleId.HasValue)
                    {
                        var imageService = App.ServiceProvider.GetRequiredService<VehicleImageService>();
                        var savedImagePath = imageService.SaveVehicleImage(tempImagePath, vehicleId.Value);
                        
                        if (!string.IsNullOrWhiteSpace(savedImagePath))
                        {
                            // Mettre à jour le véhicule avec le chemin de l'image
                            vehicle.ImagePath = savedImagePath;
                            if (_useApi && _apiClientService != null)
                            {
                                // Pour l'API, on devrait avoir un endpoint PUT, mais pour l'instant on utilise la méthode classique
                                await _vehicleService.UpdateVehicleAsync(vehicle);
                            }
                            else
                            {
                                await _vehicleService.UpdateVehicleAsync(vehicle);
                            }
                        }
                    }

                    System.Diagnostics.Debug.WriteLine($"Véhicule ajouté avec succès via {InsertionMode}");

                    // Notification automatique AVANT le MessageBox : le dialogue modal bloque l'UI ;
                    // on persiste d'abord pour que le badge / la liste voient la notif dès réouverture.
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
                                Message = $"{vehicle.RegistrationNumber} - {vehicle.Brand} {vehicle.Model} ajouté via {InsertionMode}.",
                                VehicleRegistration = vehicle.RegistrationNumber,
                                Date = DateTime.Now,
                                Priority = AlertPriority.Medium
                            });
                        }
                    }
                    catch (Exception notifEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Erreur notification véhicule ajouté: {notifEx.Message}");
                    }

                    string successMessage = InsertionMode switch
                    {
                        var m when string.Equals(m, ModeApi, StringComparison.Ordinal) => $"Véhicule ajouté avec succès via l'API REST !\n\nID: {vehicleId}",
                        var m when string.Equals(m, ModeSql, StringComparison.Ordinal) => $"Véhicule ajouté avec succès via insertion SQL !\n\nID: {vehicleId}",
                        _ => "Véhicule ajouté avec succès !"
                    };
                    
                    MessageBox.Show(successMessage, "Succès",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    // Fermer la fenêtre
                    if (parameter is Window window)
                    {
                        window.DialogResult = true;
                        window.Close();
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur ajout véhicule: {message}");
                    var errorMessage = string.Equals(InsertionMode, ModeApi, StringComparison.Ordinal)
                        ? $"Erreur lors de l'ajout du véhicule via l'API:\n\n{message}\n\nAssurez-vous que l'API est démarrée sur http://localhost:5000"
                        : $"Erreur lors de l'ajout du véhicule:\n\n{message}";
                    
                    MessageBox.Show(errorMessage,
                        "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Exception ajout véhicule: {ex.Message}");
                MessageBox.Show($"Erreur inattendue:\n\n{ex.Message}", "Erreur",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelAdd(Window? window)
        {
            var result = MessageBox.Show(
                "Êtes-vous sûr de vouloir annuler ?\nTous les données saisies seront perdues.",
                "Confirmation",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes && window != null)
            {
                window.DialogResult = false;
                window.Close();
            }
        }

        #endregion
    }
}
