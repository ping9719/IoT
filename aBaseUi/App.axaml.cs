using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Ping9719.AvaloniaEx;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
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

        public override async void OnFrameworkInitializationCompleted()
        {
            // 注册全局异常处理
            GlobalException();

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                //从注册表启动
                var isStart = desktop.Args?.FirstOrDefault()?.Contains(PlatformComp.Argument.Replace("-", "")) ?? false;

                Logs.Write($"打开软件。参数:{string.Join(" ", desktop.Args ?? new string[] { })}{(isStart ? "（开机自启）" : "")}", LogsType.Info);

                desktop.Exit += (s, e) =>
                {
                    Logs.Write($"关闭软件。退出码:{e.ApplicationExitCode}", LogsType.Info);
                };

                if (isStart)
                    await Task.Delay((LocalStatic.Config?.Sys?.PowerbootDelay ?? 0) * 1000);//延迟启动

                //临时主窗体
                var tempWindow = new Window
                {
                    WindowDecorations = WindowDecorations.None,//无边框
                    ShowInTaskbar = false,//隐藏任务栏图标
                    Width = 0,
                    Height = 0,
                    WindowState = WindowState.Minimized,//初始最小化
                    CanResize = false,//禁止调整大小
                    Background = Brushes.Transparent//透明背景
                };
                desktop.MainWindow = tempWindow;
                tempWindow.Show();

                if (await AppInit(isStart))
                {
                    //加载真实的主窗体
                    desktop.MainWindow = new MainSimpWindow();
                    desktop.MainWindow.Show();
                    tempWindow.Close();
                    Logs.Write($"启动完成。", LogsType.Info);
                }
                else
                    desktop.Shutdown();
            }

            base.OnFrameworkInitializationCompleted();
        }

        private async Task<bool> AppInit(bool isStart)
        {
            //触摸键盘
            TouchKeyboard.Enabled = LocalStatic.Config?.Sys?.IsTouch == true;

            //只允许打开一个
            mutex = new Mutex(true, string.Concat("Ping9719BaseUi", Path.GetFileNameWithoutExtension(LocalStatic.AppName)), out bool createdNew);
            if (!createdNew)
            {
                Logs.Write("启动取消：已有实例在运行", LogsType.Info);
                if (!isStart)
                    await MessageBoxTip.Show("已有实列在运行！", "提示");
                return false;
            }

            //软件授权
            if (!await SoftAuthView.Show(true))
            {
                Logs.Write("启动取消：软件授权未通过", LogsType.Info);
                return false;
            }

            //加载页面
            MainLoadInfo[] tuples = new MainLoadInfo[]
            {
                new MainLoadInfo()
                {
                    Info="检测文件..",
                    InfoErr="缺少文件，尝试将项目[data/]中的所有文件复制到[bin/data/]中",
                    Task=() =>
                    {
                        if(!System.IO.File.Exists(LocalStatic.ConfigPath)||!System.IO.File.Exists(LocalStatic.PlcDotPath))
                            throw new Exception("缺少文件，请尝试将项目[data/]中的所有文件复制到[bin/data/]中");
                    },
                },
                new MainLoadInfo()
                {
                    Info="检测文件..",
                    InfoErr="配置文件中没有内容，请联系管理员",
                    Task=() =>
                    {
                        if(string.IsNullOrWhiteSpace(System.IO.File.ReadAllText(LocalStatic.ConfigPath, Encoding.UTF8)))
                            throw new Exception($"配置文件[{LocalStatic.ConfigPath}]中没有内容");
                    },
                },
                new MainLoadInfo()
                {
                    Info="初始化数据中..",
                    InfoErr="初始化数据库失败，请联系管理员",
                    Task=() =>
                    {
                        DataDb.Ini();
                        UserDb.Ini();
                        WarnInfoDb.Ini();
                    },
                    IsErrIgnore=true,
                },
            };

            if (await LoadWindow.Show(tuples))
            {
                Logs.Write("启动取消：加载界面被关闭", LogsType.Info);
                return false;
            }

            //清理数据、日志
            Task.Run(() =>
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
            });

            //委托、事件、回调
            AllEvent();

            //最大权限登录
            {
                LocalStatic.UserInfo.LoginAdmin();
            }
            //登录
            {
                //var userLoginView = new UserLoginView();
                //await userLoginView.ShowDialog();
                //userLoginView = null;
                //return LocalStatic.UserInfo.IsLogin;
            }

            return true;
        }

        private void AllEvent()
        {
            //设备
            IotDevice.UserChange = (iot) =>
            {
                if (string.IsNullOrEmpty(iot.Funct))
                    WindowNotification.Info($"你点击了[{iot.Name}]，尝试改为[{iot.Val}]");
                else
                    WindowNotification.Info($"你点击了[{iot.Name}][{iot.Funct}]，尝试改为[{iot.Val}]");

                Logs.Write(iot, LogsType.Device);
            };
            //日志文本框
            TextBoxLog.TextBoxLogAdd = (info) =>
            {
                if (info.Tag is LogsType logsType)
                    Logs.Write(info.Text, logsType, info.Time);
                else
                    Logs.Write(info.Text, LogsType.Info, info.Time);
            };
            //接口，没有引用‘Ping9719.IoT’库时，注释掉即可
            Ping9719.IoT.Communication.HttpClient.Default.ReceivedHttp = (info) =>
            {
                Logs.Write(info.ToString(), LogsType.Api);
            };
            //弹框
            MessageBoxTip.Showed = (e) =>
            {
                Logs.Write($"弹框[{e.ContentText}]", LogsType.Dialog);
            };
            MessageBoxTip.Closed = (e) =>
            {
                Logs.Write($"弹框[{e.ContentText}]点击[{e.ClickButton}]", LogsType.Dialog);
            };
            //输入弹框
            MessageBoxTipInput.Showed = (e) =>
            {
                Logs.Write($"输入弹框[{e.ContentText}]", LogsType.Dialog);
            };
            MessageBoxTipInput.Closed = (e) =>
            {
                Logs.Write($"输入弹框[{e.ContentText}]输入[{e.InputValue?.ToString() ?? ""}]", LogsType.Dialog);
            };
            //通知
            WindowNotification.Showed = (title, message, type) =>
            {
                Logs.Write($"[{type}]({title}){message}", LogsType.Notification);
            };
            //配置文件日志
            JsConfigManager.OnException = (a, ex) =>
            {
                Logs.Write(ex, a, LogsType.Config);
            };
            JsConfigManager.OnSave = (a, b) =>
            {
                Logs.Write(a, "保存配置文件：" + b, LogsType.Config);
            };
            //警告日志
            LocalStatic.WarnInfo.WarnInfoChanged += (all, add, rem) =>
            {
                Logs.Write(add.Concat(rem).Select(o => o.ToString()), LogsType.Warning);
                if (WarnInfoDb.IsEnabled)
                {
                    WarnInfoDb.db.Insert<WarnInfoItemDb>(WarnInfoItemDb.GetList(add)).ExecuteAffrows();
                    WarnInfoDb.db.Update<WarnInfoItemDb>().SetSource(WarnInfoItemDb.GetList(rem)).ExecuteAffrows();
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
                    Logs.Write($"关闭软件。异常退出:{ex?.Message}", LogsType.Info);
                }
                catch { }
            };

            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                try
                {
                    Logs.Write(e.Exception, "任务未观察到的异常", LogsType.Error);
                }
                catch { }
            };
        }
    }
}