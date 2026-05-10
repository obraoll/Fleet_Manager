using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace FleetManager.Services
{
    /// <summary>
    /// Préférences d’interface (fichier JSON à côté de l’exécutable).
    /// Mode simple par défaut : masque statistiques détaillées, export barre, audit, etc.
    /// </summary>
    public sealed class UiPreferencesService : INotifyPropertyChanged
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        private readonly string _filePath;
        private UiPrefsFile _data;

        public UiPreferencesService()
        {
            _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui_preferences.json");
            _data = new UiPrefsFile();
            Load();
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>True = tout afficher (stats, audit, fonctionnalités, export barre…).</summary>
        public bool AdvancedUiMode
        {
            get => _data.AdvancedUiMode;
            set
            {
                if (_data.AdvancedUiMode == value)
                    return;
                _data.AdvancedUiMode = value;
                Save();
                OnPropertyChanged();
            }
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                    return;
                var json = File.ReadAllText(_filePath);
                var parsed = JsonSerializer.Deserialize<UiPrefsFile>(json, JsonOptions);
                if (parsed != null)
                    _data = parsed;
            }
            catch
            {
                /* garde les défauts */
            }
        }

        private void Save()
        {
            try
            {
                var json = JsonSerializer.Serialize(_data, JsonOptions);
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UiPreferencesService.Save: {ex.Message}");
            }
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private sealed class UiPrefsFile
        {
            public bool AdvancedUiMode { get; set; }
        }
    }
}
