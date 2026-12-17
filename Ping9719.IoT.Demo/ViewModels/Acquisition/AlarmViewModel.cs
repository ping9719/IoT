using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BaseUi;
using CommunityToolkit.Mvvm.ComponentModel;
using FreeSql;
using MiniExcelLibs;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 告警：规则管理 + 记录查询/确认/导出
    /// </summary>
    public partial class AlarmViewModel : ViewModelBase
    {
        public List<DeviceConfig> DeviceList { get; private set; } = new();
        public List<PointConfig> PointList { get; private set; } = new();
        public List<string> KindItems { get; } = new() { "Compare", "Bit", "Offline" };
        public List<string> CompareItems { get; } = new() { ">", "<", ">=", "<=", "==", "!=" };
        public List<string> LevelItems { get; } = new() { Loc.T("提示"), Loc.T("警告"), Loc.T("错误"), Loc.T("致命") };

        #region 规则
        [ObservableProperty]
        public partial List<AlarmRule> RuleList { get; set; } = new();

        [ObservableProperty]
        public partial bool IsOpenRule { get; set; }

        [ObservableProperty]
        public partial string RuleDialogHead { get; set; } = Loc.T("告警规则");

        [ObservableProperty]
        public partial AlarmRule RuleDialog { get; set; }

        [ObservableProperty]
        public partial DeviceConfig DialogDevice { get; set; }

        [ObservableProperty]
        public partial PointConfig DialogPoint { get; set; }

        [ObservableProperty]
        public partial bool IsLoad { get; set; }
        #endregion

        #region 记录
        [ObservableProperty]
        public partial List<AlarmRecord> RecordList { get; set; } = new();

        [ObservableProperty]
        public partial bool OnlyActive { get; set; }

        private int RecordPageIndex_ = 1;
        public int RecordPageIndex { get => RecordPageIndex_; set { SetProperty(ref RecordPageIndex_, value); QueryRecords(); } }
        public int RecordPageSize { get; set; } = 50;

        [ObservableProperty]
        public partial int RecordPageCount { get; set; } = 1;
        #endregion

        public void Init()
        {
            if (!DataDb.IsEnabled)
                return;
            DeviceList = DataDb.db.Select<DeviceConfig>().OrderBy(o => o.Id).ToList();
            OnPropertyChanged(nameof(DeviceList));
            UpdateRules();
            QueryRecords();
        }

        partial void OnDialogDeviceChanged(DeviceConfig value)
        {
            PointList = value == null
                ? new List<PointConfig>()
                : DataDb.db.Select<PointConfig>().Where(o => o.DeviceId == value.Id).OrderBy(o => o.Id).ToList();
            OnPropertyChanged(nameof(PointList));
            if (DialogPoint != null && DialogPoint.DeviceId != value?.Id)
                DialogPoint = null;
        }

        #region 规则 CRUD
        public void UpdateRules()
        {
            try
            {
                var devices = DataDb.db.Select<DeviceConfig>().ToList();
                var points = DataDb.db.Select<PointConfig>().ToList();
                var list = DataDb.db.Select<AlarmRule>().OrderBy(o => o.Id).ToList();
                foreach (var r in list)
                {
                    r.DeviceName = devices.FirstOrDefault(o => o.Id == r.DeviceId)?.Name ?? "";
                    r.PointName = r.PointId == 0 ? Loc.T("（设备）") : (points.FirstOrDefault(o => o.Id == r.PointId)?.Name ?? "");
                }
                RuleList = list;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("加载规则失败：") + ex.Message);
            }
        }

        public void AddRule()
        {
            if (!DeviceList.Any())
            {
                WindowNotification.Info(Loc.T("请先添加设备。"));
                return;
            }
            RuleDialog = new AlarmRule();
            DialogDevice = DeviceList.First();
            DialogPoint = PointList.FirstOrDefault();
            RuleDialogHead = Loc.T("告警规则-新增");
            IsOpenRule = true;
        }

        public void EditRule(AlarmRule rule)
        {
            RuleDialog = rule;
            DialogDevice = DeviceList.FirstOrDefault(o => o.Id == rule.DeviceId);
            DialogPoint = PointList.FirstOrDefault(o => o.Id == rule.PointId);
            RuleDialogHead = Loc.T("告警规则-编辑");
            IsOpenRule = true;
        }

        public void SaveRule()
        {
            try
            {
                if (RuleDialog == null)
                {
                    IsOpenRule = false;
                    return;
                }
                if (string.IsNullOrWhiteSpace(RuleDialog.Name))
                {
                    WindowNotification.Info(Loc.T("规则名称不能为空。"));
                    return;
                }
                if (DialogDevice == null)
                {
                    WindowNotification.Info(Loc.T("请选择设备。"));
                    return;
                }
                RuleDialog.DeviceId = DialogDevice.Id;
                RuleDialog.PointId = RuleDialog.Kind == "Offline" ? 0 : (DialogPoint?.Id ?? 0);
                if (RuleDialog.Kind != "Offline" && RuleDialog.PointId == 0)
                {
                    WindowNotification.Info(Loc.T("阈值/位规则需要选择点位。"));
                    return;
                }

                if (RuleDialog.Id == 0)
                    DataDb.db.Insert(RuleDialog).ExecuteAffrows();
                else
                    DataDb.db.Update<AlarmRule>().SetSource(RuleDialog).ExecuteAffrows();

                IsOpenRule = false;
                AlarmEvaluator.Reload();
                WindowNotification.Success(Loc.T("保存成功。"));
                UpdateRules();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("保存失败：") + ex.Message);
            }
        }

        public async void DeleteRule(AlarmRule rule)
        {
            var ok = await MessageBoxTip.Show(Loc.F("确认删除规则[{0}]吗？", rule.Name), Loc.T("删除"), new[] { Loc.T("确认"), Loc.T("取消") });
            if (ok != Loc.T("确认"))
                return;
            try
            {
                DataDb.db.Delete<AlarmRule>(rule).ExecuteAffrows();
                AlarmEvaluator.Reload();
                WindowNotification.Success(Loc.T("删除成功。"));
                UpdateRules();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("删除失败：") + ex.Message);
            }
        }
        #endregion

        #region 记录
        public async void QueryRecords()
        {
            if (!DataDb.IsEnabled || IsLoad)
                return;
            IsLoad = true;
            try
            {
                var active = OnlyActive;
                var paging = new PagingInfo(RecordPageIndex, RecordPageSize);
                RecordList = await DataDb.db.Select<AlarmRecord>()
                    .WhereIf(active, o => o.TimeTo == null)
                    .OrderByDescending(o => o.TimeGo)
                    .Page(paging).ToListAsync();
                RecordPageCount = paging.PageCount;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("查询告警失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        public void Ack(AlarmRecord rec)
        {
            if (rec == null || rec.IsAck)
                return;
            try
            {
                AlarmEvaluator.Ack(rec.Id, LocalStatic.UserInfo.User?.ShowName ?? "");
                WindowNotification.Success(Loc.T("已确认。"));
                QueryRecords();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("确认失败：") + ex.Message);
            }
        }

        public async void ExportRecords()
        {
            if (!AuthConverter.IsAuth((int)AuthEnum.数据导出))
            {
                WindowNotification.Warning(Loc.T("没有数据导出权限。"));
                return;
            }
            try
            {
                var topLevel = TopLevel.GetTopLevel(WindowHelper.GetActiveOrMainWindow());
                var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = Loc.T("导出告警记录"),
                    SuggestedFileName = $"告警记录{DateTime.Now:yyMMddHHmm}",
                    DefaultExtension = "xlsx",
                    FileTypeChoices = new[] { new FilePickerFileType(Loc.T("Excel文档")) { Patterns = new[] { "*.xlsx" } } },
                });
                if (file == null)
                    return;

                var active = OnlyActive;
                var sql = DataDb.db.Select<AlarmRecord>()
                    .WhereIf(active, o => o.TimeTo == null)
                    .OrderByDescending(o => o.TimeGo)
                    .ToSql(o => new
                    {
                        级别 = o.Level,
                        设备 = o.DeviceName,
                        点位 = o.PointName,
                        内容 = o.Text,
                        处理建议 = o.Solution,
                        触发时间 = o.TimeGo.ToString("yyyy-MM-dd HH:mm:ss"),
                        恢复时间 = o.TimeTo.HasValue ? o.TimeTo.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                        已确认 = o.IsAck,
                        确认人 = o.AckBy,
                    }, FieldAliasOptions.AsProperty);

                await DataDb.db.Ado.ExecuteReaderAsync((a) => MiniExcel.SaveAsAsync(file.Path.LocalPath, a.Object, overwriteFile: true), sql);
                WindowNotification.Success(Loc.T("导出成功。"));
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("导出失败：") + ex.Message);
            }
        }
        #endregion
    }
}
