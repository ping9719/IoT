using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.Acquisition;

public partial class DeviceManagePage : UserControl
{
    DeviceManageViewModel viewModel = new DeviceManageViewModel();

    public DeviceManagePage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private DeviceManageViewModel VM => DataContext as DeviceManageViewModel;

    private void Page_Loaded(object? sender, RoutedEventArgs e)
    {
        if (DataDb.IsEnabled)
            viewModel.UpdateList();
    }

    private void Protocol_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        //绑定更新顺序不确定：以控件当前选中值为准同步到对话框模型，再刷新字段显隐
        if (sender is ComboBox box && box.SelectedItem is string key && VM?.Dialog != null)
            VM.Dialog.ProtocolKey = key;
        VM?.RefreshFormFlags();
    }

    private void Transport_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox box && box.SelectedItem is string key && VM?.Dialog != null)
            VM.Dialog.TransportKey = key;
        VM?.RefreshFormFlags();
    }
}