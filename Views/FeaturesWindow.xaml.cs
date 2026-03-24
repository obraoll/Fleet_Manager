using System.Windows;
using FleetManager.ViewModels;

namespace FleetManager.Views
{
    public partial class FeaturesWindow : Window
    {
        public FeaturesWindow(FeaturesViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}

