using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;

namespace Ping9719.AvaloniaEx;

public partial class MessageBoxTipInput : Window
{
    public MessageBoxTipInput()
    {
        InitializeComponent();
        WindowTheme.Attach(this);

        base.Closed += (_, _) =>
        {
            Closed?.Invoke(this);
        };
    }

    /// <summary>
    /// 内容文本
    /// </summary>
    public string ContentText { get; private set; }
    /// <summary>
    /// 内容提示
    /// </summary>
    public string ContentHint { get; private set; }
    /// <summary>
    /// 是否显示关闭按钮
    /// </summary>
    public bool IsVisCloseBut { get; private set; }
    /// <summary>
    /// 默认值
    /// </summary>
    public string DefaultValue { get; private set; }
    /// <summary>
    /// 输入值
    /// </summary>
    public object InputValue { get; private set; }

    /// <summary>
    /// 在弹出前,返回是否弹框
    /// </summary>
    public static Func<MessageBoxTipInput, bool> Showing;
    /// <summary>
    /// 在弹出后
    /// </summary>
    public static Action<MessageBoxTipInput> Showed;
    /// <summary>
    /// 在关闭后
    /// </summary>
    public static Action<MessageBoxTipInput> Closed;

    /// <summary>
    /// 显示输入提示框并尝试转为指定类型
    /// </summary>
    /// <param name="type">不区分大小写的目标类型</param>
    /// <param name="contentText">内容</param>
    /// <param name="verify">验证委托</param>
    /// <param name="defaultValue">文本框里面的内容</param>
    /// <param name="isVisCloseBut">是否显示关闭按钮</param>
    /// <param name="owner">窗体所有者</param>
    /// <returns>输入的内容（关闭为null）</returns>
    public static Task<object?> ShowByType(string type, string contentText, Func<object, string> verify = null, string defaultValue = "", bool isVisCloseBut = true, Window owner = null, object tag = null) => ShowByType(type, contentText, string.Empty, "请输入值", verify, defaultValue, isVisCloseBut, owner, tag);

    /// <summary>
    /// 显示输入提示框并尝试转为指定类型
    /// </summary>
    /// <param name="type">不区分大小写的目标类型</param>
    /// <param name="contentText">内容</param>
    /// <param name="title">标题</param>
    /// <param name="contentHint">内部内容</param>
    /// <param name="verify">验证委托</param>
    /// <param name="defaultValue">文本框里面的内容</param>
    /// <param name="isVisCloseBut">是否显示关闭按钮</param>
    /// <param name="owner">窗体所有者</param>
    /// <returns>输入的内容（关闭为null）</returns>
    public static Task<object?> ShowByType(string type, string contentText, string title, string contentHint = "请输入值", Func<object, string> verify = null, string defaultValue = "", bool isVisCloseBut = true, Window owner = null, object tag = null)
    {
        var ts = type.Trim().ToLower();
        switch (ts)
        {
            case "bool":
                return Show<bool>(contentText, title, contentHint, verify == null ? null : ((a) => verify(a)), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "byte":
                return Show<byte>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "int16":
                return Show<Int16>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "int32":
                return Show<Int32>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "int64":
                return Show<Int64>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "uint16":
                return Show<UInt16>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "uint32":
                return Show<UInt32>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "uint64":
                return Show<UInt64>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "float":
            case "single":
                return Show<float>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "double":
                return Show<double>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "string":
                return Show(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, true, owner, tag).ContinueWith(o => (object?)o.Result, TaskScheduler.Default);
            case "datetime":
                return Show<DateTime>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "timespan":
                return Show<TimeSpan>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            case "char":
                return Show<Char>(contentText, title, contentHint, verify == null ? null : (a) => verify(a), defaultValue, isVisCloseBut, owner, tag).ContinueWith(o => (object?)o.Result);
            default:
                throw new Exception($"不支持的类型[{type}]");
        }

    }

    /// <summary>
    /// 显示输入提示框并尝试转为指定类型
    /// </summary>
    /// <typeparam name="T">目标类型</typeparam>
    /// <param name="contentText">内容</param>
    /// <param name="verify">验证委托</param>
    /// <param name="defaultValue">文本框里面的内容</param>
    /// <param name="isVisCloseBut">是否显示关闭按钮</param>
    /// <param name="owner">窗体所有者</param>
    /// <returns>输入的内容（关闭为null）</returns>
    public static Task<T?> Show<T>(string contentText, Func<T, string> verify = null, string defaultValue = "", bool isVisCloseBut = true, Window owner = null, object tag = null) where T : struct => Show<T>(contentText, string.Empty, "请输入值", verify, defaultValue, isVisCloseBut, owner, tag);

    /// <summary>
    /// 显示输入提示框并尝试转为指定类型
    /// </summary>
    /// <typeparam name="T">目标类型</typeparam>
    /// <param name="contentText">内容</param>
    /// <param name="title">标题</param>
    /// <param name="contentHint">内部内容</param>
    /// <param name="verify">验证委托</param>
    /// <param name="defaultValue">文本框里面的内容</param>
    /// <param name="isVisCloseBut">是否显示关闭按钮</param>
    /// <param name="owner">窗体所有者</param>
    /// <returns>输入的内容（关闭为null）</returns>
    public static Task<T?> Show<T>(string contentText, string title, string contentHint = "请输入值", Func<T, string> verify = null, string defaultValue = "", bool isVisCloseBut = true, Window owner = null, object tag = null) where T : struct
    {

        var aaa = Dispatcher.UIThread?.Invoke(async () =>
        {
            T? rval = null;

            var tipView = new MessageBoxTipInput();
            tipView.ContentText = contentText;
            tipView.ContentHint = contentHint;
            tipView.IsVisCloseBut = isVisCloseBut;
            tipView.DefaultValue = defaultValue;

            tipView.contentText.Text = contentText;
            tipView.Title = title;
            tipView.tb1.PlaceholderText = contentHint;
            tipView.tb1.Text = defaultValue;
            tipView.Tag = tag;
            tipView.tb1.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    tipView.qr.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
            };
            tipView.qr.Click += (sender, e) =>
            {
                if (string.IsNullOrWhiteSpace(tipView.tb1.Text))
                {
                    tipView.TsTxtx("请填写文本。");
                    return;
                }

                T val;
                try
                {
                    val = (T)Convert.ChangeType(tipView.tb1.Text, typeof(T));
                }
                catch (Exception)
                {
                    tipView.TsTxtx($"无法将值{tipView.tb1.Text}换为{typeof(T).Name}。");
                    return;
                }

                var ts = verify?.Invoke(val);
                if (!string.IsNullOrEmpty(ts))
                {
                    tipView.TsTxtx(ts!);
                    return;
                }
                rval = val;
                tipView.InputValue = val;
                //Closed?.Invoke(tipView);
                tipView.Close();
            };

            //tipView.DataContext = tipView;

            var ownerWindow = owner ?? WindowHelper.GetActiveOrMainWindow();
            var ownerIsNull = ownerWindow is null;

            //tipView.Owner = ownerWindow;
            tipView.WindowStartupLocation = ownerIsNull ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            tipView.Topmost = ownerIsNull;
            tipView.tb1.Text = defaultValue;
            if (typeof(T) == typeof(bool))
            {
                tipView.butt.IsVisible = true;
                tipView.butf.IsVisible = true;
            }
            if (Showing?.Invoke(tipView) ?? true)
            {
                //SystemSounds.Asterisk.Play();
                Showed?.Invoke(tipView);

                DispatcherTimer.RunOnce(() =>
                {
                    if (tipView != null && tipView.IsLoaded && tipView.tb1 != null)
                    {
                        tipView.tb1.Focus();
                        if (!string.IsNullOrEmpty(defaultValue))
                            tipView.tb1.CaretIndex = defaultValue.Length;
                    }
                }, TimeSpan.FromMilliseconds(200));

                await tipView.ShowDialog();
            }
            tipView = null;
            return rval;
        });

        return aaa!;
    }

    /// <summary>
    /// 显示输入提示框
    /// </summary>
    /// <param name="contentText">内容</param>
    /// <param name="verify">验证委托</param>
    /// <param name="defaultValue">文本框里面的内容</param>
    /// <param name="isVisCloseBut">是否显示关闭按钮</param>
    /// <param name="owner">窗体所有者</param>
    /// <returns>输入的文本（关闭为null）</returns>
    public static Task<string> Show(string contentText, Func<string, string> verify = null, string defaultValue = "", bool isVisCloseBut = true, bool isTrim = true, Window owner = null, object tag = null) => Show(contentText, string.Empty, "请输入值", verify, defaultValue, isVisCloseBut, isTrim, owner, tag);

    /// <summary>
    /// 显示输入提示框
    /// </summary>
    /// <param name="contentText">内容</param>
    /// <param name="title">标题</param>
    /// <param name="contentHint">内部内容</param>
    /// <param name="verify">验证委托</param>
    /// <param name="defaultValue">文本框里面的内容</param>
    /// <param name="isVisCloseBut">是否显示关闭按钮</param>
    /// <param name="owner">窗体所有者</param>
    /// <returns>输入的文本（关闭为null）</returns>
    public static Task<string> Show(string contentText, string title, string contentHint = "请输入值", Func<string, string> verify = null, string defaultValue = "", bool isVisCloseBut = true, bool isTrim = true, Window owner = null, object tag = null)
    {
        var aaa = Dispatcher.UIThread?.Invoke(async () =>
        {
            string? rval = null;

            var tipView = new MessageBoxTipInput();
            tipView.ContentText = contentText;
            tipView.ContentHint = contentHint;
            tipView.IsVisCloseBut = isVisCloseBut;
            tipView.DefaultValue = defaultValue;

            tipView.contentText.Text = contentText;
            tipView.Title = title;
            tipView.tb1.PlaceholderText = contentHint;
            tipView.tb1.Text = defaultValue;
            tipView.Tag = tag;
            tipView.tb1.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    tipView.qr.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
            };
            tipView.qr.Click += (sender, e) =>
            {
                var wb = isTrim ? tipView.tb1.Text.Trim() : tipView.tb1.Text;
                if (string.IsNullOrEmpty(wb))
                {
                    tipView.TsTxtx("请填写文本。");
                    return;
                }

                var ts = verify?.Invoke(wb);
                if (!string.IsNullOrEmpty(ts))
                {
                    tipView.TsTxtx(ts!);
                    return;
                }
                rval = wb;
                tipView.InputValue = wb;
                //Closed?.Invoke(tipView);
                tipView.Close();
            };
            //tipView.DataContext = tipView;

            var ownerWindow = owner ?? WindowHelper.GetActiveOrMainWindow();
            var ownerIsNull = ownerWindow is null;

            //tipView.Owner = ownerWindow;
            tipView.WindowStartupLocation = ownerIsNull ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            tipView.Topmost = ownerIsNull;
            tipView.tb1.Text = defaultValue;
            if (Showing?.Invoke(tipView) ?? true)
            {
                //SystemSounds.Asterisk.Play();
                Showed?.Invoke(tipView);
                DispatcherTimer.RunOnce(() =>
                {
                    if (tipView != null && tipView.IsLoaded && tipView.tb1 != null)
                    {
                        tipView.tb1.Focus();
                        if (!string.IsNullOrEmpty(defaultValue))
                            tipView.tb1.CaretIndex = defaultValue.Length;
                    }
                }, TimeSpan.FromMilliseconds(200));
                await tipView.ShowDialog();
            }

            tipView = null;
            return rval;
        });

        return aaa!;
    }


    #region 私有
    bool isone = true;
    private void TsTxtx(string text)
    {
        textBlock.Foreground = isone ? Brushes.DarkRed : Brushes.Red;
        textBlock.Text = text;
        isone = !isone;
    }
    private void Button_Click1(object? sender, RoutedEventArgs e) => tb1.Text = bool.TrueString;

    private void Button_Click2(object? sender, RoutedEventArgs e) => tb1.Text = bool.FalseString;

    private void Button_Click3(object? sender, RoutedEventArgs e) => tb1.Text = string.Empty;
    #endregion

}