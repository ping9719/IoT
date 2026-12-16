using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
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


        /// <summary>
        /// 初始化界面数据
        /// </summary>
        public async void Init()
        {
            //加载 程序名称
            Title = $"{LocalStatic.AppInfo.Name}  V{LocalStatic.AppInfo.Ver?.ToString(2)}";

            //加载 窗体模式
            if (LocalStatic.Config.Sys.StartupFull && WindowHelper.GetMainWindow() != null)
                WindowHelper.GetMainWindow()!.WindowState = WindowState.Maximized;

            //加载 时钟
            while (true)
            {
                Time = DateTime.Now;
                await Task.Delay(1000);
            }
        }

        /// <summary>
        /// 打开用户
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
                    WindowNotification.Info("您已退出登录。");

                }
            }
            else
            {
                var userLoginView = new UserLoginView();
                await userLoginView.ShowDialog();
                userLoginView = null;
                //登录成功
                if (LocalStatic.UserInfo.IsLogin)
                {
                    WindowNotification.Success($"欢迎您：{LocalStatic.UserInfo.User}");
                }
            }
        }

        /// <summary>
        /// 打开日记
        /// </summary>
        public void OpenLog()
        {
            if (!System.IO.Directory.Exists(LocalStatic.LogDir))
            {
                WindowNotification.Info("暂时没有日志。");
                return;
            }

            try
            {
                PlatformComp.OpenFolder(LocalStatic.LogDir);
            }
            catch (Exception)
            {
                WindowNotification.Error("打开日志目录失败。");
            }
        }

        /// <summary>
        /// 打开帮助
        /// </summary>
        public void OpenHelp()
        {
            if (!System.IO.File.Exists(LocalStatic.DocPath))
            {
                WindowNotification.Info("帮助文档正在书写中。");
                return;
            }

            try
            {
                PlatformComp.OpenFolder(LocalStatic.DocPath);
            }
            catch (Exception)
            {
                WindowNotification.Error("打开帮助文档失败。");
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
                WindowNotification.Success("你已激活授权。", "提示");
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
    }
}
