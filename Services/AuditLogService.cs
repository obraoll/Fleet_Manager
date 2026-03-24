using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Journal d'audit en base (actions utilisateur).
    /// </summary>
    public class AuditLogService
    {
        private readonly FleetDbContext _db;

        public AuditLogService(FleetDbContext db)
        {
            _db = db;
        }

        public async Task<List<AuditLogEntry>> GetRecentAsync(int take = 300)
        {
            return await _db.AuditLogEntries.AsNoTracking()
                .OrderByDescending(e => e.OccurredAt)
                .Take(take)
                .ToListAsync();
        }

        public async Task LogAsync(string userName, string action, string entityType, string? entityKey = null, string? details = null)
        {
            try
            {
                _db.AuditLogEntries.Add(new AuditLogEntry
                {
                    OccurredAt = DateTime.Now,
                    UserName = userName ?? "—",
                    Action = action,
                    EntityType = entityType,
                    EntityKey = entityKey,
                    Details = details
                });
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AuditLogService: {ex.Message}");
            }
        }
    }
}
