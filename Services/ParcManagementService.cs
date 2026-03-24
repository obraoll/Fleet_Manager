using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Réservations, documents véhicule et conducteurs (lecture simple).
    /// </summary>
    public class ParcManagementService
    {
        private readonly FleetDbContext _db;

        public ParcManagementService(FleetDbContext db)
        {
            _db = db;
        }

        public async Task<List<Driver>> GetDriversAsync()
        {
            return await _db.Drivers.AsNoTracking().OrderBy(d => d.LastName).ThenBy(d => d.FirstName).ToListAsync();
        }

        public async Task<List<VehicleReservation>> GetReservationsAsync(int? vehicleId = null)
        {
            var q = _db.VehicleReservations.AsNoTracking().Include(r => r.Vehicle).Include(r => r.Driver).AsQueryable();
            if (vehicleId.HasValue)
                q = q.Where(r => r.VehicleId == vehicleId.Value);
            return await q.OrderByDescending(r => r.StartDate).ToListAsync();
        }

        public async Task<(bool Ok, string Message)> AddReservationAsync(VehicleReservation r)
        {
            if (r.EndDate < r.StartDate)
                return (false, "La date de fin doit être après la date de début.");
            var overlap = await _db.VehicleReservations.AnyAsync(x =>
                x.VehicleId == r.VehicleId &&
                x.StartDate < r.EndDate && r.StartDate < x.EndDate);
            if (overlap)
                return (false, "Ce véhicule a déjà une réservation sur cette période.");
            r.CreatedAt = DateTime.Now;
            _db.VehicleReservations.Add(r);
            await _db.SaveChangesAsync();
            return (true, "Réservation enregistrée.");
        }

        public async Task<(bool Ok, string Message)> DeleteReservationAsync(int reservationId)
        {
            var entity = await _db.VehicleReservations.FindAsync(reservationId);
            if (entity == null) return (false, "Réservation introuvable.");
            _db.VehicleReservations.Remove(entity);
            await _db.SaveChangesAsync();
            return (true, "Réservation supprimée.");
        }

        public async Task<List<VehicleDocument>> GetDocumentsAsync(int? vehicleId = null)
        {
            var q = _db.VehicleDocuments.AsNoTracking().Include(d => d.Vehicle).AsQueryable();
            if (vehicleId.HasValue)
                q = q.Where(d => d.VehicleId == vehicleId.Value);
            return await q.OrderByDescending(d => d.CreatedAt).ToListAsync();
        }

        public async Task<(bool Ok, string Message)> AddDocumentAsync(VehicleDocument d)
        {
            d.CreatedAt = DateTime.Now;
            _db.VehicleDocuments.Add(d);
            await _db.SaveChangesAsync();
            return (true, "Document enregistré.");
        }

        public async Task<(bool Ok, string Message)> DeleteDocumentAsync(int documentId)
        {
            var entity = await _db.VehicleDocuments.FindAsync(documentId);
            if (entity == null) return (false, "Document introuvable.");
            _db.VehicleDocuments.Remove(entity);
            await _db.SaveChangesAsync();
            return (true, "Document supprimé.");
        }
    }
}
