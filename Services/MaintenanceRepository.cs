using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading.Tasks;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Repository pour MaintenanceRecords utilisant ADO.NET directement
    /// Contourne Entity Framework Core pour éviter les problèmes de propriétés fantômes
    /// Compatible avec SQLite et MySQL
    /// </summary>
    public class MaintenanceRepository
    {
        private readonly FleetDbContext _context;

        public MaintenanceRepository(FleetDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Charge tous les MaintenanceRecords
        /// </summary>
        public async Task<List<MaintenanceRecord>> GetAllAsync()
        {
            return await LoadMaintenanceRecordsAsync();
        }

        /// <summary>
        /// Charge les MaintenanceRecords pour un véhicule spécifique
        /// </summary>
        public async Task<List<MaintenanceRecord>> GetByVehicleIdAsync(int vehicleId)
        {
            return await LoadMaintenanceRecordsAsync("VehicleId = @vehicleId", 
                CreateParameter("@vehicleId", vehicleId));
        }

        /// <summary>
        /// Charge les MaintenanceRecords depuis une date
        /// </summary>
        public async Task<List<MaintenanceRecord>> GetSinceDateAsync(DateTime sinceDate)
        {
            return await LoadMaintenanceRecordsAsync("MaintenanceDate >= @sinceDate",
                CreateParameter("@sinceDate", sinceDate));
        }

        /// <summary>
        /// Récupère un MaintenanceRecord par ID
        /// </summary>
        public async Task<MaintenanceRecord?> GetByIdAsync(int maintenanceId)
        {
            var records = await LoadMaintenanceRecordsAsync("MaintenanceRecordId = @id",
                CreateParameter("@id", maintenanceId));
            return records.Count > 0 ? records[0] : null;
        }

        /// <summary>
        /// Ajoute un nouveau MaintenanceRecord
        /// </summary>
        public async Task<int> AddAsync(MaintenanceRecord maintenance)
        {
            var connection = await DatabaseConnectionHelper.CreateConnectionAsync(_context);
            try
            {
                var sql = @"INSERT INTO MaintenanceRecords 
                    (VehicleId, MaintenanceDate, Mileage, MaintenanceType, Description, Cost, 
                    Garage, NextMaintenanceDate, NextMaintenanceMileage, Parts, TechnicianName, Status, Notes, CreatedAt)
                    VALUES (@VehicleId, @MaintenanceDate, @Mileage, @MaintenanceType, @Description, @Cost,
                    @Garage, @NextMaintenanceDate, @NextMaintenanceMileage, @Parts, @TechnicianName, @Status, @Notes, @CreatedAt);";
                
                sql = DatabaseConnectionHelper.AdaptSqlForDatabase(sql, _context);

                using var command = connection.CreateCommand();
                command.CommandText = sql;
                AddParameter(command, "@VehicleId", maintenance.VehicleId);
                AddParameter(command, "@MaintenanceDate", maintenance.MaintenanceDate);
                AddParameter(command, "@Mileage", maintenance.Mileage);
                AddParameter(command, "@MaintenanceType", maintenance.MaintenanceType);
                AddParameter(command, "@Description", maintenance.Description);
                AddParameter(command, "@Cost", maintenance.Cost);
                AddParameter(command, "@Garage", (object?)maintenance.Garage ?? DBNull.Value);
                AddParameter(command, "@NextMaintenanceDate", (object?)maintenance.NextMaintenanceDate ?? DBNull.Value);
                AddParameter(command, "@NextMaintenanceMileage", (object?)maintenance.NextMaintenanceMileage ?? DBNull.Value);
                AddParameter(command, "@Parts", (object?)maintenance.Parts ?? DBNull.Value);
                AddParameter(command, "@TechnicianName", (object?)maintenance.TechnicianName ?? DBNull.Value);
                AddParameter(command, "@Status", maintenance.Status);
                AddParameter(command, "@Notes", (object?)maintenance.Notes ?? DBNull.Value);
                AddParameter(command, "@CreatedAt", maintenance.CreatedAt);

                await command.ExecuteNonQueryAsync();
                return await DatabaseConnectionHelper.GetLastInsertIdAsync(connection, _context);
            }
            finally
            {
                if (connection.State == System.Data.ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        /// <summary>
        /// Met à jour un MaintenanceRecord existant
        /// </summary>
        public async Task<bool> UpdateAsync(MaintenanceRecord maintenance)
        {
            var connection = await DatabaseConnectionHelper.CreateConnectionAsync(_context);
            try
            {
                var sql = @"UPDATE MaintenanceRecords SET
                    VehicleId = @VehicleId, MaintenanceDate = @MaintenanceDate, Mileage = @Mileage,
                    MaintenanceType = @MaintenanceType, Description = @Description, Cost = @Cost,
                    Garage = @Garage, NextMaintenanceDate = @NextMaintenanceDate, 
                    NextMaintenanceMileage = @NextMaintenanceMileage, Parts = @Parts,
                    TechnicianName = @TechnicianName, Status = @Status, Notes = @Notes
                    WHERE MaintenanceRecordId = @MaintenanceRecordId";

                sql = DatabaseConnectionHelper.AdaptSqlForDatabase(sql, _context);

                using var command = connection.CreateCommand();
                command.CommandText = sql;
                AddParameter(command, "@MaintenanceRecordId", maintenance.MaintenanceRecordId);
                AddParameter(command, "@VehicleId", maintenance.VehicleId);
                AddParameter(command, "@MaintenanceDate", maintenance.MaintenanceDate);
                AddParameter(command, "@Mileage", maintenance.Mileage);
                AddParameter(command, "@MaintenanceType", maintenance.MaintenanceType);
                AddParameter(command, "@Description", maintenance.Description);
                AddParameter(command, "@Cost", maintenance.Cost);
                AddParameter(command, "@Garage", (object?)maintenance.Garage ?? DBNull.Value);
                AddParameter(command, "@NextMaintenanceDate", (object?)maintenance.NextMaintenanceDate ?? DBNull.Value);
                AddParameter(command, "@NextMaintenanceMileage", (object?)maintenance.NextMaintenanceMileage ?? DBNull.Value);
                AddParameter(command, "@Parts", (object?)maintenance.Parts ?? DBNull.Value);
                AddParameter(command, "@TechnicianName", (object?)maintenance.TechnicianName ?? DBNull.Value);
                AddParameter(command, "@Status", maintenance.Status);
                AddParameter(command, "@Notes", (object?)maintenance.Notes ?? DBNull.Value);

                var rowsAffected = await command.ExecuteNonQueryAsync();
                return rowsAffected > 0;
            }
            finally
            {
                if (connection.State == System.Data.ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        /// <summary>
        /// Supprime un MaintenanceRecord
        /// </summary>
        public async Task<bool> DeleteAsync(int maintenanceId)
        {
            var connection = await DatabaseConnectionHelper.CreateConnectionAsync(_context);
            try
            {
                var sql = "DELETE FROM MaintenanceRecords WHERE MaintenanceRecordId = @id";
                sql = DatabaseConnectionHelper.AdaptSqlForDatabase(sql, _context);

                using var command = connection.CreateCommand();
                command.CommandText = sql;
                AddParameter(command, "@id", maintenanceId);

                var rowsAffected = await command.ExecuteNonQueryAsync();
                return rowsAffected > 0;
            }
            finally
            {
                if (connection.State == System.Data.ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        /// <summary>
        /// Compte les MaintenanceRecords
        /// </summary>
        public async Task<int> CountAsync()
        {
            var connection = await DatabaseConnectionHelper.CreateConnectionAsync(_context);
            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM MaintenanceRecords";

                var result = await command.ExecuteScalarAsync();
                return Convert.ToInt32(result);
            }
            finally
            {
                if (connection.State == System.Data.ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        /// <summary>
        /// Charge les MaintenanceRecords avec requête SQL
        /// </summary>
        private async Task<List<MaintenanceRecord>> LoadMaintenanceRecordsAsync(string? whereClause = null, params DbParameter[] parameters)
        {
            var records = new List<MaintenanceRecord>();
            var connection = await DatabaseConnectionHelper.CreateConnectionAsync(_context);
            try
            {
                var sql = @"SELECT MaintenanceRecordId, VehicleId, MaintenanceDate, Mileage, MaintenanceType, 
                            Description, Cost, Garage, NextMaintenanceDate, NextMaintenanceMileage, 
                            Parts, TechnicianName, Status, Notes, CreatedAt 
                            FROM MaintenanceRecords";

                if (!string.IsNullOrEmpty(whereClause))
                {
                    sql += " WHERE " + whereClause;
                }

                sql = DatabaseConnectionHelper.AdaptSqlForDatabase(sql, _context);

                using var command = connection.CreateCommand();
                command.CommandText = sql;
                if (parameters != null && parameters.Length > 0)
                {
                    foreach (var param in parameters)
                    {
                        command.Parameters.Add(param);
                    }
                }

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    records.Add(new MaintenanceRecord
                    {
                        MaintenanceRecordId = reader.GetInt32(reader.GetOrdinal("MaintenanceRecordId")),
                        VehicleId = reader.GetInt32(reader.GetOrdinal("VehicleId")),
                        MaintenanceDate = reader.GetDateTime(reader.GetOrdinal("MaintenanceDate")),
                        Mileage = reader.GetDecimal(reader.GetOrdinal("Mileage")),
                        MaintenanceType = reader.GetString(reader.GetOrdinal("MaintenanceType")),
                        Description = reader.GetString(reader.GetOrdinal("Description")),
                        Cost = reader.GetDecimal(reader.GetOrdinal("Cost")),
                        Garage = reader.IsDBNull(reader.GetOrdinal("Garage")) ? null : reader.GetString(reader.GetOrdinal("Garage")),
                        NextMaintenanceDate = reader.IsDBNull(reader.GetOrdinal("NextMaintenanceDate")) ? null : reader.GetDateTime(reader.GetOrdinal("NextMaintenanceDate")),
                        NextMaintenanceMileage = reader.IsDBNull(reader.GetOrdinal("NextMaintenanceMileage")) ? null : reader.GetDecimal(reader.GetOrdinal("NextMaintenanceMileage")),
                        Parts = reader.IsDBNull(reader.GetOrdinal("Parts")) ? null : reader.GetString(reader.GetOrdinal("Parts")),
                        TechnicianName = reader.IsDBNull(reader.GetOrdinal("TechnicianName")) ? null : reader.GetString(reader.GetOrdinal("TechnicianName")),
                        Status = reader.GetString(reader.GetOrdinal("Status")),
                        Notes = reader.IsDBNull(reader.GetOrdinal("Notes")) ? null : reader.GetString(reader.GetOrdinal("Notes")),
                        CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                    });
                }

                return records;
            }
            finally
            {
                if (connection.State == System.Data.ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        /// <summary>
        /// Crée un paramètre de base de données
        /// </summary>
        private DbParameter CreateParameter(string name, object value)
        {
            var connection = _context.Database.GetDbConnection();
            using var tempCommand = connection.CreateCommand();
            var parameter = tempCommand.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            return parameter;
        }

        /// <summary>
        /// Ajoute un paramètre à une commande
        /// </summary>
        private void AddParameter(DbCommand command, string name, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
    }
}
