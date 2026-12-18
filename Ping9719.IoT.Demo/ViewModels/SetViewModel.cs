using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class SetViewModel : ViewModelBase
    {
        //记忆最大数量下拉框
        public List<int> SaveLoginCountData { get => new List<int> { 3, 5, 7, 10 }; }
        //日志缓存时间下拉框
        public Dictionary<int, string> LogTimeData { get => new Dictionary<int, string>() { { 7, "一周" }, { 30, "一月" }, { 91, "三月" }, { 182, "半年" }, { 365, "一年" }, { 1095, "三年" }, { -1, "永久" } }; }

        #region 页面输入信息

        [ObservableProperty]
        public partial bool Powerboot { get; set; }

        [ObservableProperty]
        public partial int PowerbootDelay { get; set; }

        [ObservableProperty]
        public partial bool StartupFull { get; set; }

        [ObservableProperty]
        public partial bool IsTouch { get; set; }

        [ObservableProperty]
        public partial bool IsSaveLogin { get; set; }

        [ObservableProperty]
        public partial int SaveLoginCount { get; set; }

        [ObservableProperty]
        public partial KeyValuePair<int, string> SaveLogDay { get; set; } = new KeyValuePair<int, string>(30, "一月");

        [ObservableProperty]
        public partial KeyValuePair<int, string> SaveDataDay { get; set; } = new KeyValuePair<int, string>(1095, "三年");

        [ObservableProperty]
        public partial int HistoryFlushMs { get; set; } = 1000;

        [ObservableProperty]
        public partial int UiRefreshMs { get; set; } = 500;

        [ObservableProperty]
        public partial bool AllowMultiOpen { get; set; }

        [ObservableProperty]
        public partial bool RememberGroupExpand { get; set; } = true;
        #endregion

        /// <summary>
        /// 刷新界面
        /// </summary>
        public void Update()
        {
            try
            {
                LocalStatic.Config.Update();
                Powerboot = LocalStatic.Config.Sys.Powerboot;
                PowerbootDelay = LocalStatic.Config.Sys.PowerbootDelay;
                StartupFull = LocalStatic.Config.Sys.StartupFull;
                IsTouch = LocalStatic.Config.Sys.IsTouch;
                IsSaveLogin = LocalStatic.Config.Sys.IsSaveLogin;
                SaveLoginCount = LocalStatic.Config.Sys.SaveLoginCount;
                SaveLogDay = LogTimeData.FirstOrDefault(o => o.Key == LocalStatic.Config.Sys.SaveLogDay);
                SaveDataDay = LogTimeData.FirstOrDefault(o => o.Key == LocalStatic.Config.Sys.SaveDataDay);
                HistoryFlushMs = LocalStatic.Config.Sys.HistoryFlushMs;
                UiRefreshMs = LocalStatic.Config.Sys.UiRefreshMs;
                AllowMultiOpen = LocalStatic.Config.Sys.AllowMultiOpen;
                RememberGroupExpand = LocalStatic.Config.Sys.RememberGroupExpand;
            }
            catch (Exception ex)
            {
                WindowNotification.Info(Loc.T("获取配置失败。") + ex.Message);
            }
        }

        /// <summary>
        /// 保存
        /// </summary>
        public void Save()
        {
            try
            {
                LocalStatic.Config.Sys.Powerboot = Powerboot;
                LocalStatic.Config.Sys.PowerbootDelay = PowerbootDelay;
                LocalStatic.Config.Sys.StartupFull = StartupFull;
                LocalStatic.Config.Sys.IsTouch = IsTouch;
                LocalStatic.Config.Sys.IsSaveLogin = IsSaveLogin;
                LocalStatic.Config.Sys.SaveLoginCount = SaveLoginCount;
                LocalStatic.Config.Sys.SaveLogDay = SaveLogDay.Key;
                LocalStatic.Config.Sys.SaveDataDay = SaveDataDay.Key;
                LocalStatic.Config.Sys.HistoryFlushMs = HistoryFlushMs;
                LocalStatic.Config.Sys.UiRefreshMs = UiRefreshMs;
                LocalStatic.Config.Sys.AllowMultiOpen = AllowMultiOpen;
                LocalStatic.Config.Sys.RememberGroupExpand = RememberGroupExpand;
                if (!RememberGroupExpand)
                    LocalStatic.Config.Ui.CollapsedToolGroups = new List<string>();
                LocalStatic.Config.Save();
                WindowNotification.Success(Loc.T("保存成功。"));

                TouchKeyboard.Enabled = IsTouch;
                PlatformComp.SetAutoStartup(Powerboot, System.IO.Path.GetFileNameWithoutExtension(LocalStatic.AppName), LocalStatic.AppPath);
            }
            catch (Exception ex)
            {
                LocalStatic.Config.Update();
                WindowNotification.Error(Loc.T("保存失败。") + ex.Message);
            }
        }
    }
}
