using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Ping9719.AvaloniaEx;

public class PushPullState : ContentControl
{
    private Panel? p1;
    private Panel? p2;
    public Button ButPush { get; private set; } = new Button()
    {
        Padding = new Avalonia.Thickness(12, 0),
        Margin = new Avalonia.Thickness(0),
        BorderThickness = new Avalonia.Thickness(1),
        CornerRadius = new Avalonia.CornerRadius(3, 0, 0, 3),
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Content = "推",
    };

    public Button ButPull { get; private set; } = new Button()
    {
        Padding = new Avalonia.Thickness(12, 0),
        Margin = new Avalonia.Thickness(0),
        BorderThickness = new Avalonia.Thickness(0,1,1,1),
        CornerRadius = new Avalonia.CornerRadius(0, 3, 3, 0),
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Content = "回",
    };

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        p1 = e.NameScope.Find<Panel>("p1");
        p2 = e.NameScope.Find<Panel>("p2");

        if (p1 != null)
        {
            p1.Children.Clear();
            p1.Children.Add(ButPush);
        }
        if (p2 != null)
        {
            p2.Children.Clear();
            p2.Children.Add(ButPull);
        }
    }

    /// <summary>
    /// 在推按钮上显示标记
    /// </summary>
    public bool IsBadgePush { get => GetValue(IsBadgePushProperty); set => SetValue(IsBadgePushProperty, value); }
    public static readonly StyledProperty<bool> IsBadgePushProperty = AvaloniaProperty.Register<PushPullState, bool>(nameof(IsBadgePush), false);

    /// <summary>
    /// 在回按钮上显示标记
    /// </summary>
    public bool IsBadgePull { get => GetValue(IsBadgePullProperty); set => SetValue(IsBadgePullProperty, value); }
    public static readonly StyledProperty<bool> IsBadgePullProperty = AvaloniaProperty.Register<PushPullState, bool>(nameof(IsBadgePull), false);
}