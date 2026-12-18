using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ping9719.IoT.Demo.Views.Controls;

public partial class ConnectionPanel : UserControl
{
    /// <summary>
    /// 外部扩展内容（协议/设备专属字段，如机架槽号、站号、型号等）
    /// </summary>
    public static readonly StyledProperty<object?> ExtraContentProperty =
        AvaloniaProperty.Register<ConnectionPanel, object?>(nameof(ExtraContent));

    public object? ExtraContent
    {
        get => GetValue(ExtraContentProperty);
        set => SetValue(ExtraContentProperty, value);
    }

    public ConnectionPanel()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Loc.LanguageChanged += OnLanguageChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Loc.LanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() => VM?.NotifyLanguageChanged(), Avalonia.Threading.DispatcherPriority.Background);
    }

    private ConnectionViewModel VM => DataContext as ConnectionViewModel;

    private async void Connect_Click(object? sender, RoutedEventArgs e)
    {
        if (VM != null)
            await VM.Connect();
    }

    private void Disconnect_Click(object? sender, RoutedEventArgs e)
    {
        VM?.Disconnect();
    }

    private void Refresh_Click(object? sender, RoutedEventArgs e)
    {
        VM?.RefreshNames();
    }
}