using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 浮动文档窗口：承载从主工作区拖出的工具页面。
    /// 关闭窗口时页面停靠回主工作区（保留连接与状态）。
    /// </summary>
    public class FloatingDocumentWindow : Window
    {
        private readonly DocumentItem doc;
        private readonly ContentControl host;
        private bool detaching;

        public FloatingDocumentWindow(DocumentItem doc)
        {
            this.doc = doc;
            WindowTheme.Attach(this);
            Title = doc.Title + " - " + LocalStatic.AppInfo.Name;
            Width = 900;
            Height = 600;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var dockBtn = new Button
            {
                Content = Loc.T("停靠回主窗口"),
                Padding = new Thickness(12, 4),
                Margin = new Thickness(4, 0, 0, 0),
            };
            dockBtn.Click += (s, e) => Workspace.Instance.Dock(doc);

            var bar = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                Margin = new Thickness(8, 6),
            };
            var title = new TextBlock
            {
                Text = doc.Title,
                FontWeight = FontWeight.Bold,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(title, 0);
            Grid.SetColumn(dockBtn, 1);
            bar.Children.Add(title);
            bar.Children.Add(dockBtn);

            host = new ContentControl { Content = doc.Content };

            var root = new DockPanel();
            DockPanel.SetDock(bar, Dock.Top);
            root.Children.Add(bar);
            root.Children.Add(host);
            Content = root;

            Closed += (s, e) =>
            {
                host.Content = null;
                if (!detaching)
                    Workspace.Instance.OnFloatWindowClosed(doc);
            };
        }

        /// <summary>
        /// 停靠前解除内容并关闭（不触发回插逻辑）
        /// </summary>
        public void DetachAndClose()
        {
            detaching = true;
            host.Content = null;
            Close();
        }
    }
}