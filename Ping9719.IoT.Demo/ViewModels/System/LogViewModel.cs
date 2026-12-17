using BaseUi;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 日志审计（数据库 SysLog）
    /// </summary>
    public partial class LogViewModel : ViewModelBase
    {
        public List<string> TypeItems { get; } = new List<string> { Loc.T("全部"), "Info", "Warning", "Error", "Device", "Acquisition", "AcquisitionError", "Forward", "ForwardError", "Config", "Dialog", "Api", "Notification", "DbInfo", "DbError" };

        [ObservableProperty]
        public partial string TypeFilter { get; set; } = Loc.T("全部");

        [ObservableProperty]
        public partial string TextFilter { get; set; } = string.Empty;

        [ObservableProperty]
        public partial List<SysLog> DataList { get; set; } = new();

        [ObservableProperty]
        public partial bool IsLoad { get; set; }

        private int PageIndex_ = 1;
        public int PageIndex { get => PageIndex_; set { SetProperty(ref PageIndex_, value); Query(); } }
        public int PageSize { get; set; } = 100;

        [ObservableProperty]
        public partial int PageCount { get; set; } = 1;

        public async void Query()
        {
            if (!DataDb.IsEnabled || IsLoad)
                return;
            IsLoad = true;
            try
            {
                var type = TypeFilter;
                var text = TextFilter?.Trim() ?? "";
                var paging = new PagingInfo(PageIndex, PageSize);
                DataList = await DataDb.db.Select<SysLog>()
                    .WhereIf(type != "全部", o => o.Type == type)
                    .WhereIf(!string.IsNullOrEmpty(text), o => o.Text.Contains(text))
                    .OrderByDescending(o => o.Time)
                    .Page(paging).ToListAsync();
                PageCount = paging.PageCount;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("查询日志失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        public void OpenFolder()
        {
            try
            {
                PlatformComp.OpenFolder(LocalStatic.LogDir);
            }
            catch
            {
                WindowNotification.Error(Loc.T("打开日志目录失败。"));
            }
        }
    }
}
