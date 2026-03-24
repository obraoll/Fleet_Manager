using System.Windows;
using FleetManager.ViewModels;

namespace FleetManager.Views
{
    public partial class TestFeaturesWindow : Window
    {
        public TestFeaturesWindow(TestFeaturesViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}

