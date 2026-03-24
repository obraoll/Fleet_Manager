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
    /// Import en masse CSV (même séparateur et colonnes que l'export véhicules).
    /// </summary>
    public class VehicleCsvImportService
    {
        private readonly VehicleService _vehicles;

        public VehicleCsvImportService(VehicleService vehicles)
        {
            _vehicles = vehicles;
        }

        public async Task<(int Created, int Updated, string Message)> ImportAsync(string filePath, bool updateExisting = true)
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

            using var reader = new StreamReader(filePath, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, config);
            await csv.ReadAsync();
            csv.ReadHeader();

            var created = 0;
            var updated = 0;

            while (await csv.ReadAsync())
            {
                var immat = csv.GetField("Immatriculation")?.Trim();
                if (string.IsNullOrWhiteSpace(immat))
                    continue;

                var vehicle = MapRow(csv);
                var existing = await _vehicles.FindByRegistrationAsync(immat);

                if (existing == null)
                {
                    var (ok, msg) = await _vehicles.AddVehicleAsync(vehicle);
                    if (ok) created++;
                }
                else if (updateExisting)
                {
                    vehicle.VehicleId = existing.VehicleId;
                    vehicle.CreatedAt = existing.CreatedAt;
                    var (ok, msg) = await _vehicles.UpdateVehicleAsync(vehicle);
                    if (ok) updated++;
                }
            }

            return (created, updated, $"Import terminé : {created} créé(s), {updated} mis à jour.");
        }

        private static Vehicle MapRow(CsvReader csv)
        {
            int ParseInt(string? s, int def = 2000) => int.TryParse(s, NumberStyles.Any, CultureInfo.GetCultureInfo("fr-FR"), out var v) ? v : def;
            decimal ParseDec(string? s) => decimal.TryParse(s, NumberStyles.Any, CultureInfo.GetCultureInfo("fr-FR"), out var v) ? v : 0;

            var v = new Vehicle
            {
                RegistrationNumber = csv.GetField("Immatriculation")?.Trim() ?? "",
                Brand = csv.GetField("Marque")?.Trim() ?? "—",
                Model = csv.GetField("Modèle")?.Trim() ?? "—",
                Year = ParseInt(csv.GetField("Année")),
                VehicleType = csv.GetField("Type de Véhicule")?.Trim() ?? "Voiture",
                FuelType = csv.GetField("Type de Carburant")?.Trim() ?? "Essence",
                CurrentMileage = ParseDec(csv.GetField("Kilométrage Actuel")),
                TankCapacity = ParseDec(csv.GetField("Capacité Réservoir (L)")),
                AverageFuelConsumption = ParseDec(csv.GetField("Consommation Moyenne (L/100km)")),
                Status = csv.GetField("Statut")?.Trim() ?? "Actif",
                Notes = csv.GetField("Notes"),
            };

            var pd = csv.GetField("Date d'Achat");
            if (DateTime.TryParse(pd, CultureInfo.GetCultureInfo("fr-FR"), DateTimeStyles.None, out var purchase))
                v.PurchaseDate = purchase;

            var pp = csv.GetField("Prix d'Achat");
            if (decimal.TryParse(pp, NumberStyles.Any, CultureInfo.GetCultureInfo("fr-FR"), out var price))
                v.PurchasePrice = price;

            var ins = csv.GetField("Date Expiration Assurance");
            if (DateTime.TryParse(ins, CultureInfo.GetCultureInfo("fr-FR"), DateTimeStyles.None, out var insD))
                v.InsuranceExpiryDate = insD;

            var ct = csv.GetField("Date Contrôle Technique");
            if (DateTime.TryParse(ct, CultureInfo.GetCultureInfo("fr-FR"), DateTimeStyles.None, out var ctD))
                v.TechnicalInspectionDate = ctD;

            return v;
        }
    }
}
