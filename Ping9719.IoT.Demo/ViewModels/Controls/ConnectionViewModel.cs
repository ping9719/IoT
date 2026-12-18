using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 统一连接控件的视图模型。由协议/设备描述符驱动字段显隐。
    /// </summary>
    public partial class ConnectionViewModel : ViewModelBase
    {
        /// <summary>
        /// 会话
        /// </summary>
        public DeviceSession Session { get; } = new DeviceSession();

        /// <summary>
        /// 协议信息（协议页设置；通信页/设备页为null）
        /// </summary>
        public ProtocolInfo Protocol { get; private set; }

        /// <summary>
        /// 设备信息（设备页设置）
        /// </summary>
        public DeviceInfo Device { get; private set; }

        /// <summary>
        /// 连接成功后保存参数（页面用于记忆到 JsConfig）
        /// </summary>
        public Action<DeviceConfig> SaveParams;

        #region 字段
        [ObservableProperty]
        public partial string TransportKey { get; set; } = "tcp";

        [ObservableProperty]
        public partial string Ip { get; set; } = "127.0.0.1";

        [ObservableProperty]
        public partial int Port { get; set; } = 502;

        [ObservableProperty]
        public partial int LocalPort { get; set; } = 0;

        [ObservableProperty]
        public partial string SerialPort { get; set; } = "COM1";

        [ObservableProperty]
        public partial int BaudRate { get; set; } = 9600;

        [ObservableProperty]
        public partial string Parity { get; set; } = "None";

        [ObservableProperty]
        public partial int DataBits { get; set; } = 8;

        [ObservableProperty]
        public partial string StopBits { get; set; } = "One";

        [ObservableProperty]
        public partial string DevicePath { get; set; } = string.Empty;

        [ObservableProperty]
        public partial byte Station { get; set; } = 1;

        [ObservableProperty]
        public partial byte Rack { get; set; } = 0;

        [ObservableProperty]
        public partial byte Slot { get; set; } = 0;

        [ObservableProperty]
        public partial string PlcVersion { get; set; } = "S7_1200";

        [ObservableProperty]
        public partial string Endian { get; set; } = "ABCD";

        [ObservableProperty]
        public partial int TimeOut { get; set; } = 3000;

        /// <summary>
        /// 连接方式：manual（手动）/ reconnect（自动重连）/ autoopen（自动打开）
        /// </summary>
        [ObservableProperty]
        public partial string ConnectionModeKey { get; set; } = "manual";

        [ObservableProperty]
        public partial bool IsBusy { get; set; }

        [ObservableProperty]
        public partial bool CanConnect { get; set; } = true;

        [ObservableProperty]
        public partial bool CanDisconnect { get; set; }
        #endregion

        public ConnectionViewModel()
        {
            Session.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(DeviceSession.State) || e.PropertyName == nameof(DeviceSession.IsOpen))
                    Avalonia.Threading.Dispatcher.UIThread.Post(RefreshState);
            };
            RefreshState();
        }

        partial void OnIsBusyChanged(bool value) => RefreshState();

        /// <summary>
        /// 同步连接/断开按钮可用状态
        /// </summary>
        private void RefreshState()
        {
            CanConnect = !IsBusy && Session.State == ConnectionState.Disconnected;
            CanDisconnect = !IsBusy && Session.State != ConnectionState.Disconnected;
        }

        #region 列表
        public List<string> TransportItems { get; private set; } = new List<string> { "tcp", "udp", "serial", "serial2", "hid", "ble" };
        public List<string> ConnectionModeItems { get; private set; } = new List<string> { "manual", "reconnect", "autoopen" };
        public List<string> ParityItems { get; private set; } = new List<string> { "None", "Odd", "Even", "Mark", "Space" };
        public List<string> StopBitsItems { get; private set; } = new List<string> { "One", "Two", "OnePointFive" };
        public List<string> EndianItems { get; private set; } = new List<string> { "ABCD", "BADC", "CDAB", "DCBA" };
        public List<string> VersionItems { get; private set; } = new List<string>();

        [ObservableProperty]
        public partial List<string> DeviceNames { get; set; } = new List<string>();
        #endregion

        #region 显隐
        [ObservableProperty]
        public partial bool ShowIp { get; set; } = true;
        [ObservableProperty]
        public partial bool ShowLocalPort { get; set; }
        [ObservableProperty]
        public partial bool ShowSerial { get; set; }
        [ObservableProperty]
        public partial bool ShowDevicePath { get; set; }
        [ObservableProperty]
        public partial bool ShowStation { get; set; }
        [ObservableProperty]
        public partial bool ShowRackSlot { get; set; }
        [ObservableProperty]
        public partial bool ShowVersion { get; set; }
        [ObservableProperty]
        public partial bool ShowEndian { get; set; }

        [ObservableProperty]
        public partial string DeviceLabel { get; set; } = Loc.T("设备");
        #endregion

        /// <summary>
        /// 初始化为协议模式
        /// </summary>
        public void InitProtocol(ProtocolInfo protocol, string logToken)
        {
            Protocol = protocol;
            Session.Kind = "protocol";
            Session.Key = protocol.Key;
            Session.LogToken = logToken;
            TransportItems = protocol.Transports.ToList();
            VersionItems = protocol.Versions.ToList();
            if (VersionItems.Any() && !VersionItems.Contains(PlcVersion))
                PlcVersion = VersionItems[0];
            TransportKey = TransportItems.Contains(TransportKey) ? TransportKey : TransportItems[0];
            ConnectionModeKey = "manual";
            Port = protocol.DefaultPort;
            if (protocol.Key == "modbus-inovance")
                Endian = "CDAB";
            OnPropertyChanged(nameof(TransportItems));
            OnPropertyChanged(nameof(VersionItems));
            UpdateFlags();
            RefreshNames();
            RefreshState();
        }

        /// <summary>
        /// 初始化为设备模式
        /// </summary>
        public void InitDevice(DeviceInfo device, string logToken)
        {
            Device = device;
            Session.Kind = "device";
            Session.Key = device.Key;
            Session.LogToken = logToken;
            TransportItems = device.Transports.ToList();
            TransportKey = device.DefaultTransport;
            ConnectionModeKey = "manual";
            if (device.DefaultPort > 0)
                Port = device.DefaultPort;
            if (device.Key == "mile")
            {
                Endian = "BADC";
                BaudRate = 9600;
            }
            else if (device.Key == "jbc")
            {
                BaudRate = 500000;
                Parity = "Even";
            }
            else if (device.Key == "cosmo")
            {
                BaudRate = 9600;
            }
            OnPropertyChanged(nameof(TransportItems));
            UpdateFlags();
            RefreshNames();
            RefreshState();
        }

        /// <summary>
        /// 初始化为纯传输模式（通用客户端页）
        /// </summary>
        public void InitTransport(string[] transports, string logToken)
        {
            Session.Kind = "transport";
            Session.LogToken = logToken;
            TransportItems = transports.ToList();
            TransportKey = TransportItems[0];
            ConnectionModeKey = "manual";
            Port = 8080;
            OnPropertyChanged(nameof(TransportItems));
            UpdateFlags();
            RefreshNames();
            RefreshState();
        }

        partial void OnTransportKeyChanged(string value)
        {
            Session.Key = Session.Kind == "transport" ? value : Session.Key;
            UpdateFlags();
            if (ShowDevicePath || ShowSerial)
                RefreshNames();
        }

        private void UpdateFlags()
        {
            ShowIp = TransportKey == "tcp" || TransportKey == "udp";
            ShowLocalPort = TransportKey == "udp";
            ShowSerial = TransportKey == "serial";
            ShowDevicePath = TransportKey == "serial2" || TransportKey == "hid" || TransportKey == "ble";
            DeviceLabel = TransportKey == "serial2" ? Loc.T("端口") : Loc.T("设备");

            if (Protocol != null)
            {
                ShowStation = Protocol.NeedStation;
                ShowRackSlot = Protocol.NeedRackSlot;
                ShowVersion = Protocol.Versions.Any();
                ShowEndian = Protocol.NeedEndian;
            }
            else if (Device != null)
            {
                ShowStation = Device.Key == "wanquan" || Device.Key == "mile";
                ShowEndian = Device.Key == "mile";
                ShowRackSlot = false;
                ShowVersion = false;
            }
            else
            {
                ShowStation = false;
                ShowRackSlot = false;
                ShowVersion = false;
                ShowEndian = false;
            }
        }

        /// <summary>
        /// 刷新下拉框选中项绑定（用于外部扩展控件首次加载时）
        /// </summary>
        public void NotifySelections()
        {
            OnPropertyChanged(nameof(PlcVersion));
            OnPropertyChanged(nameof(Endian));
        }

        /// <summary>
        /// 语言切换后刷新下拉列表与选中项显示（转换器按当前语言重新求值）
        /// </summary>
        public void NotifyLanguageChanged()
        {
            var t = TransportKey;
            var m = ConnectionModeKey;
            var p = Parity;
            var s = StopBits;
            var e = Endian;
            var v = PlcVersion;

            TransportItems = TransportItems.ToList();
            ConnectionModeItems = ConnectionModeItems.ToList();
            ParityItems = ParityItems.ToList();
            StopBitsItems = StopBitsItems.ToList();
            EndianItems = EndianItems.ToList();
            VersionItems = VersionItems.ToList();

            OnPropertyChanged(nameof(TransportItems));
            OnPropertyChanged(nameof(ConnectionModeItems));
            OnPropertyChanged(nameof(ParityItems));
            OnPropertyChanged(nameof(StopBitsItems));
            OnPropertyChanged(nameof(EndianItems));
            OnPropertyChanged(nameof(VersionItems));

            DeviceLabel = TransportKey == "serial2" ? Loc.T("端口") : Loc.T("设备");
            OnPropertyChanged(nameof(DeviceLabel));

            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (TransportKey != t) TransportKey = t;
                if (ConnectionModeKey != m) ConnectionModeKey = m;
                if (Parity != p) Parity = p;
                if (StopBits != s) StopBits = s;
                if (Endian != e) Endian = e;
                if (PlcVersion != v) PlcVersion = v;
                OnPropertyChanged(nameof(TransportKey));
                OnPropertyChanged(nameof(ConnectionModeKey));
                OnPropertyChanged(nameof(Parity));
                OnPropertyChanged(nameof(StopBits));
                OnPropertyChanged(nameof(Endian));
                OnPropertyChanged(nameof(PlcVersion));
            }, Avalonia.Threading.DispatcherPriority.Background);
        }

        /// <summary>
        /// 刷新串口/HID/蓝牙设备列表
        /// </summary>
        public void RefreshNames()
        {
            DeviceNames = DeviceFactory.GetDeviceNames(TransportKey).ToList();
            if (ShowSerial && DeviceNames.Any() && !DeviceNames.Contains(SerialPort))
                SerialPort = DeviceNames[0];
            if (ShowDevicePath && DeviceNames.Any() && !DeviceNames.Contains(DevicePath))
                DevicePath = DeviceNames[0];
        }

        /// <summary>
        /// 生成配置
        /// </summary>
        public DeviceConfig ToConfig()
        {
            return new DeviceConfig
            {
                Name = Session.Key,
                ProtocolKey = Protocol?.Key ?? Session.Key,
                TransportKey = TransportKey,
                Ip = Ip?.Trim() ?? "",
                Port = Port,
                LocalPort = LocalPort,
                SerialPort = SerialPort?.Trim() ?? "",
                BaudRate = BaudRate,
                Parity = Parity,
                DataBits = DataBits,
                StopBits = StopBits,
                DevicePath = DevicePath ?? "",
                Station = Station,
                Rack = Rack,
                Slot = Slot,
                PlcVersion = PlcVersion,
                Endian = Endian,
                TimeOut = TimeOut,
                ConnectionModeKey = ConnectionModeKey,
                AutoReconnect = ConnectionModeKey == "reconnect",
            };
        }

        /// <summary>
        /// 应用配置
        /// </summary>
        public void FromConfig(DeviceConfig c)
        {
            if (c == null)
                return;
            if (TransportItems.Contains(c.TransportKey))
                TransportKey = c.TransportKey;
            Ip = c.Ip;
            Port = c.Port;
            LocalPort = c.LocalPort;
            SerialPort = c.SerialPort;
            BaudRate = c.BaudRate;
            Parity = c.Parity;
            DataBits = c.DataBits;
            StopBits = c.StopBits;
            DevicePath = c.DevicePath;
            Station = c.Station;
            Rack = c.Rack;
            Slot = c.Slot;
            if (VersionItems.Contains(c.PlcVersion))
                PlcVersion = c.PlcVersion;
            Endian = c.Endian;
            TimeOut = c.TimeOut;
            ConnectionModeKey = ConnectionModeItems.Contains(c.ConnectionModeKey) ? c.ConnectionModeKey : "manual";
            UpdateFlags();
        }

        /// <summary>
        /// 连接
        /// </summary>
        public async Task Connect()
        {
            if (IsBusy)
                return;
            IsBusy = true;
            try
            {
                if (TimeOut < 100)
                    TimeOut = 100;
                Session.Config = ToConfig();
                Session.Reset();
                var r = await Session.OpenAsync();
                SaveParams?.Invoke(Session.Config);
                if (!r.IsSucceed)
                    Ping9719.AvaloniaEx.WindowNotification.Error(Loc.T("连接失败：") + r.ErrorText);
            }
            catch (Exception ex)
            {
                Ping9719.AvaloniaEx.WindowNotification.Error(Loc.T("连接异常：") + ex.Message);
            }
            finally
            {
                IsBusy = false;
                RefreshState();
            }
        }

        /// <summary>
        /// 断开
        /// </summary>
        public void Disconnect()
        {
            Task.Run(() =>
            {
                try { Session.Close(); } catch { }
                Avalonia.Threading.Dispatcher.UIThread.Post(RefreshState);
            });
        }
    }
}
