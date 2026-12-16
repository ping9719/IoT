using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 触摸屏虚拟键盘（Windows 触摸键盘）。
    /// 启用后，任意 TextBox 获得焦点时自动弹出虚拟键盘，离开 TextBox 后自动收起。
    /// </summary>
    public static class TouchKeyboard
    {
        /// <summary>
        /// 焦点离开 TextBox 后延迟多久再判断是否隐藏键盘。
        /// TextBox 之间切换时 LostFocus/GotFocus 的到达顺序不固定，延迟到新焦点确定后再判断。
        /// </summary>
        private const int HideDelayMilliseconds = 300;

        /// <summary>
        /// 弹出键盘后的防抖时间，避免键盘还在弹出动画中又被再次切换。
        /// </summary>
        private const int ShowCooldownMilliseconds = 500;

        private static bool enabled;
        private static IDisposable? gotFocusHook;
        private static IDisposable? lostFocusHook;
        private static IDisposable? pointerPressedHook;
        private static TextBox? focusedTextBox;
        private static DispatcherTimer? hideTimer;
        private static DispatcherTimer? retryTimer;
        private static long lastShowTicks;

        /// <summary>
        /// 是否启用（对应设置页的“使用触摸屏”）
        /// </summary>
        public static bool Enabled
        {
            get => enabled;
            set
            {
                if (Design.IsDesignMode)
                    return;

                if (!Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Post(() => Enabled = value);
                    return;
                }

                if (enabled == value)
                    return;

                enabled = value;
                if (enabled)
                {
                    Register();
                }
                else
                {
                    StopTimers();
                    Hide();
                    focusedTextBox = null;
                }
            }
        }

        /// <summary>
        /// 注册全局的 TextBox 焦点处理（只注册一次，之后通过 Enabled 开关控制是否生效）
        /// </summary>
        private static void Register()
        {
            if (gotFocusHook != null)
                return;

            gotFocusHook = InputElement.GotFocusEvent.AddClassHandler<TextBox>(
                (textBox, _) => OnGotFocus(textBox),
                RoutingStrategies.Direct | RoutingStrategies.Bubble,
                handledEventsToo: true);

            lostFocusHook = InputElement.LostFocusEvent.AddClassHandler<TextBox>(
                (textBox, _) => OnLostFocus(textBox),
                RoutingStrategies.Direct | RoutingStrategies.Bubble,
                handledEventsToo: true);

            // 键盘被用户手动关闭后，再点已经获得焦点的 TextBox 不会触发 GotFocus，
            // 这里补一个 PointerPressed，保证还能重新弹出键盘。
            pointerPressedHook = InputElement.PointerPressedEvent.AddClassHandler<TextBox>(
                (textBox, _) => OnPointerPressed(textBox),
                RoutingStrategies.Direct | RoutingStrategies.Bubble,
                handledEventsToo: true);
        }

        private static void OnPointerPressed(TextBox textBox)
        {
            if (!enabled || !textBox.IsFocused)
                return;

            if (textBox.IsReadOnly || !textBox.IsEffectivelyEnabled || !textBox.IsEffectivelyVisible)
                return;

            focusedTextBox = textBox;
            StopHideTimer();
            Show();
        }

        private static void OnGotFocus(TextBox textBox)
        {
            if (!enabled)
                return;

            // 只读文本框、禁用或不可见的文本框不需要键盘
            if (textBox.IsReadOnly || !textBox.IsEffectivelyEnabled || !textBox.IsEffectivelyVisible)
                return;

            focusedTextBox = textBox;
            StopHideTimer();
            Show();
        }

        private static void OnLostFocus(TextBox textBox)
        {
            if (!enabled)
                return;

            // 不立即隐藏：TextBox 之间切换时，LostFocus 和 GotFocus 的到达顺序可能不一致。
            // 等新焦点确定后，再根据“是否还有 TextBox 拥有焦点”来决定是否隐藏。
            StopHideTimer();

            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(HideDelayMilliseconds)
            };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (ReferenceEquals(hideTimer, timer))
                    hideTimer = null;

                CheckHide();
            };

            hideTimer = timer;
            timer.Start();
        }

        private static void CheckHide()
        {
            if (!enabled)
            {
                Hide();
                return;
            }

            // 延迟结束后新的焦点已经确定：
            // 如果焦点还在某个可编辑的 TextBox 上，就不收起键盘（处理 TextBox 之间的切换）
            if (focusedTextBox is { IsFocused: true, IsReadOnly: false, IsEffectivelyEnabled: true } textBox
                && textBox.IsEffectivelyVisible)
                return;

            Hide();
        }

        private static void Show()
        {
            if (!WindowsTouchKeyboard.IsSupported || focusedTextBox == null)
                return;

            if (WindowsTouchKeyboard.IsVisible())
                return;

            // 刚切换过键盘状态，等界面刷新后再判断，防止快速连续 Toggle 把键盘又关掉
            var now = Environment.TickCount64;
            if (now - lastShowTicks < ShowCooldownMilliseconds)
            {
                RetryShow();
                return;
            }

            lastShowTicks = now;
            WindowsTouchKeyboard.Show(GetOwnerHwnd());
        }

        private static void RetryShow()
        {
            if (retryTimer != null)
                return;

            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(ShowCooldownMilliseconds)
            };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (ReferenceEquals(retryTimer, timer))
                    retryTimer = null;

                if (enabled && focusedTextBox is { IsFocused: true })
                    Show();
            };

            retryTimer = timer;
            timer.Start();
        }

        private static void Hide()
        {
            if (!WindowsTouchKeyboard.IsSupported)
                return;

            WindowsTouchKeyboard.Hide(GetOwnerHwnd());
        }

        private static void StopHideTimer()
        {
            hideTimer?.Stop();
            hideTimer = null;
        }

        private static void StopTimers()
        {
            StopHideTimer();
            retryTimer?.Stop();
            retryTimer = null;
        }

        private static IntPtr GetOwnerHwnd()
        {
            var topLevel = focusedTextBox != null ? TopLevel.GetTopLevel(focusedTextBox) : null;
            var hwnd = topLevel?.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            return hwnd != IntPtr.Zero ? hwnd : WindowsTouchKeyboard.GetForegroundWindow();
        }

        /// <summary>
        /// Windows 触摸键盘的 Win32 操作
        /// </summary>
        private static class WindowsTouchKeyboard
        {
            private const uint WM_CLOSE = 0x0010;
            private const uint WM_SYSCOMMAND = 0x0112;
            private const int SC_CLOSE = 0xF060;

            private static readonly string[] TabTipPaths = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86), "microsoft shared", "ink", "TabTip.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), "microsoft shared", "ink", "TabTip.exe"),
            };

            public static bool IsSupported => OperatingSystem.IsWindows();

            [DllImport("user32.dll")]
            public static extern IntPtr GetForegroundWindow();

            [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool IsWindowVisible(IntPtr hWnd);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll")]
            private static extern IntPtr WindowFromPoint(POINT point);

            [DllImport("user32.dll")]
            private static extern IntPtr GetParent(IntPtr hWnd);

            [DllImport("user32.dll")]
            private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

            private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

            [StructLayout(LayoutKind.Sequential)]
            private struct POINT
            {
                public int X;
                public int Y;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct RECT
            {
                public int Left;
                public int Top;
                public int Right;
                public int Bottom;
            }

            /// <summary>
            /// 显示 Windows 10/11 的新版触摸键盘。
            /// 注意：这里必须传窗口句柄，传 IntPtr.Zero 在部分系统上不会生效。
            /// </summary>
            public static void Show(IntPtr ownerHwnd)
            {
                if (!IsSupported)
                    return;

                try
                {
                    Toggle(ownerHwnd);
                }
                catch
                {
                    // 旧系统没有 ITipInvocation 时，退回启动 TabTip/osk
                    StartKeyboardProcess();
                }
            }

            /// <summary>
            /// 收起触摸键盘
            /// </summary>
            public static void Hide(IntPtr ownerHwnd)
            {
                if (!IsSupported || !IsVisible())
                    return;

                // 旧式屏幕键盘（osk.exe）直接关闭
                var osk = FindWindow("OSKMainClass", null);
                if (osk != IntPtr.Zero && IsWindowVisible(osk))
                {
                    PostMessage(osk, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                try
                {
                    Toggle(ownerHwnd);
                }
                catch
                {
                    CloseKeyboardWindow();
                }
            }

            /// <summary>
            /// 判断触摸键盘是否已经显示
            /// </summary>
            public static bool IsVisible()
            {
                if (!IsSupported)
                    return false;

                // 兼容旧版触摸键盘
                var tip = FindWindow("IPTip_Main_Window", null);
                if (tip != IntPtr.Zero && IsWindowVisible(tip))
                    return true;

                var osk = FindWindow("OSKMainClass", null);
                if (osk != IntPtr.Zero && IsWindowVisible(osk))
                    return true;

                // Win10/Win11 的新触摸键盘由 TextInputHost 承载，
                // 键盘显示时会覆盖屏幕底部，用“屏幕底部中点命中的窗口属于谁”来判断。
                var visible = false;
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr _, IntPtr _, ref RECT rect, IntPtr _) =>
                {
                    var point = new POINT
                    {
                        X = rect.Left + (rect.Right - rect.Left) / 2,
                        Y = rect.Bottom - 10
                    };

                    var hwnd = WindowFromPoint(point);
                    for (var i = 0; i < 8 && hwnd != IntPtr.Zero; i++)
                    {
                        if (IsKeyboardProcess(hwnd))
                        {
                            visible = true;
                            return false;
                        }

                        hwnd = GetParent(hwnd);
                    }

                    return true;
                }, IntPtr.Zero);

                return visible;
            }

            private static bool IsKeyboardProcess(IntPtr hwnd)
            {
                GetWindowThreadProcessId(hwnd, out var processId);
                if (processId == 0)
                    return false;

                try
                {
                    using var process = Process.GetProcessById((int)processId);
                    return process.ProcessName.Equals("TextInputHost", StringComparison.OrdinalIgnoreCase)
                        || process.ProcessName.Equals("TabTip", StringComparison.OrdinalIgnoreCase)
                        || process.ProcessName.Equals("osk", StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                    return false;
                }
            }

            private static void StartKeyboardProcess()
            {
                try
                {
                    var path = TabTipPaths.FirstOrDefault(File.Exists);
                    if (!string.IsNullOrEmpty(path))
                        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                    else
                        Process.Start(new ProcessStartInfo("osk.exe") { UseShellExecute = true });
                }
                catch
                {
                }
            }

            private static void CloseKeyboardWindow()
            {
                var tip = FindWindow("IPTip_Main_Window", null);
                if (tip != IntPtr.Zero && IsWindowVisible(tip))
                    PostMessage(tip, WM_SYSCOMMAND, SC_CLOSE, IntPtr.Zero);

                var osk = FindWindow("OSKMainClass", null);
                if (osk != IntPtr.Zero && IsWindowVisible(osk))
                    PostMessage(osk, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            }

            private static void Toggle(IntPtr ownerHwnd)
            {
                if (!OperatingSystem.IsWindows())
                    return;

                object host = new UIHostNoLaunch();
                try
                {
                    ((ITipInvocation)host).Toggle(ownerHwnd);
                }
                finally
                {
                    Marshal.ReleaseComObject(host);
                }
            }

            [ComImport]
            [Guid("4CE576FA-83DC-4F88-951C-9D0782B4E376")]
            private class UIHostNoLaunch
            {
            }

            [ComImport]
            [Guid("37c994E7-432B-4834-A2F7-DCE1F13B834B")]
            [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface ITipInvocation
            {
                void Toggle(IntPtr hwnd);
            }
        }
    }
}
