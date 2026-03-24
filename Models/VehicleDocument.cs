using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetManager.Models
{
    /// <summary>
    /// Document lié à un véhicule (assurance, carte grise, CT, sinistre, autre).
    /// </summary>
    [Table("VehicleDocuments")]
    public class VehicleDocument
    {
        [Key]
        [Column("DocumentId")]
        public int DocumentId { get; set; }

        [Required]
        [Column("VehicleId")]
        public int VehicleId { get; set; }

        [Required]
        [MaxLength(40)]
        [Column("DocumentType")]
        public string DocumentType { get; set; } = "Autre";

        [Required]
        [MaxLength(200)]
        [Column("Title")]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        [Column("FilePath")]
        public string? FilePath { get; set; }

        [Column("ExpiryDate")]
        public DateTime? ExpiryDate { get; set; }

        [MaxLength(2000)]
        [Column("Notes")]
        public string? Notes { get; set; }

        [Column("IncidentDate")]
        public DateTime? IncidentDate { get; set; }

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("VehicleId")]
        public virtual Vehicle? Vehicle { get; set; }
    }
}
