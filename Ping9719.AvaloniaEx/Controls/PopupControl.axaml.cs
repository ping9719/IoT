using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;

namespace Ping9719.AvaloniaEx;

/// <summary>
/// 可弹出窗体的控件
/// </summary>
public class PopupControl : ContentControl
{
    private Button? button;
    private ContentPresenter? content;
    private Window? window;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        button = e.NameScope.Find<Button>("but1");
        content = e.NameScope.Find<ContentPresenter>("con1");

        if (button != null && content != null)
        {
            button.Click += (_, __) =>
            {
                IsOpen = !IsOpen;
            };
        }

        UpdateOpen();
    }

    /// <summary>
    /// 标题
    /// </summary>
    public string Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public static readonly StyledProperty<string> HeaderProperty = AvaloniaProperty.Register<PopupControl, string>(nameof(Header), "");

    /// <summary>
    /// 窗体标题。如果为 null 则使用Header作为标题
    /// </summary>
    public string? WinHeader { get => GetValue(WinHeaderProperty); set => SetValue(WinHeaderProperty, value); }
    public static readonly StyledProperty<string?> WinHeaderProperty = AvaloniaProperty.Register<PopupControl, string?>(nameof(WinHeader), null);

    /// <summary>
    /// 是否打开窗体
    /// </summary>
    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<PopupControl, bool>(nameof(IsOpen), false);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsOpenProperty)
        {
            UpdateOpen();
        }
    }

    private void UpdateOpen()
    {
        //模板未应用时无法搬内容，等 OnApplyTemplate 再执行
        if (content == null) return;

        if (window == null && IsOpen)
        {
            //获取当前屏幕的宽高
            var topLevel = TopLevel.GetTopLevel(this)?.Screens?.ScreenFromVisual(this);
            var w = topLevel?.Bounds.Width ?? 400;
            var h = topLevel?.Bounds.Height ?? 300;

            window = new Window
            {
                Title = WinHeader ?? Header,
                Width = Math.Min(Math.Max(400, Bounds.Width), w * 0.9),
                Height = Math.Min(Math.Max(300, Bounds.Height), h * 0.9),
                WindowStartupLocation = WindowStartupLocation.Manual
            };

            var temp1 = Content;
            SetCurrentValue(ContentProperty, null);
            window.Content = temp1;

            var win = window;
            win.Closed += (a, b) =>
            {
                var temp2 = win.Content;
                win.Content = null;
                window = null;
                SetCurrentValue(ContentProperty, temp2);
                IsOpen = false;
            };

            win.Show();
        }
        else if (window != null && !IsOpen)
        {
            window.Close();
        }
    }

    /// <summary>
    /// 是否打开窗体
    /// </summary>
    public string OpenHint { get => GetValue(OpenHintProperty); set => SetValue(OpenHintProperty, value); }
    public static readonly StyledProperty<string> OpenHintProperty = AvaloniaProperty.Register<PopupControl, string>(nameof(IsOpen), "已在窗体中打开\r\n关闭窗体或点击切换还原");
}