using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;
using System.Collections.Generic;

namespace Ping9719.IoT.Demo;
public partial class HomeView : UserControlBase
{
    HomeViewModel viewModel = new HomeViewModel();
    bool isLoading = false;
    public HomeView()
    {
        InitializeComponent();

        this.DataContext = viewModel;
    }

    private void UserControl_Loaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (isLoading)
            return;

        if (Design.IsDesignMode)
            return;

        viewModel.LoadTask();

        isLoading = true;
    }
}