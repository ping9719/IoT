using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using Ping9719.IoT.Communication;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 服务端调试（TCP 服务端 / HTTP 服务端）
    /// </summary>
    public partial class CommServerViewModel : ViewModelBase, IDisposable
    {
        [ObservableProperty]
        public partial string Kind { get; set; } = "TCP";

        [ObservableProperty]
        public partial int Port { get; set; } = 8080;

        [ObservableProperty]
        public partial bool IsRunning { get; set; }

        [ObservableProperty]
        public partial string ResponseText { get; set; } = "OK";

        [ObservableProperty]
        public partial bool AutoReply { get; set; } = true;

        [ObservableProperty]
        public partial string ReceivedText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ClientCountText { get; set; } = Loc.F("客户端 {0}", 0);

        public List<string> KindItems { get; } = new() { "TCP", "HTTP" };

        private TcpService tcp;
        private HttpService http;
        private readonly StringBuilder received = new();
        private readonly object recvLock = new object();

        public async void Start()
        {
            if (IsRunning)
                return;
            try
            {
                IoTResult r;
                if (Kind == "TCP")
                {
                    tcp = new TcpService(Port);
                    tcp.Opened = (client) =>
                    {
                        Append($"[连接] {client}");
                        UpdateClientCount();
                    };
                    tcp.Closed = (client, code) =>
                    {
                        Append($"[断开] {client} 代码{code}");
                        UpdateClientCount();
                    };
                    tcp.Received = (client, bytes) =>
                    {
                        Append($"[收到] {client}：{Encoding.UTF8.GetString(bytes)}  ({HexHelp.ToHex(bytes)})");
                        if (AutoReply && !string.IsNullOrEmpty(ResponseText))
                        {
                            var reply = client.Send(Encoding.UTF8.GetBytes(ResponseText));
                            if (!reply.IsSucceed)
                                Append("[回复失败] " + reply.ErrorText);
                        }
                    };
                    r = await Task.Run(() => tcp.Open());
                }
                else
                {
                    http = new HttpService(Port);
                    http.Received = (req, resp, body) =>
                    {
                        Append($"[请求] {req.HttpMethod} {req.Url} 体：{body}");
                        return ResponseText;
                    };
                    r = await Task.Run(() => http.Open());
                }

                if (r.IsSucceed)
                {
                    IsRunning = true;
                    Append($"[启动] {Kind} 端口{Port}");
                }
                else
                {
                    WindowNotification.Error(Loc.T("启动失败：") + r.ErrorText);
                    Stop();
                }
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("启动异常：") + ex.Message);
                Stop();
            }
        }

        public void Stop()
        {
            try { tcp?.Close(); } catch { }
            try { http?.Close(); } catch { }
            tcp = null;
            http = null;
            IsRunning = false;
            ClientCountText = Loc.F("客户端 {0}", 0);
            Append("[停止]");
        }

        private void UpdateClientCount()
        {
            try { ClientCountText = Loc.F("客户端 {0}", tcp?.Clients?.Length ?? 0); } catch { }
        }

        private void Append(string text)
        {
            lock (recvLock)
            {
                if (received.Length > 200000)
                    received.Clear();
                received.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}]{text}");
                ReceivedText = received.ToString();
            }
            TextBoxLog.AddLog(text, "comm-server", tag: LogsType.Device);
        }

        public void ClearReceived()
        {
            lock (recvLock)
            {
                received.Clear();
                ReceivedText = string.Empty;
            }
        }

        public void Dispose() => Stop();
    }
}
