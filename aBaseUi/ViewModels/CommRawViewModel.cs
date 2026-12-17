using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 通用通信页（TCP/UDP/串口/HID/蓝牙 合并，均继承 ClientBase）
    /// </summary>
    public partial class CommRawViewModel : ViewModelBase, IDisposable
    {
        public ConnectionViewModel Conn { get; } = new ConnectionViewModel();

        [ObservableProperty]
        public partial string SendText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsHexSend { get; set; }

        [ObservableProperty]
        public partial string Terminator { get; set; } = "无";

        [ObservableProperty]
        public partial bool IsHexView { get; set; }

        [ObservableProperty]
        public partial string ReceivedText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial int PeriodMs { get; set; } = 1000;

        [ObservableProperty]
        public partial bool IsPeriodic { get; set; }

        public System.Collections.Generic.List<string> TerminatorItems { get; } = new() { "无", "\\r\\n", "\\n", "\\r" };

        private readonly StringBuilder received = new StringBuilder();
        private readonly object recvLock = new object();
        private CancellationTokenSource periodCts;
        private const string ToolKey = "comm-raw";

        public void Init()
        {
            Conn.InitTransport(new[] { "tcp", "udp", "serial", "hid", "ble" }, ToolKey);

            try
            {
                if (LocalStatic.Config.Ui.LastDebugParams.TryGetValue(ToolKey, out var json) && !string.IsNullOrEmpty(json))
                {
                    var c = JsonSerializer.Deserialize<DeviceConfig>(json);
                    Conn.FromConfig(c);
                }
            }
            catch { }

            Conn.SaveParams = c =>
            {
                try
                {
                    LocalStatic.Config.Ui.LastDebugParams[ToolKey] = JsonSerializer.Serialize(c);
                    LocalStatic.Config.Save();
                }
                catch { }
            };

            Conn.Session.ReceivedRaw += OnReceived;
        }

        private void OnReceived(byte[] bytes)
        {
            var text = IsHexView ? HexHelp.ToHex(bytes) : Encoding.UTF8.GetString(bytes);
            lock (recvLock)
            {
                if (received.Length > 200000)
                    received.Clear();
                received.Append(text);
                ReceivedText = received.ToString();
            }
            TextBoxLog.AddLog($"收到 {bytes.Length} 字节：{HexHelp.ToHex(bytes)}", ToolKey, tag: LogsType.Device);
        }

        public async void Send()
        {
            if (Conn.Session.Client == null || !Conn.Session.IsOpen)
            {
                WindowNotification.Info(Loc.T("请先连接。"));
                return;
            }

            try
            {
                byte[] bytes;
                if (IsHexSend)
                {
                    bytes = HexHelp.Parse(SendText);
                }
                else
                {
                    var term = Terminator switch
                    {
                        "\\r\\n" => "\r\n",
                        "\\n" => "\n",
                        "\\r" => "\r",
                        _ => string.Empty,
                    };
                    bytes = Encoding.UTF8.GetBytes((SendText ?? "") + term);
                }

                var r = await Task.Run(() => Conn.Session.Client.Send(bytes));
                if (r.IsSucceed)
                    TextBoxLog.AddLog($"发送 {bytes.Length} 字节：{HexHelp.ToHex(bytes)}", ToolKey, tag: LogsType.Device);
                else
                    WindowNotification.Error(Loc.T("发送失败：") + r.ErrorText);
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("发送异常：") + ex.Message);
            }
        }

        public void TogglePeriodic()
        {
            if (IsPeriodic)
            {
                periodCts?.Cancel();
                periodCts = null;
                IsPeriodic = false;
                return;
            }
            if (Conn.Session.Client == null || !Conn.Session.IsOpen)
            {
                WindowNotification.Info(Loc.T("请先连接。"));
                IsPeriodic = false;
                return;
            }

            periodCts = new CancellationTokenSource();
            var token = periodCts.Token;
            IsPeriodic = true;
            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        Avalonia.Threading.Dispatcher.UIThread.Post(Send);
                        await Task.Delay(Math.Max(50, PeriodMs), token);
                    }
                    catch (OperationCanceledException) { break; }
                    catch { }
                }
            }, token);
        }

        public void ClearReceived()
        {
            lock (recvLock)
            {
                received.Clear();
                ReceivedText = string.Empty;
            }
        }

        public void Dispose()
        {
            periodCts?.Cancel();
            Conn.Session.ReceivedRaw -= OnReceived;
            Conn.Session.Reset();
        }
    }
}
