using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace Ping9719.IoT.Demo.Views.Assistant;

public partial class CommRawPage : UserControl, IDisposable
{
    CommRawViewModel viewModel = new CommRawViewModel();

    public CommRawPage()
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Init();
    }

    private void Send_Click(object? sender, RoutedEventArgs e) => viewModel.Send();

    private void Periodic_Click(object? sender, RoutedEventArgs e) => viewModel.TogglePeriodic();

    public void Dispose() => viewModel.Dispose();
}