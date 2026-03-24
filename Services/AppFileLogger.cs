using System;
using System.IO;

namespace FleetManager.Services
{
    /// <summary>
    /// Journal fichier minimal dans %AppData%\FleetManager pour support / debug.
    /// </summary>
    public static class AppFileLogger
    {
        private static readonly object LockObj = new object();

        public static string LogFilePath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FleetManager", "fleetmanager.log");

        public static void EnsureDirectory()
        {
            var dir = Path.GetDirectoryName(LogFilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
        }

        public static void Write(string category, string message)
        {
            try
            {
                lock (LockObj)
                {
                    EnsureDirectory();
                    File.AppendAllText(LogFilePath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{category}] {message}{Environment.NewLine}");
                }
            }
            catch
            {
                // ne pas faire échouer l'app
            }
        }
    }
}
