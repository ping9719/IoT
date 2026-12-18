using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 实时监视
    /// </summary>
    public partial class RealtimeViewModel : ViewModelBase, IDisposable
    {
        public List<DeviceConfig> DeviceList { get; private set; } = new();

        [ObservableProperty]
        public partial DeviceConfig FilterDevice { get; set; }

        [ObservableProperty]
        public partial string StateText { get; set; } = "停止";

        [ObservableProperty]
        public partial bool IsRunning { get; set; }

        [ObservableProperty]
        public partial bool IsPaused { get; set; }

        [ObservableProperty]
        public partial bool HasData { get; set; }

        /// <summary>无数据占位提示是否显示（采集/读取过程中隐藏，避免界面闪烁）</summary>
        [ObservableProperty]
        public partial bool ShowEmpty { get; set; } = true;

        private bool isManualReading;

        public ObservableCollection<PointRow> LatestList { get; } = new();

        #region 写值弹框
        [ObservableProperty]
        public partial bool IsOpenWrite { get; set; }

        [ObservableProperty]
        public partial PointRow WritePoint { get; set; }

        [ObservableProperty]
        public partial string WriteValue { get; set; } = string.Empty;
        #endregion

        private readonly Dictionary<long, PointRow> rowMap = new();
        private DispatcherTimer timer;

        public void Init()
        {
            if (!DataDb.IsEnabled)
                return;

            if (timer == null)
            {
                var allOption = new DeviceConfig { Id = 0, Name = Loc.T("全部设备") };
                DeviceList = new List<DeviceConfig> { allOption };
                DeviceList.AddRange(DataDb.db.Select<DeviceConfig>().OrderBy(o => o.Id).ToList());
                OnPropertyChanged(nameof(DeviceList));
                FilterDevice = allOption;

                timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(200, LocalStatic.Config.Sys.UiRefreshMs)) };
                timer.Tick += (s, e) => Refresh();
                timer.Start();
            }
            Refresh();
        }

        private void Refresh()
        {
            try
            {
                StateText = AcquisitionEngine.State.ToString();
                IsRunning = AcquisitionEngine.State == EngineState.运行;
                IsPaused = AcquisitionEngine.State == EngineState.暂停;

                var deviceId = FilterDevice?.Id ?? 0;
                var latest = AcquisitionEngine.Latest.Values
                    .Where(o => deviceId == 0 || o.DeviceId == deviceId)
                    .OrderBy(o => o.DeviceId).ThenBy(o => o.PointId).Take(1000).ToList();

                //原位刷新，避免闪烁与选中丢失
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
                HasData = LatestList.Count > 0;
                ShowEmpty = !HasData && !IsRunning && !isManualReading;
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "实时监视刷新异常", LogsType.Error);
            }
        }

        public async void Start() { await AcquisitionEngine.StartAsync(); Refresh(); }
        public void Pause() { AcquisitionEngine.Pause(); Refresh(); }
        public void Resume() { AcquisitionEngine.Resume(); Refresh(); }
        public async void Stop() { await AcquisitionEngine.StopAsync(); Refresh(); }

        /// <summary>
        /// 手动采集（筛选设备或全部启用设备）
        /// </summary>
        public async void ManualRead()
        {
            if (AcquisitionEngine.IsRunning)
            {
                WindowNotification.Info(Loc.T("采集运行中，数据会自动刷新。"));
                return;
            }
            if (!DataDb.IsEnabled)
                return;

            isManualReading = true;
            ShowEmpty = false;
            try
            {
                if (FilterDevice != null && FilterDevice.Id > 0)
                {
                    await AcquisitionEngine.ManualRoundAsync(FilterDevice.Id);
                }
                else
                {
                    var devices = DataDb.db.Select<DeviceConfig>().Where(o => o.IsEnabled).ToList();
                    if (!devices.Any())
                    {
                        WindowNotification.Info(Loc.T("没有启用的采集设备，请先在“设备管理”中添加。"));
                        return;
                    }
                    foreach (var d in devices)
                        await AcquisitionEngine.ManualRoundAsync(d.Id);
                }
            }
            finally
            {
                isManualReading = false;
                Refresh();
            }
        }

        /// <summary>
        /// 打开写值弹框
        /// </summary>
        public void OpenWrite(PointRow pv)
        {
            if (pv == null)
                return;
            if (!AuthConverter.IsAuth((int)AuthEnum.实时监视))
            {
                WindowNotification.Warning(Loc.T("没有实时监视权限。"));
                return;
            }
            WritePoint = pv;
            WriteValue = pv.Quality == "Good" ? pv.ValueText : string.Empty;
            IsOpenWrite = true;
        }

        /// <summary>
        /// 保存写值
        /// </summary>
        public async void SaveWrite()
        {
            if (WritePoint == null)
            {
                IsOpenWrite = false;
                return;
            }
            if (string.IsNullOrEmpty(WriteValue))
            {
                WindowNotification.Info(Loc.T("写入值不能为空。"));
                return;
            }
            var r = await AcquisitionEngine.WritePointAsync(WritePoint.PointId, WriteValue);
            if (r.IsSucceed)
            {
                WindowNotification.Success(Loc.F("写入成功：{0} = {1}", WritePoint.PointName, WriteValue));
                IsOpenWrite = false;
            }
            else
            {
                WindowNotification.Error(Loc.T("写入失败：") + r.ErrorText);
            }
        }

        public void Dispose()
        {
            timer?.Stop();
            timer = null;
        }
    }
}
