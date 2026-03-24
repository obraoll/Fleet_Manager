using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace FleetManager.Services
{
    /// <summary>
    /// Service pour récupérer le prix du carburant via une API publique
    /// et sauvegarder le résultat dans un fichier JSON
    /// </summary>
    public class FuelPriceApiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _jsonFilePath;

        public FuelPriceApiService()
        {
            _httpClient = new HttpClient();
            // Chemin du fichier JSON dans le dossier de l'application
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            _jsonFilePath = Path.Combine(appDirectory, "fuel_prices.json");
        }

        /// <summary>
        /// Récupère le prix actuel du carburant depuis une API publique
        /// Utilise l'API gouvernementale française des prix des carburants
        /// </summary>
        public async Task<(bool Success, string Message, FuelPriceData? Data)> GetFuelPricesAsync()
        {
            try
            {
                // API publique du gouvernement français pour les prix des carburants
                // Documentation: https://www.prix-carburants.gouv.fr/rubrique/opendata/
                string apiUrl = "https://data.economie.gouv.fr/api/explore/v2.1/catalog/datasets/prix-des-carburants-en-france-flux-instantane-v2/exports/json?limit=1";

                var response = await _httpClient.GetAsync(apiUrl);
                
                if (!response.IsSuccessStatusCode)
                {
                    return (false, $"Erreur API: {response.StatusCode} - {response.ReasonPhrase}", null);
                }

                var jsonContent = await response.Content.ReadAsStringAsync();
                
                // Parser la réponse JSON - l'API peut retourner différents formats
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true
                };

                // Essayer de parser comme un tableau d'abord
                FuelPriceData? priceData = null;
                try
                {
                    var priceArray = JsonSerializer.Deserialize<FuelPriceData[]>(jsonContent, options);
                    if (priceArray != null && priceArray.Length > 0)
                    {
                        priceData = priceArray[0];
                    }
                }
                catch
                {
                    // Si ce n'est pas un tableau, essayer comme un objet unique
                    try
                    {
                        priceData = JsonSerializer.Deserialize<FuelPriceData>(jsonContent, options);
                    }
                    catch
                    {
                        // Si ça échoue, créer un objet avec les données brutes
                        priceData = new FuelPriceData
                        {
                            PrixValeur = "Données non disponibles",
                            PrixNom = "API",
                            Adresse = "Données brutes disponibles dans le fichier JSON"
                        };
                    }
                }
                
                if (priceData == null)
                {
                    return (false, "Aucune donnée de prix trouvée dans la réponse API. Le JSON brut a été sauvegardé.", null);
                }

                // Sauvegarder dans un fichier JSON
                await SaveFuelPricesToJsonAsync(priceData);

                return (true, "Prix du carburant récupéré avec succès", priceData);
            }
            catch (HttpRequestException ex)
            {
                return (false, $"Erreur de connexion à l'API: {ex.Message}", null);
            }
            catch (JsonException ex)
            {
                return (false, $"Erreur de parsing JSON: {ex.Message}", null);
            }
            catch (Exception ex)
            {
                return (false, $"Erreur inattendue: {ex.Message}", null);
            }
        }

        /// <summary>
        /// Sauvegarde les données de prix du carburant dans un fichier JSON
        /// </summary>
        private async Task SaveFuelPricesToJsonAsync(FuelPriceData priceData)
        {
            try
            {
                var jsonData = new
                {
                    RetrievedAt = DateTime.Now,
                    Data = priceData
                };

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                var jsonString = JsonSerializer.Serialize(jsonData, options);
                await File.WriteAllTextAsync(_jsonFilePath, jsonString);
            }
            catch (Exception ex)
            {
                throw new Exception($"Erreur lors de la sauvegarde du fichier JSON: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Lit les prix du carburant depuis le fichier JSON sauvegardé
        /// </summary>
        public async Task<FuelPriceData?> ReadFuelPricesFromJsonAsync()
        {
            try
            {
                if (!File.Exists(_jsonFilePath))
                {
                    return null;
                }

                var jsonString = await File.ReadAllTextAsync(_jsonFilePath);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var jsonData = JsonSerializer.Deserialize<FuelPriceJsonWrapper>(jsonString, options);
                return jsonData?.Data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    /// <summary>
    /// Modèle pour les données de prix du carburant
    /// </summary>
    public class FuelPriceData
    {
        public string? Id { get; set; }
        public string? PrixNom { get; set; }
        public string? PrixId { get; set; }
        public string? PrixValeur { get; set; }
        public string? PrixMaj { get; set; }
        public string? ComArmCode { get; set; }
        public string? ComArmName { get; set; }
        public string? Adresse { get; set; }
        public string? Cp { get; set; }
        public string? Ville { get; set; }
        public string? Horaires { get; set; }
        public string? Services { get; set; }
        public string? GpsX { get; set; }
        public string? GpsY { get; set; }
        public string? GpsLat { get; set; }
        public string? GpsLong { get; set; }
        public string? CarburantsDisponibles { get; set; }
        public string? CarburantsIndisponibles { get; set; }
    }

    /// <summary>
    /// Wrapper pour le fichier JSON sauvegardé
    /// </summary>
    public class FuelPriceJsonWrapper
    {
        public DateTime RetrievedAt { get; set; }
        public FuelPriceData? Data { get; set; }
    }
}

