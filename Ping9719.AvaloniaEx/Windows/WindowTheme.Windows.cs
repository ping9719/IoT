using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Ping9719.AvaloniaEx
{
    /// <summary>
    /// Windows 平台标题栏暗色适配实现（DWM 沉浸式暗色标题栏）。
    /// 仅在 Windows 上由 <see cref="WindowTheme"/> 调用，其它平台不会加载这些系统 DLL。
    /// </summary>
    [SupportedOSPlatform("windows")]
    internal static class WindowThemeWindows
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        private const uint WM_NCACTIVATE = 0x0086;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        /// <summary>
        /// 设置指定窗口的标题栏明暗，并在运行时切换后强制重绘非客户区。
        /// </summary>
        public static bool TryApply(IntPtr hwnd, bool dark)
        {
            if (hwnd == IntPtr.Zero)
                return false;

            int value = dark ? 1 : 0;
            int hr = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
            if (hr != 0)
                hr = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref value, sizeof(int));
            if (hr != 0)
                return false;

            // Windows 10 运行中切换主题不会自动重绘非客户区：强制重算窗口框架并通知激活态重绘标题栏
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);

            bool isActive = GetForegroundWindow() == hwnd;
            SendMessage(hwnd, WM_NCACTIVATE, IntPtr.Zero, IntPtr.Zero);
            SendMessage(hwnd, WM_NCACTIVATE, isActive ? (IntPtr)1 : IntPtr.Zero, IntPtr.Zero);
            return true;
        }
    }
}