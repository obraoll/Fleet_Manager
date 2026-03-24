using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using FleetManager.Helpers;
using FleetManager.Models;
using FleetManager.Services;

namespace FleetManager.ViewModels
{
    public class AuditLogViewModel : BaseViewModel
    {
        private readonly AuditLogService _audit;
        private ObservableCollection<AuditLogEntry> _entries = new();
        private bool _isLoading;

        public AuditLogViewModel(AuditLogService audit)
        {
            _audit = audit;
            RefreshCommand = new AsyncRelayCommand(_ => LoadAsync());
            _ = LoadAsync();
        }

        public ObservableCollection<AuditLogEntry> Entries
        {
            get => _entries;
            set => SetProperty(ref _entries, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ICommand RefreshCommand { get; }

        private async Task LoadAsync()
        {
            IsLoading = true;
            try
            {
                var list = await _audit.GetRecentAsync(500);
                Entries = new ObservableCollection<AuditLogEntry>(list);
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
