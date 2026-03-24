using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FleetManager.Models;
using Microsoft.Extensions.Configuration;

namespace FleetManager.Services
{
    /// <summary>
    /// Service client pour appeler l'API REST ParcVehicules
    /// </summary>
    public class VehicleApiClientService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiBaseUrl;

        public VehicleApiClientService(IConfiguration? configuration = null)
        {
            _httpClient = new HttpClient();
            // URL de base de l'API - par défaut localhost:5000
            _apiBaseUrl = configuration?["ApiSettings:BaseUrl"] 
                ?? "http://localhost:5000";
            
            _httpClient.BaseAddress = new Uri(_apiBaseUrl);
            _httpClient.Timeout = TimeSpan.FromSeconds(30);

            // Indispensable : le serveur intégré (IntegratedApiServer) évite alors une 2e notification
            // concurrente sur app_notifications.json (sinon l'UI peut écraser la liste et tout disparaît).
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-FleetManager-Client", "WPF");

            // ParcVehiculesAPI (port 5253) : même clé que ParcVehiculesAPI/appsettings.json → ApiSecurity:ApiKey
            var apiKey = configuration?["ApiSettings:ApiKey"]
                ?? configuration?["ApiSecurity:ApiKey"]
                ?? configuration?["ParcVehiculesApi:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", apiKey.Trim());
            }
        }

        /// <summary>
        /// Récupère tous les véhicules via l'API
        /// </summary>
        public async Task<(bool Success, string Message, List<Vehicle>? Vehicles)> GetAllVehiclesAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/vehicules");
                
                if (!response.IsSuccessStatusCode)
                {
                    return (false, $"Erreur API: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}", null);
                }

                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var vehicleDtos = JsonSerializer.Deserialize<List<VehicleDto>>(jsonContent, options);
                
                if (vehicleDtos == null)
                {
                    return (false, "Aucun véhicule retourné par l'API", null);
                }

                // Convertir les DTOs en Vehicles
                var vehicles = vehicleDtos.Select(dto => new Vehicle
                {
                    VehicleId = dto.VehicleId,
                    RegistrationNumber = dto.RegistrationNumber,
                    Brand = dto.Brand,
                    Model = dto.Model,
                    Year = dto.Year,
                    VehicleType = dto.VehicleType,
                    FuelType = dto.FuelType,
                    CurrentMileage = dto.CurrentMileage,
                    TankCapacity = dto.TankCapacity,
                    AverageFuelConsumption = dto.AverageFuelConsumption,
                    Status = dto.Status,
                    PurchaseDate = dto.PurchaseDate,
                    PurchasePrice = dto.PurchasePrice,
                    InsuranceExpiryDate = dto.InsuranceExpiryDate,
                    TechnicalInspectionDate = dto.TechnicalInspectionDate,
                    Notes = dto.Notes,
                    ImagePath = dto.ImagePath,
                    CreatedAt = dto.CreatedAt
                }).ToList();

                return (true, $"{vehicles.Count} véhicules récupérés via l'API", vehicles);
            }
            catch (HttpRequestException ex)
            {
                return (false, $"Erreur de connexion à l'API: {ex.Message}. Assurez-vous que l'API est démarrée sur {_apiBaseUrl}", null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur: {ex.Message}", null);
            }
        }

        /// <summary>
        /// Récupère un véhicule par son immatriculation via l'API
        /// </summary>
        public async Task<(bool Success, string Message, Vehicle? Vehicle)> GetVehicleByImmatAsync(string immat)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/vehicules/{Uri.EscapeDataString(immat)}");
                
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return (false, $"Aucun véhicule trouvé avec l'immatriculation '{immat}'", null);
                }

                if (!response.IsSuccessStatusCode)
                {
                    return (false, $"Erreur API: {response.StatusCode}", null);
                }

                var jsonContent = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var dto = JsonSerializer.Deserialize<VehicleDto>(jsonContent, options);
                
                if (dto == null)
                {
                    return (false, "Réponse API invalide", null);
                }

                // Convertir le DTO en Vehicle
                var vehicle = new Vehicle
                {
                    VehicleId = dto.VehicleId,
                    RegistrationNumber = dto.RegistrationNumber,
                    Brand = dto.Brand,
                    Model = dto.Model,
                    Year = dto.Year,
                    VehicleType = dto.VehicleType,
                    FuelType = dto.FuelType,
                    CurrentMileage = dto.CurrentMileage,
                    TankCapacity = dto.TankCapacity,
                    AverageFuelConsumption = dto.AverageFuelConsumption,
                    Status = dto.Status,
                    PurchaseDate = dto.PurchaseDate,
                    PurchasePrice = dto.PurchasePrice,
                    InsuranceExpiryDate = dto.InsuranceExpiryDate,
                    TechnicalInspectionDate = dto.TechnicalInspectionDate,
                    Notes = dto.Notes,
                    ImagePath = dto.ImagePath,
                    CreatedAt = dto.CreatedAt
                };

                return (true, "Véhicule récupéré via l'API", vehicle);
            }
            catch (HttpRequestException ex)
            {
                return (false, $"Erreur de connexion à l'API: {ex.Message}", null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur: {ex.Message}", null);
            }
        }

        /// <summary>
        /// Crée un nouveau véhicule via l'API
        /// </summary>
        public async Task<(bool Success, string Message, int? VehicleId)> CreateVehicleAsync(Vehicle vehicle)
        {
            try
            {
                // Créer le DTO pour l'API
                var createDto = new CreateVehicleDto
                {
                    RegistrationNumber = vehicle.RegistrationNumber,
                    Brand = vehicle.Brand,
                    Model = vehicle.Model,
                    Year = vehicle.Year,
                    VehicleType = vehicle.VehicleType,
                    FuelType = vehicle.FuelType,
                    CurrentMileage = vehicle.CurrentMileage,
                    TankCapacity = vehicle.TankCapacity,
                    AverageFuelConsumption = vehicle.AverageFuelConsumption,
                    Status = vehicle.Status ?? "Actif",
                    PurchaseDate = vehicle.PurchaseDate,
                    PurchasePrice = vehicle.PurchasePrice,
                    InsuranceExpiryDate = vehicle.InsuranceExpiryDate,
                    TechnicalInspectionDate = vehicle.TechnicalInspectionDate,
                    Notes = vehicle.Notes,
                    ImagePath = vehicle.ImagePath
                };

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                // POST avec en-têtes explicites (au cas où DefaultRequestHeaders ne suffirait pas).
                using var request = new HttpRequestMessage(HttpMethod.Post, "/vehicules");
                request.Content = JsonContent.Create(createDto, mediaType: null, options);
                request.Headers.TryAddWithoutValidation("X-FleetManager-Client", "WPF");
                var response = await _httpClient.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();

                // 201 Created (API intégrée / ParcVehiculesAPI) ou 200 OK selon proxy / configuration.
                if (response.IsSuccessStatusCode)
                {
                    // Parser la réponse pour obtenir l'ID
                    VehicleDto? createdDto = null;
                    if (!string.IsNullOrWhiteSpace(responseContent))
                    {
                        createdDto = JsonSerializer.Deserialize<VehicleDto>(responseContent, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });
                    }

                    return (true, "Véhicule créé avec succès via l'API", createdDto?.VehicleId);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    // Essayer de parser le message d'erreur
                    try
                    {
                        var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                        var message = errorResponse.TryGetProperty("message", out var msgProp) 
                            ? msgProp.GetString() 
                            : responseContent;
                        return (false, message ?? "Erreur lors de la création du véhicule", null);
                    }
                    catch
                    {
                        return (false, responseContent, null);
                    }
                }
                else
                {
                    return (false, $"Erreur API: {response.StatusCode} - {responseContent}", null);
                }
            }
            catch (HttpRequestException ex)
            {
                return (false, $"Erreur de connexion à l'API: {ex.Message}. Assurez-vous que l'API est démarrée sur {_apiBaseUrl}", null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur: {ex.Message}", null);
            }
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    // DTOs pour l'API (simplifiés, sans les using externes)
    internal class VehicleDto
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

    internal class CreateVehicleDto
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

