using System;
using System.Globalization;
using System.IO;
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
            var skipped = 0;

            using var reader = new StreamReader(filePath, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, config);
            await csv.ReadAsync();
            csv.ReadHeader();

            while (await csv.ReadAsync())
            {
                var immat = csv.GetField("Immatriculation")?.Trim();
                if (string.IsNullOrWhiteSpace(immat))
                {
                    skipped++;
                    continue;
                }

                var vehicle = await _vehicles.FindByRegistrationAsync(immat);
                if (vehicle == null)
                {
                    skipped++;
                    continue;
                }

                var record = MapRow(csv, vehicle.VehicleId);
                if (record == null)
                {
                    skipped++;
                    continue;
                }

                var (ok, _) = await _fuel.AddFuelRecordAsync(record);
                if (ok) imported++;
                else skipped++;
            }

            return (imported, skipped, $"Import pleins : {imported} ajouté(s), {skipped} ignoré(s) ou en erreur.");
        }

        private static FuelRecord? MapRow(CsvReader csv, int vehicleId)
        {
            var ci = CultureInfo.GetCultureInfo("fr-FR");
            decimal ParseDec(string? s) => decimal.TryParse(s, NumberStyles.Any, ci, out var v) ? v : -1;

            var dateStr = csv.GetField("Date du plein");
            if (!DateTime.TryParse(dateStr, ci, DateTimeStyles.None, out var refuelDate))
                return null;

            var mileage = ParseDec(csv.GetField("Kilométrage"));
            var liters = ParseDec(csv.GetField("Litres"));
            var ppl = ParseDec(csv.GetField("Prix au litre"));
            if (mileage < 0 || liters <= 0 || ppl <= 0)
                return null;

            return new FuelRecord
            {
                VehicleId = vehicleId,
                RefuelDate = refuelDate,
                Mileage = mileage,
                LitersRefueled = liters,
                PricePerLiter = ppl,
                FuelType = csv.GetField("Type carburant")?.Trim() ?? "Essence",
                IsFullTank = ParseFullTank(csv.GetField("Plein complet")),
                Station = csv.GetField("Station"),
                PaymentMethod = csv.GetField("Mode paiement"),
                Notes = csv.GetField("Notes")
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
    }
}
