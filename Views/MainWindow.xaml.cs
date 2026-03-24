using System.Windows;
using FleetManager.ViewModels;

namespace FleetManager.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Closed += (_, _) =>
            {
                if (DataContext is MainViewModel vm)
                {
                    vm.Dispose();
                }
            };
        }

    }
}