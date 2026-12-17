using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 轻量双语本地化：中文原文作为键，英文为翻译值；缺失时回退中文。
    /// 界面 XAML 使用 {local:Loc '中文'}，代码使用 Loc.T("中文") / Loc.F("中文{0}", arg)。
    /// </summary>
    public static class Loc
    {
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, LocalizedToken> Tokens = new Dictionary<string, LocalizedToken>(StringComparer.Ordinal);
        private static bool _inited;

        /// <summary>当前语言：zh / en</summary>
        public static string Current { get; private set; } = "zh";

        public static bool IsEnglish => Current == "en";

        /// <summary>语言切换后触发（用于代码动态生成文本、工具树标题等）</summary>
        public static event Action LanguageChanged;

        public static void Init()
        {
            if (_inited)
                return;
            _inited = true;
            LocalizationEnglish.Fill(English);
        }

        public static string Normalize(string lang)
        {
            return string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "zh";
        }

        public static void SetLanguage(string lang)
        {
            Init();
            var target = Normalize(lang);
            if (target == Current)
                return;
            Current = target;
            CultureInfo.CurrentUICulture = target == "en" ? new CultureInfo("en-US") : new CultureInfo("zh-CN");
            foreach (var token in Tokens.Values)
                token.Refresh();
            LanguageChanged?.Invoke();
        }

        /// <summary>翻译文本（找不到译文时原样返回）</summary>
        public static string T(string zh)
        {
            if (string.IsNullOrEmpty(zh))
                return zh;
            if (Current != "en")
                return zh;
            Init();
            return English.TryGetValue(zh, out var en) ? en : zh;
        }

        /// <summary>翻译并格式化</summary>
        public static string F(string zh, params object[] args)
        {
            var fmt = T(zh);
            if (args == null || args.Length == 0)
                return fmt;
            try { return string.Format(fmt, args); } catch { return fmt; }
        }

        internal static LocalizedToken GetToken(string key)
        {
            lock (Tokens)
            {
                if (!Tokens.TryGetValue(key, out var token))
                {
                    token = new LocalizedToken(key);
                    Tokens[key] = token;
                }
                return token;
            }
        }
    }

    /// <summary>供 XAML 绑定使用的可通知文本令牌</summary>
    public sealed class LocalizedToken : INotifyPropertyChanged
    {
        private readonly string _key;
        internal LocalizedToken(string key) => _key = key;
        public string Value => Loc.T(_key);
        public event PropertyChangedEventHandler? PropertyChanged;
        internal void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
    }
}