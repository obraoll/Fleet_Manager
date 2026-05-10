using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using FleetManager.Models;

namespace FleetManager.Services
{
    /// <summary>
    /// Import d'un fichier JSON regroupant véhicules, pleins et entretiens (référence par immatriculation).
    /// </summary>
    public class FleetBundleImportService
    {
        private readonly VehicleService _vehicles;
        private readonly FuelService _fuel;
        private readonly MaintenanceService _maintenance;

        public FleetBundleImportService(
            VehicleService vehicles,
            FuelService fuel,
            MaintenanceService maintenance)
        {
            _vehicles = vehicles;
            _fuel = fuel;
            _maintenance = maintenance;
        }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public async Task<(bool Success, string Message)> ImportFromJsonFileAsync(string filePath, bool updateExistingVehicles = true)
        {
            if (!File.Exists(filePath))
                return (false, "Fichier introuvable.");

            string json;
            try
            {
                json = await File.ReadAllTextAsync(filePath);
            }
            catch (Exception ex)
            {
                return (false, $"Lecture impossible : {ex.Message}");
            }

            FleetBundleDocument? doc;
            try
            {
                doc = JsonSerializer.Deserialize<FleetBundleDocument>(json, JsonOptions);
            }
            catch (Exception ex)
            {
                return (false, $"JSON invalide : {ex.Message}");
            }

            if (doc == null || doc.SchemaVersion < 1)
                return (false, "Format de bundle non reconnu (schemaVersion manquant).");

            doc.Vehicles ??= new List<VehicleBundleDto>();
            doc.FuelRecords ??= new List<FuelBundleDto>();
            doc.MaintenanceRecords ??= new List<MaintenanceBundleDto>();

            var vCreated = 0;
            var vUpdated = 0;
            var fOk = 0;
            var fSkip = 0;
            string? firstFuelError = null;
            var mOk = 0;
            var mSkip = 0;

            foreach (var dto in doc.Vehicles)
            {
                if (string.IsNullOrWhiteSpace(dto.RegistrationNumber))
                    continue;

                var immat = dto.RegistrationNumber.Trim();
                var vehicle = ToVehicle(dto);
                var existing = await _vehicles.FindByRegistrationAsync(immat);

                if (existing == null)
                {
                    var (ok, _) = await _vehicles.AddVehicleAsync(vehicle);
                    if (ok) vCreated++;
                }
                else if (updateExistingVehicles)
                {
                    vehicle.VehicleId = existing.VehicleId;
                    vehicle.CreatedAt = existing.CreatedAt;
                    var (ok, _) = await _vehicles.UpdateVehicleAsync(vehicle);
                    if (ok) vUpdated++;
                }
            }

            foreach (var dto in doc.FuelRecords)
            {
                if (string.IsNullOrWhiteSpace(dto.RegistrationNumber))
                {
                    fSkip++;
                    continue;
                }

                var v = await _vehicles.FindByRegistrationAsync(dto.RegistrationNumber.Trim());
                if (v == null)
                {
                    fSkip++;
                    continue;
                }

                if (dto.LitersRefueled <= 0 || dto.PricePerLiter <= 0 || dto.Mileage < 0)
                {
                    fSkip++;
                    continue;
                }

                var fr = new FuelRecord
                {
                    VehicleId = v.VehicleId,
                    RefuelDate = dto.RefuelDate,
                    Mileage = dto.Mileage,
                    LitersRefueled = dto.LitersRefueled,
                    PricePerLiter = dto.PricePerLiter,
                    FuelType = string.IsNullOrWhiteSpace(dto.FuelType) ? v.FuelType : dto.FuelType,
                    IsFullTank = dto.IsFullTank,
                    Station = dto.Station,
                    PaymentMethod = dto.PaymentMethod,
                    Notes = dto.Notes
                };

                var (ok, err) = await _fuel.AddFuelRecordAsync(fr);
                if (ok) fOk++;
                else
                {
                    fSkip++;
                    firstFuelError ??= err;
                }
            }

            foreach (var dto in doc.MaintenanceRecords)
            {
                if (string.IsNullOrWhiteSpace(dto.RegistrationNumber))
                {
                    mSkip++;
                    continue;
                }

                var v = await _vehicles.FindByRegistrationAsync(dto.RegistrationNumber.Trim());
                if (v == null)
                {
                    mSkip++;
                    continue;
                }

                if (dto.MaintenanceDate > DateTime.Now)
                {
                    mSkip++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(dto.MaintenanceType) || string.IsNullOrWhiteSpace(dto.Description)
                    || dto.Mileage < 0 || dto.Cost < 0)
                {
                    mSkip++;
                    continue;
                }

                var mr = new MaintenanceRecord
                {
                    VehicleId = v.VehicleId,
                    MaintenanceDate = dto.MaintenanceDate,
                    MaintenanceType = dto.MaintenanceType,
                    Description = dto.Description,
                    Mileage = dto.Mileage,
                    Cost = dto.Cost,
                    Garage = dto.Garage,
                    NextMaintenanceDate = dto.NextMaintenanceDate,
                    NextMaintenanceMileage = dto.NextMaintenanceMileage,
                    Status = string.IsNullOrWhiteSpace(dto.Status) ? "Terminée" : dto.Status,
                    Notes = dto.Notes,
                    CreatedAt = DateTime.Now
                };

                var (ok, _) = await _maintenance.AddMaintenanceAsync(mr);
                if (ok) mOk++;
                else mSkip++;
            }

            var msg =
                $"Import bundle terminé. Véhicules : {vCreated} créé(s), {vUpdated} mis à jour. " +
                $"Pleins : {fOk} ajouté(s), {fSkip} ignoré(s). Entretiens : {mOk} ajouté(s), {mSkip} ignoré(s).";
            if (fOk == 0 && fSkip > 0 && !string.IsNullOrWhiteSpace(firstFuelError))
                msg += " Premier échec plein : " + firstFuelError;
            return (true, msg);
        }

        private static Vehicle ToVehicle(VehicleBundleDto dto)
        {
            return new Vehicle
            {
                RegistrationNumber = dto.RegistrationNumber.Trim(),
                Brand = string.IsNullOrWhiteSpace(dto.Brand) ? "—" : dto.Brand,
                Model = string.IsNullOrWhiteSpace(dto.Model) ? "—" : dto.Model,
                Year = dto.Year <= 0 ? 2000 : dto.Year,
                VehicleType = string.IsNullOrWhiteSpace(dto.VehicleType) ? "Voiture" : dto.VehicleType,
                FuelType = string.IsNullOrWhiteSpace(dto.FuelType) ? "Essence" : dto.FuelType,
                CurrentMileage = dto.CurrentMileage,
                TankCapacity = dto.TankCapacity,
                AverageFuelConsumption = dto.AverageFuelConsumption,
                Status = string.IsNullOrWhiteSpace(dto.Status) ? "Actif" : dto.Status,
                PurchaseDate = dto.PurchaseDate,
                PurchasePrice = dto.PurchasePrice,
                InsuranceExpiryDate = dto.InsuranceExpiryDate,
                TechnicalInspectionDate = dto.TechnicalInspectionDate,
                Notes = dto.Notes
            };
        }
    }
}
