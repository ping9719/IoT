using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.Acquisition;

public partial class AlarmPage : UserControl
{
    AlarmViewModel viewModel = new AlarmViewModel();

    public AlarmPage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Page_Loaded(object? sender, RoutedEventArgs e) => viewModel.Init();
}