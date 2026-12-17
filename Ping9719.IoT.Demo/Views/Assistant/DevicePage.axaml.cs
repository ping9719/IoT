using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace Ping9719.IoT.Demo.Views.Assistant;

public partial class DevicePage : UserControl, IDisposable
{
    DeviceDebugViewModel viewModel = new DeviceDebugViewModel();

    public DevicePage() : this("气密") { }

    public DevicePage(string category)
    {
        InitializeComponent();
        DataContext = viewModel;
        log.Token = "dev-" + category;
        viewModel.Init(category);
    }

    private void Reload_Click(object? sender, RoutedEventArgs e) => viewModel.LoadMethods();

    public void Dispose() => viewModel.Dispose();
}