using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.Controls;

public partial class ConnectionPanel : UserControl
{
    public ConnectionPanel()
    {
        InitializeComponent();
    }

    private ConnectionViewModel VM => DataContext as ConnectionViewModel;

    private async void Connect_Click(object? sender, RoutedEventArgs e)
    {
        if (VM != null)
            await VM.Connect();
    }

    private void Disconnect_Click(object? sender, RoutedEventArgs e)
    {
        VM?.Disconnect();
    }

    private void Refresh_Click(object? sender, RoutedEventArgs e)
    {
        VM?.RefreshNames();
    }
}