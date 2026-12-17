using Avalonia.Controls;

namespace Ping9719.IoT.Demo.Views.Assistant;

public partial class PlcPage : UserControl
{
    public PlcPage() : this("s7") { }

    public PlcPage(string protocolKey)
    {
        InitializeComponent();
        var vm = new ProtocolDebugViewModel();
        DataContext = vm;
        var toolKey = "proto-" + protocolKey;
        log.Token = toolKey;
        vm.Init(toolKey, new[] { protocolKey }, protocolKey);
    }
}