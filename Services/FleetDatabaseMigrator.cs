using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Crée les tables ajoutées après un déploiement existant (SQLite : EnsureCreated ne met pas à jour le schéma).
    /// </summary>
    public static class FleetDatabaseMigrator
    {
        public static async Task EnsureParcExtensionTablesAsync(FleetDbContext db)
        {
            await db.Database.ExecuteSqlRawAsync(@"
CREATE TABLE IF NOT EXISTS VehicleReservations (
    ReservationId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    VehicleId INTEGER NOT NULL,
    DriverId INTEGER NULL,
    StartDate TEXT NOT NULL,
    EndDate TEXT NOT NULL,
    Purpose TEXT NULL,
    Status TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    CONSTRAINT FK_VehicleReservations_Vehicles_VehicleId FOREIGN KEY (VehicleId) REFERENCES Vehicles (VehicleId) ON DELETE CASCADE,
    CONSTRAINT FK_VehicleReservations_Drivers_DriverId FOREIGN KEY (DriverId) REFERENCES Drivers (DriverId) ON DELETE SET NULL
);");

            await db.Database.ExecuteSqlRawAsync(@"CREATE INDEX IF NOT EXISTS IX_VehicleReservations_VehicleId ON VehicleReservations (VehicleId);");
            await db.Database.ExecuteSqlRawAsync(@"CREATE INDEX IF NOT EXISTS IX_VehicleReservations_Dates ON VehicleReservations (StartDate, EndDate);");

            await db.Database.ExecuteSqlRawAsync(@"
CREATE TABLE IF NOT EXISTS VehicleDocuments (
    DocumentId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    VehicleId INTEGER NOT NULL,
    DocumentType TEXT NOT NULL,
    Title TEXT NOT NULL,
    FilePath TEXT NULL,
    ExpiryDate TEXT NULL,
    Notes TEXT NULL,
    IncidentDate TEXT NULL,
    CreatedAt TEXT NOT NULL,
    CONSTRAINT FK_VehicleDocuments_Vehicles_VehicleId FOREIGN KEY (VehicleId) REFERENCES Vehicles (VehicleId) ON DELETE CASCADE
);");

            await db.Database.ExecuteSqlRawAsync(@"CREATE INDEX IF NOT EXISTS IX_VehicleDocuments_VehicleId ON VehicleDocuments (VehicleId);");
            await db.Database.ExecuteSqlRawAsync(@"CREATE INDEX IF NOT EXISTS IX_VehicleDocuments_ExpiryDate ON VehicleDocuments (ExpiryDate);");

            await db.Database.ExecuteSqlRawAsync(@"
CREATE TABLE IF NOT EXISTS AuditLogEntries (
    AuditId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    OccurredAt TEXT NOT NULL,
    UserName TEXT NOT NULL,
    Action TEXT NOT NULL,
    EntityType TEXT NOT NULL,
    EntityKey TEXT NULL,
    Details TEXT NULL
);");

            await db.Database.ExecuteSqlRawAsync(@"CREATE INDEX IF NOT EXISTS IX_AuditLogEntries_OccurredAt ON AuditLogEntries (OccurredAt);");
        }
    }
}
