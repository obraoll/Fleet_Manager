using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Supprime toutes les données applicatives (véhicules, pleins, entretiens, conducteurs, audit, utilisateurs).
    /// Recrée les comptes par défaut (superadmin, admin, user) comme à l'installation.
    /// </summary>
    public class FleetDataResetService
    {
        private readonly FleetDbContext _context;
        private readonly NotificationPersistenceService _notifications;
        private readonly AuthenticationService _auth;

        public FleetDataResetService(
            FleetDbContext context,
            NotificationPersistenceService notifications,
            AuthenticationService auth)
        {
            _context = context;
            _notifications = notifications;
            _auth = auth;
        }

        public async Task<(bool Success, string Message)> ClearAllDataAsync()
        {
            try
            {
                await using var tx = await _context.Database.BeginTransactionAsync();

                await _context.Database.ExecuteSqlRawAsync("DELETE FROM FuelRecords");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM VehicleAssignments");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM VehicleReservations");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM VehicleDocuments");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM Vehicles");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM MaintenanceRecords");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM Drivers");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM AuditLogEntries");
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM Users");

                await tx.CommitAsync();
                _context.ChangeTracker.Clear();

                await _notifications.ResetPersistedNotificationsAsync();
                await _auth.InitializeDefaultUsersAsync();
                _auth.Logout();

                return (true,
                    "Base réinitialisée : toutes les données ont été supprimées. Les comptes par défaut (superadmin, admin, user) ont été recréés. Relancez l'application et reconnectez-vous.");
            }
            catch (Exception ex)
            {
                return (false, $"Erreur lors du vidage : {ex.Message}");
            }
        }
    }
}
