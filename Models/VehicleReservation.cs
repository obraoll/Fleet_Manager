using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetManager.Models
{
    /// <summary>
    /// Réservation d'un véhicule sur une plage de dates (MVP).
    /// </summary>
    [Table("VehicleReservations")]
    public class VehicleReservation
    {
        [Key]
        [Column("ReservationId")]
        public int ReservationId { get; set; }

        [Required]
        [Column("VehicleId")]
        public int VehicleId { get; set; }

        [Column("DriverId")]
        public int? DriverId { get; set; }

        [Required]
        [Column("StartDate")]
        public DateTime StartDate { get; set; }

        [Required]
        [Column("EndDate")]
        public DateTime EndDate { get; set; }

        [MaxLength(200)]
        [Column("Purpose")]
        public string? Purpose { get; set; }

        [Column("Status")]
        public string Status { get; set; } = "Confirmée";

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("VehicleId")]
        public virtual Vehicle? Vehicle { get; set; }

        [ForeignKey("DriverId")]
        public virtual Driver? Driver { get; set; }
    }
}
