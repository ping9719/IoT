using Avalonia.Threading;
using Ping9719.AvaloniaEx;
using Ping9719.IoT.Communication;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 引擎状态
    /// </summary>
    public enum EngineState
    {
        停止,
        运行,
        暂停,
    }

    /// <summary>
    /// 点位实时值
    /// </summary>
    public class PointValue
    {
        public long DeviceId { get; set; }
        public long PointId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string PointName { get; set; } = string.Empty;
        public string Group { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string ValueText { get; set; } = string.Empty;
        public double? ValueNum { get; set; }
        /// <summary>
        /// Good / Bad
        /// </summary>
        public string Quality { get; set; } = "Good";
        public DateTime Time { get; set; }
    }

    /// <summary>
    /// 设备运行统计
    /// </summary>
    public class DeviceRuntime
    {
        public long DeviceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsOnline { get; set; }
        public double LastRoundMs { get; set; }
        public long OkCount { get; set; }
        public long FailCount { get; set; }
        public long Rounds { get; set; }
        public string LastError { get; set; } = string.Empty;
        public DateTime LastTime { get; set; }
    }

    /// <summary>
    /// 采集引擎：每设备独立调度（并行），同设备点位串行；
    /// 历史批量落库；告警评估；转发入队。与UI完全解耦。
    /// </summary>
    public static class AcquisitionEngine
    {
        public static EngineState State { get; private set; } = EngineState.停止;
        public static event Action StateChanged;

        /// <summary>
        /// 最新值（PointId -> 值）
        /// </summary>
        public static readonly ConcurrentDictionary<long, PointValue> Latest = new();

        /// <summary>
        /// 设备运行统计（DeviceId -> 统计）
        /// </summary>
        public static readonly ConcurrentDictionary<long, DeviceRuntime> Runtimes = new();

        public static long TotalRounds;
        public static long TotalOk;
        public static long TotalFail;

        private static CancellationTokenSource cts;
        private static readonly ManualResetEventSlim PauseGate = new ManualResetEventSlim(true);
        private static readonly List<Task> workers = new List<Task>();
        private static readonly List<DeviceSession> sessions = new List<DeviceSession>();
        private static readonly object stateLock = new object();

        public static bool IsRunning => State != EngineState.停止;

        /// <summary>
        /// 启动采集
        /// </summary>
        public static async Task StartAsync()
        {
            lock (stateLock)
            {
                if (State != EngineState.停止)
                    return;
                State = EngineState.运行;
            }

            try
            {
                if (!DataDb.IsEnabled)
                {
                    WindowNotification.Warning("数据库尚未初始化完成，请稍后再试。");
                    SetState(EngineState.停止);
                    return;
                }

                var devices = DataDb.db.Select<DeviceConfig>().Where(o => o.IsEnabled).ToList();
                if (!devices.Any())
                {
                    WindowNotification.Info("没有启用的采集设备，请先在“设备管理”中添加。");
                    SetState(EngineState.停止);
                    return;
                }

                var points = DataDb.db.Select<PointConfig>().Where(o => o.IsEnabled).ToList();
                var strategies = DataDb.db.Select<StrategyConfig>().ToList();

                AlarmEvaluator.Reload();
                ForwardService.ReloadChannels();
                HistoryWriter.Start();

                cts = new CancellationTokenSource();
                PauseGate.Set();
                TotalRounds = 0;
                TotalOk = 0;
                TotalFail = 0;
                Latest.Clear();
                Runtimes.Clear();

                foreach (var dev in devices)
                {
                    var devPoints = points.Where(o => o.DeviceId == dev.Id).ToList();
                    if (!devPoints.Any())
                        continue;

                    var strategy = strategies.FirstOrDefault(o => o.Id == dev.StrategyId)
                                   ?? strategies.FirstOrDefault()
                                   ?? new StrategyConfig();

                    var session = new DeviceSession
                    {
                        Kind = "protocol",
                        Key = dev.ProtocolKey,
                        Config = CloneConfig(dev),
                        LogToken = string.Empty,
                    };
                    sessions.Add(session);

                    var runtime = new DeviceRuntime { DeviceId = dev.Id, Name = dev.Name };
                    Runtimes[dev.Id] = runtime;

                    var token = cts.Token;
                    workers.Add(Task.Run(() => WorkerLoop(session, dev, devPoints, strategy, runtime, token), token));
                }

                if (!workers.Any())
                {
                    WindowNotification.Info("启用的设备都没有启用点位，请先在“点位管理”中添加。");
                    await StopAsync();
                    return;
                }

                Logs.Write($"采集启动：{workers.Count}台设备。", LogsType.Acquisition);
                SetState(EngineState.运行);
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "采集启动失败", LogsType.Error);
                WindowNotification.Error("采集启动失败：" + ex.Message);
                await StopAsync();
            }
        }

        /// <summary>
        /// 停止采集（优雅收尾：停调度→落库）
        /// </summary>
        public static async Task StopAsync()
        {
            Task[] tasks;
            lock (stateLock)
            {
                if (State == EngineState.停止)
                    return;
                tasks = workers.ToArray();
            }

            try { cts?.Cancel(); } catch { }
            PauseGate.Set();//放行暂停中的worker以便退出

            try { await Task.WhenAll(tasks); } catch { }

            foreach (var s in sessions)
            {
                try { s.Close(); s.Dispose(); } catch { }
            }
            sessions.Clear();
            workers.Clear();

            await HistoryWriter.StopAsync();
            AlarmEvaluator.RecoverAll();

            foreach (var rt in Runtimes.Values)
                rt.IsOnline = false;

            Logs.Write("采集停止。", LogsType.Acquisition);
            SetState(EngineState.停止);
        }

        /// <summary>
        /// 暂停
        /// </summary>
        public static void Pause()
        {
            if (State != EngineState.运行)
                return;
            PauseGate.Reset();
            SetState(EngineState.暂停);
            Logs.Write("采集暂停。", LogsType.Acquisition);
        }

        /// <summary>
        /// 继续
        /// </summary>
        public static void Resume()
        {
            if (State != EngineState.暂停)
                return;
            PauseGate.Set();
            SetState(EngineState.运行);
            Logs.Write("采集继续。", LogsType.Acquisition);
        }

        private static void SetState(EngineState state)
        {
            State = state;
            StateChanged?.Invoke();
        }

        /// <summary>
        /// 手动采集一轮（停止状态下也可用；运行状态下由调度自动执行）
        /// </summary>
        public static async Task ManualRoundAsync(long deviceId)
        {
            if (!DataDb.IsEnabled)
                return;

            var dev = DataDb.db.Select<DeviceConfig>().Where(o => o.Id == deviceId).First();
            if (dev == null)
                return;
            var points = DataDb.db.Select<PointConfig>().Where(o => o.DeviceId == deviceId && o.IsEnabled).ToList();
            if (!points.Any())
            {
                WindowNotification.Info("该设备没有启用的点位。");
                return;
            }

            var strategy = DataDb.db.Select<StrategyConfig>().Where(o => o.Id == dev.StrategyId).First() ?? new StrategyConfig();

            //运行中：复用已有会话
            DeviceSession session = sessions.FirstOrDefault(o => o.Config.Id == deviceId);
            bool temp = false;
            if (session == null)
            {
                session = new DeviceSession { Kind = "protocol", Key = dev.ProtocolKey, Config = CloneConfig(dev) };
                temp = true;
            }

            try
            {
                if (temp)
                {
                    var open = await session.OpenAsync();
                    if (!open.IsSucceed)
                    {
                        WindowNotification.Error($"[{dev.Name}] 连接失败：{open.ErrorText}");
                        return;
                    }
                }

                var runtime = Runtimes.GetOrAdd(dev.Id, _ => new DeviceRuntime { DeviceId = dev.Id, Name = dev.Name });
                var roundValues = await ReadRound(session, dev, points, strategy, runtime, true);
                ForwardService.EnqueueRound(dev, roundValues);
                WindowNotification.Success($"[{dev.Name}] 手动采集完成：成功{roundValues.Count(o => o.Value.Quality == "Good")}/{points.Count}");
            }
            catch (Exception ex)
            {
                WindowNotification.Error("手动采集异常：" + ex.Message);
            }
            finally
            {
                if (temp)
                {
                    session.Close();
                    session.Dispose();
                }
            }
        }

        /// <summary>
        /// 写点位值（运行中复用会话，停止时临时连接）
        /// </summary>
        public static async Task<IoTResult> WritePointAsync(long pointId, string valueText)
        {
            if (!DataDb.IsEnabled)
                return IoTResult.Create().AddError("数据库未初始化");

            var point = DataDb.db.Select<PointConfig>().Where(o => o.Id == pointId).First();
            if (point == null)
                return IoTResult.Create().AddError("点位不存在");
            var dev = DataDb.db.Select<DeviceConfig>().Where(o => o.Id == point.DeviceId).First();
            if (dev == null)
                return IoTResult.Create().AddError("设备不存在");

            DeviceSession session = sessions.FirstOrDefault(o => o.Config.Id == dev.Id);
            bool temp = false;
            if (session == null)
            {
                session = new DeviceSession { Kind = "protocol", Key = dev.ProtocolKey, Config = CloneConfig(dev) };
                temp = true;
            }

            try
            {
                if (temp)
                {
                    var open = await session.OpenAsync();
                    if (!open.IsSucceed)
                        return open;
                }

                if (point.DataType == "string")
                    return await Task.Run(() => session.Data.Write<string>(point.Address, valueText ?? ""));
                if (point.DataType == "string2")
                    return await Task.Run(() => session.Data.WriteString(point.Address, valueText ?? "", Math.Max(0, point.Count), Encoding.UTF8));

                var obj = ReadWriteViewModel.ParseValue(point.DataType, (valueText ?? "").Trim());
                if (point.DataType == "datetime" && obj is DateTime dt)
                    return await Task.Run(() => session.Data.Write<DateTime>(point.Address, dt));
                return await Task.Run(() => session.Data.Write(point.DataType, point.Address, obj));
            }
            catch (Exception ex)
            {
                return IoTResult.Create().AddError(ex);
            }
            finally
            {
                if (temp)
                {
                    session.Close();
                    session.Dispose();
                }
            }
        }

        private static async Task WorkerLoop(DeviceSession session, DeviceConfig dev, List<PointConfig> points, StrategyConfig strategy, DeviceRuntime runtime, CancellationToken token)
        {
            try
            {
                await session.OpenAsync();
            }
            catch { }

            while (!token.IsCancellationRequested)
            {
                try
                {
                    PauseGate.Wait(token);

                    //确保连接（断线重连由库负责，这里处理从未连上的情况）
                    if (session.Client == null)
                        session.Create();
                    if (!session.IsOpen && session.Client.ConnectionMode == ConnectionMode.Manual)
                        await session.OpenAsync();

                    var roundValues = await ReadRound(session, dev, points, strategy, runtime, strategy.SaveHistory);
                    ForwardService.EnqueueRound(dev, roundValues);
                    AlarmEvaluator.CheckDevice(runtime);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    runtime.LastError = ex.Message;
                    Logs.Write(ex, $"采集循环异常[{dev.Name}]", LogsType.AcquisitionError);
                }

                try
                {
                    await Task.Delay(Math.Max(50, strategy.PeriodMs), token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        /// <summary>
        /// 读取一轮（同设备点位串行）
        /// </summary>
        private static async Task<Dictionary<long, PointValue>> ReadRound(DeviceSession session, DeviceConfig dev, List<PointConfig> points, StrategyConfig strategy, DeviceRuntime runtime, bool saveHistory)
        {
            var sw = Stopwatch.StartNew();
            var roundValues = new Dictionary<long, PointValue>();
            int ok = 0, fail = 0;
            string lastError = string.Empty;

            foreach (var point in points)
            {
                var pv = new PointValue
                {
                    DeviceId = dev.Id,
                    PointId = point.Id,
                    DeviceName = dev.Name,
                    PointName = point.Name,
                    Group = point.Group,
                    Unit = point.Unit,
                    Time = DateTime.Now,
                };

                IoTResult result = null;
                for (int attempt = 0; attempt <= Math.Max(0, strategy.RetryCount); attempt++)
                {
                    try
                    {
                        if (point.DataType == "string2")
                        {
                            var r = session.Data.ReadString(point.Address, Math.Max(1, point.Count), Encoding.UTF8);
                            result = r;
                            if (r.IsSucceed)
                                pv.ValueText = r.Value ?? string.Empty;
                        }
                        else if (point.DataType == "string")
                        {
                            var r = session.Data.Read<string>(point.Address);
                            result = r;
                            if (r.IsSucceed)
                                pv.ValueText = r.Value ?? string.Empty;
                        }
                        else if (point.DataType == "datetime")
                        {
                            var r = session.Data.Read<DateTime>(point.Address);
                            result = r;
                            if (r.IsSucceed)
                                pv.ValueText = r.Value == default ? string.Empty : r.Value.ToString("yyyy-MM-dd HH:mm:ss");
                        }
                        else if (point.Count > 1)
                        {
                            var r = session.Data.Read(point.DataType, point.Address, point.Count);
                            result = r;
                            if (r.IsSucceed)
                                pv.ValueText = string.Join(", ", r.Value ?? Enumerable.Empty<object>());
                        }
                        else
                        {
                            var r = session.Data.Read(point.DataType, point.Address);
                            result = r;
                            if (r.IsSucceed && r.Value != null)
                            {
                                double? num = TryToDouble(r.Value);
                                if (num.HasValue && (point.Scale != 1 || point.Offset != 0))
                                {
                                    num = num.Value * point.Scale + point.Offset;
                                    pv.ValueText = num.Value.ToString("0.####");
                                }
                                else
                                {
                                    pv.ValueText = r.Value.ToString();
                                }
                                pv.ValueNum = num;
                            }
                        }

                        if (result != null && result.IsSucceed)
                            break;
                    }
                    catch (Exception ex)
                    {
                        result = IoTResult.Create().AddError(ex);
                    }
                }

                if (result != null && result.IsSucceed)
                {
                    pv.Quality = "Good";
                    ok++;
                }
                else
                {
                    pv.Quality = "Bad";
                    pv.ValueText = result?.ErrorText ?? "读取失败";
                    lastError = pv.ValueText;
                    fail++;
                }

                Latest[point.Id] = pv;
                roundValues[point.Id] = pv;

                if (saveHistory)
                {
                    HistoryWriter.Enqueue(new HistoryRecord
                    {
                        DeviceId = dev.Id,
                        PointId = point.Id,
                        PointName = point.Name,
                        ValueText = pv.ValueText,
                        ValueNum = pv.ValueNum,
                        Quality = pv.Quality,
                        Time = pv.Time,
                    });
                }

                AlarmEvaluator.CheckPoint(pv);

                if (strategy.PointDelayMs > 0)
                    await Task.Delay(strategy.PointDelayMs);
            }

            runtime.IsOnline = ok > 0 || session.IsOpen;
            runtime.LastRoundMs = sw.Elapsed.TotalMilliseconds;
            runtime.OkCount += ok;
            runtime.FailCount += fail;
            runtime.Rounds++;
            runtime.LastError = lastError;
            runtime.LastTime = DateTime.Now;

            Interlocked.Increment(ref TotalRounds);
            Interlocked.Add(ref TotalOk, ok);
            Interlocked.Add(ref TotalFail, fail);

            return roundValues;
        }

        private static double? TryToDouble(object value)
        {
            try
            {
                if (value is bool b)
                    return b ? 1 : 0;
                if (value is string)
                    return null;
                return Convert.ToDouble(value);
            }
            catch
            {
                return null;
            }
        }

        private static DeviceConfig CloneConfig(DeviceConfig d)
        {
            return new DeviceConfig
            {
                Id = d.Id,
                Name = d.Name,
                ProtocolKey = d.ProtocolKey,
                TransportKey = d.TransportKey,
                Ip = d.Ip,
                Port = d.Port,
                LocalPort = d.LocalPort,
                SerialPort = d.SerialPort,
                BaudRate = d.BaudRate,
                Parity = d.Parity,
                DataBits = d.DataBits,
                StopBits = d.StopBits,
                DevicePath = d.DevicePath,
                Station = d.Station,
                Rack = d.Rack,
                Slot = d.Slot,
                PlcVersion = d.PlcVersion,
                Endian = d.Endian,
                TimeOut = d.TimeOut,
                AutoReconnect = d.AutoReconnect,
                StrategyId = d.StrategyId,
                IsEnabled = d.IsEnabled,
            };
        }
    }
}