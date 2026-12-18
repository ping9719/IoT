using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 主页仪表盘：采集控制 + 实时数据 + 设备统计 + 活动告警
    /// </summary>
    public partial class HomeViewModel : ViewModelBase, IDisposable
    {
        [ObservableProperty]
        public partial string EngineStateText { get; set; } = "Stopped";

        [ObservableProperty]
        public partial string OnlineText { get; set; } = "0/0";

        [ObservableProperty]
        public partial string TodayCountText { get; set; } = "0";

        [ObservableProperty]
        public partial string AlarmCountText { get; set; } = "0";

        [ObservableProperty]
        public partial string OutboxText { get; set; } = "0";

        [ObservableProperty]
        public partial string RoundText { get; set; } = "Rounds 0, OK 0, Failed 0";

        [ObservableProperty]
        public partial bool IsRunning { get; set; }

        [ObservableProperty]
        public partial bool IsPaused { get; set; }

        [ObservableProperty]
        public partial bool HasAlarm { get; set; }

        [ObservableProperty]
        public partial bool HasLatest { get; set; }

        [ObservableProperty]
        public partial bool HasRuntime { get; set; }

        [ObservableProperty]
        public partial bool HasAlarms { get; set; }

        public ObservableCollection<PointRow> LatestList { get; } = new();
        public ObservableCollection<RuntimeRow> RuntimeList { get; } = new();
        public ObservableCollection<AlarmRecord> AlarmList { get; } = new();

        private readonly Dictionary<long, PointRow> rowMap = new();
        private readonly Dictionary<long, RuntimeRow> runtimeMap = new();
        private string alarmSignature = string.Empty;
        private DispatcherTimer timer;
        private int tick;

        public void Init()
        {
            if (timer != null)
                return;
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(200, LocalStatic.Config.Sys.UiRefreshMs)) };
            timer.Tick += (s, e) => Refresh();
            timer.Start();
            Refresh();
        }

        private void Refresh()
        {
            try
            {
                EngineStateText = AcquisitionEngine.State switch
                {
                    EngineState.运行 => Loc.T("采集运行"),
                    EngineState.暂停 => Loc.T("采集暂停"),
                    _ => Loc.T("采集停止"),
                };
                IsRunning = AcquisitionEngine.State == EngineState.运行;
                IsPaused = AcquisitionEngine.State == EngineState.暂停;

                var rts = AcquisitionEngine.Runtimes.Values.OrderBy(o => o.DeviceId).ToList();
                OnlineText = $"{rts.Count(o => o.IsOnline)}/{rts.Count}";
                var alarmCount = AlarmEvaluator.Active.Count;
                AlarmCountText = alarmCount.ToString();
                HasAlarm = alarmCount > 0;
                RoundText = Loc.F("轮次 {0}，成功 {1}，失败 {2}", AcquisitionEngine.TotalRounds, AcquisitionEngine.TotalOk, AcquisitionEngine.TotalFail);

                //原位刷新（不清空重填），避免闪烁与选中丢失
                SyncPoints(AcquisitionEngine.Latest.Values.OrderBy(o => o.DeviceId).ThenBy(o => o.PointId).Take(500).ToList());
                SyncRuntimes(rts);
                SyncAlarms();

                tick++;
                if (tick % 10 == 1)
                {
                    OutboxText = ForwardService.PendingCount.ToString();
                    if (DataDb.IsEnabled)
                    {
                        var today = DateTime.Now.Date;
                        Task.Run(() =>
                        {
                            try
                            {
                                var count = DataDb.db.Select<HistoryRecord>().Where(o => o.Time >= today).Count();
                                Dispatcher.UIThread.Post(() => TodayCountText = count.ToString());
                            }
                            catch { }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "主页刷新异常", LogsType.Error);
            }
        }

        private void SyncPoints(List<PointValue> latest)
        {
            var ids = new HashSet<long>(latest.Select(o => o.PointId));
            for (int i = LatestList.Count - 1; i >= 0; i--)
            {
                if (!ids.Contains(LatestList[i].PointId))
                {
                    rowMap.Remove(LatestList[i].PointId);
                    LatestList.RemoveAt(i);
                }
            }
            foreach (var pv in latest)
            {
                if (!rowMap.TryGetValue(pv.PointId, out var row))
                {
                    row = new PointRow { PointId = pv.PointId };
                    rowMap[pv.PointId] = row;
                    LatestList.Add(row);
                }
                row.UpdateFrom(pv);
            }
            HasLatest = LatestList.Count > 0;
        }

        private void SyncRuntimes(List<DeviceRuntime> rts)
        {
            var ids = new HashSet<long>(rts.Select(o => o.DeviceId));
            for (int i = RuntimeList.Count - 1; i >= 0; i--)
            {
                if (!ids.Contains(RuntimeList[i].DeviceId))
                {
                    runtimeMap.Remove(RuntimeList[i].DeviceId);
                    RuntimeList.RemoveAt(i);
                }
            }
            foreach (var rt in rts)
            {
                if (!runtimeMap.TryGetValue(rt.DeviceId, out var row))
                {
                    row = new RuntimeRow { DeviceId = rt.DeviceId };
                    runtimeMap[rt.DeviceId] = row;
                    RuntimeList.Add(row);
                }
                row.UpdateFrom(rt);
            }
            HasRuntime = RuntimeList.Count > 0;
        }

        private void SyncAlarms()
        {
            var alarms = AlarmEvaluator.Active.Values.OrderByDescending(o => o.TimeGo).ToList();
            var sig = string.Join("|", alarms.Select(o => $"{o.RuleId}:{o.TimeGo.Ticks}:{o.TimeTo?.Ticks}:{o.IsAck}"));
            if (sig == alarmSignature)
                return;
            alarmSignature = sig;
            AlarmList.Clear();
            foreach (var al in alarms)
                AlarmList.Add(al);
            HasAlarms = AlarmList.Count > 0;
        }

        public async void Start()
        {
            await AcquisitionEngine.StartAsync();
            Refresh();
        }

        public void Pause()
        {
            AcquisitionEngine.Pause();
            Refresh();
        }

        public void Resume()
        {
            AcquisitionEngine.Resume();
            Refresh();
        }

        public async void Stop()
        {
            await AcquisitionEngine.StopAsync();
            Refresh();
        }

        public void Dispose()
        {
            timer?.Stop();
            timer = null;
        }
    }
}