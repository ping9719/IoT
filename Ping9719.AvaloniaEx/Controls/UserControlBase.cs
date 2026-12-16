using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx
{
    public class UserControlBase : UserControl
    {
        public UserControlBase()
        {
            AttachedToVisualTree += (_, _) =>
            {
                IsTreeVisible = true;
            };
            DetachedFromVisualTree += (_, _) =>
            {
                IsTreeVisible = false;
            };
            Loaded += (_, _) =>
            {
                if (!IsLoadOne && !Design.IsDesignMode)
                    RaiseEvent(new RoutedEventArgs(LoadedOneEvent, this));

                IsLoadOne = true;
            };
        }

        protected override Type StyleKeyOverride => typeof(UserControl);

        /// <summary>
        /// 是否在视觉树中可见
        /// </summary>
        public bool IsTreeVisible { get; private set; } = false;
        /// <summary>
        /// 是否在视觉树和当前和父级和可见
        /// </summary>
        public bool IsTreeAndParentVisible { get => IsTreeVisible && IsEffectivelyVisible; }
        /// <summary>
        /// 是否已完成第一次加载
        /// </summary>
        public bool IsLoadOne { get; set; } = false;

        /// <summary>
        /// 第一次在非设计时加载完成时触发
        /// </summary>
        public event EventHandler<RoutedEventArgs> LoadedOne { add => AddHandler(LoadedOneEvent, value); remove => RemoveHandler(LoadedOneEvent, value); }
        public static readonly RoutedEvent<RoutedEventArgs> LoadedOneEvent = RoutedEvent.Register<UserControl, RoutedEventArgs>(nameof(LoadedOne), RoutingStrategies.Bubble);

    }
}
