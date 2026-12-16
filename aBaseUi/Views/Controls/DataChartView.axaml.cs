using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo;

public partial class DataChartView : UserControlBase
{
    DataChartViewModel viewModel = new DataChartViewModel();
    public DataChartView()
    {
        InitializeComponent();
        this.DataContext = viewModel;
    }

    private void load(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var a = viewModel.UpdataYear();
    }

}