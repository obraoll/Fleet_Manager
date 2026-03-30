using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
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

                // Fallback robuste: certains exports utilisent des clés snake_case
                // ou des noms légèrement différents selon la source.
                if (string.IsNullOrWhiteSpace(priceData.PrixValeur))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(jsonContent);
                        var source = doc.RootElement;
                        if (source.ValueKind == JsonValueKind.Array && source.GetArrayLength() > 0)
                        {
                            source = source[0];
                        }

                        if (source.ValueKind == JsonValueKind.Object)
                        {
                            priceData.PrixValeur ??= GetJsonString(source, "prix_valeur", "prixValeur", "price", "price_value");
                            priceData.PrixNom ??= GetJsonString(source, "prix_nom", "prixNom", "fuel_name");
                            priceData.PrixMaj ??= GetJsonString(source, "prix_maj", "prixMaj", "maj", "updated_at");
                            priceData.Adresse ??= GetJsonString(source, "adresse", "address");
                            priceData.Ville ??= GetJsonString(source, "ville", "city");
                            priceData.Cp ??= GetJsonString(source, "cp", "postcode", "zip");
                        }
                    }
                    catch
                    {
                        // on conserve le résultat existant
                    }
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

        private static string? GetJsonString(JsonElement obj, params string[] keys)
        {
            foreach (var key in keys)
            {
                if (obj.TryGetProperty(key, out var value))
                {
                    return value.ValueKind switch
                    {
                        JsonValueKind.String => value.GetString(),
                        JsonValueKind.Number => value.GetRawText(),
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        _ => null
                    };
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Modèle pour les données de prix du carburant
    /// </summary>
    public class FuelPriceData
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        [JsonPropertyName("prix_nom")]
        public string? PrixNom { get; set; }
        [JsonPropertyName("prix_id")]
        public string? PrixId { get; set; }
        [JsonPropertyName("prix_valeur")]
        public string? PrixValeur { get; set; }
        [JsonPropertyName("prix_maj")]
        public string? PrixMaj { get; set; }
        [JsonPropertyName("com_arm_code")]
        public string? ComArmCode { get; set; }
        [JsonPropertyName("com_arm_name")]
        public string? ComArmName { get; set; }
        [JsonPropertyName("adresse")]
        public string? Adresse { get; set; }
        [JsonPropertyName("cp")]
        public string? Cp { get; set; }
        [JsonPropertyName("ville")]
        public string? Ville { get; set; }
        [JsonPropertyName("horaires")]
        public string? Horaires { get; set; }
        [JsonPropertyName("services")]
        public string? Services { get; set; }
        [JsonPropertyName("gps_x")]
        public string? GpsX { get; set; }
        [JsonPropertyName("gps_y")]
        public string? GpsY { get; set; }
        [JsonPropertyName("gps_lat")]
        public string? GpsLat { get; set; }
        [JsonPropertyName("gps_long")]
        public string? GpsLong { get; set; }
        [JsonPropertyName("carburants_disponibles")]
        public string? CarburantsDisponibles { get; set; }
        [JsonPropertyName("carburants_indisponibles")]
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

