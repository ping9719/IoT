using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.IoT.Communication;
using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 设备会话：统一管理一个连接的生命周期、事件与统计。
    /// 调试页与采集引擎共用。
    /// </summary>
    public partial class DeviceSession : ObservableObject, IDisposable
    {
        /// <summary>
        /// 连接配置
        /// </summary>
        public DeviceConfig Config { get; set; } = new DeviceConfig();

        /// <summary>
        /// 会话类型：transport / protocol / device
        /// </summary>
        public string Kind { get; set; } = "protocol";

        /// <summary>
        /// 协议Key或设备Key（Kind=transport时为传输Key）
        /// </summary>
        public string Key { get; set; } = "modbus-tcp";

        /// <summary>
        /// 日志标识（TextBoxLog 的 Token）
        /// </summary>
        public string LogToken { get; set; } = string.Empty;

        /// <summary>
        /// 实例（ClientBase / IClientData / 设备对象）
        /// </summary>
        public object Instance { get; private set; }

        /// <summary>
        /// 内部客户端
        /// </summary>
        public ClientBase Client { get; private set; }

        /// <summary>
        /// 数据读写接口（协议会话才有）
        /// </summary>
        public IClientData Data => Instance as IClientData;

        [ObservableProperty]
        public partial bool IsOpen { get; set; }

        private string _statusSource = "未连接";
        /// <summary>连接状态文本（内部保存中文源文，显示时按当前语言翻译）</summary>
        public string StatusText
        {
            get => Loc.T(_statusSource);
            set { _statusSource = value ?? string.Empty; OnPropertyChanged(); }
        }
        public DeviceSession() { Loc.LanguageChanged += OnLanguageChanged; }
        private void OnLanguageChanged() => OnPropertyChanged(nameof(StatusText));

        [ObservableProperty]
        public partial string LastError { get; set; } = string.Empty;

        /// <summary>
        /// 连接耗时（毫秒）
        /// </summary>
        [ObservableProperty]
        public partial double OpenElapsedMs { get; set; }

        /// <summary>
        /// 收到原始数据事件
        /// </summary>
        public event Action<byte[]> ReceivedRaw;

        /// <summary>
        /// 状态变化事件
        /// </summary>
        public event Action StatusChanged;

        private readonly object lockObj = new object();

        /// <summary>
        /// 创建实例（不连接）
        /// </summary>
        public void Create()
        {
            lock (lockObj)
            {
                if (Instance != null)
                    return;

                switch (Kind)
                {
                    case "transport":
                        Instance = DeviceFactory.CreateTransport(Config);
                        break;
                    case "protocol":
                        Config.ProtocolKey = Key;
                        Instance = DeviceFactory.CreateProtocol(Config);
                        break;
                    case "device":
                        Instance = DeviceFactory.CreateDevice(Key, Config);
                        break;
                    default:
                        throw new NotSupportedException(Kind);
                }

                Client = DeviceFactory.GetClient(Instance) ?? Instance as ClientBase;
                if (Client == null)
                    throw new InvalidOperationException("无法获取客户端");

                Client.TimeOut = Config.TimeOut <= 0 ? 3000 : Config.TimeOut;
                Client.ConnectionMode = Config.AutoReconnect ? ConnectionMode.AutoReconnection : ConnectionMode.Manual;
                if (Config.TransportKey == "udp")
                    Client.ConnectionMode = ConnectionMode.Manual;//UDP 不使用断线重连

                Client.Opened = (a) =>
                {
                    IsOpen = true;
                    StatusText = "已连接";
                    LastError = string.Empty;
                    AddLog("连接成功。");
                    StatusChanged?.Invoke();
                };
                Client.Closed = (a, code) =>
                {
                    IsOpen = false;
                    StatusText = Config.AutoReconnect && !a.IsUserClose ? "重连中.." : "已断开";
                    AddLog($"连接关闭。代码：{code}");
                    StatusChanged?.Invoke();
                };
                Client.Received = (a, bytes) =>
                {
                    ReceivedRaw?.Invoke(bytes);
                };
            }
        }

        /// <summary>
        /// 打开连接
        /// </summary>
        public IoTResult Open()
        {
            try
            {
                Create();
                var sw = Stopwatch.StartNew();
                var result = Client.Open();
                OpenElapsedMs = sw.Elapsed.TotalMilliseconds;
                if (!result.IsSucceed)
                {
                    LastError = result.ErrorText;
                    StatusText = "连接失败";
                    AddLog("连接失败：" + result.ErrorText);
                }
                StatusChanged?.Invoke();
                return result;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                StatusText = "连接失败";
                AddLog("连接异常：" + ex.Message);
                StatusChanged?.Invoke();
                return IoTResult.Create().AddError(ex);
            }
        }

        /// <summary>
        /// 异步打开
        /// </summary>
        public Task<IoTResult> OpenAsync() => Task.Run(Open);

        /// <summary>
        /// 关闭连接
        /// </summary>
        public IoTResult Close()
        {
            try
            {
                if (Client == null)
                    return IoTResult.Create();
                var r = Client.Close();
                IsOpen = false;
                StatusText = "未连接";
                StatusChanged?.Invoke();
                return r;
            }
            catch (Exception ex)
            {
                return IoTResult.Create().AddError(ex);
            }
        }

        /// <summary>
        /// 配置变更后重置（关闭并丢弃实例，下次Open重建）
        /// </summary>
        public void Reset()
        {
            lock (lockObj)
            {
                try { Client?.Close(); } catch { }
                if (Client != null)
                {
                    Client.Opened = null;
                    Client.Closed = null;
                    Client.Received = null;
                }
                Instance = null;
                Client = null;
                IsOpen = false;
                StatusText = "未连接";
                StatusChanged?.Invoke();
            }
        }

        public void AddLog(string text)
        {
            if (!string.IsNullOrEmpty(LogToken))
                Ping9719.AvaloniaEx.TextBoxLog.AddLog(text, LogToken, tag: LogsType.Device);
        }

        public void Dispose()
        {
            Loc.LanguageChanged -= OnLanguageChanged;
            Reset();
        }
    }
}