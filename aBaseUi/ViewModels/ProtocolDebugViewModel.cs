using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 协议调试页视图模型（Modbus合并页 / 各PLC页共用）
    /// </summary>
    public partial class ProtocolDebugViewModel : ViewModelBase
    {
        public ConnectionViewModel Conn { get; } = new ConnectionViewModel();
        public ReadWriteViewModel RW { get; } = new ReadWriteViewModel();

        /// <summary>
        /// 持久化Key
        /// </summary>
        public string ToolKey { get; private set; } = string.Empty;

        /// <summary>
        /// 协议选项（Modbus合并页有多个，PLC页只有一个）
        /// </summary>
        public List<ProtocolInfo> ProtocolOptions { get; private set; } = new List<ProtocolInfo>();

        /// <summary>
        /// 是否显示协议选择器
        /// </summary>
        public bool ShowProtocolSelector => ProtocolOptions.Count > 1;

        [ObservableProperty]
        public partial ProtocolInfo SelectedProtocol { get; set; }

        private DeviceConfig savedConfig;

        public void Init(string toolKey, string[] protocolKeys, string defaultKey)
        {
            ToolKey = toolKey;
            ProtocolOptions = protocolKeys.Select(DeviceFactory.GetProtocol).Where(o => o != null).ToList();
            OnPropertyChanged(nameof(ProtocolOptions));
            OnPropertyChanged(nameof(ShowProtocolSelector));

            //恢复上次参数
            savedConfig = null;
            try
            {
                if (LocalStatic.Config.Ui.LastDebugParams.TryGetValue(toolKey, out var json) && !string.IsNullOrEmpty(json))
                    savedConfig = JsonSerializer.Deserialize<DeviceConfig>(json);
            }
            catch { }

            var key = savedConfig?.ProtocolKey;
            SelectedProtocol = ProtocolOptions.FirstOrDefault(o => o.Key == key)
                               ?? ProtocolOptions.FirstOrDefault(o => o.Key == defaultKey)
                               ?? ProtocolOptions.First();

            Conn.SaveParams = c =>
            {
                try
                {
                    LocalStatic.Config.Ui.LastDebugParams[ToolKey] = JsonSerializer.Serialize(c);
                    LocalStatic.Config.Save();
                }
                catch { }
            };

            RW.Session = Conn.Session;
            RW.LogToken = toolKey;
        }

        partial void OnSelectedProtocolChanged(ProtocolInfo value)
        {
            if (value == null)
                return;

            Conn.Session.Reset();
            Conn.InitProtocol(value, ToolKey);

            //恢复上次参数（传输方式需被当前协议支持）
            if (savedConfig != null && value.Transports.Contains(savedConfig.TransportKey))
                Conn.FromConfig(savedConfig);

            RW.Session = Conn.Session;
            RW.AddressHelp = value.AddressHelp;
        }
    }
}