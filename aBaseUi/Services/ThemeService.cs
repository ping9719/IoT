using Avalonia;
using Avalonia.Styling;
using System;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 外观主题服务：自动（跟随系统）/ 浅色 / 暗色
    /// 主题偏好保存在 JsConfig.Ui.ThemeMode，默认自动。
    /// </summary>
    public static class ThemeService
    {
        public const string Auto = "auto";
        public const string Light = "light";
        public const string Dark = "dark";

        /// <summary>
        /// 当前设置的主题模式（auto/light/dark）
        /// </summary>
        public static string Current { get; private set; } = Auto;

        /// <summary>
        /// 实际主题发生变化（手动切换或自动模式下系统切换）时触发
        /// </summary>
        public static event Action<string>? ThemeChanged;

        public static string Normalize(string? mode)
        {
            return (mode ?? string.Empty).Trim().ToLowerInvariant() switch
            {
                Light => Light,
                Dark => Dark,
                _ => Auto,
            };
        }

        public static ThemeVariant ToVariant(string? mode) => Normalize(mode) switch
        {
            Light => ThemeVariant.Light,
            Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };

        /// <summary>
        /// 当前实际是否为暗色（用于图表等非 XAML 资源绘制）
        /// </summary>
        public static bool IsDark => Application.Current?.ActualThemeVariant == ThemeVariant.Dark;

        /// <summary>
        /// 应用主题模式（设置 Application.RequestedThemeVariant，资源字典随主题切换）
        /// </summary>
        public static void Apply(string? mode)
        {
            Current = Normalize(mode);
            var app = Application.Current;
            if (app != null)
                app.RequestedThemeVariant = ToVariant(Current);
        }

        /// <summary>
        /// 由程序集内 ActualThemeVariantChanged 调用，通知各页面刷新非资源绑定内容
        /// </summary>
        public static void NotifyThemeChanged() => ThemeChanged?.Invoke(Current);
    }
}