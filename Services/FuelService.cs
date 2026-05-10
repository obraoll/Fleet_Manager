using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Service de gestion des enregistrements de carburant
    /// </summary>
    public class FuelService
    {
        private readonly FleetDbContext _context;

        public FuelService(FleetDbContext context)
        {
            _context = context;
        }

        public async Task<List<FuelRecord>> GetAllFuelRecordsAsync()
        {
            return await _context.FuelRecords
                .Include(f => f.Vehicle)
                .OrderByDescending(f => f.RefuelDate)
                .ToListAsync();
        }

        public async Task<List<FuelRecord>> GetFuelRecordsByVehicleAsync(int vehicleId)
        {
            return await _context.FuelRecords
                .Include(f => f.Vehicle)
                .Where(f => f.VehicleId == vehicleId)
                .OrderByDescending(f => f.RefuelDate)
                .ToListAsync();
        }

        public async Task<decimal> GetTotalFuelCostAsync()
        {
            try
            {
                return await _context.FuelRecords.SumAsync(f => f.TotalCost);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public async Task<(bool Success, string Message)> AddFuelRecordAsync(FuelRecord fuelRecord)
        {
            try
            {
                // CreatedBy removed from model
                fuelRecord.CreatedAt = DateTime.Now;
                fuelRecord.TotalCost = fuelRecord.LitersRefueled * fuelRecord.PricePerLiter;

                // Calculer la consommation
                await CalculateConsumptionAsync(fuelRecord);

                _context.FuelRecords.Add(fuelRecord);
                await _context.SaveChangesAsync();

                // Mettre à jour le kilométrage du véhicule
                var vehicle = await _context.Vehicles.FindAsync(fuelRecord.VehicleId);
                if (vehicle != null && fuelRecord.Mileage > vehicle.CurrentMileage)
                {
                    vehicle.CurrentMileage = fuelRecord.Mileage;
                    await _context.SaveChangesAsync();
                }

                return (true, "Plein de carburant enregistré avec succès.");
            }
            catch (Exception ex)
            {
                var detail = ex.InnerException?.Message;
                return (false, string.IsNullOrEmpty(detail) ? $"Erreur: {ex.Message}" : $"Erreur: {ex.Message} ({detail})");
            }
        }

        private async Task CalculateConsumptionAsync(FuelRecord fuelRecord)
        {
            // SQLite : pas de ORDER BY sur decimal côté serveur — filtrer en SQL, trier en mémoire
            var prior = await _context.FuelRecords
                .Where(f => f.VehicleId == fuelRecord.VehicleId && f.Mileage < fuelRecord.Mileage)
                .ToListAsync();
            var lastRecord = prior.OrderByDescending(f => f.Mileage).FirstOrDefault();

            if (lastRecord != null && fuelRecord.IsFullTank)
            {
                var distance = fuelRecord.Mileage - lastRecord.Mileage;
                if (distance > 0)
                {
                    // DistanceSinceLastRefuel removed from model
                    var raw = (fuelRecord.LitersRefueled / distance) * 100;
                    // Colonne decimal(5,2) : éviter dépassement si écart de km très faible
                    if (raw < 0) raw = 0;
                    else if (raw > 999.99m) raw = 999.99m;
                    fuelRecord.CalculatedConsumption = Math.Round(raw, 2, MidpointRounding.AwayFromZero);
                }
            }
        }

        public async Task<(bool Success, string Message)> UpdateFuelRecordAsync(FuelRecord fuelRecord)
        {
            try
            {
                var existing = await _context.FuelRecords.FindAsync(fuelRecord.FuelRecordId);
                if (existing == null)
                    return (false, "Enregistrement introuvable.");

                // Mettre à jour les propriétés
                existing.VehicleId = fuelRecord.VehicleId;
                existing.RefuelDate = fuelRecord.RefuelDate;
                existing.FuelType = fuelRecord.FuelType;
                existing.LitersRefueled = fuelRecord.LitersRefueled;
                existing.PricePerLiter = fuelRecord.PricePerLiter;
                existing.TotalCost = fuelRecord.LitersRefueled * fuelRecord.PricePerLiter;
                existing.Mileage = fuelRecord.Mileage;
                existing.Station = fuelRecord.Station;
                existing.IsFullTank = fuelRecord.IsFullTank;
                existing.Notes = fuelRecord.Notes;

                // Recalculer la consommation
                await CalculateConsumptionAsync(existing);

                await _context.SaveChangesAsync();

                // Mettre à jour le kilométrage du véhicule si nécessaire
                var vehicle = await _context.Vehicles.FindAsync(fuelRecord.VehicleId);
                if (vehicle != null && fuelRecord.Mileage > vehicle.CurrentMileage)
                {
                    vehicle.CurrentMileage = fuelRecord.Mileage;
                    await _context.SaveChangesAsync();
                }

                return (true, "Plein de carburant modifié avec succès.");
            }
            catch (Exception ex)
            {
                var detail = ex.InnerException?.Message;
                return (false, string.IsNullOrEmpty(detail) ? $"Erreur: {ex.Message}" : $"Erreur: {ex.Message} ({detail})");
            }
        }

        public async Task<(bool Success, string Message)> DeleteFuelRecordAsync(int fuelRecordId)
        {
            try
            {
                var record = await _context.FuelRecords.FindAsync(fuelRecordId);
                if (record == null)
                    return (false, "Enregistrement introuvable.");

                _context.FuelRecords.Remove(record);
                await _context.SaveChangesAsync();
                return (true, "Enregistrement supprimé.");
            }
            catch (Exception ex)
            {
                return (false, $"Erreur: {ex.Message}");
            }
        }
    }
}
