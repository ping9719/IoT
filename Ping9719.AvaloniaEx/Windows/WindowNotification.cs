using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx
{
    /// <summary>
    /// 窗体的通知管理
    /// </summary>
    public static class WindowNotification
    {
        static List<WindowNotificationInfo> WNI = new List<WindowNotificationInfo>();

        /// <summary>
        /// 在通知显示前（标题、消息、类型）
        /// </summary>
        public static Action<string, string, NotificationType> Showed;

        /// <summary>
        /// 信息
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="token">null：激活的；空白：主窗体或第一个；其他：自定义的</param>
        /// <param name="dwellTime">滞留时间（秒）</param>
        /// <param name="onClick">点击通知时要执行的操作</param>
        /// <param name="onClose">通知关闭时要调用的操作</param>
        public static void Info(string message, string token = "", int dwellTime = 5, Action? onClick = null, Action? onClose = null) => Show("信息", message, token, NotificationType.Information, dwellTime, onClick, onClose);
        /// <summary>
        /// 成功
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="token">null：激活的；空白：主窗体或第一个；其他：自定义的</param>
        /// <param name="dwellTime">滞留时间（秒）</param>
        /// <param name="onClick">点击通知时要执行的操作</param>
        /// <param name="onClose">通知关闭时要调用的操作</param>
        public static void Success(string message, string token = "", int dwellTime = 5, Action? onClick = null, Action? onClose = null) => Show("成功", message, token, NotificationType.Success, dwellTime, onClick, onClose);
        /// <summary>
        /// 警告
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="token">null：激活的；空白：主窗体或第一个；其他：自定义的</param>
        /// <param name="dwellTime">滞留时间（秒）</param>
        /// <param name="onClick">点击通知时要执行的操作</param>
        /// <param name="onClose">通知关闭时要调用的操作</param>
        public static void Warning(string message, string token = "", int dwellTime = 5, Action? onClick = null, Action? onClose = null) => Show("警告", message, token, NotificationType.Warning, dwellTime, onClick, onClose);
        /// <summary>
        /// 错误
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="token">null：激活的；空白：主窗体或第一个；其他：自定义的</param>
        /// <param name="dwellTime">滞留时间（秒）</param>
        /// <param name="onClick">点击通知时要执行的操作</param>
        /// <param name="onClose">通知关闭时要调用的操作</param>
        public static void Error(string message, string token = "", int dwellTime = 0, Action? onClick = null, Action? onClose = null) => Show("错误", message, token, NotificationType.Error, dwellTime, onClick, onClose);
        /// <summary>
        /// 错误
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="token">null：激活的；空白：主窗体或第一个；其他：自定义的</param>
        /// <param name="dwellTime">滞留时间（秒）</param>
        /// <param name="onClick">点击通知时要执行的操作</param>
        /// <param name="onClose">通知关闭时要调用的操作</param>
        public static void Error(Exception message, string token = "", int dwellTime = 0, Action? onClick = null, Action? onClose = null) => Show("错误", message.Message, token, NotificationType.Error, dwellTime, onClick, onClose);
        /// <summary>
        /// 显示通知
        /// </summary>
        /// <param name="title">标题</param>
        /// <param name="message">信息</param>
        /// <param name="token">null：激活的；空白：主窗体或第一个；其他：自定义的</param>
        /// <param name="type">类型</param>
        /// <param name="dwellTime">滞留时间（秒）</param>
        /// <param name="onClick">点击通知时要执行的操作</param>
        /// <param name="onClose">通知关闭时要调用的操作</param>
        public static void Show(string title, string message, string token = "", NotificationType type = NotificationType.Information, int dwellTime = 5, Action? onClick = null, Action? onClose = null)
        {
            Showed?.Invoke(title, message, type);
            var notification = new Notification(title, message, type, TimeSpan.FromSeconds(Math.Max(0, dwellTime)), onClick, onClose);
            Dispatcher.UIThread?.Post(() => Get(token)?.Show(notification));
        }

        /// <summary>
        /// 更新或添加窗体和token的关联
        /// </summary>
        /// <param name="window">窗体</param>
        /// <param name="token">不许为空的token</param>
        /// <param name="maxItems">窗体中可显示的最大项</param>
        /// <param name="position">显示的位置</param>
        public static void AddOrUpdata(Window window, string token = "", int maxItems = 6, NotificationPosition position = NotificationPosition.TopRight)
        {
            if (Design.IsDesignMode)
                return;
            if (window == null || token == null)
                return;

            var sy = WNI.FirstOrDefault(o => o.Window == window);
            //存在
            if (sy != null)
            {
                sy.ToKen = token;
                sy.Manager.MaxItems = maxItems;
                sy.Manager.Position = position;
            }
            else
            {
                WindowNotificationInfo windowNotificationInfo = new WindowNotificationInfo();
                windowNotificationInfo.Window = window;
                windowNotificationInfo.ToKen = token;
                windowNotificationInfo.Manager = new WindowNotificationManager(TopLevel.GetTopLevel(window))
                {
                    MaxItems = maxItems, // 最大显示数量
                    Position = position // 显示位置
                };
                windowNotificationInfo.Manager.TemplateApplied += (s, e) => windowNotificationInfo.OnManagerTemplateApplied();
                windowNotificationInfo.Window.Closed += (s, e) =>
                {
                    WNI.RemoveAll(o => o.Window == (Window?)s);
                };
                WNI.Add(windowNotificationInfo);
            }
        }

        static WindowNotificationInfo? Get(string token = "")
        {
            Window? window = null;
            WindowNotificationInfo? windowNotificationInfo = null;
            if (token == null)
            {
                window = WindowHelper.GetActiveWindow();
                windowNotificationInfo = WNI.FirstOrDefault(o => o.Window == window);
                if (windowNotificationInfo != null)
                    return windowNotificationInfo;

                token = Guid.NewGuid().ToString();
            }
            else
            {
                if (windowNotificationInfo == null)
                    windowNotificationInfo = string.IsNullOrEmpty(token) ? WNI.FirstOrDefault() : WNI.FirstOrDefault(o => o.ToKen == token);
                if (windowNotificationInfo != null)
                    return windowNotificationInfo;
            }

            if (window == null)
                window = WindowHelper.GetMainWindow();

            AddOrUpdata(window, token);
            return WNI.FirstOrDefault(o => o.Window == window);
        }
    }


    class WindowNotificationInfo
    {
        private readonly Queue<Notification> _pendingNotifications = new Queue<Notification>();
        private bool _isManagerReady;

        public Window Window { get; set; }
        public WindowNotificationManager Manager { get; set; }
        public string ToKen { get; set; }

        /// <summary>
        /// 管理器模板已应用，可以安全地显示通知了
        /// </summary>
        public void OnManagerTemplateApplied()
        {
            if (_isManagerReady)
                return;

            _isManagerReady = true;
            while (_pendingNotifications.Count > 0)
                Manager.Show(_pendingNotifications.Dequeue());
        }

        /// <summary>
        /// 显示通知。管理器模板未应用时先排队，避免第一次通知丢失
        /// </summary>
        public void Show(Notification notification)
        {
            if (_isManagerReady)
                Manager.Show(notification);
            else
                _pendingNotifications.Enqueue(notification);
        }
    }
}
