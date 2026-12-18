using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.IoT.Communication;
using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 连接状态（界面状态文本与颜色均由该枚举驱动）
    /// </summary>
    public enum ConnectionState
    {
        /// <summary>未连接</summary>
        Disconnected,
        /// <summary>正在连接</summary>
        Connecting,
        /// <summary>已连接</summary>
        Connected,
        /// <summary>正在重连</summary>
        Reconnecting,
        /// <summary>正在等待重连</summary>
        WaitingReconnect,
    }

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

        /// <summary>连接状态（界面绑定用）</summary>
        [ObservableProperty]
        public partial ConnectionState State { get; set; } = ConnectionState.Disconnected;

        /// <summary>连接状态文本（由 ConnectionState 驱动，随当前语言翻译）</summary>
        public string StatusText => State switch
        {
            ConnectionState.Connecting => Loc.T("正在连接"),
            ConnectionState.Connected => Loc.T("已连接"),
            ConnectionState.Reconnecting => Loc.T("正在重连"),
            ConnectionState.WaitingReconnect => Loc.T("正在等待重连"),
            _ => Loc.T("未连接"),
        };

        partial void OnStateChanged(ConnectionState value)
        {
            OnPropertyChanged(nameof(StatusText));
        }

        public DeviceSession() { Loc.LanguageChanged += OnLanguageChanged; }
        private void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(State));
        }

        private CancellationTokenSource reconnectWatchCts;
        private CancellationTokenSource healthWatchCts;

        private void StopHealthWatch()
        {
            try { healthWatchCts?.Cancel(); } catch { }
            healthWatchCts?.Dispose();
            healthWatchCts = null;
        }

        /// <summary>
        /// 连接健康探测：底层连接已断开但未触发 Closed 事件时，主动同步状态
        /// </summary>
        private void StartHealthWatch()
        {
            StopHealthWatch();
            var cts = new CancellationTokenSource();
            healthWatchCts = cts;
            var token = cts.Token;
            Task.Run(async () =>
            {
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        await Task.Delay(300, token);
                        var client = Client;
                        if (client == null)
                            break;
                        if (client.IsOpen)
                            continue;
                        if (client.IsUserClose)
                            break;
                        if (State != ConnectionState.Connected)
                            break;
                        IsOpen = false;
                        if (client.ConnectionMode == ConnectionMode.AutoReconnection)
                        {
                            SetState(ConnectionState.WaitingReconnect);
                            StartReconnectWatch();
                        }
                        else
                        {
                            StopReconnectWatch();
                            SetState(ConnectionState.Disconnected);
                        }
                        StatusChanged?.Invoke();
                        break;
                    }
                }
                catch (OperationCanceledException) { }
                catch { }
            }, token);
        }

        private void SetState(ConnectionState state)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
                State = state;
            else
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    State = state;
                    StatusChanged?.Invoke();
                });
        }

        private void StopReconnectWatch()
        {
            try { reconnectWatchCts?.Cancel(); } catch { }
            reconnectWatchCts?.Dispose();
            reconnectWatchCts = null;
        }

        /// <summary>
        /// 断线重连看门狗：等待重连 → 正在重连，循环直至连接成功或被主动关闭
        /// </summary>
        private void StartReconnectWatch()
        {
            StopReconnectWatch();
            var cts = new CancellationTokenSource();
            reconnectWatchCts = cts;
            var token = cts.Token;
            var client = Client;
            if (client == null)
                return;

            Task.Run(async () =>
            {
                var maxWaitMs = Math.Max(1, client.MaxReconnectionTime) * 1000;
                var timeoutMs = Math.Max(500, client.TimeOut <= 0 ? 3000 : client.TimeOut);
                var attempt = 1;
                try
                {
                    while (!token.IsCancellationRequested && !IsOpen && !client.IsUserClose
                           && client.ConnectionMode == ConnectionMode.AutoReconnection)
                    {
                        SetState(ConnectionState.WaitingReconnect);
                        await Task.Delay(Math.Min(attempt * 1000, maxWaitMs), token);
                        if (token.IsCancellationRequested || IsOpen || client.IsUserClose)
                            break;
                        SetState(ConnectionState.Reconnecting);
                        await Task.Delay(timeoutMs, token);
                        attempt++;
                    }
                }
                catch (OperationCanceledException) { }
                catch { }
            }, token);
        }

        /// <summary>
        /// 解析连接方式：优先使用界面显式保存的方式，否则兼容旧配置的自动重连开关
        /// </summary>
        private static ConnectionMode ResolveConnectionMode(DeviceConfig config)
        {
            if (config.TransportKey == "udp")
                return ConnectionMode.Manual;
            switch ((config.ConnectionModeKey ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "manual": return ConnectionMode.Manual;
                case "reconnect": return ConnectionMode.AutoReconnection;
                case "autoopen": return ConnectionMode.AutoOpen;
            }
            return config.AutoReconnect ? ConnectionMode.AutoReconnection : ConnectionMode.Manual;
        }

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
                Client.ConnectionMode = ResolveConnectionMode(Config);

                Client.Opened = (a) =>
                {
                    StopReconnectWatch();
                    StopHealthWatch();
                    IsOpen = true;
                    SetState(ConnectionState.Connected);
                    StartHealthWatch();
                    LastError = string.Empty;
                    AddLog("连接成功。");
                    StatusChanged?.Invoke();
                };
                Client.Closed = (a, code) =>
                {
                    StopHealthWatch();
                    IsOpen = false;
                    if (Client.ConnectionMode == ConnectionMode.AutoReconnection && !a.IsUserClose)
                    {
                        SetState(ConnectionState.WaitingReconnect);
                        StartReconnectWatch();
                    }
                    else
                    {
                        StopReconnectWatch();
                        SetState(ConnectionState.Disconnected);
                    }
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
                StopReconnectWatch();
                StopHealthWatch();
                SetState(ConnectionState.Connecting);
                Create();
                var sw = Stopwatch.StartNew();
                var result = Client.Open();
                OpenElapsedMs = sw.Elapsed.TotalMilliseconds;
                if (!result.IsSucceed)
                {
                    LastError = result.ErrorText;
                    AddLog("连接失败：" + result.ErrorText);
                    if (Client.ConnectionMode == ConnectionMode.AutoReconnection)
                    {
                        SetState(ConnectionState.WaitingReconnect);
                        StartReconnectWatch();
                    }
                    else
                    {
                        SetState(ConnectionState.Disconnected);
                    }
                }
                StatusChanged?.Invoke();
                return result;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                AddLog("连接异常：" + ex.Message);
                StopReconnectWatch();
                SetState(ConnectionState.Disconnected);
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
                StopReconnectWatch();
                StopHealthWatch();
                if (Client == null)
                {
                    IsOpen = false;
                    SetState(ConnectionState.Disconnected);
                    return IoTResult.Create();
                }
                var r = Client.Close();
                IsOpen = false;
                SetState(ConnectionState.Disconnected);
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
                StopReconnectWatch();
                StopHealthWatch();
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
                SetState(ConnectionState.Disconnected);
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
            StopReconnectWatch();
            StopHealthWatch();
            Reset();
        }
    }
}