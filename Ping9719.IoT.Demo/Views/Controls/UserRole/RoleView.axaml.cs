using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo;

public partial class RoleView : UserControlBase
{
    RoleViewModel viewModel = new RoleViewModel();
    public RoleView()
    {
        InitializeComponent();
        if (!Design.IsDesignMode)
            viewModel.IsOpen = false;
        this.DataContext = viewModel;
    }

    private void load(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        viewModel.UpdateList();
    }
}