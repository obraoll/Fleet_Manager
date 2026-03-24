using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FleetManager.Services;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace FleetManager
{
    public class DatabaseDiagnostic
    {
        public static async Task<bool> TestDatabaseConnectionAsync()
        {
            try
            {
                // Charger la configuration
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();

                var connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
                System.Diagnostics.Debug.WriteLine($"=== TEST DE CONNEXION BASE DE DONNÉES ===");
                System.Diagnostics.Debug.WriteLine($"Chaîne de connexion : {connectionString}");

                // Détecter le type de base de données
                var dbConfigService = new DatabaseConfigurationService(configuration);
                System.Diagnostics.Debug.WriteLine($"Type de base de données détecté : {dbConfigService.CurrentDatabaseType}");

                if (dbConfigService.CurrentDatabaseType == DatabaseConfigurationService.DatabaseType.SQLite)
                {
                    return await TestSqliteConnectionAsync(dbConfigService);
                }
                else
                {
                    return await TestMySqlConnectionAsync(connectionString);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ ERREUR : {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Type : {ex.GetType().Name}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur interne : {ex.InnerException.Message}");
                }
                return false;
            }
        }

        private static async Task<bool> TestSqliteConnectionAsync(DatabaseConfigurationService dbConfig)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("1. Vérification du fichier SQLite...");
                dbConfig.EnsureSqliteDatabaseExists();
                System.Diagnostics.Debug.WriteLine($"✅ Fichier SQLite : {dbConfig.DatabasePath}");

                System.Diagnostics.Debug.WriteLine("2. Test de connexion...");
                var serviceCollection = new ServiceCollection();
                serviceCollection.AddSingleton(dbConfig);
                serviceCollection.AddDbContext<FleetDbContext>(options =>
                {
                    dbConfig.ConfigureDbContext(options);
                });

                using var serviceProvider = serviceCollection.BuildServiceProvider();
                using var scope = serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<FleetDbContext>();

                bool canConnect = await Task.Run(() => dbContext.Database.CanConnect());
                if (!canConnect)
                {
                    System.Diagnostics.Debug.WriteLine("❌ Impossible de se connecter à SQLite");
                    return false;
                }
                System.Diagnostics.Debug.WriteLine("✅ Connexion SQLite réussie");

                System.Diagnostics.Debug.WriteLine("3. Vérification des tables...");
                bool tablesExist = await Task.Run(() => dbContext.Database.EnsureCreated());
                System.Diagnostics.Debug.WriteLine($"✅ Tables vérifiées/créées : {tablesExist}");

                System.Diagnostics.Debug.WriteLine("🎉 TOUS LES TESTS SQLITE RÉUSSIS !");
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ ERREUR SQLITE : {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Type : {ex.GetType().Name}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur interne : {ex.InnerException.Message}");
                }
                return false;
            }
        }

        private static async Task<bool> TestMySqlConnectionAsync(string connectionString)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("1. Test de connexion MySQL...");
                using var connection = new MySqlConnection(connectionString);
                await connection.OpenAsync();
                System.Diagnostics.Debug.WriteLine("✅ Connexion MySQL réussie");

                System.Diagnostics.Debug.WriteLine("2. Version MySQL...");
                using var versionCommand = new MySqlCommand("SELECT VERSION()", connection);
                var version = await versionCommand.ExecuteScalarAsync();
                System.Diagnostics.Debug.WriteLine($"✅ Version MySQL : {version}");

                System.Diagnostics.Debug.WriteLine("3. Création de la base 'fleet_manager' si nécessaire...");
                var createDbCommand = new MySqlCommand("CREATE DATABASE IF NOT EXISTS fleet_manager", connection);
                await createDbCommand.ExecuteNonQueryAsync();
                System.Diagnostics.Debug.WriteLine("✅ Base de données prête");

                System.Diagnostics.Debug.WriteLine("4. Sélection de la base...");
                var useCommand = new MySqlCommand("USE fleet_manager", connection);
                await useCommand.ExecuteNonQueryAsync();
                System.Diagnostics.Debug.WriteLine("✅ Base sélectionnée");

                System.Diagnostics.Debug.WriteLine("🎉 TOUS LES TESTS MYSQL RÉUSSIS !");
                return true;
            }
            catch (MySqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ ERREUR MYSQL : {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Code d'erreur : {ex.Number}");

                switch (ex.Number)
                {
                    case 1045:
                        System.Diagnostics.Debug.WriteLine("🔧 SOLUTION : Vérifiez les identifiants MySQL");
                        break;
                    case 1049:
                        System.Diagnostics.Debug.WriteLine("🔧 SOLUTION : La base sera créée automatiquement");
                        break;
                    case 2003:
                        System.Diagnostics.Debug.WriteLine("🔧 SOLUTION : Vérifiez que MySQL est démarré");
                        break;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ ERREUR : {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Type : {ex.GetType().Name}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur interne : {ex.InnerException.Message}");
                }
                return false;
            }
        }

        public static async Task TestConnectionAsync()
        {
            Console.WriteLine("=== TEST DE CONNEXION BASE DE DONNÉES ===\n");

            try
            {
                // Charger la configuration
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();

                var connectionString = configuration.GetConnectionString("DefaultConnection");
                Console.WriteLine($"Chaîne de connexion : {connectionString}\n");

                // Détecter le type de base de données
                var dbConfigService = new DatabaseConfigurationService(configuration);
                Console.WriteLine($"Type de base de données : {dbConfigService.CurrentDatabaseType}\n");

                if (dbConfigService.CurrentDatabaseType == DatabaseConfigurationService.DatabaseType.SQLite)
                {
                    var result = await TestSqliteConnectionAsync(dbConfigService);
                    if (result)
                    {
                        Console.WriteLine("\n🎉 TOUS LES TESTS SQLITE RÉUSSIS !");
                        Console.WriteLine("\nVotre base de données SQLite est prête pour Fleet Manager.");
                    }
                }
                else
                {
                    var result = await TestMySqlConnectionAsync(connectionString ?? "");
                    if (result)
                    {
                        Console.WriteLine("\n🎉 TOUS LES TESTS MYSQL RÉUSSIS !");
                        Console.WriteLine("\nVotre base de données MySQL est prête pour Fleet Manager.");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ ERREUR : {ex.Message}");
                Console.WriteLine($"Type : {ex.GetType().Name}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Erreur interne : {ex.InnerException.Message}");
                }
            }
        }
    }
}
