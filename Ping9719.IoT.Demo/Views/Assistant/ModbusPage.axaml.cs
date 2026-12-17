using Avalonia.Controls;

namespace Ping9719.IoT.Demo.Views.Assistant;

public partial class ModbusPage : UserControl
{
    public ModbusPage()
    {
        InitializeComponent();
        var vm = new ProtocolDebugViewModel();
        DataContext = vm;
        vm.Init("proto-modbus",
            new[] { "modbus-tcp", "modbus-rtu", "modbus-ascii", "modbus-inovance" },
            "modbus-tcp");
    }
}