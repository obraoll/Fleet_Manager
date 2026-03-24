using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FleetManager.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Serveur HTTP intégré pour exposer l'API REST directement dans l'application WPF
    /// Utilise SQLite uniquement
    /// </summary>
    public class IntegratedApiServer : IDisposable
    {
        private HttpListener? _listener;
        private bool _isRunning;
        private readonly IServiceProvider _serviceProvider;
        private readonly int _port;
        private Thread? _serverThread;

        public IntegratedApiServer(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            _port = int.Parse(configuration["ApiSettings:Port"] ?? "5000");
        }

        /// <summary>
        /// Démarre le serveur HTTP en arrière-plan
        /// </summary>
        public void Start()
        {
            if (_isRunning)
                return;

            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://localhost:{_port}/");
                _listener.Start();
                _isRunning = true;

                _serverThread = new Thread(Listen)
                {
                    IsBackground = true
                };
                _serverThread.Start();

                System.Diagnostics.Debug.WriteLine($"✅ Serveur API intégré démarré sur http://localhost:{_port}/");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Erreur démarrage serveur API: {ex.Message}");

                _isRunning = false;
            }
        }

        /// <summary>
        /// Arrête le serveur HTTP
        /// </summary>
        public void Stop()
        {
            if (!_isRunning)
                return;

            _isRunning = false;
            _listener?.Stop();
            _listener?.Close();
            System.Diagnostics.Debug.WriteLine("Serveur API intégré arrêté");
        }

        private void Listen()
        {
            while (_isRunning && _listener != null)
            {
                try
                {
                    var context = _listener.GetContext();
                    Task.Run(() => HandleRequest(context));
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                    {
                        System.Diagnostics.Debug.WriteLine($"Erreur écoute serveur: {ex.Message}");
                    }
                }
            }
        }

        private async Task HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            try
            {
                response.ContentType = "application/json; charset=utf-8";
                response.Headers.Add("Access-Control-Allow-Origin", "*");

                string path = request.Url?.AbsolutePath ?? "";
                string method = request.HttpMethod;

                System.Diagnostics.Debug.WriteLine($"API Request: {method} {path}");

                // GET /vehicules
                if (method == "GET" && path == "/vehicules")
                {
                    await HandleGetAllVehicles(response);
                }
                // GET /vehicules/{immat}
                else if (method == "GET" && path.StartsWith("/vehicules/"))
                {
                    string immat = Uri.UnescapeDataString(path.Substring("/vehicules/".Length));
                    await HandleGetVehicleByImmat(response, immat);
                }
                // POST /vehicules
                else if (method == "POST" && path == "/vehicules")
                {
                    await HandleCreateVehicle(request, response);
                }
                else
                {
                    response.StatusCode = 404;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = "Endpoint non trouvé" }));
                }
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                await WriteResponse(response, JsonSerializer.Serialize(new { message = $"Erreur serveur: {ex.Message}" }));
            }
            finally
            {
                response.Close();
            }
        }

        private async Task HandleGetAllVehicles(HttpListenerResponse response)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<FleetDbContext>();
                
                var vehiclesList = await context.Vehicles
                    .OrderBy(v => v.RegistrationNumber)
                    .ToListAsync();

                var vehicles = vehiclesList.Select(v => new VehicleDto
                {
                    VehicleId = v.VehicleId,
                    RegistrationNumber = v.RegistrationNumber,
                    Brand = v.Brand,
                    Model = v.Model,
                    Year = v.Year,
                    VehicleType = v.VehicleType,
                    FuelType = v.FuelType,
                    CurrentMileage = v.CurrentMileage,
                    TankCapacity = v.TankCapacity,
                    AverageFuelConsumption = v.AverageFuelConsumption,
                    Status = v.Status,
                    PurchaseDate = v.PurchaseDate,
                    PurchasePrice = v.PurchasePrice,
                    InsuranceExpiryDate = v.InsuranceExpiryDate,
                    TechnicalInspectionDate = v.TechnicalInspectionDate,
                    Notes = v.Notes,
                    ImagePath = v.ImagePath,
                    CreatedAt = v.CreatedAt
                }).ToList();

                response.StatusCode = 200;
                await WriteResponse(response, JsonSerializer.Serialize(vehicles, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                await WriteResponse(response, JsonSerializer.Serialize(new { message = ex.Message }));
            }
        }

        private async Task HandleGetVehicleByImmat(HttpListenerResponse response, string immat)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<FleetDbContext>();
                
                var vehicle = await context.Vehicles
                    .FirstOrDefaultAsync(v => v.RegistrationNumber == immat);

                if (vehicle != null)
                {
                    var vehicleDto = new VehicleDto
                    {
                        VehicleId = vehicle.VehicleId,
                        RegistrationNumber = vehicle.RegistrationNumber,
                        Brand = vehicle.Brand,
                        Model = vehicle.Model,
                        Year = vehicle.Year,
                        VehicleType = vehicle.VehicleType,
                        FuelType = vehicle.FuelType,
                        CurrentMileage = vehicle.CurrentMileage,
                        TankCapacity = vehicle.TankCapacity,
                        AverageFuelConsumption = vehicle.AverageFuelConsumption,
                        Status = vehicle.Status,
                        PurchaseDate = vehicle.PurchaseDate,
                        PurchasePrice = vehicle.PurchasePrice,
                        InsuranceExpiryDate = vehicle.InsuranceExpiryDate,
                        TechnicalInspectionDate = vehicle.TechnicalInspectionDate,
                        Notes = vehicle.Notes,
                        ImagePath = vehicle.ImagePath,
                        CreatedAt = vehicle.CreatedAt
                    };

                    response.StatusCode = 200;
                    await WriteResponse(response, JsonSerializer.Serialize(vehicleDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
                }
                else
                {
                    response.StatusCode = 404;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = $"Aucun véhicule trouvé avec l'immatriculation '{immat}'" }));
                }
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                await WriteResponse(response, JsonSerializer.Serialize(new { message = ex.Message }));
            }
        }

        private async Task HandleCreateVehicle(HttpListenerRequest request, HttpListenerResponse response)
        {
            try
            {
                // Lire le corps de la requête
                string body;
                if (request.HasEntityBody)
                {
                    using var bodyReader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8);
                    body = await bodyReader.ReadToEndAsync();
                    System.Diagnostics.Debug.WriteLine($"API POST Body reçu: {body.Substring(0, Math.Min(500, body.Length))}...");
                }
                else
                {
                    response.StatusCode = 400;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = "Le corps de la requête est vide" }));
                    return;
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                CreateVehicleDto? createDto;
                try
                {
                    createDto = JsonSerializer.Deserialize<CreateVehicleDto>(body, options);
                }
                catch (JsonException ex)
                {
                    response.StatusCode = 400;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = $"Erreur de parsing JSON: {ex.Message}" }));
                    return;
                }

                if (createDto == null)
                {
                    response.StatusCode = 400;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = "Les données du véhicule sont requises (DTO null)" }));
                    return;
                }

                if (string.IsNullOrWhiteSpace(createDto.RegistrationNumber))
                {
                    response.StatusCode = 400;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = "L'immatriculation est requise" }));
                    return;
                }

                // S'assurer que les valeurs obligatoires sont définies
                if (string.IsNullOrWhiteSpace(createDto.Brand))
                {
                    response.StatusCode = 400;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = "La marque est requise" }));
                    return;
                }

                if (string.IsNullOrWhiteSpace(createDto.Model))
                {
                    response.StatusCode = 400;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = "Le modèle est requis" }));
                    return;
                }

                // Valeurs par défaut pour les champs optionnels
                if (string.IsNullOrWhiteSpace(createDto.VehicleType))
                {
                    createDto.VehicleType = "Voiture";
                }

                if (string.IsNullOrWhiteSpace(createDto.FuelType))
                {
                    createDto.FuelType = "Essence";
                }

                if (string.IsNullOrWhiteSpace(createDto.Status))
                {
                    createDto.Status = "Actif";
                }

                // S'assurer que les valeurs numériques ont des valeurs par défaut
                if (createDto.Year <= 0)
                {
                    createDto.Year = DateTime.Now.Year;
                }

                System.Diagnostics.Debug.WriteLine($"Création véhicule via API: {createDto.RegistrationNumber} - {createDto.Brand} {createDto.Model} - Année: {createDto.Year}");

                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<FleetDbContext>();

                // Vérifier si le véhicule existe déjà
                var exists = await context.Vehicles
                    .AnyAsync(v => v.RegistrationNumber == createDto.RegistrationNumber.Trim().ToUpper());

                if (exists)
                {
                    response.StatusCode = 400;
                    await WriteResponse(response, JsonSerializer.Serialize(new { message = $"Un véhicule avec l'immatriculation '{createDto.RegistrationNumber}' existe déjà" }));
                    return;
                }

                // Créer le véhicule
                var vehicle = new Vehicle
                {
                    RegistrationNumber = createDto.RegistrationNumber.Trim().ToUpper(),
                    Brand = createDto.Brand.Trim(),
                    Model = createDto.Model.Trim(),
                    Year = createDto.Year,
                    VehicleType = createDto.VehicleType,
                    FuelType = createDto.FuelType,
                    CurrentMileage = createDto.CurrentMileage,
                    TankCapacity = createDto.TankCapacity,
                    AverageFuelConsumption = createDto.AverageFuelConsumption,
                    Status = createDto.Status,
                    PurchaseDate = createDto.PurchaseDate,
                    PurchasePrice = createDto.PurchasePrice,
                    InsuranceExpiryDate = createDto.InsuranceExpiryDate,
                    TechnicalInspectionDate = createDto.TechnicalInspectionDate,
                    Notes = string.IsNullOrWhiteSpace(createDto.Notes) ? null : createDto.Notes.Trim(),
                    ImagePath = string.IsNullOrWhiteSpace(createDto.ImagePath) ? null : createDto.ImagePath.Trim(),
                    CreatedAt = DateTime.Now
                };

                context.Vehicles.Add(vehicle);
                await context.SaveChangesAsync();

                System.Diagnostics.Debug.WriteLine($"Véhicule créé via API avec ID: {vehicle.VehicleId}");

                // Notification automatique pour création via API (clients externes / curl).
                // Si la requête vient du client WPF (VehicleApiClientService), on ne notifie pas ici :
                // AddVehicleViewModel ajoute la notification côté UI (évite double écriture + course critique sur app_notifications.json).
                var isWpfClient = IsFleetManagerWpfClient(request);

                if (!isWpfClient)
                {
                    try
                    {
                        var notificationService = scope.ServiceProvider.GetRequiredService<NotificationPersistenceService>();
                        if (notificationService.ShouldNotifyVehicle(isDeletion: false))
                        {
                            await notificationService.AddAppNotificationAsync(new DashboardAlert
                            {
                                Id = $"App_VehicleCreatedApi_{vehicle.RegistrationNumber}_{DateTime.Now:yyyyMMddHHmmssfff}",
                                Type = AlertType.VehicleInactive,
                                Title = "Véhicule ajouté (API)",
                                Message = $"{vehicle.RegistrationNumber} - {vehicle.Brand} {vehicle.Model} ajouté via API.",
                                VehicleRegistration = vehicle.RegistrationNumber,
                                Date = DateTime.Now,
                                Priority = AlertPriority.Medium
                            });
                        }
                    }
                    catch (Exception notifEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Erreur notification ajout API: {notifEx.Message}");
                    }
                }

                var createdVehicle = new VehicleDto
                {
                    VehicleId = vehicle.VehicleId,
                    RegistrationNumber = vehicle.RegistrationNumber,
                    Brand = vehicle.Brand,
                    Model = vehicle.Model,
                    Year = vehicle.Year,
                    VehicleType = vehicle.VehicleType,
                    FuelType = vehicle.FuelType,
                    CurrentMileage = vehicle.CurrentMileage,
                    TankCapacity = vehicle.TankCapacity,
                    AverageFuelConsumption = vehicle.AverageFuelConsumption,
                    Status = vehicle.Status,
                    PurchaseDate = vehicle.PurchaseDate,
                    PurchasePrice = vehicle.PurchasePrice,
                    InsuranceExpiryDate = vehicle.InsuranceExpiryDate,
                    TechnicalInspectionDate = vehicle.TechnicalInspectionDate,
                    Notes = vehicle.Notes,
                    ImagePath = vehicle.ImagePath,
                    CreatedAt = vehicle.CreatedAt
                };

                response.StatusCode = 201;
                await WriteResponse(response, JsonSerializer.Serialize(createdVehicle, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Erreur dans HandleCreateVehicle: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"Message: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner: {ex.InnerException.Message}");
                }

                response.StatusCode = 500;
                await WriteResponse(response, JsonSerializer.Serialize(new { message = $"Erreur serveur: {ex.Message}" }));
            }
        }

        /// <summary>
        /// Détecte le client WPF FleetManager (évite double notification concurrente sur le fichier JSON).
        /// HttpListener peut exposer les clés d'en-tête différemment selon la plateforme.
        /// </summary>
        private static bool IsFleetManagerWpfClient(HttpListenerRequest request)
        {
            try
            {
                foreach (string? key in request.Headers.AllKeys)
                {
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    if (!string.Equals(key, "X-FleetManager-Client", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var value = request.Headers[key];
                    return string.Equals(value, "WPF", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lecture en-tête client WPF: {ex.Message}");
            }

            return false;
        }

        private async Task WriteResponse(HttpListenerResponse response, string content)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(content);
            response.ContentLength64 = buffer.Length;
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }

        public void Dispose()
        {
            Stop();
        }

        // DTOs internes
        private class VehicleDto
        {
            public int VehicleId { get; set; }
            public string RegistrationNumber { get; set; } = string.Empty;
            public string Brand { get; set; } = string.Empty;
            public string Model { get; set; } = string.Empty;
            public int Year { get; set; }
            public string VehicleType { get; set; } = string.Empty;
            public string FuelType { get; set; } = string.Empty;
            public decimal CurrentMileage { get; set; }
            public decimal TankCapacity { get; set; }
            public decimal AverageFuelConsumption { get; set; }
            public string Status { get; set; } = "Actif";
            public DateTime? PurchaseDate { get; set; }
            public decimal? PurchasePrice { get; set; }
            public DateTime? InsuranceExpiryDate { get; set; }
            public DateTime? TechnicalInspectionDate { get; set; }
            public string? Notes { get; set; }
            public string? ImagePath { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        private class CreateVehicleDto
        {
            public string RegistrationNumber { get; set; } = string.Empty;
            public string Brand { get; set; } = string.Empty;
            public string Model { get; set; } = string.Empty;
            public int Year { get; set; }
            public string VehicleType { get; set; } = string.Empty;
            public string FuelType { get; set; } = string.Empty;
            public decimal CurrentMileage { get; set; }
            public decimal TankCapacity { get; set; }
            public decimal AverageFuelConsumption { get; set; }
            public string Status { get; set; } = "Actif";
            public DateTime? PurchaseDate { get; set; }
            public decimal? PurchasePrice { get; set; }
            public DateTime? InsuranceExpiryDate { get; set; }
            public DateTime? TechnicalInspectionDate { get; set; }
            public string? Notes { get; set; }
            public string? ImagePath { get; set; }
        }
    }
}

