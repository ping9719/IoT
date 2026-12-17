using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo.Views.Controls;

public partial class LogPanel : UserControl
{
    public static readonly StyledProperty<string> TokenProperty =
        AvaloniaProperty.Register<LogPanel, string>(nameof(Token), string.Empty);

    /// <summary>
    /// 日志标识（TextBoxLog.AddLog 的 token）
    /// </summary>
    public string Token
    {
        get => GetValue(TokenProperty);
        set => SetValue(TokenProperty, value);
    }

    public LogPanel()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TokenProperty)
            log.Token = Token;
    }

    private void Clear_Click(object? sender, RoutedEventArgs e)
    {
        TextBoxLog.ClearLog(Token);
    }
}