using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Ping9719.IoT.Demo;

public partial class MainSimpWindow : Window
{
    MainViewModel viewModel = new MainViewModel();
    public MainSimpWindow()
    {
        InitializeComponent();
        this.DataContext = viewModel;
    }

    private void Window_Loaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (Design.IsDesignMode)
            return;

        viewModel.Init();
    }
}