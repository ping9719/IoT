using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo;

public partial class DataListWarnInfoView : UserControlBase
{
    DataListWarnInfoViewModel viewModel = new DataListWarnInfoViewModel();
    public DataListWarnInfoView()
    {
        InitializeComponent();
        this.DataContext = viewModel;
    }

    private void load(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        viewModel.Query();
    }
}