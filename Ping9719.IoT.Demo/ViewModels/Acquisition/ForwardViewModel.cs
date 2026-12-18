using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BaseUi;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniExcelLibs;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 转发点位绑定行
    /// </summary>
    public partial class BindingRow : ObservableObject
    {
        [ObservableProperty]
        public partial PointConfig SelectedPoint { get; set; }

        [ObservableProperty]
        public partial string Alias { get; set; } = string.Empty;
    }

    /// <summary>
    /// 转发设置：通道管理 + 点位绑定 + 模板 + 测试发送 + 日志
    /// </summary>
    public partial class ForwardViewModel : ViewModelBase
    {
        public List<DeviceConfig> DeviceList { get; private set; } = new();
        private DeviceConfig allDeviceOption = new() { Id = 0, Name = Loc.T("全部设备") };
        public List<PointConfig> AvailablePoints { get; private set; } = new();
        public List<string> KindItems { get; } = new() { "Http", "Tcp", "Udp", "Serial" };
        public List<string> HttpMethodItems { get; } = new() { "POST", "GET" };

        [ObservableProperty]
        public partial List<ForwardChannel> ChannelList { get; set; } = new();

        [ObservableProperty]
        public partial bool IsOpenChannel { get; set; }

        [ObservableProperty]
        public partial string ChannelDialogHead { get; set; } = Loc.T("转发通道");

        [ObservableProperty]
        public partial ForwardChannel ChannelDialog { get; set; }

        [ObservableProperty]
        public partial DeviceConfig DialogDevice { get; set; }

        [ObservableProperty]
        public partial string PreviewText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsLoad { get; set; }

        public ObservableCollection<BindingRow> BindingRows { get; } = new();

        #region 日志
        [ObservableProperty]
        public partial List<ForwardLog> LogList { get; set; } = new();

        [ObservableProperty]
        public partial List<ForwardOutbox> OutboxList { get; set; } = new();

        [ObservableProperty]
        public partial string OutboxCountText { get; set; } = "Pending 0";

        private int LogPageIndex_ = 1;
        public int LogPageIndex { get => LogPageIndex_; set { SetProperty(ref LogPageIndex_, value); QueryLogs(); } }
        public int LogPageSize { get; set; } = 50;

        [ObservableProperty]
        public partial int LogPageCount { get; set; } = 1;
        #endregion

        public void Init()
        {
            if (!DataDb.IsEnabled)
                return;
            allDeviceOption = new DeviceConfig { Id = 0, Name = Loc.T("全部设备") };
            DeviceList = new List<DeviceConfig> { allDeviceOption };
            DeviceList.AddRange(DataDb.db.Select<DeviceConfig>().OrderBy(o => o.Id).ToList());
            OnPropertyChanged(nameof(DeviceList));
            DialogDevice = allDeviceOption;
            LoadAvailablePoints(allDeviceOption);
            UpdateChannels();
            QueryLogs();
            QueryOutbox();
        }

        private void LoadAvailablePoints(DeviceConfig value)
        {
            AvailablePoints = value == null || value.Id <= 0
                ? DataDb.db.Select<PointConfig>().OrderBy(o => o.DeviceId).OrderBy(o => o.Id).ToList()
                : DataDb.db.Select<PointConfig>().Where(o => o.DeviceId == value.Id).OrderBy(o => o.Id).ToList();
            OnPropertyChanged(nameof(AvailablePoints));
        }

        partial void OnDialogDeviceChanged(DeviceConfig value) => LoadAvailablePoints(value);

        public void UpdateChannels()
        {
            try
            {
                ChannelList = DataDb.db.Select<ForwardChannel>().OrderBy(o => o.Id).ToList();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("加载通道失败：") + ex.Message);
            }
        }

        public void AddChannel()
        {
            ChannelDialog = new ForwardChannel();
            DialogDevice = allDeviceOption;
            LoadAvailablePoints(allDeviceOption);
            BindingRows.Clear();
            PreviewText = string.Empty;
            ChannelDialogHead = Loc.T("转发通道-新增");
            IsOpenChannel = true;
        }

        public void EditChannel(ForwardChannel ch)
        {
            ChannelDialog = ch;
            DialogDevice = DeviceList.FirstOrDefault(o => o.Id == ch.DeviceId) ?? allDeviceOption;
            LoadAvailablePoints(DialogDevice);
            BindingRows.Clear();
            foreach (var b in ForwardService.ParseBindings(ch.Bindings))
            {
                BindingRows.Add(new BindingRow
                {
                    SelectedPoint = AvailablePoints.FirstOrDefault(o => o.Id == b.PointId),
                    Alias = b.Alias,
                });
            }
            PreviewText = string.Empty;
            ChannelDialogHead = Loc.T("转发通道-编辑");
            IsOpenChannel = true;
        }

        public void AddBinding()
        {
            BindingRows.Add(new BindingRow { SelectedPoint = AvailablePoints.FirstOrDefault(), Alias = $"P{BindingRows.Count + 1}" });
        }

        public void RemoveBinding(BindingRow row)
        {
            BindingRows.Remove(row);
        }

        public void SaveChannel()
        {
            try
            {
                if (ChannelDialog == null)
                {
                    IsOpenChannel = false;
                    return;
                }
                if (string.IsNullOrWhiteSpace(ChannelDialog.Name) || string.IsNullOrWhiteSpace(ChannelDialog.Target))
                {
                    WindowNotification.Info(Loc.T("通道名称和目标不能为空。"));
                    return;
                }
                ChannelDialog.DeviceId = DialogDevice?.Id ?? 0;
                ChannelDialog.Bindings = JsonSerializer.Serialize(BindingRows
                    .Where(o => o.SelectedPoint != null && !string.IsNullOrWhiteSpace(o.Alias))
                    .Select(o => new ForwardBinding { PointId = o.SelectedPoint.Id, Alias = o.Alias.Trim() }).ToList());

                if (ChannelDialog.Id == 0)
                    DataDb.db.Insert(ChannelDialog).ExecuteAffrows();
                else
                    DataDb.db.Update<ForwardChannel>().SetSource(ChannelDialog).ExecuteAffrows();

                IsOpenChannel = false;
                ForwardService.ReloadChannels();
                WindowNotification.Success(Loc.T("保存成功。"));
                UpdateChannels();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("保存失败：") + ex.Message);
            }
        }

        public async void DeleteChannel(ForwardChannel ch)
        {
            var ok = await MessageBoxTip.Show(Loc.F("确认删除通道[{0}]吗？", ch.Name), Loc.T("删除"), new[] { Loc.T("确认"), Loc.T("取消") });
            if (ok != Loc.T("确认"))
                return;
            try
            {
                DataDb.db.Delete<ForwardOutbox>().Where(o => o.ChannelId == ch.Id).ExecuteAffrows();
                DataDb.db.Delete<ForwardChannel>(ch).ExecuteAffrows();
                ForwardService.ReloadChannels();
                WindowNotification.Success(Loc.T("删除成功。"));
                UpdateChannels();
                QueryOutbox();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("删除失败：") + ex.Message);
            }
        }

        /// <summary>
        /// 预览报文（用最新采集值，没有则用null）
        /// </summary>
        public void Preview()
        {
            if (ChannelDialog == null)
                return;
            var dev = DialogDevice ?? new DeviceConfig { Name = Loc.T("全部设备") };
            var values = new Dictionary<long, PointValue>();
            foreach (var row in BindingRows)
            {
                if (row.SelectedPoint == null)
                    continue;
                if (AcquisitionEngine.Latest.TryGetValue(row.SelectedPoint.Id, out var pv))
                    values[row.SelectedPoint.Id] = pv;
            }
            var bindings = JsonSerializer.Serialize(BindingRows
                .Where(o => o.SelectedPoint != null && !string.IsNullOrWhiteSpace(o.Alias))
                .Select(o => new ForwardBinding { PointId = o.SelectedPoint.Id, Alias = o.Alias.Trim() }).ToList());
            var tmp = new ForwardChannel { Template = ChannelDialog.Template, Bindings = bindings };
            PreviewText = ForwardService.Render(tmp, dev, values);
        }

        /// <summary>
        /// 测试发送
        /// </summary>
        public async void TestSend()
        {
            if (ChannelDialog == null)
                return;
            Preview();
            var payload = PreviewText;
            if (string.IsNullOrWhiteSpace(payload))
            {
                WindowNotification.Info(Loc.T("报文为空。"));
                return;
            }
            IsLoad = true;
            try
            {
                var r = await ForwardService.TestSendAsync(ChannelDialog, payload);
                if (r.IsSucceed)
                    WindowNotification.Success(Loc.T("测试发送成功。"));
                else
                    WindowNotification.Error(Loc.T("测试发送失败：") + r.ErrorText);
                QueryLogs();
            }
            finally
            {
                IsLoad = false;
            }
        }

        public async void QueryLogs()
        {
            if (!DataDb.IsEnabled)
                return;
            try
            {
                var paging = new PagingInfo(LogPageIndex, LogPageSize);
                LogList = await DataDb.db.Select<ForwardLog>().OrderByDescending(o => o.Time).Page(paging).ToListAsync();
                LogPageCount = paging.PageCount;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("查询转发日志失败：") + ex.Message);
            }
        }

        public void QueryOutbox()
        {
            if (!DataDb.IsEnabled)
                return;
            try
            {
                OutboxList = DataDb.db.Select<ForwardOutbox>().OrderByDescending(o => o.Time).Take(200).ToList();
                OutboxCountText = Loc.F("待发 {0}", ForwardService.PendingCount);
            }
            catch { }
        }

        /// <summary>
        /// 清空失败放弃的队列
        /// </summary>
        public void ClearFailed()
        {
            try
            {
                var n = DataDb.db.Delete<ForwardOutbox>().Where(o => o.Status == 2).ExecuteAffrows();
                WindowNotification.Success(Loc.F("已清理{0}条放弃记录。", n));
                QueryOutbox();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("清理失败：") + ex.Message);
            }
        }
    }
}
