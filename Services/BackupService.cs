using System;
using System.IO;
using System.Threading.Tasks;
namespace FleetManager.Services
{
    /// <summary>
    /// Sauvegarde guidée : copie SQLite + export CSV optionnel.
    /// </summary>
    public class BackupService
    {
        private readonly DatabaseConfigurationService _dbConfig;
        private readonly VehicleService _vehicles;
        private readonly ExportService _export;

        public BackupService(DatabaseConfigurationService dbConfig, VehicleService vehicles, ExportService export)
        {
            _dbConfig = dbConfig;
            _vehicles = vehicles;
            _export = export;
        }

        public async Task<(bool Ok, string Message)> BackupSqliteToFolderAsync(string targetFolder)
        {
            try
            {
                if (_dbConfig.CurrentDatabaseType != DatabaseConfigurationService.DatabaseType.SQLite)
                    return (false, "La sauvegarde fichier n'est disponible qu'en mode SQLite.");

                Directory.CreateDirectory(targetFolder);
                var src = _dbConfig.DatabasePath;
                if (string.IsNullOrWhiteSpace(src) || !File.Exists(src))
                    return (false, "Fichier base introuvable.");

                var dest = Path.Combine(targetFolder, $"fleet_manager_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db");
                await Task.Run(() => File.Copy(src, dest, overwrite: true));
                return (true, $"Copie enregistrée : {dest}");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool Ok, string Message)> ExportVehiclesCsvToFolderAsync(string targetFolder)
        {
            try
            {
                Directory.CreateDirectory(targetFolder);
                var path = Path.Combine(targetFolder, $"vehicles_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
                var list = await _vehicles.GetAllVehiclesAsync();
                var (ok, msg) = await _export.ExportVehiclesToCsvAsync(list, path);
                return (ok, ok ? msg + $" → {path}" : msg);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }
    }
}
