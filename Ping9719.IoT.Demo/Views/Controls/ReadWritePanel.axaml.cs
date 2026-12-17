using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.Controls;

public partial class ReadWritePanel : UserControl
{
    public ReadWritePanel()
    {
        InitializeComponent();
    }

    private ReadWriteViewModel VM => DataContext as ReadWriteViewModel;

    private async void Read_Click(object? sender, RoutedEventArgs e)
    {
        if (VM != null)
            await VM.ReadAsync();
    }

    private async void Write_Click(object? sender, RoutedEventArgs e)
    {
        if (VM != null)
            await VM.WriteAsync();
    }

    private void Periodic_Click(object? sender, RoutedEventArgs e)
    {
        if (VM == null)
            return;
        //ToggleButton 已切换 IsChecked，这里按当前状态执行
        if (VM.IsPeriodic)
            VM.StartPeriodic();
        else
            VM.StopPeriodic();
    }
}