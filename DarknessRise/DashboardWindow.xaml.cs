// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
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
