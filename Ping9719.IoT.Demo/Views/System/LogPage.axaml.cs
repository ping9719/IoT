using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.System;

public partial class LogPage : UserControl
{
    LogViewModel viewModel = new LogViewModel();

    public LogPage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Page_Loaded(object? sender, RoutedEventArgs e) => viewModel.Query();

    private void Filter_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            viewModel.PageIndex = 1;
            viewModel.Query();
            e.Handled = true;
        }
    }

    private void Query_Click(object? sender, RoutedEventArgs e)
    {
        viewModel.PageIndex = 1;
        viewModel.Query();
    }
}