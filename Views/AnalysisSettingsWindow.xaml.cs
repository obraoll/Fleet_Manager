using System.Windows;
using FleetManager.ViewModels;

namespace FleetManager.Views
{
    public partial class AnalysisSettingsWindow : Window
    {
        public AnalysisSettingsWindow(AnalysisSettingsViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
