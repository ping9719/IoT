using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Ping9719.AvaloniaEx
{
    /// <summary>
    /// 扫码文本框
    /// </summary>
    public class TextBoxScanner : TextBox, ICommandSource
    {
        //样式继承
        protected override Type StyleKeyOverride => typeof(TextBox);

        /// <summary>
        /// 初始化
        /// </summary>
        public TextBoxScanner() : base()
        {
            PlaceholderText = "鼠标单击此处激活";

            base.Loaded += TextBoxScanner_Loaded;
            base.TextChanged += TextBoxScanner_TextChanged;
            base.GotFocus += TextBoxScanner_GotFocus;
        }

        private void TextBoxScanner_Loaded(object? sender, RoutedEventArgs e)
        {
            if (IsAutoFocus && (e.Source is TextBox tb))
            {
                if (tb.IsVisible && tb.IsEffectivelyVisible)
                {
                    Task.Run(() =>
                    {
                        Thread.Sleep(400);
                        this.FocusInvoke();
                    });
                }
            }
        }

        private void TextBoxScanner_GotFocus(object sender, RoutedEventArgs e)
        {
            //if (sender is TextBox textBox)
            //{
            //    if (IsAutoAlphanumeric)
            //    {
            //        //InputMethod.Current.ImeConversionMode = ImeConversionModeValues.Alphanumeric;
            //        //InputMethod.Current.ImeState = InputMethodState.On;

            //        //var hWnd = ((HwndSource)PresentationSource.FromVisual(textBox))?.Handle ?? IntPtr.Zero;
            //        //if (hWnd != IntPtr.Zero)
            //        //{
            //        //    SetEnglishMode(hWnd);
            //        //}
            //    }
            //}
        }

        ///// <summary>
        ///// 是否自动切换为英文的键盘输入法，默认true
        ///// </summary>
        //public bool IsAutoAlphanumeric { get { return GetValue(IsAutoAlphanumericProperty); } set { SetValue(IsAutoAlphanumericProperty, value); } }
        //public static readonly StyledProperty<bool> IsAutoAlphanumericProperty = AvaloniaProperty.Register<TextBoxLog, bool>(nameof(IsAutoAlphanumeric), true);

        /// <summary>
        /// 是否自动设置焦点，默认false（在显示控件的时候尝试将焦点设置为此元素）
        /// </summary>
        public bool IsAutoFocus { get { return GetValue(IsAutoFocusProperty); } set { SetValue(IsAutoFocusProperty, value); } }
        public static readonly StyledProperty<bool> IsAutoFocusProperty = AvaloniaProperty.Register<TextBoxLog, bool>("IsAutoFocus", false);

        /// <summary>
        /// 自动清除文本（当达到计时变化间隔时）
        /// </summary>
        public TextBoxScannerAutoClear AutoClear { get { return GetValue(AutoClearProperty); } set { SetValue(AutoClearProperty, value); } }
        public static readonly StyledProperty<TextBoxScannerAutoClear> AutoClearProperty = AvaloniaProperty.Register<TextBoxLog, TextBoxScannerAutoClear>("AutoClear", TextBoxScannerAutoClear.Clear);

        /// <summary>
        /// 触发方式，默认为时间
        /// </summary>
        public TextBoxScannerTriggerMode TriggerMode { get { return GetValue(TriggerModeProperty); } set { SetValue(TriggerModeProperty, value); } }
        public static readonly StyledProperty<TextBoxScannerTriggerMode> TriggerModeProperty = AvaloniaProperty.Register<TextBoxLog, TextBoxScannerTriggerMode>("TriggerMode", TextBoxScannerTriggerMode.IntervalTime);

        /// <summary>
        /// 计时变化间隔，默认600ms
        /// </summary>
        public int IntervalTime { get { return GetValue(IntervalTimeProperty); } set { SetValue(IntervalTimeProperty, value); } }
        public static readonly StyledProperty<int> IntervalTimeProperty = AvaloniaProperty.Register<TextBoxLog, int>("IntervalTime", 600);

        /// <summary>
        /// 字符串结尾，默认（\n）
        /// </summary>
        public string StringEnd { get { return GetValue(StringEndProperty); } set { SetValue(StringEndProperty, value); } }
        public static readonly StyledProperty<string> StringEndProperty = AvaloniaProperty.Register<TextBoxLog, string>("StringEnd", "\n");

        /// <summary>
        /// 文本扫码改变
        /// </summary>
        public event EventHandler<RoutedEventArgs> TextScannerChanged { add { this.AddHandler(TextScannerChangedEvent, value); } remove { this.RemoveHandler(TextScannerChangedEvent, value); } }
        public static readonly RoutedEvent<RoutedEventArgs> TextScannerChangedEvent = RoutedEvent.Register<TextBoxLog, RoutedEventArgs>(nameof(TextScannerChanged), RoutingStrategies.Direct);

        /// <summary>
        /// 扫码文本
        /// </summary>
        public string ScannerText { get { return GetValue(ScannerTextProperty); } set { SetValue(ScannerTextProperty, value); } }
        public static readonly StyledProperty<string> ScannerTextProperty = AvaloniaProperty.Register<TextBoxLog, string>("ScannerText", string.Empty);

        /// <summary>
        /// 尝试将焦点设置为此元素，针对多线程优化
        /// </summary>
        public void FocusInvoke(int time = 0)
        {
            try
            {
                Dispatcher.UIThread?.Invoke(async () =>
                {
                    if (time > 0)
                        await Task.Delay(time);

                    base.Focus();
                    base.CaretIndex = Text?.Length ?? 0;
                });
            }
            catch (Exception)
            {

            }
        }

        /// <summary>
        /// 清除所有内容
        /// </summary>
        public new void Clear()
        {
            try
            {
                t1.Wait();
                strTop = string.Empty;
                strTopEnd = string.Empty;

                Dispatcher.UIThread?.Invoke(() =>
                {
                    base.Clear();
                });
            }
            catch (Exception)
            {

            }
        }

        DateTime dt = DateTime.Now;
        string strTop = string.Empty;//上次的文本
        string strTopEnd = string.Empty;//以字符串结尾的时候的上次文本
        Task t1 = Task.FromResult(true);

        private void TextBoxScanner_TextChanged(object sender, TextChangedEventArgs e)
        {
            dt = DateTime.Now;
            //var isadd = e.Changes.Any(o => o.AddedLength > 0 && o.RemovedLength == 0);
            var isadd = Text?.Length > strTop.Length;
            if (isadd && t1.IsCompleted)
            {
                if (TriggerMode == TextBoxScannerTriggerMode.StringEnd)
                {
                    if (Text?.EndsWith(StringEnd) == true)
                    {
                        GoJx(strTopEnd);
                        strTopEnd = Text;
                    }
                }
                else if (TriggerMode == TextBoxScannerTriggerMode.IntervalTime)
                {
                    var IntervalTime_ = IntervalTime;
                    var StringEnd_ = StringEnd;
                    var TriggerMode_ = TriggerMode;
                    var sText = strTop;
                    t1 = Task.Run(async () =>
                    {
                        try
                        {
                            while (true)
                            {
                                await Task.Delay(10);

                                //扫码完成
                                if (TriggerMode_ == TextBoxScannerTriggerMode.IntervalTime && (DateTime.Now - dt).TotalMilliseconds >= IntervalTime_)
                                {
                                    Dispatcher.UIThread?.Invoke(() =>
                                    {
                                        GoJx(sText);
                                    });
                                    break;
                                }
                            }
                        }
                        catch (Exception)
                        {

                        }
                    });
                }
            }
            strTop = Text ?? "";
        }

        private void GoJx(string sText)
        {
            if (AutoClear == TextBoxScannerAutoClear.NoClear)
            {
                ScannerText = Text ?? "";

                if (!string.IsNullOrEmpty(ScannerText))
                {
                    this.RaiseEvent(new RoutedEventArgs(TextScannerChangedEvent));
                    OnClick();
                }

                base.CaretIndex = Text?.Length ?? 0;
            }
            else if (AutoClear == TextBoxScannerAutoClear.NextClear)
            {
                ScannerText = Text.StartsWith(sText) ? Text.Substring(sText.Length) : Text;

                if (!string.IsNullOrEmpty(ScannerText))
                {
                    this.RaiseEvent(new RoutedEventArgs(TextScannerChangedEvent));
                    OnClick();
                }

                Text = ScannerText;
                base.CaretIndex = Text.Length;
            }
            else if (AutoClear == TextBoxScannerAutoClear.Clear)
            {
                ScannerText = Text;

                if (!string.IsNullOrEmpty(ScannerText))
                {
                    this.RaiseEvent(new RoutedEventArgs(TextScannerChangedEvent));
                    OnClick();
                }

                Text = string.Empty;
            }
        }

        #region Command
        public static readonly DirectProperty<TextBoxScanner, ICommand?> CommandProperty = AvaloniaProperty.RegisterDirect<TextBoxScanner, ICommand?>(nameof(Command), o => o.Command, (o, v) => o.Command = v);

        public static readonly DirectProperty<TextBoxScanner, object?> CommandParameterProperty = AvaloniaProperty.RegisterDirect<TextBoxScanner, object?>(nameof(CommandParameter), o => o.CommandParameter, (o, v) => o.CommandParameter = v);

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

    /// <summary>
    /// 自动清空模式
    /// </summary>
    public enum TextBoxScannerAutoClear
    {
        /// <summary>
        /// 默认，不清空
        /// </summary>
        NoClear,
        /// <summary>
        /// 每次清空
        /// </summary>
        Clear,
        /// <summary>
        /// 下次清空
        /// </summary>
        NextClear
    }

    /// <summary>
    /// 自动清空模式
    /// </summary>
    public enum TextBoxScannerTriggerMode
    {
        /// <summary>
        /// 一定时间间隔没有变化
        /// </summary>
        IntervalTime,
        /// <summary>
        /// 指定的字符串结尾
        /// </summary>
        StringEnd,
    }
}
