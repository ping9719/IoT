using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo;

public partial class HomeView : UserControl
{
    HomeViewModel viewModel = new HomeViewModel();

    public HomeView()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void UserControl_Loaded(object? sender, RoutedEventArgs e)
    {
        if (Design.IsDesignMode)
            return;
        viewModel.Init();
    }
}