using System;

namespace ParcVehiculesAPI.Models;

/// <summary>
/// DTO pour représenter un véhicule dans l'API
/// </summary>
public class VehicleDto
{
    public int VehicleId { get; set; }
    public string RegistrationNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VehicleType { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public decimal CurrentMileage { get; set; }
    public decimal TankCapacity { get; set; }
    public decimal AverageFuelConsumption { get; set; }
    public string Status { get; set; } = "Actif";
    public DateTime? PurchaseDate { get; set; }
    public decimal? PurchasePrice { get; set; }
    public DateTime? InsuranceExpiryDate { get; set; }
    public DateTime? TechnicalInspectionDate { get; set; }
    public string? Notes { get; set; }
    public string? ImagePath { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO pour créer un nouveau véhicule
/// </summary>
public class CreateVehicleDto
{
    public string RegistrationNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VehicleType { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public decimal CurrentMileage { get; set; }
    public decimal TankCapacity { get; set; }
    public decimal AverageFuelConsumption { get; set; }
    public string Status { get; set; } = "Actif";
    public DateTime? PurchaseDate { get; set; }
    public decimal? PurchasePrice { get; set; }
    public DateTime? InsuranceExpiryDate { get; set; }
    public DateTime? TechnicalInspectionDate { get; set; }
    public string? Notes { get; set; }
    public string? ImagePath { get; set; }
}

/// <summary>
/// DTO pour mettre à jour un véhicule existant
/// </summary>
public class UpdateVehicleDto
{
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VehicleType { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public decimal CurrentMileage { get; set; }
    public decimal TankCapacity { get; set; }
    public decimal AverageFuelConsumption { get; set; }
    public string Status { get; set; } = "Actif";
    public DateTime? PurchaseDate { get; set; }
    public decimal? PurchasePrice { get; set; }
    public DateTime? InsuranceExpiryDate { get; set; }
    public DateTime? TechnicalInspectionDate { get; set; }
    public string? Notes { get; set; }
    public string? ImagePath { get; set; }
}

/// <summary>
/// Résultat paginé
/// </summary>
public class PagedResult<T>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public List<T> Items { get; set; } = new();
}

