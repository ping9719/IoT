using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Generators;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx.Controls
{
    /// <summary>
    /// 延迟选项卡
    /// </summary>
    public class LazyTabControl : TabControl
    {
        //样式继承
        protected override Type StyleKeyOverride => typeof(TabControl);

        /// <summary>
        /// 是否延迟加载选项卡内容，默认true切换到指定选项卡在加载指定选项卡，当为false的时候加载完模板后会立即加载所有选项卡内容
        /// </summary>
        public bool IsLazyLoad { get => GetValue(IsLazyLoadProperty); set => SetValue(IsLazyLoadProperty, value); }
        public static readonly StyledProperty<bool> IsLazyLoadProperty = AvaloniaProperty.Register<LazyTabControl, bool>(nameof(IsLazyLoad), true);

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            if (!IsLazyLoad)
            {
                this.Loaded += OnLoaded;
            }
        }

        private void OnLoaded(object? sender, RoutedEventArgs e)
        {
            this.Loaded -= OnLoaded;

            if (Items == null)
                return;

            foreach (var item in Items)
            {
                if (item is TabItem tab)
                {
                    (tab.Content as Control)?.ApplyTemplate();
                }
            }
        }
    }
}
