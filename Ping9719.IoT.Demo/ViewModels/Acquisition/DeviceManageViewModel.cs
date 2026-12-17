using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 设备管理
    /// </summary>
    public partial class DeviceManageViewModel : ListViewModelBase<DeviceConfig>
    {
        public List<string> ProtocolKeys { get; } = DeviceFactory.Protocols.Select(o => o.Key).ToList();
        public List<string> TransportKeys { get; } = new() { "tcp", "serial", "udp" };
        public List<string> ParityItems { get; } = new() { "None", "Odd", "Even", "Mark", "Space" };
        public List<string> StopBitsItems { get; } = new() { "One", "Two", "OnePointFive" };
        public List<string> EndianItems { get; } = new() { "ABCD", "BADC", "CDAB", "DCBA" };

        public List<StrategyConfig> StrategyList { get; private set; } = new();

        [ObservableProperty]
        public partial StrategyConfig DialogStrategy { get; set; }

        [ObservableProperty]
        public partial string FilterText { get; set; } = string.Empty;

        #region 编辑框按协议/传输动态显隐
        [ObservableProperty]
        public partial bool ShowTcp { get; set; }

        [ObservableProperty]
        public partial bool ShowSerial { get; set; }

        [ObservableProperty]
        public partial bool ShowStation { get; set; }

        [ObservableProperty]
        public partial bool ShowRackSlot { get; set; }

        [ObservableProperty]
        public partial bool ShowVersion { get; set; }

        [ObservableProperty]
        public partial bool ShowEndian { get; set; }

        [ObservableProperty]
        public partial List<string> DialogVersionItems { get; set; } = new();

        /// <summary>
        /// 根据当前协议/传输刷新表单字段显隐（协议/传输下拉变化时由页面调用）
        /// </summary>
        public void RefreshFormFlags()
        {
            var proto = DeviceFactory.GetProtocol(Dialog?.ProtocolKey);
            var transport = Dialog?.TransportKey;
            ShowTcp = transport == "tcp" || transport == "udp";
            ShowSerial = transport == "serial";
            ShowStation = proto?.NeedStation == true;
            ShowRackSlot = proto?.NeedRackSlot == true;
            ShowEndian = proto?.NeedEndian == true;

            DialogVersionItems = proto?.Versions?.ToList() ?? new List<string>();
            ShowVersion = DialogVersionItems.Any();
            if (ShowVersion && Dialog != null && !DialogVersionItems.Contains(Dialog.PlcVersion))
                Dialog.PlcVersion = DialogVersionItems[0];
        }
        #endregion

        public override async void UpdateList()
        {
            if (Busy())
                return;
            IsLoad = true;
            try
            {
                StrategyList = await Task.Run(() => DataDb.db.Select<StrategyConfig>().ToList());
                OnPropertyChanged(nameof(StrategyList));

                var filter = FilterText?.Trim() ?? "";
                var list = await Task.Run(() => DataDb.db.Select<DeviceConfig>()
                    .WhereIf(!string.IsNullOrEmpty(filter), o => o.Name.Contains(filter))
                    .OrderBy(o => o.Id).ToList());

                foreach (var d in list)
                {
                    d.StrategyName = StrategyList.FirstOrDefault(o => o.Id == d.StrategyId)?.Name ?? "";
                    d.ProtocolName = DeviceFactory.GetProtocol(d.ProtocolKey)?.Name ?? d.ProtocolKey;
                    d.TransportName = DisplayConverter.Get(d.TransportKey);
                    d.EndpointText = d.TransportKey switch
                    {
                        "serial" => $"{d.SerialPort}  {d.BaudRate} {DisplayConverter.Get(d.Parity)} {d.DataBits} {DisplayConverter.Get(d.StopBits)}",
                        "hid" or "ble" => string.IsNullOrEmpty(d.DevicePath) ? "-" : d.DevicePath,
                        _ => $"{d.Ip}:{d.Port}",
                    };
                }
                DataList = list;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("加载设备失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        public override void Add()
        {
            base.Add();
            DialogStrategy = StrategyList.FirstOrDefault();
            RefreshFormFlags();
        }

        public override void Edit(DeviceConfig obj)
        {
            base.Edit(obj);
            DialogStrategy = StrategyList.FirstOrDefault(o => o.Id == obj.StrategyId) ?? StrategyList.FirstOrDefault();
            RefreshFormFlags();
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
                if (string.IsNullOrWhiteSpace(Dialog.Name))
                {
                    WindowNotification.Info(Loc.T("设备名称不能为空。"));
                    return;
                }
                var proto = DeviceFactory.GetProtocol(Dialog.ProtocolKey);
                if (proto == null)
                {
                    WindowNotification.Info(Loc.T("请选择协议。"));
                    return;
                }
                if (!proto.Transports.Contains(Dialog.TransportKey))
                {
                    WindowNotification.Info(Loc.F("协议[{0}]不支持传输方式[{1}]。", proto.Name, DisplayConverter.Get(Dialog.TransportKey)));
                    return;
                }
                if ((Dialog.TransportKey == "tcp" || Dialog.TransportKey == "udp"))
                {
                    if (string.IsNullOrWhiteSpace(Dialog.Ip))
                    {
                        WindowNotification.Info(Loc.T("IP 地址不能为空。"));
                        return;
                    }
                    if (Dialog.Port <= 0)
                    {
                        WindowNotification.Info(Loc.T("端口必须大于 0。"));
                        return;
                    }
                }
                if (Dialog.TransportKey == "serial" && string.IsNullOrWhiteSpace(Dialog.SerialPort))
                {
                    WindowNotification.Info(Loc.T("串口号不能为空。"));
                    return;
                }

                Dialog.StrategyId = DialogStrategy?.Id ?? 1;
                Dialog.Name = Dialog.Name.Trim();
                Dialog.Ip = Dialog.Ip?.Trim() ?? string.Empty;
                Dialog.SerialPort = Dialog.SerialPort?.Trim() ?? string.Empty;

                if (Dialog.Id == 0)
                    DataDb.db.Insert(Dialog).ExecuteAffrows();
                else
                    DataDb.db.Update<DeviceConfig>().SetSource(Dialog).ExecuteAffrows();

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

        public override async Task Delete(DeviceConfig obj)
        {
            if (Busy())
                return;
            var ok = await MessageBoxTip.Show(Loc.F("确认删除设备[{0}]及其点位、告警规则吗？", obj.Name), Loc.T("删除"), new[] { Loc.T("确认"), Loc.T("取消") });
            if (ok != Loc.T("确认"))
                return;
            try
            {
                DataDb.db.Delete<PointConfig>().Where(o => o.DeviceId == obj.Id).ExecuteAffrows();
                DataDb.db.Delete<AlarmRule>().Where(o => o.DeviceId == obj.Id).ExecuteAffrows();
                DataDb.db.Delete<DeviceConfig>(obj).ExecuteAffrows();
                WindowNotification.Success(Loc.T("删除成功。"));
                UpdateList();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("删除失败：") + ex.Message);
            }
        }

        /// <summary>
        /// 测试连接
        /// </summary>
        public async void TestConnect(DeviceConfig obj)
        {
            if (obj == null)
                return;
            var session = new DeviceSession { Kind = "protocol", Key = obj.ProtocolKey, Config = obj };
            try
            {
                var r = await session.OpenAsync();
                if (r.IsSucceed)
                    WindowNotification.Success(Loc.F("[{0}] 连接成功，耗时{1}ms。", obj.Name, session.OpenElapsedMs.ToString("F0")));
                else
                    WindowNotification.Error(Loc.F("[{0}] 连接失败：{1}", obj.Name, r.ErrorText));
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("连接异常：") + ex.Message);
            }
            finally
            {
                session.Close();
                session.Dispose();
            }
        }
    }
}
