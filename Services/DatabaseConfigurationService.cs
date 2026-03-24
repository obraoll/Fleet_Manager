using System;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Services
{
    /// <summary>
    /// Service de configuration de base de données qui détecte automatiquement
    /// le type de base de données (SQLite ou MySQL) et configure le DbContext en conséquence
    /// </summary>
    public class DatabaseConfigurationService
    {
        public enum DatabaseType
        {
            SQLite,
            MySQL
        }

        public DatabaseType CurrentDatabaseType { get; private set; }
        public string ConnectionString { get; private set; } = string.Empty;
        public string DatabasePath { get; private set; } = string.Empty;

        public DatabaseConfigurationService(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
            
            // Détecter le type de base de données
            if (connectionString.Contains("Data Source=") || 
                connectionString.Contains("Filename=") || 
                connectionString.EndsWith(".db") || 
                connectionString.EndsWith(".sqlite") ||
                connectionString.EndsWith(".sqlite3"))
            {
                // SQLite
                CurrentDatabaseType = DatabaseType.SQLite;
                DatabasePath = ExtractSqlitePath(connectionString);
                ConnectionString = connectionString;
            }
            else if (connectionString.Contains("Server=") || connectionString.Contains("Database="))
            {
                // MySQL
                CurrentDatabaseType = DatabaseType.MySQL;
                ConnectionString = connectionString;
            }
            else
            {
                // Par défaut, utiliser SQLite avec un fichier local dans le répertoire de l'application
                CurrentDatabaseType = DatabaseType.SQLite;
                var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
                DatabasePath = Path.Combine(appDirectory, "fleet_manager.db");
                ConnectionString = $"Data Source={DatabasePath}";
            }
        }

        private string ExtractSqlitePath(string connectionString)
        {
            // Extraire le chemin du fichier SQLite depuis la chaîne de connexion
            if (connectionString.Contains("Data Source="))
            {
                var startIndex = connectionString.IndexOf("Data Source=") + "Data Source=".Length;
                var endIndex = connectionString.IndexOf(";", startIndex);
                if (endIndex == -1) endIndex = connectionString.Length;
                return connectionString.Substring(startIndex, endIndex - startIndex).Trim();
            }
            else if (connectionString.Contains("Filename="))
            {
                var startIndex = connectionString.IndexOf("Filename=") + "Filename=".Length;
                var endIndex = connectionString.IndexOf(";", startIndex);
                if (endIndex == -1) endIndex = connectionString.Length;
                return connectionString.Substring(startIndex, endIndex - startIndex).Trim();
            }
            return connectionString;
        }

        /// <summary>
        /// Configure le DbContextOptionsBuilder selon le type de base de données détecté
        /// </summary>
        public void ConfigureDbContext(DbContextOptionsBuilder optionsBuilder)
        {
            if (CurrentDatabaseType == DatabaseType.SQLite)
            {
                // S'assurer que le répertoire existe
                if (!string.IsNullOrEmpty(DatabasePath))
                {
                    var directory = Path.GetDirectoryName(DatabasePath);
                    if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }
                }

                optionsBuilder.UseSqlite(ConnectionString, options =>
                {
                    options.MigrationsAssembly(typeof(DatabaseConfigurationService).Assembly.GetName().Name);
                });
            }
            else
            {
                // MySQL
                optionsBuilder.UseMySql(
                    ConnectionString,
                    Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(ConnectionString),
                    options =>
                    {
                        options.MigrationsAssembly(typeof(DatabaseConfigurationService).Assembly.GetName().Name);
                    });
            }
        }

        /// <summary>
        /// Vérifie si la base de données SQLite existe, sinon la crée
        /// </summary>
        public void EnsureSqliteDatabaseExists()
        {
            if (CurrentDatabaseType == DatabaseType.SQLite && !string.IsNullOrEmpty(DatabasePath))
            {
                var directory = Path.GetDirectoryName(DatabasePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Créer le fichier SQLite s'il n'existe pas
                if (!File.Exists(DatabasePath))
                {
                    // Créer un fichier SQLite vide
                    File.Create(DatabasePath).Close();
                }
            }
        }
    }
}

