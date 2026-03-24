using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;
using ParcVehiculesAPI.Models;

namespace ParcVehiculesAPI.Services;

/// <summary>
/// Service pour gérer les véhicules via l'API
/// </summary>
public class VehicleApiService
{
    private readonly string _connectionString;

    public VehicleApiService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Chaîne de connexion non trouvée");
    }

    /// <summary>
    /// Récupère tous les véhicules
    /// </summary>
    public async Task<PagedResult<VehicleDto>> GetVehiclesAsync(int page, int pageSize, string? immat = null, string? brand = null, string? model = null)
    {
        var items = new List<VehicleDto>();
        var where = new List<string>();
        using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        using var countCommand = new MySqlCommand("", connection);
        if (!string.IsNullOrWhiteSpace(immat))
        {
            where.Add("RegistrationNumber LIKE @immat");
            countCommand.Parameters.AddWithValue("@immat", $"%{immat.Trim().ToUpper()}%");
        }
        if (!string.IsNullOrWhiteSpace(brand))
        {
            where.Add("Brand LIKE @brand");
            countCommand.Parameters.AddWithValue("@brand", $"%{brand.Trim()}%");
        }
        if (!string.IsNullOrWhiteSpace(model))
        {
            where.Add("Model LIKE @model");
            countCommand.Parameters.AddWithValue("@model", $"%{model.Trim()}%");
        }

        var whereSql = where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty;
        countCommand.CommandText = $"SELECT COUNT(*) FROM Vehicles{whereSql}";
        var totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync());

        var offset = (page - 1) * pageSize;
        var sql = $@"
            SELECT VehicleId, RegistrationNumber, Brand, Model, Year, VehicleType, FuelType,
                   CurrentMileage, TankCapacity, AverageFuelConsumption, Status,
                   PurchaseDate, PurchasePrice, InsuranceExpiryDate, TechnicalInspectionDate,
                   Notes, ImagePath, CreatedAt
            FROM Vehicles{whereSql}
            ORDER BY RegistrationNumber
            LIMIT @limit OFFSET @offset";
        using var command = new MySqlCommand(sql, connection);
        foreach (MySqlParameter parameter in countCommand.Parameters)
        {
            command.Parameters.AddWithValue(parameter.ParameterName, parameter.Value);
        }
        command.Parameters.AddWithValue("@limit", pageSize);
        command.Parameters.AddWithValue("@offset", offset);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            items.Add(new VehicleDto
            {
                VehicleId = Convert.ToInt32(reader["VehicleId"]),
                RegistrationNumber = Convert.ToString(reader["RegistrationNumber"]) ?? string.Empty,
                Brand = Convert.ToString(reader["Brand"]) ?? string.Empty,
                Model = Convert.ToString(reader["Model"]) ?? string.Empty,
                Year = Convert.ToInt32(reader["Year"]),
                VehicleType = Convert.ToString(reader["VehicleType"]) ?? string.Empty,
                FuelType = Convert.ToString(reader["FuelType"]) ?? string.Empty,
                CurrentMileage = Convert.ToDecimal(reader["CurrentMileage"]),
                TankCapacity = Convert.ToDecimal(reader["TankCapacity"]),
                AverageFuelConsumption = Convert.ToDecimal(reader["AverageFuelConsumption"]),
                Status = Convert.ToString(reader["Status"]) ?? "Actif",
                PurchaseDate = reader["PurchaseDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["PurchaseDate"]),
                PurchasePrice = reader["PurchasePrice"] == DBNull.Value ? null : Convert.ToDecimal(reader["PurchasePrice"]),
                InsuranceExpiryDate = reader["InsuranceExpiryDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["InsuranceExpiryDate"]),
                TechnicalInspectionDate = reader["TechnicalInspectionDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["TechnicalInspectionDate"]),
                Notes = reader["Notes"] == DBNull.Value ? null : Convert.ToString(reader["Notes"]),
                ImagePath = reader["ImagePath"] == DBNull.Value ? null : Convert.ToString(reader["ImagePath"]),
                CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
            });
        }

        return new PagedResult<VehicleDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Items = items
        };
    }

    /// <summary>
    /// Récupère un véhicule par son immatriculation
    /// </summary>
    public async Task<VehicleDto?> GetVehicleByImmatAsync(string immat)
    {
        string sql = @"
            SELECT VehicleId, RegistrationNumber, Brand, Model, Year, VehicleType, FuelType,
                   CurrentMileage, TankCapacity, AverageFuelConsumption, Status,
                   PurchaseDate, PurchasePrice, InsuranceExpiryDate, TechnicalInspectionDate,
                   Notes, ImagePath, CreatedAt
            FROM Vehicles
            WHERE RegistrationNumber = @Immat";

        using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Immat", immat);

        using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new VehicleDto
            {
                VehicleId = Convert.ToInt32(reader["VehicleId"]),
                RegistrationNumber = Convert.ToString(reader["RegistrationNumber"]) ?? string.Empty,
                Brand = Convert.ToString(reader["Brand"]) ?? string.Empty,
                Model = Convert.ToString(reader["Model"]) ?? string.Empty,
                Year = Convert.ToInt32(reader["Year"]),
                VehicleType = Convert.ToString(reader["VehicleType"]) ?? string.Empty,
                FuelType = Convert.ToString(reader["FuelType"]) ?? string.Empty,
                CurrentMileage = Convert.ToDecimal(reader["CurrentMileage"]),
                TankCapacity = Convert.ToDecimal(reader["TankCapacity"]),
                AverageFuelConsumption = Convert.ToDecimal(reader["AverageFuelConsumption"]),
                Status = Convert.ToString(reader["Status"]) ?? "Actif",
                PurchaseDate = reader["PurchaseDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["PurchaseDate"]),
                PurchasePrice = reader["PurchasePrice"] == DBNull.Value ? null : Convert.ToDecimal(reader["PurchasePrice"]),
                InsuranceExpiryDate = reader["InsuranceExpiryDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["InsuranceExpiryDate"]),
                TechnicalInspectionDate = reader["TechnicalInspectionDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["TechnicalInspectionDate"]),
                Notes = reader["Notes"] == DBNull.Value ? null : Convert.ToString(reader["Notes"]),
                ImagePath = reader["ImagePath"] == DBNull.Value ? null : Convert.ToString(reader["ImagePath"]),
                CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
            };
        }

        return null;
    }

    /// <summary>
    /// Met à jour un véhicule existant
    /// </summary>
    public async Task<(bool Success, string Message)> UpdateVehicleAsync(string immat, UpdateVehicleDto vehicle)
    {
        try
        {
            var existing = await GetVehicleByImmatAsync(immat);
            if (existing == null)
            {
                return (false, $"Aucun véhicule trouvé avec l'immatriculation '{immat}'.");
            }

            const string sql = @"
                UPDATE Vehicles
                SET Brand = @Brand,
                    Model = @Model,
                    Year = @Year,
                    VehicleType = @VehicleType,
                    FuelType = @FuelType,
                    CurrentMileage = @CurrentMileage,
                    TankCapacity = @TankCapacity,
                    AverageFuelConsumption = @AverageFuelConsumption,
                    Status = @Status,
                    PurchaseDate = @PurchaseDate,
                    PurchasePrice = @PurchasePrice,
                    InsuranceExpiryDate = @InsuranceExpiryDate,
                    TechnicalInspectionDate = @TechnicalInspectionDate,
                    Notes = @Notes,
                    ImagePath = @ImagePath
                WHERE RegistrationNumber = @RegistrationNumber";

            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@RegistrationNumber", immat.Trim().ToUpper());
            command.Parameters.AddWithValue("@Brand", vehicle.Brand);
            command.Parameters.AddWithValue("@Model", vehicle.Model);
            command.Parameters.AddWithValue("@Year", vehicle.Year);
            command.Parameters.AddWithValue("@VehicleType", vehicle.VehicleType);
            command.Parameters.AddWithValue("@FuelType", vehicle.FuelType);
            command.Parameters.AddWithValue("@CurrentMileage", vehicle.CurrentMileage);
            command.Parameters.AddWithValue("@TankCapacity", vehicle.TankCapacity);
            command.Parameters.AddWithValue("@AverageFuelConsumption", vehicle.AverageFuelConsumption);
            command.Parameters.AddWithValue("@Status", vehicle.Status ?? "Actif");
            command.Parameters.AddWithValue("@PurchaseDate", vehicle.PurchaseDate.HasValue ? (object)vehicle.PurchaseDate.Value : DBNull.Value);
            command.Parameters.AddWithValue("@PurchasePrice", vehicle.PurchasePrice.HasValue ? (object)vehicle.PurchasePrice.Value : DBNull.Value);
            command.Parameters.AddWithValue("@InsuranceExpiryDate", vehicle.InsuranceExpiryDate.HasValue ? (object)vehicle.InsuranceExpiryDate.Value : DBNull.Value);
            command.Parameters.AddWithValue("@TechnicalInspectionDate", vehicle.TechnicalInspectionDate.HasValue ? (object)vehicle.TechnicalInspectionDate.Value : DBNull.Value);
            command.Parameters.AddWithValue("@Notes", string.IsNullOrWhiteSpace(vehicle.Notes) ? DBNull.Value : vehicle.Notes);
            command.Parameters.AddWithValue("@ImagePath", string.IsNullOrWhiteSpace(vehicle.ImagePath) ? DBNull.Value : vehicle.ImagePath);

            var rows = await command.ExecuteNonQueryAsync();
            return rows > 0
                ? (true, "Véhicule mis à jour avec succès.")
                : (false, "Aucune modification effectuée.");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur: {ex.Message}");
        }
    }

    /// <summary>
    /// Supprime un véhicule
    /// </summary>
    public async Task<(bool Success, string Message)> DeleteVehicleAsync(string immat)
    {
        try
        {
            const string sql = "DELETE FROM Vehicles WHERE RegistrationNumber = @RegistrationNumber";
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@RegistrationNumber", immat.Trim().ToUpper());
            var rows = await command.ExecuteNonQueryAsync();
            return rows > 0
                ? (true, "Véhicule supprimé avec succès.")
                : (false, $"Aucun véhicule trouvé avec l'immatriculation '{immat}'.");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur: {ex.Message}");
        }
    }

    /// <summary>
    /// Crée un nouveau véhicule
    /// </summary>
    public async Task<(bool Success, string Message, int? VehicleId)> CreateVehicleAsync(CreateVehicleDto vehicle)
    {
        try
        {
            // Vérifier si le véhicule existe déjà
            var existing = await GetVehicleByImmatAsync(vehicle.RegistrationNumber);
            if (existing != null)
            {
                return (false, $"Un véhicule avec l'immatriculation '{vehicle.RegistrationNumber}' existe déjà.", null);
            }

            string sql = @"
                INSERT INTO Vehicles (
                    RegistrationNumber, Brand, Model, Year, VehicleType, FuelType,
                    CurrentMileage, TankCapacity, AverageFuelConsumption, Status,
                    PurchaseDate, PurchasePrice, InsuranceExpiryDate, TechnicalInspectionDate,
                    Notes, ImagePath, CreatedAt
                ) VALUES (
                    @RegistrationNumber, @Brand, @Model, @Year, @VehicleType, @FuelType,
                    @CurrentMileage, @TankCapacity, @AverageFuelConsumption, @Status,
                    @PurchaseDate, @PurchasePrice, @InsuranceExpiryDate, @TechnicalInspectionDate,
                    @Notes, @ImagePath, @CreatedAt
                );
                SELECT LAST_INSERT_ID();";

            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            
            command.Parameters.AddWithValue("@RegistrationNumber", vehicle.RegistrationNumber);
            command.Parameters.AddWithValue("@Brand", vehicle.Brand);
            command.Parameters.AddWithValue("@Model", vehicle.Model);
            command.Parameters.AddWithValue("@Year", vehicle.Year);
            command.Parameters.AddWithValue("@VehicleType", vehicle.VehicleType);
            command.Parameters.AddWithValue("@FuelType", vehicle.FuelType);
            command.Parameters.AddWithValue("@CurrentMileage", vehicle.CurrentMileage);
            command.Parameters.AddWithValue("@TankCapacity", vehicle.TankCapacity);
            command.Parameters.AddWithValue("@AverageFuelConsumption", vehicle.AverageFuelConsumption);
            command.Parameters.AddWithValue("@Status", vehicle.Status ?? "Actif");
            command.Parameters.AddWithValue("@PurchaseDate", vehicle.PurchaseDate.HasValue ? (object)vehicle.PurchaseDate.Value : DBNull.Value);
            command.Parameters.AddWithValue("@PurchasePrice", vehicle.PurchasePrice.HasValue ? (object)vehicle.PurchasePrice.Value : DBNull.Value);
            command.Parameters.AddWithValue("@InsuranceExpiryDate", vehicle.InsuranceExpiryDate.HasValue ? (object)vehicle.InsuranceExpiryDate.Value : DBNull.Value);
            command.Parameters.AddWithValue("@TechnicalInspectionDate", vehicle.TechnicalInspectionDate.HasValue ? (object)vehicle.TechnicalInspectionDate.Value : DBNull.Value);
            command.Parameters.AddWithValue("@Notes", string.IsNullOrWhiteSpace(vehicle.Notes) ? DBNull.Value : vehicle.Notes);
            command.Parameters.AddWithValue("@ImagePath", string.IsNullOrWhiteSpace(vehicle.ImagePath) ? DBNull.Value : vehicle.ImagePath);
            command.Parameters.AddWithValue("@CreatedAt", DateTime.Now);

            var result = await command.ExecuteScalarAsync();
            int vehicleId = Convert.ToInt32(result);

            return (true, "Véhicule créé avec succès.", vehicleId);
        }
        catch (MySqlException ex)
        {
            return (false, $"Erreur de base de données: {ex.Message}", null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur: {ex.Message}", null);
        }
    }

    /// <summary>
    /// Validation métier commune pour création/mise à jour
    /// </summary>
    public static (bool Success, string Message) ValidateVehicleData(
        string registrationNumber,
        string brand,
        string model,
        int year,
        decimal tankCapacity,
        decimal averageFuelConsumption)
    {
        if (string.IsNullOrWhiteSpace(registrationNumber))
        {
            return (false, "Le numéro d'immatriculation est requis.");
        }
        if (registrationNumber.Length > 20)
        {
            return (false, "L'immatriculation ne peut pas dépasser 20 caractères.");
        }
        if (string.IsNullOrWhiteSpace(brand) || string.IsNullOrWhiteSpace(model))
        {
            return (false, "La marque et le modèle sont requis.");
        }
        if (year < 1900 || year > DateTime.Now.Year + 1)
        {
            return (false, $"L'année doit être comprise entre 1900 et {DateTime.Now.Year + 1}.");
        }
        if (tankCapacity <= 0 || averageFuelConsumption <= 0)
        {
            return (false, "Les valeurs de réservoir et consommation doivent être positives.");
        }
        return (true, "OK");
    }
}

