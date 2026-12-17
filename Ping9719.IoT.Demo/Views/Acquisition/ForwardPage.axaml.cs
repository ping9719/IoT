using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.Acquisition;

public partial class ForwardPage : UserControl
{
    ForwardViewModel viewModel = new ForwardViewModel();

    public ForwardPage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Page_Loaded(object? sender, RoutedEventArgs e) => viewModel.Init();
}