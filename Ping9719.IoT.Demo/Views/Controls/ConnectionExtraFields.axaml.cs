using Avalonia.Controls;
using Avalonia.Threading;

namespace Ping9719.IoT.Demo.Views.Controls;

public partial class ConnectionExtraFields : UserControl
{
    public ConnectionExtraFields()
    {
        InitializeComponent();
        Loaded += OnAttached;
        DataContextChanged += OnAttached;
    }

    private void OnAttached(object? sender, global::System.EventArgs e)
    {
        if (DataContext is ConnectionViewModel vm)
            Dispatcher.UIThread.Post(vm.NotifySelections, DispatcherPriority.Background);
    }

    private void Version_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { DataContext: ConnectionViewModel vm, SelectedItem: string v } && vm.PlcVersion != v)
            vm.PlcVersion = v;
    }

    private void Endian_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { DataContext: ConnectionViewModel vm, SelectedItem: string v } && vm.Endian != v)
            vm.Endian = v;
    }
}