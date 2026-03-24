using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetManager.Models
{
    /// <summary>
    /// Entrée d'audit (création / modification / suppression) pour traçabilité.
    /// </summary>
    [Table("AuditLogEntries")]
    public class AuditLogEntry
    {
        [Key]
        [Column("AuditId")]
        public int AuditId { get; set; }

        [Column("OccurredAt")]
        public DateTime OccurredAt { get; set; } = DateTime.Now;

        [MaxLength(100)]
        [Column("UserName")]
        public string UserName { get; set; } = string.Empty;

        [MaxLength(50)]
        [Column("Action")]
        public string Action { get; set; } = string.Empty;

        [MaxLength(80)]
        [Column("EntityType")]
        public string EntityType { get; set; } = string.Empty;

        [MaxLength(200)]
        [Column("EntityKey")]
        public string? EntityKey { get; set; }

        [MaxLength(4000)]
        [Column("Details")]
        public string? Details { get; set; }
    }
}
