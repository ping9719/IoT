using Ping9719.AvaloniaEx;
using Ping9719.IoT.Communication;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IoTHttp = Ping9719.IoT.Communication.HttpClient;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 数据转发：采集轮次数据按模板聚合为一条报文，经待发送队列发往 HTTP/TCP/UDP/串口。
    /// 失败退避重试，发送日志可查。新增通道类型只需扩展 SendPayload。
    /// </summary>
    public static class ForwardService
    {
        private static List<ForwardChannel> channels = new List<ForwardChannel>();
        private static readonly object channelLock = new object();
        private static readonly ConcurrentDictionary<long, object> clients = new();
        private static readonly ConcurrentDictionary<long, DateTime> lastSend = new();
        private static CancellationTokenSource cts;
        private static Task worker;

        /// <summary>
        /// 待发送积压数（界面显示）
        /// </summary>
        public static int PendingCount
        {
            get
            {
                try
                {
                    if (!DataDb.IsEnabled)
                        return 0;
                    return (int)DataDb.db.Select<ForwardOutbox>().Where(o => o.Status == 0).Count();
                }
                catch { return 0; }
            }
        }

        public static void Start()
        {
            ReloadChannels();
            if (worker != null && !worker.IsCompleted)
                return;

            cts = new CancellationTokenSource();
            var token = cts.Token;
            worker = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(500, token);
                        await ProcessOutboxAsync();
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        Logs.Write(ex, "转发循环异常", LogsType.ForwardError);
                    }
                }
            }, token);
        }

        public static void Stop()
        {
            try { cts?.Cancel(); } catch { }
            foreach (var kv in clients)
                DisposeClient(kv.Value);
            clients.Clear();
        }

        /// <summary>
        /// 重新加载通道配置（配置变更后调用）
        /// </summary>
        public static void ReloadChannels()
        {
            try
            {
                if (!DataDb.IsEnabled)
                    return;
                var list = DataDb.db.Select<ForwardChannel>().ToList();
                lock (channelLock)
                    channels = list;

                //配置可能变化，丢弃缓存连接
                foreach (var kv in clients)
                    DisposeClient(kv.Value);
                clients.Clear();
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "加载转发通道失败", LogsType.Error);
            }
        }

        /// <summary>
        /// 采集轮次结束后入队（多点位聚合为一条报文）
        /// </summary>
        public static void EnqueueRound(DeviceConfig dev, Dictionary<long, PointValue> roundValues)
        {
            List<ForwardChannel> snapshot;
            lock (channelLock)
                snapshot = channels;

            foreach (var ch in snapshot)
            {
                if (!ch.IsEnabled)
                    continue;
                if (ch.DeviceId != 0 && ch.DeviceId != dev.Id)
                    continue;

                try
                {
                    //周期节流
                    if (ch.PeriodMs > 0)
                    {
                        var last = lastSend.GetOrAdd(ch.Id, DateTime.MinValue);
                        if ((DateTime.Now - last).TotalMilliseconds < ch.PeriodMs)
                            continue;
                        lastSend[ch.Id] = DateTime.Now;
                    }

                    var payload = Render(ch, dev, roundValues);
                    if (string.IsNullOrEmpty(payload))
                        continue;

                    if (DataDb.IsEnabled)
                        DataDb.db.Insert(new ForwardOutbox { ChannelId = ch.Id, Payload = payload, NextTime = DateTime.Now }).ExecuteAffrows();
                }
                catch (Exception ex)
                {
                    Logs.Write(ex, $"转发入队失败[{ch.Name}]", LogsType.ForwardError);
                }
            }
        }

        /// <summary>
        /// 渲染模板：{Device} {Time} {点位别名}
        /// </summary>
        public static string Render(ForwardChannel ch, DeviceConfig dev, Dictionary<long, PointValue> values)
        {
            var text = ch.Template ?? string.Empty;
            text = text.Replace("{Device}", dev.Name).Replace("{Time}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            var bindings = ParseBindings(ch.Bindings);
            foreach (var b in bindings)
            {
                if (string.IsNullOrEmpty(b.Alias))
                    continue;
                values.TryGetValue(b.PointId, out var pv);
                var v = pv == null || pv.Quality != "Good" ? "null" : pv.ValueText;
                text = text.Replace("{" + b.Alias + "}", v);
            }
            return text;
        }

        public static List<ForwardBinding> ParseBindings(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<List<ForwardBinding>>(json ?? "[]") ?? new List<ForwardBinding>();
            }
            catch
            {
                return new List<ForwardBinding>();
            }
        }

        /// <summary>
        /// 处理待发送队列
        /// </summary>
        private static async Task ProcessOutboxAsync()
        {
            if (!DataDb.IsEnabled)
                return;

            var now = DateTime.Now;
            var due = await Task.Run(() => DataDb.db.Select<ForwardOutbox>()
                .Where(o => o.Status == 0 && o.NextTime <= now)
                .OrderBy(o => o.Time)
                .Take(20)
                .ToList());
            if (!due.Any())
                return;

            List<ForwardChannel> snapshot;
            lock (channelLock)
                snapshot = channels;

            foreach (var item in due)
            {
                var ch = snapshot.FirstOrDefault(o => o.Id == item.ChannelId);
                if (ch == null || !ch.IsEnabled)
                {
                    //通道已删除或停用：丢弃
                    DataDb.db.Delete<ForwardOutbox>().Where(o => o.Id == item.Id).ExecuteAffrows();
                    continue;
                }

                var sw = Stopwatch.StartNew();
                IoTResult result;
                try
                {
                    result = await Task.Run(() => SendPayload(ch, item.Payload, useCache: true));
                }
                catch (Exception ex)
                {
                    result = IoTResult.Create().AddError(ex);
                }
                sw.Stop();

                if (result.IsSucceed)
                {
                    DataDb.db.Delete<ForwardOutbox>().Where(o => o.Id == item.Id).ExecuteAffrows();
                    InsertLog(ch, true, item.Payload, (int)sw.ElapsedMilliseconds);
                }
                else
                {
                    item.RetryCount++;
                    if (item.RetryCount > ch.RetryCount)
                    {
                        item.Status = 2;//放弃
                        DataDb.db.Update<ForwardOutbox>().SetSource(item).ExecuteAffrows();
                        InsertLog(ch, false, $"重试{item.RetryCount - 1}次后放弃：{result.ErrorText}\r\n{item.Payload}", (int)sw.ElapsedMilliseconds);
                        //发送失败丢弃缓存连接，下次重建
                        if (clients.TryRemove(ch.Id, out var old))
                            DisposeClient(old);
                    }
                    else
                    {
                        item.NextTime = DateTime.Now.AddSeconds(Math.Min(30, Math.Pow(2, item.RetryCount)));
                        DataDb.db.Update<ForwardOutbox>().SetSource(item).ExecuteAffrows();
                    }
                }
            }
        }

        /// <summary>
        /// 测试发送（不走队列，直接发一条）
        /// </summary>
        public static async Task<IoTResult> TestSendAsync(ForwardChannel ch, string payload)
        {
            var sw = Stopwatch.StartNew();
            IoTResult result;
            try
            {
                result = await Task.Run(() => SendPayload(ch, payload, useCache: false));
            }
            catch (Exception ex)
            {
                result = IoTResult.Create().AddError(ex);
            }
            sw.Stop();
            InsertLog(ch, result.IsSucceed, result.IsSucceed ? payload : result.ErrorText + "\r\n" + payload, (int)sw.ElapsedMilliseconds);
            return result;
        }

        /// <summary>
        /// 发送一条报文
        /// </summary>
        private static IoTResult SendPayload(ForwardChannel ch, string payload, bool useCache)
        {
            switch (ch.Kind)
            {
                case "Http":
                    {
                        IoTHttp http;
                        if (useCache)
                            http = (IoTHttp)clients.GetOrAdd(ch.Id, _ => new IoTHttp(ch.TimeOutMs));
                        else
                            http = new IoTHttp(ch.TimeOutMs);

                        if (string.Equals(ch.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
                            return http.Get<string>(ch.Target);
                        //原始报文作为请求体发送（模板通常是JSON）
                        var content = new System.Net.Http.StringContent(payload, Encoding.UTF8, "application/json");
                        return http.Send<string>(System.Net.Http.HttpMethod.Post, ch.Target, null, null, content);
                    }
                case "Tcp":
                    {
                        var (ip, port) = SplitHost(ch.Target, 8080);
                        TcpClient tcp;
                        if (useCache)
                        {
                            tcp = (TcpClient)clients.GetOrAdd(ch.Id, _ =>
                            {
                                var c = new TcpClient(ip, port) { ConnectionMode = ConnectionMode.AutoOpen, TimeOut = ch.TimeOutMs };
                                return c;
                            });
                        }
                        else
                        {
                            tcp = new TcpClient(ip, port) { ConnectionMode = ConnectionMode.AutoOpen, TimeOut = ch.TimeOutMs };
                        }
                        return tcp.Send(Encoding.UTF8.GetBytes(payload));
                    }
                case "Udp":
                    {
                        var (ip, port) = SplitHost(ch.Target, 8080);
                        UdpClient udp;
                        if (useCache)
                        {
                            udp = (UdpClient)clients.GetOrAdd(ch.Id, _ =>
                            {
                                var c = new UdpClient(ip, port, 0) { ConnectionMode = ConnectionMode.AutoOpen, TimeOut = ch.TimeOutMs };
                                return c;
                            });
                        }
                        else
                        {
                            udp = new UdpClient(ip, port, 0) { ConnectionMode = ConnectionMode.AutoOpen, TimeOut = ch.TimeOutMs };
                        }
                        return udp.Send(Encoding.UTF8.GetBytes(payload));
                    }
                case "Serial":
                    {
                        SerialPortClient sp;
                        if (useCache)
                        {
                            sp = (SerialPortClient)clients.GetOrAdd(ch.Id, _ =>
                            {
                                var c = new SerialPortClient(ch.Target) { ConnectionMode = ConnectionMode.AutoOpen, TimeOut = ch.TimeOutMs };
                                return c;
                            });
                        }
                        else
                        {
                            sp = new SerialPortClient(ch.Target) { ConnectionMode = ConnectionMode.AutoOpen, TimeOut = ch.TimeOutMs };
                        }
                        return sp.Send(Encoding.UTF8.GetBytes(payload));
                    }
                default:
                    return IoTResult.Create().AddError($"不支持的通道类型[{ch.Kind}]");
            }
        }

        private static (string ip, int port) SplitHost(string target, int defaultPort)
        {
            var parts = (target ?? "").Split(':');
            var ip = parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]) ? parts[0].Trim() : "127.0.0.1";
            var port = parts.Length > 1 && int.TryParse(parts[1], out var p) ? p : defaultPort;
            return (ip, port);
        }

        private static void DisposeClient(object client)
        {
            try
            {
                if (client is ClientBase cb)
                    cb.Close();
                (client as IDisposable)?.Dispose();
            }
            catch { }
        }

        private static void InsertLog(ForwardChannel ch, bool ok, string text, int elapsedMs)
        {
            try
            {
                if (!DataDb.IsEnabled)
                    return;
                DataDb.db.Insert(new ForwardLog
                {
                    ChannelId = ch.Id,
                    ChannelName = ch.Name,
                    IsSucceed = ok,
                    Text = text,
                    ElapsedMs = elapsedMs,
                    Time = DateTime.Now,
                }).ExecuteAffrows();
                if (!ok)
                    Logs.Write($"转发失败[{ch.Name}]：{text}", LogsType.ForwardError);
            }
            catch { }
        }
    }
}