using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Ping9719.AvaloniaEx;
using System;
using System.ComponentModel;
using System.Linq;

namespace Ping9719.IoT.Demo.Views.Controls;

/// <summary>
/// 标签条：点击激活、拖动排序（插入指示线 + 影子）、拖出为独立窗口、双击浮动、中键关闭、右键重命名/菜单。
/// 标签溢出时隐藏滚动条，改为滚轮 + 左右按钮 + 全部标签下拉。
/// </summary>
public partial class TabStrip : UserControl
{
    private const double DragThreshold = 8;
    private DocumentItem? dragDoc;
    private Point dragStart;
    private bool dragging;
    private bool willFloat;
    private int lastTarget;
    private Border? dragSource;
    private IPointer? dragPointer;

    public TabStrip()
    {
        InitializeComponent();
        DataContext = Workspace.Instance;
        Workspace.Instance.PropertyChanged += OnWorkspaceChanged;
        Workspace.Instance.Documents.CollectionChanged += (_, _) => UpdateOverflow();
        tabScroller.PropertyChanged += (_, e) =>
        {
            if (e.Property == ScrollViewer.ExtentProperty || e.Property == ScrollViewer.ViewportProperty)
                UpdateOverflow();
        };
        SizeChanged += (_, _) => UpdateOverflow();
        AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(UpdateOverflow);
    }

    private void UpdateOverflow()
    {
        if (overflowPanel == null || tabScroller == null)
            return;
        overflowPanel.IsVisible = tabScroller.Extent.Width > tabScroller.Viewport.Width + 1;
    }

    private void OnWorkspaceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Workspace.Active))
            return;
        Dispatcher.UIThread.Post(() =>
        {
            BringActiveIntoView();
            UpdateOverflow();
        });
    }

    private void BringActiveIntoView()
    {
        var active = Workspace.Instance.Active;
        if (active == null)
            return;
        var index = Workspace.Instance.Documents.IndexOf(active);
        if (index < 0)
            return;
        (tabs.ContainerFromIndex(index) as Control)?.BringIntoView();
    }

    private void Tab_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border border || border.DataContext is not DocumentItem doc)
            return;

        //点在关闭按钮上不启动拖拽
        if (e.Source is Visual v && (v is Button || v.GetVisualAncestors().OfType<Button>().Any()))
            return;

        var point = e.GetCurrentPoint(this);
        if (point.Properties.IsMiddleButtonPressed)
        {
            if (doc.CanClose)
                Workspace.Instance.Close(doc);
            e.Handled = true;
            return;
        }

        if (!point.Properties.IsLeftButtonPressed)
            return;

        dragDoc = doc;
        dragSource = border;
        dragStart = e.GetPosition(this);
        dragging = false;
        willFloat = false;
        lastTarget = Workspace.Instance.Documents.IndexOf(doc);
        dragPointer = e.Pointer;
        e.Pointer.Capture(border);
    }

    private void Tab_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (dragDoc == null)
            return;

        var p = e.GetPosition(this);
        if (!dragging)
        {
            if (Math.Abs(p.X - dragStart.X) < DragThreshold && Math.Abs(p.Y - dragStart.Y) < DragThreshold)
                return;
            dragging = true;
            if (dragSource != null)
                dragSource.Opacity = 0.45;
            dragGhostText.Text = dragDoc.Title;
            dragGhost.IsVisible = true;
        }

        var op = e.GetPosition(overlay);
        Canvas.SetLeft(dragGhost, op.X + 10);
        Canvas.SetTop(dragGhost, op.Y + 8);

        //拖离标签条下沿一定距离：进入“浮动”模式，松开鼠标后才浮动（避免误触）
        willFloat = dragDoc.CanClose && p.Y > Bounds.Height + 24;
        if (willFloat)
        {
            dragGhostText.Text = dragDoc.Title + "  ⤓";
            dragIndicator.IsVisible = false;
            dragGhost.Opacity = 0.78;
            return;
        }
        dragGhost.Opacity = 0.92;
        dragGhostText.Text = dragDoc.Title;

        var docs = Workspace.Instance.Documents;
        int target = docs.Count - 1;
        double indicatorX = 0;
        double indicatorY = 6;
        for (int i = 0; i < docs.Count; i++)
        {
            var container = tabs.ContainerFromIndex(i) as Control;
            if (container == null)
                continue;
            var pos = container.TranslatePoint(new Point(0, 0), overlay);
            if (pos == null)
                continue;
            if (p.X < pos.Value.X + container.Bounds.Width / 2)
            {
                target = i;
                indicatorX = pos.Value.X - 1;
                indicatorY = pos.Value.Y + (container.Bounds.Height - 24) / 2;
                break;
            }
            indicatorX = pos.Value.X + container.Bounds.Width;
            indicatorY = pos.Value.Y + (container.Bounds.Height - 24) / 2;
        }

        //目标索引与当前索引不同才移动，减少拖动抖动（拖动中不写配置，松手时统一保存）
        var oldIndex = docs.IndexOf(dragDoc);
        if (oldIndex >= 0 && target != oldIndex)
            Workspace.Instance.Move(dragDoc, target, false);

        Canvas.SetLeft(dragIndicator, indicatorX);
        Canvas.SetTop(dragIndicator, indicatorY);
        dragIndicator.IsVisible = true;

        AutoScroll(p.X);
    }

    private void AutoScroll(double x)
    {
        if (tabScroller.Extent.Width <= tabScroller.Viewport.Width + 1)
            return;
        double step = 0;
        if (x < 28)
            step = -(28 - x) / 2.2 - 6;
        else if (x > Bounds.Width - 28)
            step = (x - (Bounds.Width - 28)) / 2.2 + 6;
        if (Math.Abs(step) < 0.5)
            return;
        var max = Math.Max(0, tabScroller.Extent.Width - tabScroller.Viewport.Width);
        var nx = Math.Clamp(tabScroller.Offset.X + step, 0, max);
        tabScroller.Offset = new Vector(nx, 0);
    }

    private void Tab_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (dragDoc == null)
            return;

        var doc = dragDoc;
        bool wasDrag = dragging;
        bool floatNow = willFloat;
        EndDrag();
        if (!wasDrag)
            Workspace.Instance.Activate(doc);
        else
        {
            Workspace.Instance.SaveLayout();
            if (floatNow)
                Workspace.Instance.Float(doc);
        }
    }

    private void Tab_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (dragDoc != null)
            EndDrag();
    }

    private void Tab_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border border && border.DataContext is DocumentItem doc && doc.CanClose)
        {
            EndDrag();
            Workspace.Instance.Float(doc);
            e.Handled = true;
        }
    }

    private void EndDrag()
    {
        try { dragPointer?.Capture(null); } catch { }
        if (dragSource != null)
            dragSource.Opacity = 1;
        dragDoc = null;
        dragSource = null;
        dragPointer = null;
        dragging = false;
        willFloat = false;
        dragIndicator.IsVisible = false;
        dragGhost.IsVisible = false;
    }

    private void Scroller_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (tabScroller.Extent.Width <= tabScroller.Viewport.Width + 1)
            return;
        double delta = Math.Abs(e.Delta.X) > 0.01 ? e.Delta.X : -e.Delta.Y;
        var max = Math.Max(0, tabScroller.Extent.Width - tabScroller.Viewport.Width);
        var nx = Math.Clamp(tabScroller.Offset.X + delta * 56, 0, max);
        tabScroller.Offset = new Vector(nx, 0);
        e.Handled = true;
    }

    private void ScrollLeft_Click(object? sender, RoutedEventArgs e) => ScrollBy(-180);

    private void ScrollRight_Click(object? sender, RoutedEventArgs e) => ScrollBy(180);

    private void ScrollBy(double px)
    {
        var max = Math.Max(0, tabScroller.Extent.Width - tabScroller.Viewport.Width);
        var nx = Math.Clamp(tabScroller.Offset.X + px, 0, max);
        tabScroller.Offset = new Vector(nx, 0);
    }

    private void TabList_Click(object? sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        var activeKey = Workspace.Instance.Active;
        foreach (var doc in Workspace.Instance.Documents.ToList())
        {
            var item = new MenuItem { Header = (doc == activeKey ? "● " : "   ") + doc.Title };
            var captured = doc;
            item.Click += (_, _) =>
            {
                Workspace.Instance.Activate(captured);
                Dispatcher.UIThread.Post(BringActiveIntoView);
            };
            menu.Items.Add(item);
        }
        menu.Open(overflowBtn);
    }

    private void Close_Click(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if ((sender as Control)?.DataContext is DocumentItem doc)
            Workspace.Instance.Close(doc);
    }

    private async void MenuRename_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not DocumentItem doc)
            return;
        var text = await MessageBoxTipInput.Show(
            Loc.T("请输入新的标签名称"),
            Loc.T("重命名标签"),
            defaultValue: doc.Title,
            owner: TopLevel.GetTopLevel(this) as Window);
        if (!string.IsNullOrWhiteSpace(text))
            Workspace.Instance.Rename(doc, text);
    }

    private void MenuClose_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is DocumentItem doc)
            Workspace.Instance.Close(doc);
    }

    private void MenuCloseOthers_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is DocumentItem doc)
            Workspace.Instance.CloseOthers(doc);
    }

    private void MenuCloseAll_Click(object? sender, RoutedEventArgs e)
    {
        Workspace.Instance.CloseAll();
    }

    private void MenuFloat_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is DocumentItem doc)
            Workspace.Instance.Float(doc);
    }
}