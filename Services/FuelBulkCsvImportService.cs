using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CsvHelper;
using CsvHelper.Configuration;
using FleetManager.Models;

namespace FleetManager.Services
{
    /// <summary>
    /// Import CSV des pleins (référence par immatriculation). Séparateur ; culture fr-FR.
    /// </summary>
    public class FuelBulkCsvImportService
    {
        private readonly VehicleService _vehicles;
        private readonly FuelService _fuel;

        public FuelBulkCsvImportService(VehicleService vehicles, FuelService fuel)
        {
            _vehicles = vehicles;
            _fuel = fuel;
        }

        public async Task<(int Imported, int Skipped, string Message)> ImportAsync(string filePath)
        {
            if (!File.Exists(filePath))
                return (0, 0, "Fichier introuvable.");

            var config = new CsvConfiguration(CultureInfo.GetCultureInfo("fr-FR"))
            {
                Delimiter = ";",
                HasHeaderRecord = true,
                MissingFieldFound = null,
                BadDataFound = null
            };

            var imported = 0;
            var skippedNoVehicle = 0;
            var skippedBadRow = 0;
            var failedAdd = 0;
            string? firstAddError = null;
            var sampleMissingPlates = new List<string>();

            var allVehicles = await _vehicles.GetAllVehiclesAsync();
            var vehicleByNormPlate = BuildPlateIndex(allVehicles);

            using var reader = new StreamReader(filePath, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, config);
            await csv.ReadAsync();
            csv.ReadHeader();

            while (await csv.ReadAsync())
            {
                var immat = GetField(csv, "Immatriculation", "Immat", "Registration")?.Trim();
                if (string.IsNullOrWhiteSpace(immat))
                {
                    skippedBadRow++;
                    continue;
                }

                if (!vehicleByNormPlate.TryGetValue(NormalizePlate(immat), out var vehicle))
                {
                    skippedNoVehicle++;
                    if (sampleMissingPlates.Count < 5 &&
                        !sampleMissingPlates.Any(x => string.Equals(x, immat, StringComparison.OrdinalIgnoreCase)))
                        sampleMissingPlates.Add(immat);
                    continue;
                }

                var record = MapRow(csv, vehicle.VehicleId);
                if (record == null)
                {
                    skippedBadRow++;
                    continue;
                }

                var (ok, errMsg) = await _fuel.AddFuelRecordAsync(record);
                if (ok)
                {
                    imported++;
                }
                else
                {
                    failedAdd++;
                    firstAddError ??= errMsg;
                    System.Diagnostics.Debug.WriteLine($"Import plein ignoré (save): {errMsg}");
                }
            }

            var msg = BuildMessage(imported, skippedNoVehicle, skippedBadRow, failedAdd, sampleMissingPlates, firstAddError);
            var skipped = skippedNoVehicle + skippedBadRow + failedAdd;
            return (imported, skipped, msg);
        }

        private static Dictionary<string, Vehicle> BuildPlateIndex(List<Vehicle> vehicles)
        {
            var d = new Dictionary<string, Vehicle>(StringComparer.Ordinal);
            foreach (var v in vehicles)
            {
                var k = NormalizePlate(v.RegistrationNumber);
                if (k.Length == 0)
                    continue;
                if (!d.ContainsKey(k))
                    d[k] = v;
            }

            return d;
        }

        /// <summary>
        /// Compare les plaques en ne gardant que lettres/chiffres (insensible aux tirets et espaces).
        /// </summary>
        private static string NormalizePlate(string? s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return string.Empty;
            return new string(s.Trim().ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        }

        private static string? GetField(CsvReader csv, params string[] names)
        {
            foreach (var name in names)
            {
                try
                {
                    var v = csv.GetField(name);
                    if (v != null)
                        return v;
                }
                catch
                {
                    /* colonne absente ou nom différent */
                }
            }

            return null;
        }

        private static FuelRecord? MapRow(CsvReader csv, int vehicleId)
        {
            var ci = CultureInfo.GetCultureInfo("fr-FR");
            decimal ParseDec(string? s) => decimal.TryParse(s, NumberStyles.Any, ci, out var v) ? v : -1;

            var dateStr = GetField(csv, "Date du plein", "Date", "RefuelDate");
            if (string.IsNullOrWhiteSpace(dateStr) ||
                !DateTime.TryParse(dateStr, ci, DateTimeStyles.None, out var refuelDate))
                return null;

            var kmStr = GetField(csv, "Kilométrage", "Kilometrage", "Mileage");
            var mileage = ParseDec(kmStr);
            var liters = ParseDec(GetField(csv, "Litres", "Litre"));
            var ppl = ParseDec(GetField(csv, "Prix au litre", "Prix au litre ", "Prix/litre"));
            if (mileage < 0 || liters <= 0 || ppl <= 0)
                return null;

            return new FuelRecord
            {
                VehicleId = vehicleId,
                RefuelDate = refuelDate,
                Mileage = mileage,
                LitersRefueled = liters,
                PricePerLiter = ppl,
                FuelType = GetField(csv, "Type carburant", "Carburant")?.Trim() ?? "Essence",
                IsFullTank = ParseFullTank(GetField(csv, "Plein complet")),
                Station = GetField(csv, "Station"),
                PaymentMethod = GetField(csv, "Mode paiement", "Paiement"),
                Notes = GetField(csv, "Notes")
            };
        }

        private static bool ParseFullTank(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return true;
            var t = s.Trim();
            if (bool.TryParse(t, out var b)) return b;
            if (string.Equals(t, "Oui", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(t, "Non", StringComparison.OrdinalIgnoreCase)) return false;
            if (t == "1" || t == "0") return t == "1";
            return true;
        }

        private static string BuildMessage(
            int imported,
            int skippedNoVehicle,
            int skippedBadRow,
            int failedAdd,
            List<string> sampleMissingPlates,
            string? firstAddError)
        {
            var lines = new List<string>
            {
                $"Import pleins : {imported} ajouté(s)."
            };

            if (skippedNoVehicle > 0)
            {
                lines.Add($"{skippedNoVehicle} ligne(s) : aucun véhicule du parc ne correspond à l’immatriculation (après normalisation des tirets / espaces).");
                if (sampleMissingPlates.Count > 0)
                    lines.Add("Exemples dans le fichier : " + string.Join(", ", sampleMissingPlates) + ".");
                lines.Add("Importez ou créez d’abord ces véhicules (bundle JSON, CSV véhicules, ou saisie manuelle), puis relancez l’import des pleins.");
            }

            if (skippedBadRow > 0)
                lines.Add($"{skippedBadRow} ligne(s) ignorée(s) : date ou montants invalides (vérifiez les colonnes Date du plein, Kilométrage, Litres, Prix au litre).");

            if (failedAdd > 0)
            {
                lines.Add($"{failedAdd} ligne(s) : enregistrement refusé par la base.");
                if (!string.IsNullOrWhiteSpace(firstAddError))
                    lines.Add("Première erreur : " + firstAddError);
                else
                    lines.Add("Voir le journal de débogage pour le détail.");
            }

            return string.Join("\n", lines);
        }
    }
}
