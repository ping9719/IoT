using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Ping9719.AvaloniaEx;

/// <summary>
/// 运行状态
/// </summary>
public enum RunState
{
    /// <summary>
    /// 运行中
    /// </summary>
    Run,
    /// <summary>
    /// 暂停中
    /// </summary>
    Pause,
    /// <summary>
    /// 已停止
    /// </summary>
    Stop,
    /// <summary>
    /// 暂停中
    /// </summary>
    Pausing,
    /// <summary>
    /// 停止中
    /// </summary>
    Stopping,
}

public enum RunButtonClick
{
    /// <summary>
    /// 启动
    /// </summary>
    Start,
    /// <summary>
    /// 暂停
    /// </summary>
    Pause,
    /// <summary>
    /// 继续
    /// </summary>
    Continue,
    /// <summary>
    /// 停止
    /// </summary>
    Stop,
    /// <summary>
    /// 复位
    /// </summary>
    Rset
}

public class RunButton : TemplatedControl, ICommandSource
{
    private Button? _start;
    private Button? _pause;
    private Button? _continue;
    private Button? _stop;
    private Button? _rset;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _start = e.NameScope.Find<Button>("_start");
        _pause = e.NameScope.Find<Button>("_pause");
        _continue = e.NameScope.Find<Button>("_continue");
        _stop = e.NameScope.Find<Button>("_stop");
        _rset = e.NameScope.Find<Button>("_rset");

        if (_start != null)
        {
            _start.Click += (_, __) =>
            {
                LastClick = RunButtonClick.Start;
                RaiseEvent(new RoutedEventArgs(ClickEvent, this)); OnClick();
            };
        }

        if (_pause != null)
        {
            _pause.Click += (_, __) =>
            {
                LastClick = RunButtonClick.Pause;
                RaiseEvent(new RoutedEventArgs(ClickEvent, this)); OnClick();
            };
        }

        if (_continue != null)
        {
            _continue.Click += (_, __) =>
            {
                LastClick = RunButtonClick.Continue;
                RaiseEvent(new RoutedEventArgs(ClickEvent, this)); OnClick();
            };
        }

        if (_stop != null)
        {
            _stop.Click += (_, __) =>
            {
                LastClick = RunButtonClick.Stop;
                RaiseEvent(new RoutedEventArgs(ClickEvent, this)); OnClick();
            };
        }

        if (_rset != null)
        {
            _rset.Click += (_, __) =>
            {
                LastClick = RunButtonClick.Rset;
                RaiseEvent(new RoutedEventArgs(ClickEvent, this)); OnClick();
            };
        }

        UpdateState();
    }

    /// <summary>
    /// 上次点击的按钮
    /// </summary>
    public RunButtonClick LastClick { get => GetValue(LastClickProperty); set => SetValue(LastClickProperty, value); }
    public static readonly StyledProperty<RunButtonClick> LastClickProperty = AvaloniaProperty.Register<RunButton, RunButtonClick>(nameof(LastClick), defaultValue: RunButtonClick.Stop);

    /// <summary>
    /// 单击事件
    /// </summary>
    public event EventHandler<RoutedEventArgs> Click { add => AddHandler(ClickEvent, value); remove => RemoveHandler(ClickEvent, value); }
    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent = RoutedEvent.Register<RunButton, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    /// <summary>
    /// 是否提供暂停功能
    /// </summary>
    public bool IsPause { get => GetValue(IsPauseProperty); set => SetValue(IsPauseProperty, value); }
    public static readonly StyledProperty<bool> IsPauseProperty = AvaloniaProperty.Register<RunButton, bool>(nameof(IsPause), defaultValue: true);

    /// <summary>
    /// 是否提供复位功能
    /// </summary>
    public bool IsRset { get => GetValue(IsRsetProperty); set => SetValue(IsRsetProperty, value); }
    public static readonly StyledProperty<bool> IsRsetProperty = AvaloniaProperty.Register<RunButton, bool>(nameof(IsRset), defaultValue: true);

    /// <summary>
    /// 自动启用禁用复位按钮可用状态
    /// </summary>
    public bool IsAutoRset { get => GetValue(IsAutoRsetProperty); set => SetValue(IsAutoRsetProperty, value); }
    public static readonly StyledProperty<bool> IsAutoRsetProperty = AvaloniaProperty.Register<RunButton, bool>(nameof(IsAutoRset), defaultValue: true);

    /// <summary>
    /// 运行状态
    /// </summary>
    public RunState RunState { get => GetValue(RunStateProperty); set => SetValue(RunStateProperty, value); }
    public static readonly StyledProperty<RunState> RunStateProperty = AvaloniaProperty.Register<RunButton, RunState>(nameof(RunState), defaultValue: RunState.Stop);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == RunStateProperty || change.Property == IsPauseProperty || change.Property == IsAutoRsetProperty)
        {
            UpdateState();
        }
    }

    private void UpdateState()
    {
        if (_start is null || _pause is null || _continue is null || _stop is null || _rset is null) return;

        var start = _start;
        var pause = _pause;
        var cont = _continue;
        var stop = _stop;
        var rset = _rset;
        var val = RunState;

        if (val == RunState.Run)
        {
            start.IsEnabled = false;
            pause.IsEnabled = true;
            cont.IsEnabled = false;
            stop.IsEnabled = true;
            rset.IsEnabled = false;
            if (IsPause)
            {
                start.IsVisible = false;
                pause.IsVisible = true;
                cont.IsVisible = false;
            }
        }
        else if (val == RunState.Pause)
        {
            start.IsEnabled = false;
            pause.IsEnabled = false;
            cont.IsEnabled = true;
            stop.IsEnabled = true;
            rset.IsEnabled = true;
            if (IsPause)
            {
                start.IsVisible = false;
                pause.IsVisible = false;
                cont.IsVisible = true;
            }
        }
        else if (val == RunState.Stop)
        {
            start.IsEnabled = true;
            pause.IsEnabled = false;
            cont.IsEnabled = false;
            stop.IsEnabled = false;
            rset.IsEnabled = true;
            if (IsPause)
            {
                start.IsVisible = true;
                pause.IsVisible = false;
                cont.IsVisible = false;
            }
        }
        else if (val == RunState.Pausing)
        {
            start.IsEnabled = false;
            pause.IsEnabled = false;
            cont.IsEnabled = false;
            stop.IsEnabled = false;
            rset.IsEnabled = false;
            if (IsPause)
            {
                start.IsVisible = false;
                pause.IsVisible = true;
                cont.IsVisible = false;
            }
        }
        else if (val == RunState.Stopping)
        {
            start.IsEnabled = false;
            pause.IsEnabled = false;
            cont.IsEnabled = false;
            stop.IsEnabled = false;
            rset.IsEnabled = false;
            if (IsPause)
            {
                start.IsVisible = true;
                pause.IsVisible = false;
                cont.IsVisible = false;
            }
        }

        if (!IsAutoRset)
        {
            rset.IsEnabled = true;
        }
    }

    /// <summary>
    /// 启动按钮内容
    /// </summary>
    public object? StartButContent { get => GetValue(StartButContentProperty); set => SetValue(StartButContentProperty, value); }
    public static readonly StyledProperty<object?> StartButContentProperty =
        AvaloniaProperty.Register<RunButton, object?>(nameof(StartButContent), defaultValue: "启动");

    /// <summary>
    /// 暂停按钮内容
    /// </summary>
    public object? PauseButContent { get => GetValue(PauseButContentProperty); set => SetValue(PauseButContentProperty, value); }
    public static readonly StyledProperty<object?> PauseButContentProperty = AvaloniaProperty.Register<RunButton, object?>(nameof(PauseButContent), defaultValue: "暂停");

    /// <summary>
    /// 继续按钮内容
    /// </summary>
    public object? ContinueButContent { get => GetValue(ContinueButContentProperty); set => SetValue(ContinueButContentProperty, value); }
    public static readonly StyledProperty<object?> ContinueButContentProperty = AvaloniaProperty.Register<RunButton, object?>(nameof(ContinueButContent), defaultValue: "继续");

    /// <summary>
    /// 停止按钮内容
    /// </summary>
    public object? StopButContent { get => GetValue(StopButContentProperty); set => SetValue(StopButContentProperty, value); }
    public static readonly StyledProperty<object?> StopButContentProperty = AvaloniaProperty.Register<RunButton, object?>(nameof(StopButContent), defaultValue: "停止");

    /// <summary>
    /// 复位按钮内容
    /// </summary>
    public object? RsetButContent { get => GetValue(RsetButContentProperty); set => SetValue(RsetButContentProperty, value); }
    public static readonly StyledProperty<object?> RsetButContentProperty = AvaloniaProperty.Register<RunButton, object?>(nameof(RsetButContent), defaultValue: "复位");

    #region Command
    public static readonly DirectProperty<RunButton, ICommand?> CommandProperty = AvaloniaProperty.RegisterDirect<RunButton, ICommand?>(nameof(Command), o => o.Command, (o, v) => o.Command = v);

    public static readonly DirectProperty<RunButton, object?> CommandParameterProperty = AvaloniaProperty.RegisterDirect<RunButton, object?>(nameof(CommandParameter), o => o.CommandParameter, (o, v) => o.CommandParameter = v);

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
