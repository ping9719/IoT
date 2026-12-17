using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.Acquisition;

public partial class StrategyPage : UserControl
{
    StrategyViewModel viewModel = new StrategyViewModel();

    public StrategyPage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Page_Loaded(object? sender, RoutedEventArgs e)
    {
        if (DataDb.IsEnabled)
            viewModel.UpdateList();
    }
}