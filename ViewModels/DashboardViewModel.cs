using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using FleetManager.Helpers;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.WPF;
using FleetManager.Models;
using FleetManager.Services;
using SkiaSharp;

namespace FleetManager.ViewModels
{
    public class DashboardViewModel : BaseViewModel, IDisposable
    {
        private readonly VehicleService _vehicleService;
        private readonly FuelService _fuelService;
        private readonly StatisticsService _statisticsService;
        private readonly ExportService _exportService;
        private readonly ITargetService _targetService;
        private readonly IApplicationNavigationService _applicationNavigation;
        private readonly UiPreferencesService _uiPreferences;

        // Propriétés pour les indicateurs clés
        private int _totalVehicles;
        private int _activeVehicles;
        private int _vehiclesInMaintenance;
        private int _totalFuelRecords;
        private decimal _totalFuelCost;
        private decimal _averageFuelConsumption;
        private decimal _monthlyFuelCost;
        private decimal _totalMaintenanceCost;
        private decimal _monthlyMaintenanceCost;

        // Collections pour les données
        private ObservableCollection<Vehicle> _vehicles = new();
        private ObservableCollection<VehicleStatistics> _topVehiclesByConsumption = new();
        private ObservableCollection<VehicleStatistics> _topVehiclesByCost = new();
        private ObservableCollection<RecentMovement> _recentMovements = new();
        private ObservableCollection<DashboardAlert> _alerts = new();
        private ObservableCollection<MonthlyStatistics> _monthlyTrends = new();
        private ObservableCollection<VehicleTypeStatistics> _vehicleTypeStats = new();
        private ObservableCollection<FuelTypeStatistics> _fuelTypeStats = new();

        // Propriétés pour les graphiques
        private ObservableCollection<TimeSeriesData> _consumptionTrend = new();
        private ObservableCollection<TimeSeriesData> _costTrend = new();

        // LiveCharts series & labels pour le dashboard (initialiser pour éviter NullReference)
        private IEnumerable<ISeries> _consumptionSeries = new List<ISeries>
        {
            new LineSeries<double> { Values = new double[] { }, Name = "Consommation" }
        };
        private IEnumerable<ISeries> _costSeries = new List<ISeries>
        {
            new ColumnSeries<double> { Values = new double[] { }, Name = "Coûts" }
        };
        private IEnumerable<ISeries> _monthlyTrendsSeries = new List<ISeries>
        {
            new ColumnSeries<double> { Values = new double[] { }, Name = "Carburant" },
            new ColumnSeries<double> { Values = new double[] { }, Name = "Maintenance" }
        };
        private string[] _trendLabels = Array.Empty<string>();

        // Maquette dashboard : donut, sparklines, graphique combiné
        private IEnumerable<ISeries> _fleetMixPieSeries = Array.Empty<ISeries>();
        private IEnumerable<ISeries> _sparkVehiclesSeries = Array.Empty<ISeries>();
        private IEnumerable<ISeries> _sparkFuelSeries = Array.Empty<ISeries>();
        private IEnumerable<ISeries> _sparkConsumptionSeries = Array.Empty<ISeries>();
        private IEnumerable<ISeries> _sparkCostSeries = Array.Empty<ISeries>();
        private IEnumerable<ISeries> _overviewComboSeries = Array.Empty<ISeries>();
        private IEnumerable<Axis> _overviewXAxes = Array.Empty<Axis>();
        private IEnumerable<Axis> _overviewYAxes = Array.Empty<Axis>();
        private IEnumerable<Axis> _consumptionChartXAxes = Array.Empty<Axis>();
        private IEnumerable<Axis> _consumptionChartYAxes = Array.Empty<Axis>();
        private IEnumerable<Axis> _costChartXAxes = Array.Empty<Axis>();
        private IEnumerable<Axis> _costChartYAxes = Array.Empty<Axis>();

        // Propriétés pour les statistiques annuelles
        private decimal _yearlyFuelTotal;
        private decimal _yearlyMaintenanceTotal;
        private decimal _yearlyOperatingCost;
        private decimal _monthlyAverageCost;

        // Objectifs & conformité (aperçu)
        private string _objectivesSummary = string.Empty;
        private string _complianceScoreLabel = "—";

        // État de chargement
        private bool _isLoading;
        private string _lastUpdated = string.Empty;
        
        // Filtres pour le dashboard
        private DateTime? _startDate = DateTime.Now.AddDays(-7);
        private DateTime? _endDate = DateTime.Now;

        public DashboardViewModel(
            VehicleService vehicleService,
            FuelService fuelService,
            StatisticsService statisticsService,
            ExportService exportService,
            ITargetService targetService,
            IApplicationNavigationService applicationNavigation,
            UiPreferencesService uiPreferences)
        {
            _vehicleService = vehicleService;
            _fuelService = fuelService;
            _statisticsService = statisticsService;
            _exportService = exportService;
            _targetService = targetService;
            _applicationNavigation = applicationNavigation;
            _uiPreferences = uiPreferences ?? throw new ArgumentNullException(nameof(uiPreferences));
            ((INotifyPropertyChanged)_uiPreferences).PropertyChanged += UiPreferencesOnPropertyChanged;

            LoadDataCommand = new AsyncRelayCommand(_ => LoadDataAsync(null));
            RefreshCommand = new AsyncRelayCommand(_ => RefreshDataAsync(null));
            ViewDetailedStatisticsCommand = new RelayCommand(_ => ViewDetailedStatistics());
            GenerateReportCommand = new AsyncRelayCommand(GenerateReportAsync);
            ExportDataCommand = new AsyncRelayCommand(ExportDataAsync);
            OpenSettingsCommand = new RelayCommand(_ => OpenSettings());
            NavigateToStatisticsCommand = new RelayCommand(_ => _applicationNavigation.NavigateToView("StatisticsView"));
            OpenAlertVehicleCommand = new RelayCommand<DashboardAlert>(OpenAlertVehicle);
            ApplyDashboardFilterCommand = new AsyncRelayCommand(_ => LoadDataAsync(null));
            ResetDashboardFilterCommand = new AsyncRelayCommand(ResetDashboardFilterAsync);

            // Initialiser avec des données vides pour éviter les erreurs de binding
            InitializeEmptyData();

            // Charger les données au démarrage (de façon asynchrone et sécurisée)
            // Utiliser Dispatcher pour s'assurer que la vue est chargée
            try
            {
                var dispatcher = System.Windows.Application.Current?.Dispatcher;
                if (dispatcher != null && !dispatcher.CheckAccess())
                {
                    dispatcher.BeginInvoke(new Action(async () =>
                    {
                        try
                        {
                            await Task.Delay(200); // Petit délai pour que la vue soit complètement chargée
                            await LoadDataAsync(null);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement initial: {ex.Message}");
                            System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                            InitializeEmptyData();
                        }
                    }), System.Windows.Threading.DispatcherPriority.Background);
                }
                else
                {
                    // Si on est déjà dans le thread UI, charger directement sans Task.Run
                    // pour éviter les exceptions cross-thread lors des mises à jour UI
                    _ = Application.Current.Dispatcher.InvokeAsync(async () =>
                    {
                        try
                        {
                            await Task.Delay(200);
                            await LoadDataAsync(null);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement initial: {ex.Message}");
                            InitializeEmptyData();
                        }
                    }, System.Windows.Threading.DispatcherPriority.Background);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors de l'initialisation du chargement: {ex.Message}");
            }
        }

        private void UiPreferencesOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(UiPreferencesService.AdvancedUiMode))
                OnPropertyChanged(nameof(ShowAdvancedUiShortcuts));
        }

        /// <summary>Raccourcis vers statistiques détaillées (masqués en interface simple).</summary>
        public bool ShowAdvancedUiShortcuts => _uiPreferences.AdvancedUiMode;

        public void Dispose()
        {
            ((INotifyPropertyChanged)_uiPreferences).PropertyChanged -= UiPreferencesOnPropertyChanged;
        }

        #region Propriétés des indicateurs clés

        public int TotalVehicles
        {
            get => _totalVehicles;
            set => SetProperty(ref _totalVehicles, value);
        }

        public int ActiveVehicles
        {
            get => _activeVehicles;
            set => SetProperty(ref _activeVehicles, value);
        }

        public int VehiclesInMaintenance
        {
            get => _vehiclesInMaintenance;
            set => SetProperty(ref _vehiclesInMaintenance, value);
        }

        public int TotalFuelRecords
        {
            get => _totalFuelRecords;
            set => SetProperty(ref _totalFuelRecords, value);
        }

        public decimal TotalFuelCost
        {
            get => _totalFuelCost;
            set => SetProperty(ref _totalFuelCost, value);
        }

        public decimal AverageFuelConsumption
        {
            get => _averageFuelConsumption;
            set => SetProperty(ref _averageFuelConsumption, value);
        }

        public decimal MonthlyFuelCost
        {
            get => _monthlyFuelCost;
            set => SetProperty(ref _monthlyFuelCost, value);
        }

        public decimal TotalMaintenanceCost
        {
            get => _totalMaintenanceCost;
            set => SetProperty(ref _totalMaintenanceCost, value);
        }

        public decimal MonthlyMaintenanceCost
        {
            get => _monthlyMaintenanceCost;
            set => SetProperty(ref _monthlyMaintenanceCost, value);
        }

        #endregion

        #region Collections pour les données

        public ObservableCollection<Vehicle> Vehicles
        {
            get => _vehicles;
            set => SetProperty(ref _vehicles, value);
        }

        public ObservableCollection<VehicleStatistics> TopVehiclesByConsumption
        {
            get => _topVehiclesByConsumption;
            set => SetProperty(ref _topVehiclesByConsumption, value);
        }

        public ObservableCollection<VehicleStatistics> TopVehiclesByCost
        {
            get => _topVehiclesByCost;
            set => SetProperty(ref _topVehiclesByCost, value);
        }

        public ObservableCollection<RecentMovement> RecentMovements
        {
            get => _recentMovements;
            set => SetProperty(ref _recentMovements, value);
        }

        public ObservableCollection<DashboardAlert> Alerts
        {
            get => _alerts;
            set => SetProperty(ref _alerts, value);
        }

        public ObservableCollection<MonthlyStatistics> MonthlyTrends
        {
            get => _monthlyTrends;
            set => SetProperty(ref _monthlyTrends, value);
        }

        public ObservableCollection<VehicleTypeStatistics> VehicleTypeStats
        {
            get => _vehicleTypeStats;
            set => SetProperty(ref _vehicleTypeStats, value);
        }

        public ObservableCollection<FuelTypeStatistics> FuelTypeStats
        {
            get => _fuelTypeStats;
            set => SetProperty(ref _fuelTypeStats, value);
        }

        public ObservableCollection<TimeSeriesData> ConsumptionTrend
        {
            get => _consumptionTrend;
            set => SetProperty(ref _consumptionTrend, value);
        }

        public ObservableCollection<TimeSeriesData> CostTrend
        {
            get => _costTrend;
            set => SetProperty(ref _costTrend, value);
        }

        // Séries exposées pour LiveCharts
        public IEnumerable<ISeries> ConsumptionSeries
        {
            get => _consumptionSeries;
            set => SetProperty(ref _consumptionSeries, value);
        }

        public IEnumerable<ISeries> CostSeries
        {
            get => _costSeries;
            set => SetProperty(ref _costSeries, value);
        }

        public IEnumerable<ISeries> MonthlyTrendsSeries
        {
            get => _monthlyTrendsSeries;
            set => SetProperty(ref _monthlyTrendsSeries, value);
        }

        public string[] TrendLabels
        {
            get => _trendLabels;
            set => SetProperty(ref _trendLabels, value);
        }

        /// <summary>Donut — répartition du parc par type de véhicule (effectifs).</summary>
        public IEnumerable<ISeries> FleetMixPieSeries
        {
            get => _fleetMixPieSeries;
            set => SetProperty(ref _fleetMixPieSeries, value);
        }

        public IEnumerable<ISeries> SparkVehiclesSeries
        {
            get => _sparkVehiclesSeries;
            set => SetProperty(ref _sparkVehiclesSeries, value);
        }

        public IEnumerable<ISeries> SparkFuelSeries
        {
            get => _sparkFuelSeries;
            set => SetProperty(ref _sparkFuelSeries, value);
        }

        public IEnumerable<ISeries> SparkConsumptionSeries
        {
            get => _sparkConsumptionSeries;
            set => SetProperty(ref _sparkConsumptionSeries, value);
        }

        public IEnumerable<ISeries> SparkCostSeries
        {
            get => _sparkCostSeries;
            set => SetProperty(ref _sparkCostSeries, value);
        }

        /// <summary>Colonnes (carburant) + courbe (total) — vue d’ensemble mensuelle.</summary>
        public IEnumerable<ISeries> OverviewComboSeries
        {
            get => _overviewComboSeries;
            set => SetProperty(ref _overviewComboSeries, value);
        }

        public IEnumerable<Axis> OverviewXAxes
        {
            get => _overviewXAxes;
            set => SetProperty(ref _overviewXAxes, value);
        }

        public IEnumerable<Axis> OverviewYAxes
        {
            get => _overviewYAxes;
            set => SetProperty(ref _overviewYAxes, value);
        }

        /// <summary>Axes masqués pour les mini-graphiques KPI (sparklines).</summary>
        public IEnumerable<Axis> SparkXAxes => HiddenSparkAxes;

        public IEnumerable<Axis> SparkYAxes => HiddenSparkAxes;

        /// <summary>Axes période — tendance consommation (grille + typo Inter / taille 11).</summary>
        public IEnumerable<Axis> ConsumptionChartXAxes
        {
            get => _consumptionChartXAxes;
            set => SetProperty(ref _consumptionChartXAxes, value);
        }

        public IEnumerable<Axis> ConsumptionChartYAxes
        {
            get => _consumptionChartYAxes;
            set => SetProperty(ref _consumptionChartYAxes, value);
        }

        /// <summary>Axes période — tendance coûts.</summary>
        public IEnumerable<Axis> CostChartXAxes
        {
            get => _costChartXAxes;
            set => SetProperty(ref _costChartXAxes, value);
        }

        public IEnumerable<Axis> CostChartYAxes
        {
            get => _costChartYAxes;
            set => SetProperty(ref _costChartYAxes, value);
        }

        // Propriétés pour les statistiques annuelles
        public decimal YearlyFuelTotal
        {
            get => _yearlyFuelTotal;
            set => SetProperty(ref _yearlyFuelTotal, value);
        }

        public decimal YearlyMaintenanceTotal
        {
            get => _yearlyMaintenanceTotal;
            set => SetProperty(ref _yearlyMaintenanceTotal, value);
        }

        public decimal YearlyOperatingCost
        {
            get => _yearlyOperatingCost;
            set => SetProperty(ref _yearlyOperatingCost, value);
        }

        public decimal MonthlyAverageCost
        {
            get => _monthlyAverageCost;
            set => SetProperty(ref _monthlyAverageCost, value);
        }

        #endregion

        #region Propriétés d'état

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string LastUpdated
        {
            get => _lastUpdated;
            set => SetProperty(ref _lastUpdated, value);
        }

        public DateTime? StartDate
        {
            get => _startDate;
            set => SetProperty(ref _startDate, value);
        }

        public DateTime? EndDate
        {
            get => _endDate;
            set => SetProperty(ref _endDate, value);
        }

        public int AlertCount => Alerts?.Count ?? 0;
        public int CriticalAlerts => Alerts?.Count(a => a.Priority == AlertPriority.Critical) ?? 0;
        public int HighPriorityAlerts => Alerts?.Count(a => a.Priority == AlertPriority.High) ?? 0;

        // Propriétés calculées pour les pourcentages et ratios
        public decimal ActiveVehiclePercentage => TotalVehicles > 0 ? (decimal)ActiveVehicles / TotalVehicles * 100 : 0;
        public decimal MaintenanceVehiclePercentage => TotalVehicles > 0 ? (decimal)VehiclesInMaintenance / TotalVehicles * 100 : 0;
        public decimal TotalMonthlyCost => MonthlyFuelCost + MonthlyMaintenanceCost;
        public decimal FuelToMaintenanceRatio => TotalMaintenanceCost > 0 ? TotalFuelCost / TotalMaintenanceCost : 0;

        #endregion

        #region Commandes

        public ICommand LoadDataCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ViewDetailedStatisticsCommand { get; }
        public ICommand GenerateReportCommand { get; }
        public ICommand ExportDataCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand NavigateToStatisticsCommand { get; }
        public ICommand OpenAlertVehicleCommand { get; }
        public ICommand ApplyDashboardFilterCommand { get; }
        public ICommand ResetDashboardFilterCommand { get; }

        public string ObjectivesSummary
        {
            get => _objectivesSummary;
            set => SetProperty(ref _objectivesSummary, value);
        }

        public string ComplianceScoreLabel
        {
            get => _complianceScoreLabel;
            set => SetProperty(ref _complianceScoreLabel, value);
        }

        public bool HasAlerts => Alerts != null && Alerts.Count > 0;

        #endregion

        #region Méthodes de chargement des données

        private async Task LoadDataAsync(object? parameter)
        {
            if (IsLoading) return;

            try
            {
                IsLoading = true;
                System.Diagnostics.Debug.WriteLine("Chargement des données du dashboard...");

                // Obtenir toutes les données du dashboard en une seule fois
                var dashboardData = await _statisticsService.GetDashboardDataAsync();

                // Vérifier que dashboardData n'est pas null
                if (dashboardData == null)
                {
                    System.Diagnostics.Debug.WriteLine("dashboardData est null, initialisation avec des valeurs par défaut");
                    InitializeEmptyData();
                    LastUpdated = "Erreur de chargement";
                    return;
                }

                // Mettre à jour les indicateurs clés (avec vérification de nullité)
                if (dashboardData.FleetStats != null)
                {
                    UpdateFleetStatistics(dashboardData.FleetStats);
                }

                // Charger les véhicules
                try
                {
                    var vehicles = await _vehicleService.GetAllVehiclesAsync();
                    Vehicles = vehicles != null ? new ObservableCollection<Vehicle>(vehicles) : new ObservableCollection<Vehicle>();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement des véhicules: {ex.Message}");
                    Vehicles = new ObservableCollection<Vehicle>();
                }

                // Mettre à jour les collections (avec vérification de nullité)
                TopVehiclesByConsumption = dashboardData.TopVehiclesByConsumption != null 
                    ? new ObservableCollection<VehicleStatistics>(dashboardData.TopVehiclesByConsumption) 
                    : new ObservableCollection<VehicleStatistics>();
                
                TopVehiclesByCost = dashboardData.TopVehiclesByCost != null 
                    ? new ObservableCollection<VehicleStatistics>(dashboardData.TopVehiclesByCost) 
                    : new ObservableCollection<VehicleStatistics>();
                
                MonthlyTrends = dashboardData.MonthlyTrends != null 
                    ? new ObservableCollection<MonthlyStatistics>(dashboardData.MonthlyTrends) 
                    : new ObservableCollection<MonthlyStatistics>();
                
                VehicleTypeStats = dashboardData.TypeBreakdown != null 
                    ? new ObservableCollection<VehicleTypeStatistics>(dashboardData.TypeBreakdown) 
                    : new ObservableCollection<VehicleTypeStatistics>();
                
                FuelTypeStats = dashboardData.FuelBreakdown != null 
                    ? new ObservableCollection<FuelTypeStatistics>(dashboardData.FuelBreakdown) 
                    : new ObservableCollection<FuelTypeStatistics>();
                
                Alerts = dashboardData.Alerts != null 
                    ? new ObservableCollection<DashboardAlert>(dashboardData.Alerts) 
                    : new ObservableCollection<DashboardAlert>();
                
                var rangeStart = StartDate ?? DateTime.Now.AddDays(-7);
                var rangeEnd = EndDate ?? DateTime.Now;
                var consumptionTrendRange = await _statisticsService.GetConsumptionTrendForRangeAsync(rangeStart, rangeEnd);
                var costTrendRange = await _statisticsService.GetCostTrendForRangeAsync(rangeStart, rangeEnd);
                ConsumptionTrend = new ObservableCollection<TimeSeriesData>(consumptionTrendRange);
                CostTrend = new ObservableCollection<TimeSeriesData>(costTrendRange);

                await LoadObjectivesSummaryAsync();

                // Préparer les séries et labels pour LiveCharts (pour affichage rapide)
                try
                {
                    if (ConsumptionTrend != null && ConsumptionTrend.Any())
                    {
                        TrendLabels = ConsumptionTrend.Select(t => t.Date.ToString("dd/MM")).ToArray();
                        var consumptionValues = ConsumptionTrend.Select(t => (double)t.Value).ToArray();
                        ConsumptionSeries = new ISeries[]
                        {
                            new LineSeries<double>
                            {
                                Values = consumptionValues,
                                Name = "Consommation",
                                Stroke = new SolidColorPaint(PrimarySk, 2.5f),
                                GeometrySize = 4,
                                Fill = new SolidColorPaint(new SKColor(0, 72, 141, 28)),
                                YToolTipLabelFormatter = point => 
                                {
                                    var label = TrendLabels.ElementAtOrDefault((int)point.Index) ?? "N/A";
                                    return $"{label}: {point.Coordinate.PrimaryValue:F2} L/100km";
                                }
                            }
                        };
                    }
                    else
                    {
                        TrendLabels = Array.Empty<string>();
                        ConsumptionSeries = new ISeries[]
                        {
                            new LineSeries<double> { Values = new double[] { }, Name = "Consommation" }
                        };
                    }

                    if (CostTrend != null && CostTrend.Any())
                    {
                        var costValues = CostTrend.Select(t => (double)t.Value).ToArray();
                        CostSeries = new ISeries[]
                        {
                            new ColumnSeries<double>
                            {
                                Values = costValues,
                                Name = "Coûts",
                                Fill = new SolidColorPaint(SKColors.Orange),
                                Stroke = new SolidColorPaint(SKColors.DarkOrange, 1),
                                YToolTipLabelFormatter = point => 
                                {
                                    var label = TrendLabels?.ElementAtOrDefault((int)point.Index) ?? "N/A";
                                    return $"{label}: {point.Coordinate.PrimaryValue:C0}";
                                }
                            }
                        };
                    }
                    else
                    {
                        CostSeries = new ISeries[]
                        {
                            new ColumnSeries<double> { Values = new double[] { }, Name = "Coûts" }
                        };
                    }

                    // Créer les séries pour l'évolution mensuelle (12 mois)
                    if (MonthlyTrends != null && MonthlyTrends.Any())
                    {
                        var fuelCostValues = MonthlyTrends.Select(m => (double)m.FuelCost).ToArray();
                        var maintenanceCostValues = MonthlyTrends.Select(m => (double)m.MaintenanceCost).ToArray();
                        var monthLabels = MonthlyTrends.Select(m => new DateTime(m.Year, m.Month, 1).ToString("MMM yyyy")).ToArray();

                        MonthlyTrendsSeries = new ISeries[]
                        {
                            new ColumnSeries<double>
                            {
                                Values = fuelCostValues,
                                Name = "Carburant",
                                Fill = new SolidColorPaint(new SKColor(76, 175, 80)),
                                Stroke = new SolidColorPaint(new SKColor(56, 142, 60), 1),
                                YToolTipLabelFormatter = point => 
                                {
                                    var label = monthLabels.ElementAtOrDefault((int)point.Index) ?? "N/A";
                                    return $"{label}: {point.Coordinate.PrimaryValue:C0}";
                                }
                            },
                            new ColumnSeries<double>
                            {
                                Values = maintenanceCostValues,
                                Name = "Maintenance",
                                Fill = new SolidColorPaint(new SKColor(255, 152, 0)),
                                Stroke = new SolidColorPaint(new SKColor(245, 124, 0), 1),
                                YToolTipLabelFormatter = point => 
                                {
                                    var label = monthLabels.ElementAtOrDefault((int)point.Index) ?? "N/A";
                                    return $"{label}: {point.Coordinate.PrimaryValue:C0}";
                                }
                            }
                        };

                        // Calculer les totaux annuels
                        YearlyFuelTotal = MonthlyTrends.Sum(m => m.FuelCost);
                        YearlyMaintenanceTotal = MonthlyTrends.Sum(m => m.MaintenanceCost);
                        YearlyOperatingCost = YearlyFuelTotal + YearlyMaintenanceTotal;
                        MonthlyAverageCost = MonthlyTrends.Count > 0 ? YearlyOperatingCost / MonthlyTrends.Count : 0;
                    }
                    else
                    {
                        MonthlyTrendsSeries = new ISeries[]
                        {
                            new ColumnSeries<double> { Values = new double[] { }, Name = "Carburant" },
                            new ColumnSeries<double> { Values = new double[] { }, Name = "Maintenance" }
                        };
                        YearlyFuelTotal = 0;
                        YearlyMaintenanceTotal = 0;
                        YearlyOperatingCost = 0;
                        MonthlyAverageCost = 0;
                    }

                    var costLabels = CostTrend != null && CostTrend.Any()
                        ? CostTrend.Select(t => t.Date.ToString("dd/MM")).ToArray()
                        : TrendLabels ?? Array.Empty<string>();
                    ConsumptionChartXAxes = new[] { CreateFleetChartXAxis(TrendLabels ?? Array.Empty<string>()) };
                    ConsumptionChartYAxes = new[] { CreateFleetChartYAxisConsumption() };
                    CostChartXAxes = new[] { CreateFleetChartXAxis(costLabels) };
                    CostChartYAxes = new[] { CreateFleetChartYAxisCurrency() };
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur lors de la préparation des graphiques: {ex.Message}");
                    System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                    
                    TrendLabels = Array.Empty<string>();
                    ConsumptionSeries = new ISeries[]
                    {
                        new LineSeries<double> { Values = new double[] { }, Name = "Consommation" }
                    };
                    CostSeries = new ISeries[]
                    {
                        new ColumnSeries<double> { Values = new double[] { }, Name = "Coûts" }
                    };
                    MonthlyTrendsSeries = new ISeries[]
                    {
                        new ColumnSeries<double> { Values = new double[] { }, Name = "Carburant" },
                        new ColumnSeries<double> { Values = new double[] { }, Name = "Maintenance" }
                    };
                    YearlyFuelTotal = 0;
                    YearlyMaintenanceTotal = 0;
                    YearlyOperatingCost = 0;
                    MonthlyAverageCost = 0;
                    ConsumptionChartXAxes = Array.Empty<Axis>();
                    ConsumptionChartYAxes = Array.Empty<Axis>();
                    CostChartXAxes = Array.Empty<Axis>();
                    CostChartYAxes = Array.Empty<Axis>();
                }

                RefreshFleetCommandVisuals();

                // Charger les mouvements récents séparément
                try
                {
                    var recentMovements = await _statisticsService.GetRecentMovementsAsync(10);
                    RecentMovements = recentMovements != null 
                        ? new ObservableCollection<RecentMovement>(recentMovements) 
                        : new ObservableCollection<RecentMovement>();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement des mouvements récents: {ex.Message}");
                    RecentMovements = new ObservableCollection<RecentMovement>();
                }

                // Calculer le nombre total de pleins (pour compatibilité avec l'ancienne interface)
                try
                {
                    TotalFuelRecords = await GetTotalFuelRecordsAsync();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur lors du calcul du nombre de pleins: {ex.Message}");
                    TotalFuelRecords = 0;
                }

                // Mettre à jour l'horodatage
                LastUpdated = $"{DateTime.Now:dd/MM/yyyy à HH:mm}";

                // Notifier les changements des propriétés calculées
                OnPropertyChanged(nameof(AlertCount));
                OnPropertyChanged(nameof(CriticalAlerts));
                OnPropertyChanged(nameof(HighPriorityAlerts));
                OnPropertyChanged(nameof(ActiveVehiclePercentage));
                OnPropertyChanged(nameof(MaintenanceVehiclePercentage));
                OnPropertyChanged(nameof(TotalMonthlyCost));
                OnPropertyChanged(nameof(FuelToMaintenanceRatio));

                System.Diagnostics.Debug.WriteLine($"Dashboard chargé: {TotalVehicles} véhicules, {ActiveVehicles} actifs, {AlertCount} alertes");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement du dashboard: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                
                // Initialiser avec des données vides pour éviter le crash
                InitializeEmptyData();
                
                // Afficher un message d'erreur mais ne pas bloquer l'application
                System.Windows.MessageBox.Show(
                    $"Erreur lors du chargement des données du tableau de bord:\n\n{ex.Message}\n\nL'application continue avec des données vides.",
                    "Erreur",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void InitializeEmptyData()
        {
            System.Diagnostics.Debug.WriteLine("Initialisation avec des données vides...");
            
            // Réinitialiser toutes les collections
            Vehicles = new ObservableCollection<Vehicle>();
            TopVehiclesByConsumption = new ObservableCollection<VehicleStatistics>();
            TopVehiclesByCost = new ObservableCollection<VehicleStatistics>();
            MonthlyTrends = new ObservableCollection<MonthlyStatistics>();
            VehicleTypeStats = new ObservableCollection<VehicleTypeStatistics>();
            FuelTypeStats = new ObservableCollection<FuelTypeStatistics>();
            Alerts = new ObservableCollection<DashboardAlert>();
            ConsumptionTrend = new ObservableCollection<TimeSeriesData>();
            CostTrend = new ObservableCollection<TimeSeriesData>();
            RecentMovements = new ObservableCollection<RecentMovement>();

            // Réinitialiser les indicateurs
            TotalVehicles = 0;
            ActiveVehicles = 0;
            VehiclesInMaintenance = 0;
            TotalFuelRecords = 0;
            TotalFuelCost = 0;
            AverageFuelConsumption = 0;
            MonthlyFuelCost = 0;
            TotalMaintenanceCost = 0;
            MonthlyMaintenanceCost = 0;

            // Réinitialiser les graphiques
            TrendLabels = Array.Empty<string>();
            ConsumptionSeries = new ISeries[]
            {
                new LineSeries<double> { Values = new double[] { }, Name = "Consommation" }
            };
            CostSeries = new ISeries[]
            {
                new ColumnSeries<double> { Values = new double[] { }, Name = "Coûts" }
            };
            MonthlyTrendsSeries = new ISeries[]
            {
                new ColumnSeries<double> { Values = new double[] { }, Name = "Carburant" },
                new ColumnSeries<double> { Values = new double[] { }, Name = "Maintenance" }
            };
            ConsumptionChartXAxes = Array.Empty<Axis>();
            ConsumptionChartYAxes = Array.Empty<Axis>();
            CostChartXAxes = Array.Empty<Axis>();
            CostChartYAxes = Array.Empty<Axis>();

            LastUpdated = "Données non disponibles";
            ObjectivesSummary = string.Empty;
            ComplianceScoreLabel = "—";

            // Notifier les changements
            OnPropertyChanged(nameof(AlertCount));
            OnPropertyChanged(nameof(CriticalAlerts));
            OnPropertyChanged(nameof(HighPriorityAlerts));
            OnPropertyChanged(nameof(ActiveVehiclePercentage));
            OnPropertyChanged(nameof(MaintenanceVehiclePercentage));
            OnPropertyChanged(nameof(TotalMonthlyCost));
            OnPropertyChanged(nameof(FuelToMaintenanceRatio));
            OnPropertyChanged(nameof(HasAlerts));

            ResetFleetCommandVisuals();
        }

        private static readonly SKColor PrimarySk = new SKColor(0, 72, 141);

        private static readonly Axis[] HiddenSparkAxes =
        {
            new Axis { IsVisible = false }
        };

        private static readonly SKColor FleetAxisLabelColor = new SKColor(100, 116, 139);
        private static readonly SKColor FleetGridLineColor = new SKColor(226, 232, 240, 160);

        /// <summary>Axe X avec grille verticale discrète (DESIGN.md — pas de bordure dure, grille légère).</summary>
        private static Axis CreateFleetChartXAxis(string[] labels)
        {
            return new Axis
            {
                Labels = labels,
                LabelsPaint = new SolidColorPaint(FleetAxisLabelColor),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(FleetGridLineColor),
                ShowSeparatorLines = true,
                MinStep = 1
            };
        }

        private static Axis CreateFleetChartYAxisConsumption()
        {
            var ci = CultureInfo.GetCultureInfo("fr-FR");
            return new Axis
            {
                Labeler = v => $"{((double)v).ToString("F1", ci)}",
                LabelsPaint = new SolidColorPaint(FleetAxisLabelColor),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(FleetGridLineColor),
                ShowSeparatorLines = true
            };
        }

        private static Axis CreateFleetChartYAxisCurrency()
        {
            var ci = CultureInfo.GetCultureInfo("fr-FR");
            return new Axis
            {
                Labeler = v => ((double)v).ToString("N0", ci),
                LabelsPaint = new SolidColorPaint(FleetAxisLabelColor),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(FleetGridLineColor),
                ShowSeparatorLines = true
            };
        }

        private void RefreshFleetCommandVisuals()
        {
            UpdateFleetMixPie();
            UpdateSparklines();
            UpdateOverviewCombo();
        }

        private void ResetFleetCommandVisuals()
        {
            FleetMixPieSeries = new ISeries[]
            {
                new PieSeries<double>
                {
                    Values = new[] { 1.0 },
                    Name = "—",
                    InnerRadius = 55,
                    Fill = new SolidColorPaint(new SKColor(226, 232, 240))
                }
            };
            SparkVehiclesSeries = BuildSparkline(Array.Empty<double>(), PrimarySk);
            SparkFuelSeries = BuildSparkline(Array.Empty<double>(), PrimarySk);
            SparkConsumptionSeries = BuildSparkline(Array.Empty<double>(), PrimarySk);
            SparkCostSeries = BuildSparkline(Array.Empty<double>(), PrimarySk);
            OverviewComboSeries = Array.Empty<ISeries>();
            OverviewXAxes = new Axis[] { new Axis { Labels = Array.Empty<string>() } };
            OverviewYAxes = new Axis[] { new Axis() };
            ConsumptionChartXAxes = Array.Empty<Axis>();
            ConsumptionChartYAxes = Array.Empty<Axis>();
            CostChartXAxes = Array.Empty<Axis>();
            CostChartYAxes = Array.Empty<Axis>();
        }

        private void UpdateFleetMixPie()
        {
            var stats = VehicleTypeStats?.Where(s => s.Count > 0).OrderByDescending(s => s.Count).ToList()
                        ?? new List<VehicleTypeStatistics>();
            var palette = new[]
            {
                new SKColor(0, 72, 141),
                new SKColor(0, 95, 184),
                new SKColor(56, 189, 248),
                new SKColor(147, 197, 253),
                new SKColor(186, 230, 253),
            };
            if (stats.Count == 0)
            {
                FleetMixPieSeries = new ISeries[]
                {
                    new PieSeries<double>
                    {
                        Values = new[] { 1.0 },
                        Name = "Aucune donnée",
                        InnerRadius = 60,
                        Fill = new SolidColorPaint(new SKColor(226, 232, 240))
                    }
                };
                return;
            }

            FleetMixPieSeries = stats.Select((t, i) => new PieSeries<double>
            {
                Values = new[] { (double)t.Count },
                Name = string.IsNullOrWhiteSpace(t.VehicleType) ? "—" : t.VehicleType,
                InnerRadius = 65,
                Fill = new SolidColorPaint(palette[i % palette.Length]),
            }).ToArray();
        }

        private void UpdateSparklines()
        {
            var con = ConsumptionTrend?.Select(t => (double)t.Value).ToArray() ?? Array.Empty<double>();
            var cost = CostTrend?.Select(t => (double)t.Value).ToArray() ?? Array.Empty<double>();
            SparkConsumptionSeries = BuildSparkline(con, PrimarySk);
            SparkCostSeries = BuildSparkline(cost, new SKColor(217, 119, 6));

            var fuelSpark = MonthlyTrends is { Count: > 0 }
                ? MonthlyTrends.TakeLast(7).Select(m => (double)m.FuelCost).ToArray()
                : cost;
            SparkFuelSeries = BuildSparkline(fuelSpark, new SKColor(5, 120, 87));

            var vSpark = Enumerable.Repeat((double)Math.Max(ActiveVehicles, 0), 7).ToArray();
            SparkVehiclesSeries = BuildSparkline(vSpark, new SKColor(79, 70, 229));
        }

        private static IEnumerable<ISeries> BuildSparkline(IReadOnlyList<double> values, SKColor stroke)
        {
            var v = NormalizeSparkPoints(values, 7);
            return new ISeries[]
            {
                new LineSeries<double>
                {
                    Values = v,
                    Stroke = new SolidColorPaint(stroke, 2),
                    Fill = null,
                    GeometrySize = 0,
                    LineSmoothness = 0.55
                }
            };
        }

        private static double[] NormalizeSparkPoints(IReadOnlyList<double> src, int count)
        {
            if (src == null || src.Count == 0)
                return Enumerable.Repeat(0.0, count).ToArray();
            if (src.Count >= count)
            {
                var skip = src.Count - count;
                return src.Skip(skip).ToArray();
            }

            var pad = count - src.Count;
            var first = src[0];
            return Enumerable.Repeat(first, pad).Concat(src).ToArray();
        }

        private void UpdateOverviewCombo()
        {
            if (MonthlyTrends == null || !MonthlyTrends.Any())
            {
                OverviewComboSeries = Array.Empty<ISeries>();
                OverviewXAxes = new Axis[] { new Axis { Labels = Array.Empty<string>() } };
                OverviewYAxes = new Axis[] { new Axis() };
                return;
            }

            var ci = CultureInfo.GetCultureInfo("fr-FR");
            var monthLabels = MonthlyTrends.Select(m => new DateTime(m.Year, m.Month, 1).ToString("MMM yy", ci)).ToArray();
            var fuelVals = MonthlyTrends.Select(m => (double)m.FuelCost).ToArray();
            var totalVals = MonthlyTrends.Select(m => (double)(m.FuelCost + m.MaintenanceCost)).ToArray();
            var fillPrimary = new SolidColorPaint(new SKColor(0, 72, 141, 40));

            OverviewComboSeries = new ISeries[]
            {
                new ColumnSeries<double>
                {
                    Values = fuelVals,
                    Name = "Carburant",
                    Fill = new SolidColorPaint(new SKColor(214, 226, 248)),
                    YToolTipLabelFormatter = p => $"Carburant : {p.Coordinate.PrimaryValue:C0}"
                },
                new LineSeries<double>
                {
                    Values = totalVals,
                    Name = "Total charges",
                    Stroke = new SolidColorPaint(PrimarySk, 3),
                    Fill = fillPrimary,
                    GeometrySize = 5,
                    LineSmoothness = 0.35,
                    YToolTipLabelFormatter = p => $"Total : {p.Coordinate.PrimaryValue:C0}"
                }
            };

            OverviewXAxes = new Axis[]
            {
                new Axis
                {
                    Labels = monthLabels,
                    LabelsPaint = new SolidColorPaint(FleetAxisLabelColor),
                    TextSize = 11,
                    SeparatorsPaint = new SolidColorPaint(FleetGridLineColor),
                    ShowSeparatorLines = true,
                    MinStep = 1
                }
            };
            OverviewYAxes = new Axis[]
            {
                new Axis
                {
                    Labeler = v => ((double)v).ToString("N0", ci),
                    LabelsPaint = new SolidColorPaint(FleetAxisLabelColor),
                    TextSize = 11,
                    SeparatorsPaint = new SolidColorPaint(FleetGridLineColor),
                    ShowSeparatorLines = true
                }
            };
        }

        private async Task LoadObjectivesSummaryAsync()
        {
            try
            {
                var targets = await _targetService.GetAllTargetsAsync();
                if (targets == null || targets.Count == 0)
                {
                    ObjectivesSummary = "Aucun objectif défini (Statistiques → Objectifs).";
                    ComplianceScoreLabel = "—";
                    return;
                }

                var avgTargetConso = targets.Average(t => t.TargetConsumption);
                ObjectivesSummary =
                    $"{targets.Count} objectif(s) — conso cible moy. {avgTargetConso:F1} L/100km, budget max moy. {targets.Average(t => t.MaxMonthlyCost):F0} €/mois.";
                if (avgTargetConso > 0 && AverageFuelConsumption > 0)
                {
                    var ratio = AverageFuelConsumption / avgTargetConso;
                    ComplianceScoreLabel = ratio <= 1m
                        ? $"Flotte sous objectif ({ratio:P0} de la cible moyenne)"
                        : $"Flotte au-dessus de la cible ({ratio:P0} de la cible moyenne)";
                }
                else
                {
                    ComplianceScoreLabel = "Comparer après chargement des données.";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Objectifs dashboard: {ex.Message}");
                ObjectivesSummary = "Objectifs indisponibles.";
                ComplianceScoreLabel = "—";
            }
        }

        private void OpenAlertVehicle(DashboardAlert? alert)
        {
            if (alert == null || string.IsNullOrWhiteSpace(alert.VehicleRegistration))
                return;
            _applicationNavigation.NavigateToVehicleByRegistration(alert.VehicleRegistration);
        }

        private async Task ResetDashboardFilterAsync(object? _)
        {
            StartDate = DateTime.Now.AddDays(-7);
            EndDate = DateTime.Now;
            await LoadDataAsync(null);
        }

        private async Task RefreshDataAsync(object? parameter)
        {
            await LoadDataAsync(parameter);
        }

        private void UpdateFleetStatistics(FleetStatistics fleetStats)
        {
            TotalVehicles = fleetStats.TotalVehicles;
            ActiveVehicles = fleetStats.ActiveVehicles;
            VehiclesInMaintenance = fleetStats.VehiclesInMaintenance;
            TotalFuelCost = fleetStats.TotalFuelCost;
            AverageFuelConsumption = fleetStats.AverageFleetConsumption;
            MonthlyFuelCost = fleetStats.MonthlyFuelCost;
            TotalMaintenanceCost = fleetStats.TotalMaintenanceCost;
            MonthlyMaintenanceCost = fleetStats.MonthlyMaintenanceCost;
        }

        private async Task<int> GetTotalFuelRecordsAsync()
        {
            try
            {
                var fuelRecords = await _fuelService.GetAllFuelRecordsAsync();
                return fuelRecords.Count;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur calcul nombre de pleins: {ex.Message}");
                return 0;
            }
        }

        #endregion

        #region Méthodes utilitaires

        /// <summary>
        /// Obtient la couleur d'une alerte selon sa priorité
        /// </summary>
        public string GetAlertColor(AlertPriority priority)
        {
            return priority switch
            {
                AlertPriority.Critical => "#F44336",
                AlertPriority.High => "#FF9800",
                AlertPriority.Medium => "#FFC107",
                AlertPriority.Low => "#4CAF50",
                _ => "#9E9E9E"
            };
        }

        /// <summary>
        /// Obtient l'icône d'une alerte selon son type
        /// </summary>
        public string GetAlertIcon(AlertType type)
        {
            return type switch
            {
                AlertType.MaintenanceDue => "🔧",
                AlertType.InspectionExpired => "📋",
                AlertType.InsuranceExpired => "🛡️",
                AlertType.HighConsumption => "⛽",
                AlertType.CostThreshold => "💰",
                AlertType.VehicleInactive => "⚠️",
                _ => "ℹ️"
            };
        }

        /// <summary>
        /// Formate un montant en euros
        /// </summary>
        public string FormatCurrency(decimal amount)
        {
            return amount.ToString("C2");
        }

        /// <summary>
        /// Formate une consommation en L/100km
        /// </summary>
        public string FormatConsumption(decimal consumption)
        {
            return $"{consumption:F1} L/100km";
        }

        #region Nouvelles commandes Dashboard

        private void ViewDetailedStatistics()
        {
            try
            {
                // Créer et ouvrir la fenêtre de statistiques détaillées
                var viewModel = new DetailedStatisticsViewModel(_statisticsService, _exportService);
                var window = new FleetManager.Views.DetailedStatisticsWindow(viewModel);
                
                // Vérifier que MainWindow est visible avant de définir Owner
                var mainWindow = Application.Current.MainWindow;
                if (mainWindow != null && mainWindow.IsLoaded && mainWindow.IsVisible)
                {
                    window.Owner = mainWindow;
                    window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
                else
                {
                    window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                }
                
                window.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de l'ouverture des statistiques détaillées:\n{ex.Message}",
                    "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task GenerateReportAsync(object? parameter)
        {
            try
            {
                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Fichiers PDF (*.pdf)|*.pdf",
                    FileName = $"Dashboard_FleetManager_{DateTime.Now:yyyyMMdd}.pdf"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    var content = GenerateReportContent();
                    var (success, message) = _exportService.GeneratePdfReport(
                        "Rapport Tableau de Bord Fleet Manager",
                        content,
                        saveDialog.FileName);

                    if (success)
                    {
                        MessageBox.Show("Rapport PDF généré avec succès", "Succès",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show(message, "Erreur",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur: {ex.Message}", "Erreur", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task ExportDataAsync(object? parameter)
        {
            try
            {
                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Fichiers CSV (*.csv)|*.csv",
                    FileName = $"Dashboard_Export_{DateTime.Now:yyyyMMdd}.csv"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    // Exporter les statistiques simplifiées du top coûts (ou consommation)
                    var statsToExport = TopVehiclesByCost.Any() ? TopVehiclesByCost : TopVehiclesByConsumption;
                    // Utiliser directement la liste existante (les propriétés calculées sont en lecture seule)
                    var vehicleStatsList = statsToExport.ToList();

                    var exportResult = await _exportService.ExportStatisticsToCsvAsync(vehicleStatsList, saveDialog.FileName);
                    bool success = exportResult.Success;
                    string message = exportResult.Message;

                    if (success)
                    {
                        MessageBox.Show("Export CSV réussi", "Succès",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show(message, "Erreur",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur: {ex.Message}", "Erreur",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenSettings()
        {
            try
            {
                // Créer et ouvrir la fenêtre de configuration
                var viewModel = new SettingsViewModel();
                var window = new FleetManager.Views.SettingsWindow(viewModel);
                DialogOwnerHelper.SetDialogOwner(window);
                window.ShowDialog();
                
                // Après fermeture des paramètres, recharger les données si nécessaire
                // LoadDataAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de l'ouverture des paramètres:\n{ex.Message}",
                    "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GenerateReportContent()
        {
            var content = $"TABLEAU DE BORD FLEET MANAGER\n";
            content += $"Généré le: {DateTime.Now:dd/MM/yyyy HH:mm}\n\n";
            content += $"Véhicules: {TotalVehicles}\n";
            content += $"Actifs: {ActiveVehicles}\n";
            content += $"En maintenance: {VehiclesInMaintenance}\n";
            content += $"Coût carburant: {TotalFuelCost:C}\n";
            content += $"Maintenance: {TotalMaintenanceCost:C}\n";
            return content;
        }

        #endregion

        #endregion
    }
}
