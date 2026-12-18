using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 点位管理
    /// </summary>
    public partial class PointManageViewModel : ListViewModelBase<PointConfig>
    {
        public List<string> DataTypeItems { get; } = new()
        {
            "bool","byte","int16","uint16","int32","uint32","int64","uint64","float","double","string","string2","datetime"
        };

        public List<DeviceConfig> DeviceList { get; private set; } = new();

        /// <summary>真实设备列表（不包含“全部设备”占位项，供新增/修改点位选择）</summary>
        public List<DeviceConfig> DeviceOptions { get; private set; } = new();

        [ObservableProperty]
        public partial DeviceConfig FilterDevice { get; set; }

        [ObservableProperty]
        public partial DeviceConfig DialogDevice { get; set; }

        [ObservableProperty]
        public partial string FilterText { get; set; } = string.Empty;

        public override async void UpdateList()
        {
            if (Busy())
                return;
            IsLoad = true;
            try
            {
                DeviceOptions = await Task.Run(() => DataDb.db.Select<DeviceConfig>().OrderBy(o => o.Id).ToList());
                var currentDeviceId = FilterDevice?.Id ?? 0;
                var allOption = new DeviceConfig { Id = 0, Name = Loc.T("全部设备") };
                DeviceList = new List<DeviceConfig> { allOption };
                DeviceList.AddRange(DeviceOptions);
                OnPropertyChanged(nameof(DeviceList));
                OnPropertyChanged(nameof(DeviceOptions));
                FilterDevice = DeviceList.FirstOrDefault(o => o.Id == currentDeviceId) ?? allOption;

                var deviceId = FilterDevice?.Id ?? 0;
                var filter = FilterText?.Trim() ?? "";
                var list = await Task.Run(() => DataDb.db.Select<PointConfig>()
                    .WhereIf(deviceId > 0, o => o.DeviceId == deviceId)
                    .WhereIf(!string.IsNullOrEmpty(filter), o => o.Name.Contains(filter) || o.Address.Contains(filter))
                    .OrderBy(o => o.DeviceId).OrderBy(o => o.Id).ToList());

                foreach (var p in list)
                    p.DeviceName = DeviceOptions.FirstOrDefault(o => o.Id == p.DeviceId)?.Name ?? "";
                DataList = list;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("加载点位失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        public override void Add()
        {
            if (!DeviceOptions.Any())
            {
                WindowNotification.Info(Loc.T("请先在“设备管理”中添加设备。"));
                return;
            }
            base.Add();
            DialogDevice = FilterDevice is { Id: > 0 }
                ? DeviceOptions.FirstOrDefault(o => o.Id == FilterDevice.Id) ?? DeviceOptions.First()
                : DeviceOptions.First();
        }

        public override void Edit(PointConfig obj)
        {
            base.Edit(obj);
            DialogDevice = DeviceOptions.FirstOrDefault(o => o.Id == obj.DeviceId) ?? DeviceOptions.FirstOrDefault();
        }

        public override void Save()
        {
            if (Busy())
                return;
            try
            {
                if (Dialog == null)
                {
                    IsOpen = false;
                    return;
                }
                if (string.IsNullOrWhiteSpace(Dialog.Name) || string.IsNullOrWhiteSpace(Dialog.Address))
                {
                    WindowNotification.Info(Loc.T("点位名称和地址不能为空。"));
                    return;
                }
                if (DialogDevice == null || DialogDevice.Id <= 0)
                {
                    WindowNotification.Info(Loc.T("请选择所属设备。"));
                    return;
                }
                Dialog.DeviceId = DialogDevice.Id;

                if (Dialog.Id == 0)
                    DataDb.db.Insert(Dialog).ExecuteAffrows();
                else
                    DataDb.db.Update<PointConfig>().SetSource(Dialog).ExecuteAffrows();

                IsOpen = false;
                WindowNotification.Success(Loc.T("保存成功。"));
                UpdateList();
                if (AcquisitionEngine.IsRunning)
                    WindowNotification.Info(Loc.T("采集运行中，配置将在下次启动采集时生效。"));
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("保存失败：") + ex.Message);
            }
        }

        public override async Task Delete(PointConfig obj)
        {
            if (Busy())
                return;
            var ok = await MessageBoxTip.Show($"确认删除点位[{obj.Name}]吗？", Loc.T("删除"), new[] { Loc.T("确认"), Loc.T("取消") });
            if (ok != Loc.T("确认"))
                return;
            try
            {
                DataDb.db.Delete<AlarmRule>().Where(o => o.PointId == obj.Id).ExecuteAffrows();
                DataDb.db.Delete<PointConfig>(obj).ExecuteAffrows();
                WindowNotification.Success(Loc.T("删除成功。"));
                UpdateList();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("删除失败：") + ex.Message);
            }
        }
    }
}
