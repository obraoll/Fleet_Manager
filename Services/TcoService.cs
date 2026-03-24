using System;
using System.Linq;
using System.Threading.Tasks;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Coût total de possession (TCO) approximatif sur une période : carburant + entretien + amortissement linéaire.
    /// </summary>
    public class TcoService
    {
        private readonly FleetDbContext _db;
        private readonly MaintenanceRepository _maintenanceRepo;

        public TcoService(FleetDbContext db, MaintenanceRepository maintenanceRepo)
        {
            _db = db;
            _maintenanceRepo = maintenanceRepo;
        }

        public async Task<TcoResult> ComputeForVehicleAsync(int vehicleId, DateTime from, DateTime to, int amortizationYears = 5)
        {
            var vehicle = await _db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.VehicleId == vehicleId);
            if (vehicle == null)
                return new TcoResult();

            var fuel = await _db.FuelRecords.AsNoTracking()
                .Where(f => f.VehicleId == vehicleId && f.RefuelDate >= from && f.RefuelDate <= to)
                .ToListAsync();
            var fuelCost = fuel.Sum(f => f.TotalCost);

            var maintenances = await _maintenanceRepo.GetByVehicleIdAsync(vehicleId);
            var maintCost = maintenances
                .Where(m => m.MaintenanceDate >= from && m.MaintenanceDate <= to)
                .Sum(m => m.Cost);

            decimal amortization = 0;
            if (vehicle.PurchasePrice.HasValue && vehicle.PurchaseDate.HasValue && amortizationYears > 0)
            {
                var annual = vehicle.PurchasePrice.Value / amortizationYears;
                var daysInYear = 365.25m;
                var overlapDays = (decimal)(to.Date - from.Date).TotalDays + 1;
                if (overlapDays > 0)
                    amortization = annual * (overlapDays / (decimal)daysInYear);
            }

            var km = Math.Max(0.01m, vehicle.CurrentMileage);
            var periodKmEstimate = fuel.Any()
                ? fuel.Max(f => f.Mileage) - fuel.Min(f => f.Mileage)
                : 0;
            if (periodKmEstimate <= 0)
                periodKmEstimate = km;

            var total = fuelCost + maintCost + amortization;
            var costPerKm = periodKmEstimate > 0 ? total / periodKmEstimate : total / km;

            return new TcoResult
            {
                VehicleId = vehicleId,
                RegistrationNumber = vehicle.RegistrationNumber,
                From = from,
                To = to,
                FuelCost = fuelCost,
                MaintenanceCost = maintCost,
                AmortizationEstimate = amortization,
                TotalTco = total,
                CostPerKm = costPerKm
            };
        }
    }

    public class TcoResult
    {
        public int VehicleId { get; set; }
        public string RegistrationNumber { get; set; } = string.Empty;
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public decimal FuelCost { get; set; }
        public decimal MaintenanceCost { get; set; }
        public decimal AmortizationEstimate { get; set; }
        public decimal TotalTco { get; set; }
        public decimal CostPerKm { get; set; }
    }
}
