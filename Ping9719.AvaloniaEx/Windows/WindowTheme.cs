using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;
using System;
using System.Runtime.CompilerServices;

namespace Ping9719.AvaloniaEx
{
    /// <summary>
    /// 窗口标题栏主题跟随（跨平台入口）。
    /// <para>Windows：通过 DWM 让原生标题栏跟随浅色/暗色主题（仅在 Windows 上调用平台实现）。</para>
    /// <para>macOS / Linux：标题栏由系统窗口管理器或 Avalonia 原生后端按应用主题变体自动处理，此处不做平台私有调用。</para>
    /// </summary>
    public static class WindowTheme
    {
        private sealed class State
        {
            public int AppliedValue = -1;
            public DispatcherTimer? Timer;
        }

        private static readonly ConditionalWeakTable<Window, State> States = new();

        /// <summary>
        /// 为窗口附加标题栏主题跟随（重复调用安全）。
        /// 非 Windows 平台为空操作，不会加载任何系统 DLL。
        /// </summary>
        public static void Attach(Window window)
        {
            if (window == null || !OperatingSystem.IsWindows())
                return;
            if (States.TryGetValue(window, out _))
                return;

            var state = new State();
            States.Add(window, state);

            void ScheduleApply()
            {
                // 主题切换后等待样式与 ActualThemeVariant 完成更新，再刷新原生标题栏
                if (state.Timer == null)
                {
                    state.Timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
                    state.Timer.Tick += (_, _) =>
                    {
                        state.Timer!.Stop();
                        Apply(window, state, true);
                    };
                }
                state.Timer.Stop();
                state.Timer.Start();
            }

            void OnThemeChanged(object? sender, EventArgs e) => ScheduleApply();

            window.Opened += (_, _) =>
            {
                Apply(window, state, true);
                ScheduleApply();
            };
            window.Activated += (_, _) => Apply(window, state, false);
            window.ActualThemeVariantChanged += OnThemeChanged;
            var app = Application.Current;
            if (app != null)
                app.ActualThemeVariantChanged += OnThemeChanged;

            window.Closed += (_, _) =>
            {
                state.Timer?.Stop();
                state.Timer = null;
                window.ActualThemeVariantChanged -= OnThemeChanged;
                var currentApp = Application.Current;
                if (currentApp != null)
                    currentApp.ActualThemeVariantChanged -= OnThemeChanged;
            };
        }

        private static void Apply(Window window, State state, bool force)
        {
            if (!OperatingSystem.IsWindows())
                return;

            var handle = window.TryGetPlatformHandle();
            if (handle == null || handle.Handle == IntPtr.Zero)
                return;

            var variant = Application.Current?.ActualThemeVariant ?? window.ActualThemeVariant;
            if (variant == ThemeVariant.Default)
                variant = window.ActualThemeVariant;
            bool dark = variant == ThemeVariant.Dark;

            int value = dark ? 1 : 0;
            if (!force && state.AppliedValue == value)
                return;

            if (!WindowThemeWindows.TryApply(handle.Handle, dark))
                return;

            state.AppliedValue = value;
        }
    }
}