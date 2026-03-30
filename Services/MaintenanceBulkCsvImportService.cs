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
    /// Import CSV des entretiens (référence par immatriculation). Séparateur ; culture fr-FR.
    /// </summary>
    public class MaintenanceBulkCsvImportService
    {
        private readonly VehicleService _vehicles;
        private readonly MaintenanceService _maintenance;

        public MaintenanceBulkCsvImportService(VehicleService vehicles, MaintenanceService maintenance)
        {
            _vehicles = vehicles;
            _maintenance = maintenance;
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

                var (ok, _) = await _maintenance.AddMaintenanceAsync(record);
                if (ok) imported++;
                else skipped++;
            }

            return (imported, skipped, $"Import maintenance : {imported} ajouté(s), {skipped} ignoré(s) ou en erreur.");
        }

        private static MaintenanceRecord? MapRow(CsvReader csv, int vehicleId)
        {
            var ci = CultureInfo.GetCultureInfo("fr-FR");
            decimal ParseDec(string? s) => decimal.TryParse(s, NumberStyles.Any, ci, out var v) ? v : -1;

            var dateStr = csv.GetField("Date maintenance");
            if (!DateTime.TryParse(dateStr, ci, DateTimeStyles.None, out var maintDate))
                return null;

            if (maintDate > DateTime.Now)
                return null;

            var mileage = ParseDec(csv.GetField("Kilométrage"));
            var cost = ParseDec(csv.GetField("Coût"));
            var type = csv.GetField("Type")?.Trim() ?? "";
            var description = csv.GetField("Description")?.Trim() ?? "";
            if (mileage < 0 || cost < 0 || string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(description))
                return null;

            DateTime? nextDate = null;
            var nd = csv.GetField("Date prochaine entretien");
            if (!string.IsNullOrWhiteSpace(nd) && DateTime.TryParse(nd, ci, DateTimeStyles.None, out var ndParsed))
                nextDate = ndParsed;

            decimal? nextKm = null;
            var nk = csv.GetField("Kilométrage prochain");
            if (!string.IsNullOrWhiteSpace(nk) && decimal.TryParse(nk, NumberStyles.Any, ci, out var nkParsed))
                nextKm = nkParsed;

            return new MaintenanceRecord
            {
                VehicleId = vehicleId,
                MaintenanceDate = maintDate,
                MaintenanceType = type,
                Description = description,
                Mileage = mileage,
                Cost = cost,
                Garage = csv.GetField("Garage"),
                NextMaintenanceDate = nextDate,
                NextMaintenanceMileage = nextKm,
                Status = string.IsNullOrWhiteSpace(csv.GetField("Statut")) ? "Terminée" : csv.GetField("Statut")!.Trim(),
                Notes = csv.GetField("Notes"),
                CreatedAt = DateTime.Now
            };
        }
    }
}
