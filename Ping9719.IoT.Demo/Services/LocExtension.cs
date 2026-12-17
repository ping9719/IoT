using Avalonia.Data;
using Avalonia.Markup.Xaml;
using System;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// XAML 本地化扩展：{local:Loc '主页'}，切换语言时自动刷新。
    /// </summary>
    public class LocExtension : MarkupExtension
    {
        public string Key { get; set; } = string.Empty;

        public LocExtension() { }

        public LocExtension(string key)
        {
            Key = key;
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            Loc.Init();
            var token = Loc.GetToken(Key);
            return new Binding(nameof(LocalizedToken.Value))
            {
                Source = token,
                Mode = BindingMode.OneWay,
            };
        }
    }
}