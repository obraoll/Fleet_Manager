using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace FleetManager.Services
{
    /// <summary>
    /// Service pour récupérer le prix du carburant via une API publique
    /// et sauvegarder le résultat dans un fichier JSON.
    /// Flux instantané v2 : prix dans gazole_prix, e10_prix, etc. (pas prix_valeur à la racine).
    /// </summary>
    public class FuelPriceApiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _jsonFilePath;

        public FuelPriceApiService()
        {
            _httpClient = new HttpClient();
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            _jsonFilePath = Path.Combine(appDirectory, "fuel_prices.json");
        }

        public async Task<(bool Success, string Message, FuelPriceData? Data)> GetFuelPricesAsync()
        {
            try
            {
                const string apiUrl =
                    "https://data.economie.gouv.fr/api/explore/v2.1/catalog/datasets/prix-des-carburants-en-france-flux-instantane-v2/exports/json?limit=1";

                var response = await _httpClient.GetAsync(apiUrl);

                if (!response.IsSuccessStatusCode)
                {
                    return (false, $"Erreur API: {response.StatusCode} - {response.ReasonPhrase}", null);
                }

                var jsonContent = await response.Content.ReadAsStringAsync();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    NumberHandling = JsonNumberHandling.AllowReadingFromString
                };

                FuelPriceData? priceData = TryDeserializeFirstRecord(jsonContent, options);

                if (priceData == null)
                {
                    return (false, "Aucune donnée exploitable dans la réponse API. Le JSON brut a été ignoré.", null);
                }

                MergeInstantFluxFieldsFromJson(priceData, jsonContent);
                NormalizeInstantFluxPrices(priceData, jsonContent);

                await SaveFuelPricesToJsonAsync(priceData);

                var ok = !FuelPriceData.IsPriceValueMissing(priceData.PrixValeur);
                var msg = ok
                    ? "Prix du carburant récupéré avec succès"
                    : "Réponse API reçue, mais aucun prix numérique n'a pu être extrait.";
                return (true, msg, priceData);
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

        private static FuelPriceData? TryDeserializeFirstRecord(string jsonContent, JsonSerializerOptions options)
        {
            try
            {
                var arr = JsonSerializer.Deserialize<FuelPriceData[]>(jsonContent, options);
                if (arr != null && arr.Length > 0)
                    return arr[0];
            }
            catch
            {
                /* fallback ci-dessous */
            }

            try
            {
                using var doc = JsonDocument.Parse(jsonContent);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
                {
                    var first = root[0];
                    return JsonSerializer.Deserialize<FuelPriceData>(first.GetRawText(), options);
                }
            }
            catch
            {
                /* null */
            }

            return null;
        }

        private static void MergeInstantFluxFieldsFromJson(FuelPriceData target, string jsonContent)
        {
            try
            {
                using var doc = JsonDocument.Parse(jsonContent);
                var el = doc.RootElement;
                if (el.ValueKind == JsonValueKind.Array && el.GetArrayLength() > 0)
                    el = el[0];
                if (el.ValueKind != JsonValueKind.Object)
                    return;

                target.GazolePrix ??= GetJsonDouble(el, "gazole_prix");
                target.Sp95Prix ??= GetJsonDouble(el, "sp95_prix");
                target.E10Prix ??= GetJsonDouble(el, "e10_prix");
                target.Sp98Prix ??= GetJsonDouble(el, "sp98_prix");
                target.E85Prix ??= GetJsonDouble(el, "e85_prix");
                target.GplcPrix ??= GetJsonDouble(el, "gplc_prix");

                target.GazoleMaj ??= GetJsonString(el, "gazole_maj");
                target.Sp95Maj ??= GetJsonString(el, "sp95_maj");
                target.E10Maj ??= GetJsonString(el, "e10_maj");
                target.Sp98Maj ??= GetJsonString(el, "sp98_maj");
                target.E85Maj ??= GetJsonString(el, "e85_maj");
                target.GplcMaj ??= GetJsonString(el, "gplc_maj");

                target.PrixNom ??= GetJsonString(el, "prix_nom", "prixNom");
                target.PrixValeur ??= GetJsonString(el, "prix_valeur", "prixValeur", "price", "price_value");
                target.PrixMaj ??= GetJsonString(el, "prix_maj", "prixMaj", "maj", "updated_at");
                target.Adresse ??= GetJsonString(el, "adresse", "address");
                target.Ville ??= GetJsonString(el, "ville", "city");
                target.Cp ??= GetJsonString(el, "cp", "postcode", "zip");

                var prixEmbedded = GetJsonString(el, "prix");
                if (!string.IsNullOrWhiteSpace(prixEmbedded))
                    TryFillFromEmbeddedPrixArray(prixEmbedded, target);
            }
            catch
            {
                /* on garde target tel quel */
            }
        }

        private static void TryApplyNumericColumns(FuelPriceData d)
        {
            var candidates = new (double? Price, string Label, string? Maj)[]
            {
                (d.GazolePrix, "Gazole", d.GazoleMaj),
                (d.Sp95Prix, "SP95", d.Sp95Maj),
                (d.E10Prix, "E10", d.E10Maj),
                (d.Sp98Prix, "SP98", d.Sp98Maj),
                (d.E85Prix, "E85", d.E85Maj),
                (d.GplcPrix, "GPLc", d.GplcMaj),
            };

            foreach (var (price, label, maj) in candidates)
            {
                if (!price.HasValue || price.Value <= 0)
                    continue;

                d.PrixValeur = price.Value.ToString("F3", CultureInfo.InvariantCulture);
                d.PrixNom ??= label;
                d.PrixMaj ??= maj;
                return;
            }
        }

        private static void NormalizeInstantFluxPrices(FuelPriceData d, string rawJson)
        {
            if (!FuelPriceData.IsPriceValueMissing(d.PrixValeur))
                return;

            TryApplyNumericColumns(d);
            if (!FuelPriceData.IsPriceValueMissing(d.PrixValeur))
                return;

            if (!string.IsNullOrWhiteSpace(d.Prix))
                TryFillFromEmbeddedPrixArray(d.Prix, d);
            if (!FuelPriceData.IsPriceValueMissing(d.PrixValeur))
                return;

            try
            {
                using var doc = JsonDocument.Parse(rawJson);
                var el = doc.RootElement;
                if (el.ValueKind == JsonValueKind.Array && el.GetArrayLength() > 0)
                    el = el[0];
                var prixEmbedded = GetJsonString(el, "prix");
                if (!string.IsNullOrWhiteSpace(prixEmbedded))
                    TryFillFromEmbeddedPrixArray(prixEmbedded, d);
            }
            catch
            {
                /* ignore */
            }
        }

        private static void TryFillFromEmbeddedPrixArray(string prixJson, FuelPriceData d)
        {
            try
            {
                using var inner = JsonDocument.Parse(prixJson);
                if (inner.RootElement.ValueKind != JsonValueKind.Array)
                    return;

                foreach (var item in inner.RootElement.EnumerateArray())
                {
                    var nom = GetJsonString(item, "@nom", "nom");
                    var valeur = GetJsonString(item, "@valeur", "valeur");
                    var maj = GetJsonString(item, "@maj", "maj");

                    if (string.IsNullOrWhiteSpace(valeur))
                        continue;

                    if (!decimal.TryParse(valeur.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var dec))
                        continue;

                    var label = string.IsNullOrWhiteSpace(nom) ? "Carburant" : nom;
                    if (nom != null && nom.Contains("Gazole", StringComparison.OrdinalIgnoreCase))
                    {
                        d.PrixValeur = ((double)dec).ToString("F3", CultureInfo.InvariantCulture);
                        d.PrixNom = label;
                        d.PrixMaj ??= maj;
                        return;
                    }
                }

                foreach (var item in inner.RootElement.EnumerateArray())
                {
                    var valeur = GetJsonString(item, "@valeur", "valeur");
                    var maj = GetJsonString(item, "@maj", "maj");
                    var nom = GetJsonString(item, "@nom", "nom");
                    if (string.IsNullOrWhiteSpace(valeur))
                        continue;
                    if (!decimal.TryParse(valeur.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var dec))
                        continue;

                    d.PrixValeur = ((double)dec).ToString("F3", CultureInfo.InvariantCulture);
                    d.PrixNom ??= string.IsNullOrWhiteSpace(nom) ? "Carburant" : nom;
                    d.PrixMaj ??= maj;
                    return;
                }
            }
            catch
            {
                /* ignore */
            }
        }

        private static double? GetJsonDouble(JsonElement obj, params string[] keys)
        {
            foreach (var key in keys)
            {
                if (!obj.TryGetProperty(key, out var value))
                    continue;

                return value.ValueKind switch
                {
                    JsonValueKind.Number => value.TryGetDouble(out var d) ? d : null,
                    JsonValueKind.String => double.TryParse(
                        value.GetString()?.Replace(",", "."),
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out var d2)
                        ? d2
                        : null,
                    _ => null
                };
            }

            return null;
        }

        private static string? GetJsonString(JsonElement obj, params string[] keys)
        {
            foreach (var key in keys)
            {
                if (!obj.TryGetProperty(key, out var value))
                    continue;

                return value.ValueKind switch
                {
                    JsonValueKind.String => value.GetString(),
                    JsonValueKind.Number => value.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => null
                };
            }

            return null;
        }

        private async Task SaveFuelPricesToJsonAsync(FuelPriceData priceData)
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

        public async Task<FuelPriceData?> ReadFuelPricesFromJsonAsync()
        {
            try
            {
                if (!File.Exists(_jsonFilePath))
                    return null;

                var jsonString = await File.ReadAllTextAsync(_jsonFilePath);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = JsonNumberHandling.AllowReadingFromString
                };

                var jsonData = JsonSerializer.Deserialize<FuelPriceJsonWrapper>(jsonString, options);
                var data = jsonData?.Data;
                if (data != null && FuelPriceData.IsPriceValueMissing(data.PrixValeur))
                {
                    TryApplyNumericColumns(data);
                    if (FuelPriceData.IsPriceValueMissing(data.PrixValeur) && !string.IsNullOrWhiteSpace(data.Prix))
                        TryFillFromEmbeddedPrixArray(data.Prix, data);
                }

                return data;
            }
            catch
            {
                return null;
            }
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }

        public string JsonFilePath => _jsonFilePath;
    }

    /// <summary>
    /// Données prix — flux instantané v2 + champs historiques prix_nom / prix_valeur si présents.
    /// </summary>
    public class FuelPriceData
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }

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
        public List<string>? CarburantsDisponibles { get; set; }

        [JsonPropertyName("carburants_indisponibles")]
        public List<string>? CarburantsIndisponibles { get; set; }

        [JsonPropertyName("gazole_maj")]
        public string? GazoleMaj { get; set; }

        [JsonPropertyName("gazole_prix")]
        public double? GazolePrix { get; set; }

        [JsonPropertyName("sp95_maj")]
        public string? Sp95Maj { get; set; }

        [JsonPropertyName("sp95_prix")]
        public double? Sp95Prix { get; set; }

        [JsonPropertyName("e10_maj")]
        public string? E10Maj { get; set; }

        [JsonPropertyName("e10_prix")]
        public double? E10Prix { get; set; }

        [JsonPropertyName("sp98_maj")]
        public string? Sp98Maj { get; set; }

        [JsonPropertyName("sp98_prix")]
        public double? Sp98Prix { get; set; }

        [JsonPropertyName("e85_maj")]
        public string? E85Maj { get; set; }

        [JsonPropertyName("e85_prix")]
        public double? E85Prix { get; set; }

        [JsonPropertyName("gplc_maj")]
        public string? GplcMaj { get; set; }

        [JsonPropertyName("gplc_prix")]
        public double? GplcPrix { get; set; }

        [JsonPropertyName("prix")]
        public string? Prix { get; set; }

        public static bool IsPriceValueMissing(string? v)
        {
            if (string.IsNullOrWhiteSpace(v))
                return true;
            if (v.Contains("non disponible", StringComparison.OrdinalIgnoreCase))
                return true;
            if (!decimal.TryParse(
                    v.Replace(",", "."),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out _))
                return true;
            return false;
        }

        public string CarburantsDisponiblesDisplay =>
            CarburantsDisponibles == null || CarburantsDisponibles.Count == 0
                ? "N/A"
                : string.Join(", ", CarburantsDisponibles);
    }

    public class FuelPriceJsonWrapper
    {
        public DateTime RetrievedAt { get; set; }
        public FuelPriceData? Data { get; set; }
    }
}
