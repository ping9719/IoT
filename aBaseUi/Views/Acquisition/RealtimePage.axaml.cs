using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace Ping9719.IoT.Demo.Views.Acquisition;

public partial class RealtimePage : UserControl, IDisposable
{
    RealtimeViewModel viewModel = new RealtimeViewModel();

    public RealtimePage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Page_Loaded(object? sender, RoutedEventArgs e) => viewModel.Init();

    public void Dispose() => viewModel.Dispose();
}