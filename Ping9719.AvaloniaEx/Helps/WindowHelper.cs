using Avalonia;
using Avalonia.VisualTree;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Ping9719.AvaloniaEx
{
    /// <summary>
    /// wpf扩展帮助
    /// </summary>
    public static class WindowHelper
    {
        /// <summary>
        /// 得到激活的窗体
        /// </summary>
        /// <returns></returns>
        public static Window? GetActiveWindow()
        {
            var aaa = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            return aaa?.Windows?.FirstOrDefault(o => o.IsActive);
        }

        /// <summary>
        /// 得到主窗体
        /// </summary>
        /// <returns></returns>
        public static Window? GetMainWindow()
        {
            var aaa = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            return aaa?.MainWindow;
        }

        /// <summary>
        /// 得到激活或者主窗体
        /// </summary>
        /// <returns></returns>
        public static Window? GetActiveOrMainWindow()
        {
            var aaa = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            return aaa?.Windows?.FirstOrDefault(o => o.IsActive) ?? aaa?.MainWindow;
        }

        /// <summary>
        /// 显示对话框
        /// </summary>
        /// <param name="window">窗体</param>
        /// <param name="owner">父窗体，为null先寻找激活的在寻找主窗体</param>
        /// <returns></returns>
        public static Task ShowDialog(this Window window, Window owner = null)
        {
            var ownerWindow = owner ?? WindowHelper.GetActiveOrMainWindow();
            if (ownerWindow == null)
            {
                CancellationTokenSource cancellationToken = new CancellationTokenSource();
                window.Closed += (s, e) =>
                {
                    cancellationToken.Cancel();
                };
                window.Show();

                return Task.Run(async () =>
                {
                    while (!cancellationToken.IsCancellationRequested)
                    {
                        await Task.Delay(10);
                    }
                });
            }
            else
            {
                return window.ShowDialog(ownerWindow);
            }
        }
    }
}
