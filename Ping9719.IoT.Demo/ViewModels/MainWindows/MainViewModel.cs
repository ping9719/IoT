using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class MainViewModel : ViewModelBase
    {
        /// <summary>
        /// 标题
        /// </summary>
        [ObservableProperty]
        public partial string Title { get; set; } = string.Empty;

        /// <summary>
        /// 时间
        /// </summary>
        [ObservableProperty]
        public partial DateTime Time { get; set; }

        #region 状态栏
        [ObservableProperty]
        public partial string EngineStateText { get; set; } = Loc.T("采集停止");

        [ObservableProperty]
        public partial string OnlineText { get; set; } = "Devices 0/0";

        [ObservableProperty]
        public partial string AlarmText { get; set; } = "告警 0";

        [ObservableProperty]
        public partial string OutboxText { get; set; } = "待发 0";

        [ObservableProperty]
        public partial bool HasAlarm { get; set; }

        /// <summary>
        /// 是否显示左侧工具树（记忆到 JsConfig）
        /// </summary>
        [ObservableProperty]
        public partial bool ShowToolTree { get; set; } = true;

        partial void OnShowToolTreeChanged(bool value)
        {
            try
            {
                LocalStatic.Config.Ui.ShowToolTree = value;
                LocalStatic.Config.Save();
            }
            catch { }
        }

        /// <summary>
        /// 打开指定工具（状态栏快捷入口）
        /// </summary>
        public void OpenTool(string key)
        {
            var tool = ToolCatalog.Find(key);
            if (tool == null)
                return;
            if (tool.Auth.HasValue && !AuthConverter.IsAuth((int)tool.Auth.Value))
            {
                WindowNotification.Warning(Loc.F("没有[{0}]的权限，请联系管理员。", tool.Title));
                return;
            }
            Workspace.Instance.Open(tool, LocalStatic.Config.Sys.AllowMultiOpen);
        }
        #endregion

        #region 界面语言
        [ObservableProperty]
        public partial bool IsChinese { get; set; } = true;

        [ObservableProperty]
        public partial bool IsEnglish { get; set; }

        private void RefreshLangFlags()
        {
            IsChinese = !Loc.IsEnglish;
            IsEnglish = Loc.IsEnglish;
        }

        /// <summary>切换语言：zh / en（保存到 JsConfig）</summary>
        public void SetLanguage(string lang)
        {
            Loc.SetLanguage(lang);
            RefreshLangFlags();
            try
            {
                LocalStatic.Config.Ui.Language = Loc.Current;
                LocalStatic.Config.Save();
            }
            catch { }
        }
        #endregion

        #region 外观主题
        [ObservableProperty]
        public partial bool IsThemeAuto { get; set; } = true;

        [ObservableProperty]
        public partial bool IsThemeLight { get; set; }

        [ObservableProperty]
        public partial bool IsThemeDark { get; set; }

        private void RefreshThemeFlags()
        {
            IsThemeAuto = ThemeService.Current == ThemeService.Auto;
            IsThemeLight = ThemeService.Current == ThemeService.Light;
            IsThemeDark = ThemeService.Current == ThemeService.Dark;
        }

        /// <summary>
        /// 切换外观主题：auto / light / dark（保存到 JsConfig）
        /// </summary>
        public void SetTheme(string mode)
        {
            mode = ThemeService.Normalize(mode);
            ThemeService.Apply(mode);
            RefreshThemeFlags();
            try
            {
                LocalStatic.Config.Ui.ThemeMode = mode;
                LocalStatic.Config.Save();
            }
            catch { }
        }
        #endregion

        /// <summary>
        /// 初始化界面数据
        /// </summary>
        public async void Init()
        {
            //恢复界面语言
            Loc.Init();
            Loc.SetLanguage(LocalStatic.Config.Ui.Language);
            RefreshLangFlags();
            Loc.LanguageChanged += () =>
            {
                Title = $"{LocalStatic.AppInfo.Name}  V{LocalStatic.AppInfo.Ver?.ToString(2)}";
                RefreshLangFlags();
                LocalStatic.UserInfo.NotifyLanguageChanged();
                OutboxText = Loc.F("待发 {0}", ForwardService.PendingCount);
                { var rts0 = AcquisitionEngine.Runtimes.Values; OnlineText = Loc.F("设备 {0}/{1}", rts0.Count(o => o.IsOnline), rts0.Count); }
                AlarmText = Loc.F("告警 {0}", AlarmEvaluator.Active.Count);
            };
            Title = $"{LocalStatic.AppInfo.Name}  V{LocalStatic.AppInfo.Ver?.ToString(2)}";

            //恢复外观主题状态
            ThemeService.Apply(LocalStatic.Config.Ui.ThemeMode);
            RefreshThemeFlags();

            //加载 窗体模式
            if (LocalStatic.Config.Sys.StartupFull && WindowHelper.GetMainWindow() != null)
                WindowHelper.GetMainWindow()!.WindowState = WindowState.Maximized;

            //恢复界面偏好
            ShowToolTree = LocalStatic.Config.Ui.ShowToolTree;

            //时钟与状态栏
            int tick = 0;
            while (true)
            {
                Time = DateTime.Now;
                var stateKey = AcquisitionEngine.State switch
                {
                    EngineState.运行 => "采集运行",
                    EngineState.暂停 => "采集暂停",
                    _ => "采集停止",
                };
                EngineStateText = Loc.T(stateKey);
                var rts = AcquisitionEngine.Runtimes.Values;
                OnlineText = Loc.F("设备 {0}/{1}", rts.Count(o => o.IsOnline), rts.Count);
                var alarmCount = AlarmEvaluator.Active.Count;
                AlarmText = Loc.F("告警 {0}", alarmCount);
                HasAlarm = alarmCount > 0;
                if (tick % 5 == 0)
                    OutboxText = Loc.F("待发 {0}", ForwardService.PendingCount);
                tick++;
                await Task.Delay(1000);
            }
        }

        /// <summary>
        /// 打开用户（登录/切换/退出）
        /// </summary>
        public async void OpenUser()
        {
            if (LocalStatic.UserInfo.IsLogin)
            {
                var userInfoView = new UserInfoView();
                await userInfoView.ShowDialog();
                userInfoView = null;
                if (!LocalStatic.UserInfo.IsLogin)
                {
                    WindowNotification.Info(Loc.T("您已退出登录。"));
                }
            }
            else
            {
                var userLoginView = new UserLoginView();
                await userLoginView.ShowDialog();
                userLoginView = null;
                if (LocalStatic.UserInfo.IsLogin)
                {
                    WindowNotification.Success(Loc.F("欢迎您：{0}", LocalStatic.UserInfo.User));
                }
            }

            //记住本次登录（下次启动免登录恢复）
            try
            {
                LocalStatic.Config.Ui.LastUser = LocalStatic.UserInfo.IsLogin ? (LocalStatic.UserInfo.User?.UserName ?? string.Empty) : string.Empty;
                LocalStatic.Config.Save();
            }
            catch { }
        }

        /// <summary>
        /// 打开日记目录
        /// </summary>
        public void OpenLog()
        {
            if (!System.IO.Directory.Exists(LocalStatic.LogDir))
            {
                WindowNotification.Info(Loc.T("暂时没有日志。"));
                return;
            }

            try
            {
                PlatformComp.OpenFolder(LocalStatic.LogDir);
            }
            catch (Exception)
            {
                WindowNotification.Error(Loc.T("打开日志目录失败。"));
            }
        }

        /// <summary>
        /// 打开帮助
        /// </summary>
        public void OpenHelp()
        {
            if (!System.IO.File.Exists(LocalStatic.DocPath))
            {
                WindowNotification.Info(Loc.T("帮助文档正在书写中。"));
                return;
            }

            try
            {
                PlatformComp.OpenFolder(LocalStatic.DocPath);
            }
            catch (Exception)
            {
                WindowNotification.Error(Loc.T("打开帮助文档失败。"));
            }
        }

        /// <summary>
        /// 打开授权
        /// </summary>
        public async void SoftAuth()
        {
            var isok = await SoftAuthView.Show(false);
            if (isok)
            {
                WindowNotification.Success(Loc.T("你已激活授权。"), Loc.T("提示"));
            }
        }

        /// <summary>
        /// 打开关于
        /// </summary>
        public async void OpenWe()
        {
            var aboutView = new AboutView();
            await aboutView.ShowDialog();
            aboutView = null;
        }

        /// <summary>
        /// 关闭全部标签
        /// </summary>
        public void CloseAllTabs() => Workspace.Instance.CloseAll();

        /// <summary>
        /// 重置布局
        /// </summary>
        public void ResetLayout() => Workspace.Instance.ResetLayout();

        /// <summary>
        /// 退出
        /// </summary>
        public void Exit()
        {
            WindowHelper.GetMainWindow()?.Close();
        }

        /// <summary>
        /// 导出配置（设备/点位/策略/告警规则/转发通道 → json）
        /// </summary>
        public async void ExportConfig()
        {
            try
            {
                if (!DataDb.IsEnabled)
                {
                    WindowNotification.Info(Loc.T("数据库尚未初始化完成。"));
                    return;
                }
                if (!AuthConverter.IsAuth((int)AuthEnum.设备管理))
                {
                    WindowNotification.Warning(Loc.T("没有配置导出权限。"));
                    return;
                }

                var topLevel = TopLevel.GetTopLevel(WindowHelper.GetActiveOrMainWindow());
                var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = Loc.T("导出配置"),
                    SuggestedFileName = $"采集配置{DateTime.Now:yyMMddHHmm}",
                    DefaultExtension = "json",
                    FileTypeChoices = new[] { new FilePickerFileType(Loc.T("JSON配置")) { Patterns = new[] { "*.json" } } },
                });
                if (file == null)
                    return;

                var cfg = new ConfigPackage
                {
                    Devices = DataDb.db.Select<DeviceConfig>().ToList(),
                    Points = DataDb.db.Select<PointConfig>().ToList(),
                    Strategies = DataDb.db.Select<StrategyConfig>().ToList(),
                    AlarmRules = DataDb.db.Select<AlarmRule>().ToList(),
                    ForwardChannels = DataDb.db.Select<ForwardChannel>().ToList(),
                };
                var json = JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(file.Path.LocalPath, json);
                WindowNotification.Success(Loc.T("配置导出成功。"));
                Logs.Write($"导出配置到 {file.Path.LocalPath}", LogsType.Config);
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("导出配置失败：") + ex.Message);
            }
        }

        /// <summary>
        /// 导入配置（覆盖现有配置）
        /// </summary>
        public async void ImportConfig()
        {
            try
            {
                if (!DataDb.IsEnabled)
                {
                    WindowNotification.Info(Loc.T("数据库尚未初始化完成。"));
                    return;
                }
                if (!AuthConverter.IsAuth((int)AuthEnum.设备管理))
                {
                    WindowNotification.Warning(Loc.T("没有配置导入权限。"));
                    return;
                }
                if (AcquisitionEngine.IsRunning)
                {
                    WindowNotification.Info(Loc.T("请先停止采集再导入配置。"));
                    return;
                }

                var topLevel = TopLevel.GetTopLevel(WindowHelper.GetActiveOrMainWindow());
                var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = Loc.T("导入配置"),
                    AllowMultiple = false,
                    FileTypeFilter = new[] { new FilePickerFileType(Loc.T("JSON配置")) { Patterns = new[] { "*.json" } } },
                });
                var file = files?.FirstOrDefault();
                if (file == null)
                    return;

                var json = await File.ReadAllTextAsync(file.Path.LocalPath);
                var cfg = JsonSerializer.Deserialize<ConfigPackage>(json);
                if (cfg == null)
                {
                    WindowNotification.Error(Loc.T("配置文件解析失败。"));
                    return;
                }

                var ok = await MessageBoxTip.Show(Loc.F("将覆盖现有配置：设备{0}、点位{1}、策略{2}、告警规则{3}、转发通道{4}。确认导入？", cfg.Devices.Count, cfg.Points.Count, cfg.Strategies.Count, cfg.AlarmRules.Count, cfg.ForwardChannels.Count), Loc.T("导入配置"), new[] { Loc.T("确认"), Loc.T("取消") });
                if (ok != Loc.T("确认"))
                    return;

                DataDb.db.Delete<DeviceConfig>().Where("1=1").ExecuteAffrows();
                DataDb.db.Delete<PointConfig>().Where("1=1").ExecuteAffrows();
                DataDb.db.Delete<StrategyConfig>().Where("1=1").ExecuteAffrows();
                DataDb.db.Delete<AlarmRule>().Where("1=1").ExecuteAffrows();
                DataDb.db.Delete<ForwardChannel>().Where("1=1").ExecuteAffrows();

                if (cfg.Strategies.Any()) DataDb.db.Insert(cfg.Strategies).ExecuteAffrows();
                if (cfg.Devices.Any()) DataDb.db.Insert(cfg.Devices).ExecuteAffrows();
                if (cfg.Points.Any()) DataDb.db.Insert(cfg.Points).ExecuteAffrows();
                if (cfg.AlarmRules.Any()) DataDb.db.Insert(cfg.AlarmRules).ExecuteAffrows();
                if (cfg.ForwardChannels.Any()) DataDb.db.Insert(cfg.ForwardChannels).ExecuteAffrows();

                ForwardService.ReloadChannels();
                AlarmEvaluator.Reload();
                WindowNotification.Success(Loc.T("配置导入成功。"));
                Logs.Write($"导入配置 {file.Path.LocalPath}", LogsType.Config);
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("导入配置失败：") + ex.Message);
            }
        }
    }

    /// <summary>
    /// 配置导入导出包
    /// </summary>
    public class ConfigPackage
    {
        public List<DeviceConfig> Devices { get; set; } = new();
        public List<PointConfig> Points { get; set; } = new();
        public List<StrategyConfig> Strategies { get; set; } = new();
        public List<AlarmRule> AlarmRules { get; set; } = new();
        public List<ForwardChannel> ForwardChannels { get; set; } = new();
    }
}
