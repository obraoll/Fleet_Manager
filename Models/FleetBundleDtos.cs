using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace FleetManager.Models
{
    /// <summary>
    /// Fichier JSON unique d'import (véhicules, pleins, entretiens).
    /// </summary>
    public class FleetBundleDocument
    {
        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = 1;

        [JsonPropertyName("exportedAt")]
        public DateTime? ExportedAt { get; set; }

        [JsonPropertyName("vehicles")]
        public List<VehicleBundleDto> Vehicles { get; set; } = new();

        [JsonPropertyName("fuelRecords")]
        public List<FuelBundleDto> FuelRecords { get; set; } = new();

        [JsonPropertyName("maintenanceRecords")]
        public List<MaintenanceBundleDto> MaintenanceRecords { get; set; } = new();
    }

    public class VehicleBundleDto
    {
        [JsonPropertyName("registrationNumber")]
        public string RegistrationNumber { get; set; } = "";

        [JsonPropertyName("brand")]
        public string Brand { get; set; } = "";

        [JsonPropertyName("model")]
        public string Model { get; set; } = "";

        [JsonPropertyName("year")]
        public int Year { get; set; }

        [JsonPropertyName("vehicleType")]
        public string VehicleType { get; set; } = "Voiture";

        [JsonPropertyName("fuelType")]
        public string FuelType { get; set; } = "Essence";

        [JsonPropertyName("currentMileage")]
        public decimal CurrentMileage { get; set; }

        [JsonPropertyName("tankCapacity")]
        public decimal TankCapacity { get; set; }

        [JsonPropertyName("averageFuelConsumption")]
        public decimal AverageFuelConsumption { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = "Actif";

        [JsonPropertyName("purchaseDate")]
        public DateTime? PurchaseDate { get; set; }

        [JsonPropertyName("purchasePrice")]
        public decimal? PurchasePrice { get; set; }

        [JsonPropertyName("insuranceExpiryDate")]
        public DateTime? InsuranceExpiryDate { get; set; }

        [JsonPropertyName("technicalInspectionDate")]
        public DateTime? TechnicalInspectionDate { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }

    public class FuelBundleDto
    {
        [JsonPropertyName("registrationNumber")]
        public string RegistrationNumber { get; set; } = "";

        [JsonPropertyName("refuelDate")]
        public DateTime RefuelDate { get; set; }

        [JsonPropertyName("mileage")]
        public decimal Mileage { get; set; }

        [JsonPropertyName("litersRefueled")]
        public decimal LitersRefueled { get; set; }

        [JsonPropertyName("pricePerLiter")]
        public decimal PricePerLiter { get; set; }

        [JsonPropertyName("fuelType")]
        public string FuelType { get; set; } = "";

        [JsonPropertyName("isFullTank")]
        public bool IsFullTank { get; set; } = true;

        [JsonPropertyName("station")]
        public string? Station { get; set; }

        [JsonPropertyName("paymentMethod")]
        public string? PaymentMethod { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }

    public class MaintenanceBundleDto
    {
        [JsonPropertyName("registrationNumber")]
        public string RegistrationNumber { get; set; } = "";

        [JsonPropertyName("maintenanceDate")]
        public DateTime MaintenanceDate { get; set; }

        [JsonPropertyName("maintenanceType")]
        public string MaintenanceType { get; set; } = "";

        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        [JsonPropertyName("mileage")]
        public decimal Mileage { get; set; }

        [JsonPropertyName("cost")]
        public decimal Cost { get; set; }

        [JsonPropertyName("garage")]
        public string? Garage { get; set; }

        [JsonPropertyName("nextMaintenanceDate")]
        public DateTime? NextMaintenanceDate { get; set; }

        [JsonPropertyName("nextMaintenanceMileage")]
        public decimal? NextMaintenanceMileage { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = "Terminée";

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }
}
