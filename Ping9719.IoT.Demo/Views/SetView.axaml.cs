using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Ping9719.IoT.Demo;

public partial class SetView : UserControl
{
    SetViewModel viewModel = new SetViewModel();
    public SetView()
    {
        InitializeComponent();
        this.DataContext = viewModel;
    }

    private void UserControl_Loaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (Design.IsDesignMode)
            return;

        viewModel.Update();
    }
}