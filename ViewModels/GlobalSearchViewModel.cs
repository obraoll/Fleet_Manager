using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FleetManager.Helpers;
using FleetManager.Models;
using FleetManager.Services;

namespace FleetManager.ViewModels
{
    public class GlobalSearchViewModel : BaseViewModel
    {
        private readonly VehicleService _vehicles;
        private string _query = string.Empty;
        private ObservableCollection<Vehicle> _results = new();

        public GlobalSearchViewModel(VehicleService vehicles)
        {
            _vehicles = vehicles;
            SearchCommand = new AsyncRelayCommand(SearchAsync);
        }

        public string Query
        {
            get => _query;
            set => SetProperty(ref _query, value);
        }

        public ObservableCollection<Vehicle> Results
        {
            get => _results;
            set => SetProperty(ref _results, value);
        }

        public ICommand SearchCommand { get; }

        private async Task SearchAsync(object? _)
        {
            if (string.IsNullOrWhiteSpace(Query))
            {
                Results = new ObservableCollection<Vehicle>();
                return;
            }

            var list = await _vehicles.SearchVehiclesAsync(Query.Trim());
            Results = new ObservableCollection<Vehicle>(list.Take(50).ToList());
        }
    }
}
