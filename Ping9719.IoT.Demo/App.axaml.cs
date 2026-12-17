using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Ping9719.AvaloniaEx;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class App : Application
    {
        Mutex mutex;

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        /// <summary>
        /// 应用 Avalonia Fluent 内置控件文案（TextBox 右键菜单、文件选择、滚动条等）。
        /// 官方英文原版与中文翻译分别维护在 Resources/Avalonia/FluentStrings.*.xaml，切换语言时覆盖应用资源。
        /// </summary>
        private static System.Collections.Generic.Dictionary<string, string> fluentZh;
        private static System.Collections.Generic.Dictionary<string, string> fluentEn;

        private static System.Collections.Generic.Dictionary<string, string> LoadFluentMap(string lang)
        {
            var map = new System.Collections.Generic.Dictionary<string, string>();
            var path = Path.Combine(AppContext.BaseDirectory, "Resources", "Avalonia", $"FluentStrings.{lang}.xaml");
            if (!File.Exists(path))
                return map;
            using var stream = File.OpenRead(path);
            var doc = System.Xml.Linq.XDocument.Load(stream);
            var xamlNs = System.Xml.Linq.XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml");
            if (doc.Root == null)
                return map;
            foreach (var el in doc.Root.Elements())
            {
                if (el.Name.LocalName != "String")
                    continue;
                var key = el.Attribute(xamlNs + "Key")?.Value;
                if (!string.IsNullOrEmpty(key))
                    map[key] = el.Value;
            }
            return map;
        }

        private static void ApplyFluentStrings(string lang)
        {
            try
            {
                var app = Application.Current;
                if (app?.Resources == null)
                    return;
                if (fluentZh == null || fluentEn == null)
                {
                    fluentZh = LoadFluentMap("zh");
                    fluentEn = LoadFluentMap("en");
                }
                var map = Loc.IsEnglish ? fluentEn : fluentZh;
                foreach (var kv in map)
                    app.Resources[kv.Key] = kv.Value;
            }
            catch
            {
                //忽略：不影响主程序运行
            }
        }

        public override void OnFrameworkInitializationCompleted()
        {
            //注册全局异常处理
            GlobalException();

            //主题变化通知（手动切换或自动模式跟随系统变化）
            ActualThemeVariantChanged += (s, e) => ThemeService.NotifyThemeChanged();

            //恢复上次选择的外观主题（默认自动/跟随系统）
            try
            {
                ThemeService.Apply(LocalStatic.Config.Ui.ThemeMode);
            }
            catch
            {
                ThemeService.Apply(ThemeService.Auto);
            }

            //恢复界面语言（必须在创建主窗体与工具页面之前）
            try
            {
                Loc.Init();
                Loc.SetLanguage(LocalStatic.Config.Ui.Language);
            }
            catch
            {
                Loc.SetLanguage("zh");
            }
            ApplyFluentStrings(Loc.Current);
            Loc.LanguageChanged += () => Dispatcher.UIThread.Post(() => ApplyFluentStrings(Loc.Current));

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                Logs.Write($"打开软件。参数:{string.Join(" ", desktop.Args ?? Array.Empty<string>())}", LogsType.Info);

                //只允许打开一个
                mutex = new Mutex(true, string.Concat("Ping9719IoTdemo", Path.GetFileNameWithoutExtension(LocalStatic.AppName)), out bool createdNew);
                if (!createdNew)
                {
                    Logs.Write("启动取消：已有实例在运行", LogsType.Info);
                    desktop.Shutdown();
                    return;
                }

                //触摸键盘
                TouchKeyboard.Enabled = LocalStatic.Config?.Sys?.IsTouch == true;

                //委托、事件、回调
                AllEvent();

                //立即显示主窗体（不等待任何加载任务）
                var main = new MainSimpWindow();
                desktop.MainWindow = main;
                main.Show();
                Logs.Write("主窗体已显示。", LogsType.Info);

                //主窗体显示后再做初始化：数据库、登录恢复、清理
                Task.Run(() => BackgroundInit(main));

                desktop.Exit += (s, e) =>
                {
                    try
                    {
                        //优雅停止采集与转发
                        AcquisitionEngine.StopAsync().Wait(3000);
                        ForwardService.Stop();
                        Workspace.Instance.SaveLayout();
                    }
                    catch { }
                    Logs.Write($"关闭软件。退出码:{e.ApplicationExitCode}", LogsType.Info);
                };
            }

            base.OnFrameworkInitializationCompleted();
        }

        /// <summary>
        /// 主窗体显示后的后台初始化
        /// </summary>
        private void BackgroundInit(MainSimpWindow main)
        {
            try
            {
                DataDb.Ini();
                UserDb.Ini();
                WarnInfoDb.Ini();

                //日志写入数据库（审计）
                Logs.DbSink = (text, type, time) =>
                {
                    if (DataDb.IsEnabled)
                        DataDb.db.Insert(new SysLog { Text = text, Type = type, Time = time }).ExecuteAffrows();
                };
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "初始化数据库失败", LogsType.Error);
                Dispatcher.UIThread.Post(() => WindowNotification.Error("初始化数据库失败：" + ex.Message));
            }

            //恢复登录：上次登录用户，否则超级管理员（免登录）
            try
            {
                var lastName = LocalStatic.Config.Ui.LastUser;
                User user = null;
                if (!string.IsNullOrWhiteSpace(lastName))
                    user = UserDb.db.Select<User>().Where(o => o.UserName == lastName).First();

                Dispatcher.UIThread.Post(() =>
                {
                    if (user == null)
                        LocalStatic.UserInfo.LoginAdmin();
                    else if (user.IsAdmin)
                        LocalStatic.UserInfo.LoginAdmin();
                    else
                        LocalStatic.UserInfo.Login(user);
                });
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "恢复登录失败", LogsType.Error);
                Dispatcher.UIThread.Post(() => LocalStatic.UserInfo.LoginAdmin(false));
            }

            //恢复上次的工具布局
            try
            {
                Dispatcher.UIThread.Post(() => Workspace.Instance.RestoreLayout());
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "恢复布局失败", LogsType.Error);
            }

            //清理过期日志与数据（不阻塞任何界面）
            try
            {
                if (LocalStatic.Config.Sys.SaveLogDay >= 0)
                {
                    var t = TimeSpan.FromDays(LocalStatic.Config.Sys.SaveLogDay);
                    var size = Logs.Clear(t);
                    if (size > 0)
                        Logs.Write($"清理{t.TotalDays}天前的日志，释放{size / 1024.0:F1}KB", LogsType.Info);
                }

                if (LocalStatic.Config.Sys.SaveDataDay >= 0)
                {
                    var t = TimeSpan.FromDays(LocalStatic.Config.Sys.SaveDataDay);
                    var count = WarnInfoDb.Clear(t) + DataDb.Clear(t);
                    if (count > 0)
                        Logs.Write($"清理{t.TotalDays}天前的记录{count}条", LogsType.Info);
                }
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "清理数据失败", LogsType.Error);
            }

            //启动转发后台服务
            try
            {
                ForwardService.Start();
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "启动转发服务失败", LogsType.Error);
            }

            Logs.Write("后台初始化完成。", LogsType.Info);
        }

        private void AllEvent()
        {
            //日志文本框
            TextBoxLog.TextBoxLogAdd = (info) =>
            {
                if (info.Tag is LogsType logsType)
                    Logs.Write(info.Text, logsType, info.Time);
                else
                    Logs.Write(info.Text, LogsType.Info, info.Time);
            };
            //接口日志
            Ping9719.IoT.Communication.HttpClient.Default.ReceivedHttp = (info) =>
            {
                Logs.Write(info.ToString(), LogsType.Api);
            };
            //弹框
            MessageBoxTip.Showed = (e) => Logs.Write($"弹框[{e.ContentText}]", LogsType.Dialog);
            MessageBoxTip.Closed = (e) => Logs.Write($"弹框[{e.ContentText}]点击[{e.ClickButton}]", LogsType.Dialog);
            MessageBoxTipInput.Showed = (e) => Logs.Write($"输入弹框[{e.ContentText}]", LogsType.Dialog);
            MessageBoxTipInput.Closed = (e) => Logs.Write($"输入弹框[{e.ContentText}]输入[{e.InputValue?.ToString() ?? ""}]", LogsType.Dialog);
            //通知
            WindowNotification.Showed = (title, message, type) => Logs.Write($"[{type}]({title}){message}", LogsType.Notification);
            //配置文件日志：仅记录异常；常规保存（布局/临时参数）不刷屏审计日志
            JsConfigManager.OnException = (a, ex) => Logs.Write(ex, a, LogsType.Config);
            //警告日志
            LocalStatic.WarnInfo.WarnInfoChanged += (all, add, rem) =>
            {
                Logs.Write(add.Concat(rem).Select(o => o.ToString()), LogsType.Warning);
                if (WarnInfoDb.IsEnabled)
                {
                    try
                    {
                        if (add.Any())
                            WarnInfoDb.db.Insert<WarnInfoItemDb>(WarnInfoItemDb.GetList(add)).ExecuteAffrows();
                        if (rem.Any())
                            WarnInfoDb.db.Update<WarnInfoItemDb>().SetSource(WarnInfoItemDb.GetList(rem)).ExecuteAffrows();
                    }
                    catch (Exception ex)
                    {
                        Logs.Write(ex, "警告入库失败", LogsType.DbError);
                    }
                }
            };
        }

        private void GlobalException()
        {
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                try
                {
                    var ex = e.ExceptionObject as Exception;
                    Logs.Write(ex, "全局未处理异常", LogsType.Error);
                }
                catch { }
            };

            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                try
                {
                    Logs.Write(e.Exception, "任务未观察到的异常", LogsType.Error);
                    e.SetObserved();
                }
                catch { }
            };

            Dispatcher.UIThread.UnhandledException += (sender, e) =>
            {
                try
                {
                    Logs.Write(e.Exception, "UI线程未处理异常", LogsType.Error);
                    e.Handled = true;
                    WindowNotification.Error("发生异常：" + e.Exception.Message);
                }
                catch { }
            };
        }
    }
}