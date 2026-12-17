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

        [ObservableProperty]
        public partial bool AutoReconnect { get; set; } = true;

        [ObservableProperty]
        public partial bool IsBusy { get; set; }

        [ObservableProperty]
        public partial bool CanDisconnect { get; set; }
        #endregion

        public ConnectionViewModel()
        {
            Session.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(DeviceSession.IsOpen) || e.PropertyName == nameof(DeviceSession.StatusText))
                    Avalonia.Threading.Dispatcher.UIThread.Post(RefreshState);
            };
        }

        /// <summary>
        /// 同步“断开”按钮可用状态
        /// </summary>
        private void RefreshState()
        {
            CanDisconnect = Session.IsOpen || Session.StatusText == "重连中..";
        }

        #region 列表
        public List<string> TransportItems { get; private set; } = new List<string> { "tcp", "serial" };
        public List<string> ParityItems { get; } = new List<string> { "None", "Odd", "Even", "Mark", "Space" };
        public List<string> StopBitsItems { get; } = new List<string> { "One", "Two", "OnePointFive" };
        public List<string> EndianItems { get; } = new List<string> { "ABCD", "BADC", "CDAB", "DCBA" };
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
            Port = protocol.DefaultPort;
            if (protocol.Key == "modbus-inovance")
                Endian = "CDAB";
            OnPropertyChanged(nameof(TransportItems));
            OnPropertyChanged(nameof(VersionItems));
            UpdateFlags();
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
        }

        /// <summary>
        /// 初始化为纯传输模式（通用通信页）
        /// </summary>
        public void InitTransport(string[] transports, string logToken)
        {
            Session.Kind = "transport";
            Session.LogToken = logToken;
            TransportItems = transports.ToList();
            TransportKey = TransportItems[0];
            Port = 8080;
            OnPropertyChanged(nameof(TransportItems));
            UpdateFlags();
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
            ShowDevicePath = TransportKey == "hid" || TransportKey == "ble";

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
        /// 刷新串口/HID/蓝牙设备列表
        /// </summary>
        public void RefreshNames()
        {
            DeviceNames = DeviceFactory.GetDeviceNames(TransportKey).ToList();
            if (ShowSerial && DeviceNames.Any() && !DeviceNames.Contains(SerialPort))
                SerialPort = DeviceNames[0];
            if (ShowDevicePath && DeviceNames.Any() && string.IsNullOrEmpty(DevicePath))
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
                AutoReconnect = AutoReconnect,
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
            AutoReconnect = c.AutoReconnect;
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
