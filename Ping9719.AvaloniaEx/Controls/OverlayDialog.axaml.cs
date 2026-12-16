using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace Ping9719.AvaloniaEx;

/// <summary>
/// 遮罩弹筐
/// </summary>
public class OverlayDialog : ContentControl, ICommandSource
{
    private Button? close;
    private Button? qr;
    private Button? qx;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // 获取模板中的控件
        close = e.NameScope.Find<Button>("close");
        qr = e.NameScope.Find<Button>("qr");
        qx = e.NameScope.Find<Button>("qx");

        if (close != null)
            close.Click += (_, _) => { IsOpen = false; };
        if (qr != null)
            qr.Click += (_, _) => { RaiseEvent(new RoutedEventArgs(ClickOkEvent, this)); OnClick(); };
        if (qx != null)
            qx.Click += (_, _) => { IsOpen = false; };
    }

    /// <summary>
    /// 弹框内容
    /// </summary>
    public object? DialogContent { get => GetValue(DialogContentProperty); set => SetValue(DialogContentProperty, value); }
    public static readonly StyledProperty<object?> DialogContentProperty = AvaloniaProperty.Register<OverlayDialog, object?>(nameof(DialogContent), null);

    /// <summary>
    /// 弹框标题
    /// </summary>
    public string DialogHead { get => GetValue(DialogHeadProperty); set => SetValue(DialogHeadProperty, value); }
    public static readonly StyledProperty<string> DialogHeadProperty = AvaloniaProperty.Register<OverlayDialog, string>(nameof(DialogHead), null, defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>
    /// 弹框内容，水平对齐方式
    /// </summary>
    public HorizontalAlignment DialogHorizontalAlignment { get => GetValue(DialogHorizontalAlignmentProperty); set => SetValue(DialogHorizontalAlignmentProperty, value); }
    public static readonly StyledProperty<HorizontalAlignment> DialogHorizontalAlignmentProperty = AvaloniaProperty.Register<OverlayDialog, HorizontalAlignment>(nameof(DialogHorizontalAlignment), HorizontalAlignment.Stretch);

    /// <summary>
    /// 弹框内容，垂直对齐方式
    /// </summary>
    public VerticalAlignment DialogVerticalAlignment { get => GetValue(DialogVerticalAlignmentProperty); set => SetValue(DialogVerticalAlignmentProperty, value); }
    public static readonly StyledProperty<VerticalAlignment> DialogVerticalAlignmentProperty = AvaloniaProperty.Register<OverlayDialog, VerticalAlignment>(nameof(DialogVerticalAlignment), VerticalAlignment.Stretch);

    /// <summary>
    /// 是否打开弹框
    /// </summary>
    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<OverlayDialog, bool>(nameof(IsOpen), true, defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>
    /// 是否显示关闭按钮
    /// </summary>
    public bool IsVisibleClose { get => GetValue(IsVisibleCloseProperty); set => SetValue(IsVisibleCloseProperty, value); }
    public static readonly StyledProperty<bool> IsVisibleCloseProperty = AvaloniaProperty.Register<OverlayDialog, bool>(nameof(IsVisibleClose), true, defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>
    /// 是否显示按钮组（确认、取消）
    /// </summary>
    public bool IsVisibleButtons { get => GetValue(IsVisibleButtonsProperty); set => SetValue(IsVisibleButtonsProperty, value); }
    public static readonly StyledProperty<bool> IsVisibleButtonsProperty = AvaloniaProperty.Register<OverlayDialog, bool>(nameof(IsVisibleButtons), true);

    /// <summary>
    /// 单击确认按钮
    /// </summary>
    public event EventHandler<RoutedEventArgs> ClickOk { add => AddHandler(ClickOkEvent, value); remove => RemoveHandler(ClickOkEvent, value); }
    public static readonly RoutedEvent<RoutedEventArgs> ClickOkEvent = RoutedEvent.Register<OverlayDialog, RoutedEventArgs>(nameof(ClickOk), RoutingStrategies.Bubble);

    #region Command
    public static readonly DirectProperty<OverlayDialog, ICommand?> CommandProperty = AvaloniaProperty.RegisterDirect<OverlayDialog, ICommand?>(nameof(Command), o => o.Command, (o, v) => o.Command = v);

    public static readonly DirectProperty<OverlayDialog, object?> CommandParameterProperty = AvaloniaProperty.RegisterDirect<OverlayDialog, object?>(nameof(CommandParameter), o => o.CommandParameter, (o, v) => o.CommandParameter = v);

    private ICommand? _command;
    private object? _commandParameter;

    public ICommand? Command
    {
        get => _command;
        set
        {
            if (_command != null)
                _command.CanExecuteChanged -= OnCommandCanExecuteChanged;

            _command = value;

            if (_command != null)
                _command.CanExecuteChanged += OnCommandCanExecuteChanged;

            OnCommandChanged();
        }
    }

    public object? CommandParameter { get => _commandParameter; set => SetAndRaise(CommandParameterProperty, ref _commandParameter, value); }

    //public bool IsEffectivelyEnabled => this.IsEnabled;

    protected virtual void OnClick()
    {
        if (Command?.CanExecute(CommandParameter) == true)
        {
            Command.Execute(CommandParameter);
        }
    }

    private void OnCommandCanExecuteChanged(object? sender, EventArgs e)
    {
        CanExecuteChanged(sender, e);
        UpdateCanExecute();
    }

    protected virtual void OnCommandChanged()
    {
        UpdateCanExecute();
    }

    private void UpdateCanExecute()
    {
        if (Command != null)
        {
            IsEnabled = Command.CanExecute(CommandParameter);
        }
    }

    public void CanExecuteChanged(object sender, EventArgs e)
    {

    }
    #endregion
}