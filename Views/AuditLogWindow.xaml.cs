using System.Windows;
using FleetManager.ViewModels;

namespace FleetManager.Views
{
    public partial class AuditLogWindow : Window
    {
        public AuditLogWindow(AuditLogViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
