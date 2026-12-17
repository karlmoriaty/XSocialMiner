using System.Windows;

namespace DarknessRise;

public partial class DashboardWindow : Window
{
    public DashboardWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is ViewModels.DashboardViewModel vm)
            {
                await vm.InitializeAsync();
            }
        };
    }
}
