using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FleetManager.Services
{
    /// <summary>
    /// Sauvegarde planifiée optionnelle (timer UI) vers un dossier (ex. Bureau).
    /// </summary>
    public sealed class ScheduledBackupService
    {
        private readonly IConfiguration _configuration;
        private readonly IServiceProvider _serviceProvider;
        private DispatcherTimer? _timer;

        public ScheduledBackupService(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            _configuration = configuration;
            _serviceProvider = serviceProvider;
        }

        public void Start()
        {
            if (_configuration["Backup:ScheduledEnabled"] != "true")
                return;

            if (!double.TryParse(_configuration["Backup:IntervalHours"], out var hours) || hours < 1)
                hours = 24;

            _timer = new DispatcherTimer { Interval = TimeSpan.FromHours(hours) };
            _timer.Tick += async (_, _) => await RunBackupSafeAsync();
            _timer.Start();
            AppFileLogger.Write("Backup", $"Sauvegarde planifiée activée (toutes les {hours} h).");
        }

        private async System.Threading.Tasks.Task RunBackupSafeAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var backup = scope.ServiceProvider.GetRequiredService<BackupService>();
                var folder = _configuration["Backup:TargetFolder"];
                if (string.IsNullOrWhiteSpace(folder))
                    folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "FleetManagerBackup");
                var (okDb, msgDb) = await backup.BackupSqliteToFolderAsync(folder);
                var (okCsv, msgCsv) = await backup.ExportVehiclesCsvToFolderAsync(folder);
                AppFileLogger.Write("Backup", $"{msgDb} | {msgCsv}");
            }
            catch (Exception ex)
            {
                AppFileLogger.Write("Backup", $"Erreur: {ex.Message}");
            }
        }
    }
}
