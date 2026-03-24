using System.Windows;
using System.Windows.Input;
using FleetManager.ViewModels;

namespace FleetManager.Views
{
    public partial class GlobalSearchWindow : Window
    {
        private readonly GlobalSearchViewModel _vm;

        public GlobalSearchWindow(GlobalSearchViewModel vm)
        {
            InitializeComponent();
            _vm = vm;
            DataContext = vm;
            Loaded += (_, _) => _vm.SearchCommand.Execute(null);
        }

        private void Query_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                _vm.SearchCommand.Execute(null);
        }

        private void ResultsList_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ResultsList.SelectedItem == null)
                return;
            DialogResult = true;
            Close();
        }

        public string? SelectedRegistration =>
            ResultsList.SelectedItem is FleetManager.Models.Vehicle v ? v.RegistrationNumber : null;
    }
}
