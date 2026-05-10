using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FleetManager.Services;
using FleetManager.ViewModels;
using FleetManager.Views;
using System.IO;
using Microsoft.EntityFrameworkCore;

namespace FleetManager
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; } = null!;
        public static IConfiguration Configuration { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var fr = CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.DefaultThreadCurrentCulture = fr;
            CultureInfo.DefaultThreadCurrentUICulture = fr;
            Thread.CurrentThread.CurrentCulture = fr;
            Thread.CurrentThread.CurrentUICulture = fr;

            // Ajouter un gestionnaire d'exceptions global pour capturer les InnerExceptions
            DispatcherUnhandledException += (s, args) =>
            {
                var ex = args.Exception;
                var innerMsg = ex.InnerException?.Message ?? "Aucune exception interne";
                System.Diagnostics.Debug.WriteLine($"EXCEPTION NON GÉRÉE: {ex.Message}\nInner: {innerMsg}\nStack: {ex.StackTrace}");
                MessageBox.Show($"Erreur:\n{ex.Message}\n\nDétails:\n{innerMsg}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            try
            {
                // Configuration
                var builder = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

                Configuration = builder.Build();

                // Dependency Injection
                var serviceCollection = new ServiceCollection();
                ConfigureServices(serviceCollection);
                ServiceProvider = serviceCollection.BuildServiceProvider();

                // Démarrer le serveur API intégré en arrière-plan
                var apiServer = ServiceProvider.GetRequiredService<IntegratedApiServer>();
                apiServer.Start();

                AppFileLogger.Write("Startup", "Application démarrée.");

                // Ouvrir la fenêtre de connexion IMMÉDIATEMENT
                var loginWindow = ServiceProvider.GetRequiredService<LoginWindow>();
                loginWindow.Show();

                // Initialiser la base de données en arrière-plan
                Task.Run(() => InitializeDatabaseAsync());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Erreur au démarrage de l'application:\n\n{ex.Message}\n\nDétails:\n{ex.InnerException?.Message}",
                    "Erreur fatale",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Current.Shutdown();
            }
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // Configuration
            services.AddSingleton(Configuration);

            // Service de configuration de base de données
            var dbConfigService = new DatabaseConfigurationService(Configuration);
            services.AddSingleton(dbConfigService);

            // DbContext - Configuration automatique selon le type de base de données
            services.AddDbContext<FleetDbContext>(options =>
            {
                dbConfigService.ConfigureDbContext(options);
            });

            // Services
            // Dans la méthode ConfigureServices
            services.AddSingleton<AuthenticationService>();
            services.AddTransient<VehicleService>();
            services.AddTransient<FuelService>();
            services.AddTransient<ExportService>();
            services.AddTransient<StatisticsService>();
            // Nouveaux services (configuration, objectifs, email)
            services.AddSingleton<ConfigurationService>();
            services.AddSingleton<ITargetService, TargetService>();
            services.AddTransient<IEmailService, EmailService>();
            // Service de persistance des notifications
            services.AddSingleton<NotificationPersistenceService>();
            services.AddSingleton<IApplicationNavigationService, ApplicationNavigationService>();
            services.AddSingleton<UiPreferencesService>();
            services.AddSingleton<FleetActivityNotifier>();
            services.AddTransient<ParcManagementService>();
            services.AddTransient<TcoService>();
            services.AddTransient<VehicleCsvImportService>();
            services.AddTransient<FuelBulkCsvImportService>();
            services.AddTransient<MaintenanceBulkCsvImportService>();
            services.AddTransient<FleetDataResetService>();
            services.AddTransient<FleetBundleImportService>();
            services.AddTransient<AuditLogService>();
            services.AddTransient<WebhookNotificationService>();
            services.AddTransient<BackupService>();
            // Service de gestion des images de véhicules
            services.AddSingleton<VehicleImageService>();
            // Service de gestion des images d'utilisateurs
            services.AddSingleton<UserImageService>();
            // Service API Prix du Carburant
            services.AddSingleton<FuelPriceApiService>();
            // Service client pour l'API REST ParcVehicules
            services.AddSingleton<VehicleApiClientService>();
            // Serveur API intégré (démarre automatiquement avec l'application)
            services.AddSingleton<IntegratedApiServer>(sp => 
                new IntegratedApiServer(Configuration, sp));
            // Services et Repository pour Maintenance (ADO.NET)
            services.AddTransient<MaintenanceRepository>(sp => 
            {
                var context = sp.GetRequiredService<FleetDbContext>();
                return new MaintenanceRepository(context);
            });
            services.AddTransient<MaintenanceService>();

            // ViewModels
            services.AddTransient<LoginViewModel>();
            services.AddTransient<MainViewModel>();
            services.AddTransient<DashboardViewModel>();
            services.AddTransient<VehiclesViewModel>();
            services.AddTransient<FuelViewModel>();
            services.AddTransient<StatisticsViewModel>();
            services.AddTransient<AddVehicleViewModel>();
            services.AddTransient<AddFuelRecordViewModel>();
            services.AddTransient<MaintenanceViewModel>();
            services.AddTransient<UsersViewModel>();
            services.AddTransient<FeaturesViewModel>();
            services.AddTransient<GlobalSearchViewModel>();
            services.AddTransient<AuditLogViewModel>();
            services.AddSingleton<ScheduledBackupService>();

            // Views
            services.AddTransient<LoginWindow>();
            services.AddTransient<MainWindow>();
            services.AddTransient<DashboardView>();
            services.AddTransient<VehiclesView>();
            services.AddTransient<FuelView>();
            services.AddTransient<StatisticsView>();
            services.AddTransient<AddVehicleWindow>();
            services.AddTransient<MaintenanceView>();
            services.AddTransient<UsersView>();
            services.AddTransient<FeaturesWindow>();
        }

        private async Task InitializeDatabaseAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("=== INITIALISATION BASE DE DONNÉES ===");

                using var scope = ServiceProvider.CreateScope();
                var dbConfigService = scope.ServiceProvider.GetRequiredService<DatabaseConfigurationService>();
                var dbContext = scope.ServiceProvider.GetRequiredService<FleetDbContext>();
                var authService = scope.ServiceProvider.GetRequiredService<AuthenticationService>();

                System.Diagnostics.Debug.WriteLine($"Type de base de données : {dbConfigService.CurrentDatabaseType}");
                System.Diagnostics.Debug.WriteLine($"Chaîne de connexion : {dbConfigService.ConnectionString}");

                // Pour SQLite, s'assurer que le fichier existe
                if (dbConfigService.CurrentDatabaseType == DatabaseConfigurationService.DatabaseType.SQLite)
                {
                    dbConfigService.EnsureSqliteDatabaseExists();
                    System.Diagnostics.Debug.WriteLine($"Fichier SQLite : {dbConfigService.DatabasePath}");
                }

                System.Diagnostics.Debug.WriteLine("Test de connexion à la base de données...");

                // Vérifier la connexion
                bool canConnect = await Task.Run(() => dbContext.Database.CanConnect());
                System.Diagnostics.Debug.WriteLine($"Connexion possible : {canConnect}");

                if (!canConnect)
                {
                    var dbType = dbConfigService.CurrentDatabaseType == DatabaseConfigurationService.DatabaseType.SQLite 
                        ? "SQLite" 
                        : "MySQL";
                    throw new Exception($"Impossible de se connecter à {dbType}. Vérifiez la configuration.");
                }

                System.Diagnostics.Debug.WriteLine("Création des tables si nécessaire...");
                // Créer les tables si elles n'existent pas
                bool created = await Task.Run(() => dbContext.Database.EnsureCreated());
                System.Diagnostics.Debug.WriteLine($"Tables créées/vérifiées : {created}");

                if (dbConfigService.CurrentDatabaseType == DatabaseConfigurationService.DatabaseType.SQLite)
                {
                    await FleetDatabaseMigrator.EnsureParcExtensionTablesAsync(dbContext);
                    System.Diagnostics.Debug.WriteLine("Tables d'extension (réservations, documents, audit) vérifiées.");
                }

                // SQLite utilise EnsureCreated qui crée toutes les colonnes automatiquement
                // Les migrations MySQL ne sont plus nécessaires avec SQLite

                // Exécuter la migration SuperAdmin
                System.Diagnostics.Debug.WriteLine("Vérification/ajout du compte SuperAdmin...");
                var superAdminResult = await MigrationAddSuperAdmin.ExecuteAsync(dbContext);
                System.Diagnostics.Debug.WriteLine($"Migration SuperAdmin: {superAdminResult.Message}");

                System.Diagnostics.Debug.WriteLine("Initialisation des utilisateurs par défaut...");
                // Initialiser les utilisateurs par défaut
                await authService.InitializeDefaultUsersAsync();
                System.Diagnostics.Debug.WriteLine("Utilisateurs par défaut initialisés");

                System.Diagnostics.Debug.WriteLine("=== INITIALISATION TERMINÉE AVEC SUCCÈS ===");
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                System.Diagnostics.Debug.WriteLine($"ERREUR DB UPDATE: {dbEx.Message}");
                System.Diagnostics.Debug.WriteLine($"Inner Exception: {dbEx.InnerException?.Message}");

                await Dispatcher.InvokeAsync(() =>
                {
                    MessageBox.Show(
                        $"Erreur de base de données:\n\n{dbEx.Message}\n\nDétail: {dbEx.InnerException?.Message}\n\nVérifiez la structure de la base de données.",
                        "Erreur Base de Données",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                });
            }
            catch (MySqlConnector.MySqlException mysqlEx)
            {
                // Vérifier si on utilise MySQL
                using var scope = ServiceProvider.CreateScope();
                var dbConfig = scope.ServiceProvider.GetRequiredService<DatabaseConfigurationService>();
                if (dbConfig.CurrentDatabaseType != DatabaseConfigurationService.DatabaseType.MySQL)
                {
                    throw; // Re-lancer si ce n'est pas MySQL
                }
                System.Diagnostics.Debug.WriteLine($"ERREUR MYSQL: Code {mysqlEx.Number} - {mysqlEx.Message}");

                string errorMessage = mysqlEx.Number switch
                {
                    1045 => "Accès refusé - Vérifiez le nom d'utilisateur et mot de passe MySQL",
                    2003 => "Serveur MySQL inaccessible - Vérifiez que MySQL est démarré sur le port 3306",
                    1049 => "Base de données 'fleet_manager' introuvable - Elle sera créée automatiquement",
                    1044 => "Accès refusé à la base - Vérifiez les permissions de l'utilisateur MySQL",
                    _ => $"Erreur MySQL #{mysqlEx.Number}: {mysqlEx.Message}"
                };

                await Dispatcher.InvokeAsync(() =>
                {
                    MessageBox.Show(
                        $"Erreur MySQL:\n\n{errorMessage}\n\nChaîne de connexion:\n{Configuration.GetConnectionString("DefaultConnection")}",
                        "Erreur MySQL",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERREUR GÉNÉRALE: {ex.GetType().Name} - {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");

                // Utiliser le Dispatcher pour afficher le MessageBox depuis le thread UI
                await Dispatcher.InvokeAsync(() =>
                {
                    MessageBox.Show(
                        $"Erreur lors de l'initialisation:\n\n{ex.Message}\n\nType: {ex.GetType().Name}\n\nDétails: {ex.InnerException?.Message}",
                        "Erreur d'initialisation",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                });
            }
        }
    }
}
