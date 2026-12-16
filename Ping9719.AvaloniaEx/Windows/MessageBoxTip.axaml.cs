using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Ping9719.AvaloniaEx;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx;

public partial class MessageBoxTip : WindowEx
{
    public MessageBoxTip()
    {
        InitializeComponent();

        base.Closed += (_, _) =>
        {
            Closed?.Invoke(this);
        };
    }

    /// <summary>
    /// 全部按钮
    /// </summary>
    public IEnumerable<string> Buttons { get; private set; }
    /// <summary>
    /// 确定后选中的按钮
    /// </summary>
    public string ClickButton { get; private set; }
    /// <summary>
    /// 内容文本
    /// </summary>
    public string ContentText { get; private set; }

    /// <summary>
    /// 在弹出前,返回是否弹框
    /// </summary>
    public static Func<MessageBoxTip, bool> Showing;
    /// <summary>
    /// 在弹出后
    /// </summary>
    public static Action<MessageBoxTip> Showed;
    /// <summary>
    /// 在关闭后
    /// </summary>
    public static Action<MessageBoxTip> Closed;

    /// <summary>
    /// 显示提示框
    /// </summary>
    /// <param name="contentText">内容</param>
    /// <param name="isVisCloseBut">界面右上角是否显示关闭按钮</param>
    /// <returns>点击的按钮文本</returns>
    public static Task<string> Show(string contentText, bool isVisCloseBut = true, Window owner = null, object tag = null) => Show(contentText, string.Empty, isVisCloseBut, owner, tag);

    /// <summary>
    /// 显示提示框
    /// </summary>
    /// <param name="contentText">内容</param>
    /// <param name="title">标题</param>
    /// <param name="isVisCloseBut">界面右上角是否显示关闭按钮</param>
    /// <returns>点击的按钮文本</returns>
    public static Task<string> Show(string contentText, string title, bool isVisCloseBut = true, Window owner = null, object tag = null) => Show(contentText, title, new string[] { "确认" }, isVisCloseBut, owner, tag);

    /// <summary>
    /// 显示提示框
    /// </summary>
    /// <param name="contentText">内容</param>
    /// <param name="buttons">按钮内容</param>
    /// <param name="isVisCloseBut">界面右上角是否显示关闭按钮</param>
    /// <returns>点击的按钮文本</returns>
    public static Task<string> Show(string contentText, IEnumerable<string> buttons, bool isVisCloseBut = true, Window owner = null, object tag = null) => Show(contentText, string.Empty, buttons, isVisCloseBut, owner, tag);

    /// <summary>
    /// 显示提示框
    /// </summary>
    /// <param name="contentText">内容</param>
    /// <param name="title">标题</param>
    /// <param name="buttons">按钮内容</param>
    /// <param name="isVisCloseBut">界面右上角是否显示关闭按钮</param>
    /// <returns>点击的按钮文本</returns>
    public static Task<string> Show(string contentText, string title, IEnumerable<string> buttons, bool isVisCloseBut = true, Window owner = null, object tag = null)
    {
        var aaa = Dispatcher.UIThread?.Invoke(async () =>
        {
            string rInfo = null!;

            var tipView = new MessageBoxTip();
            tipView.ContentText = contentText ?? "";
            tipView.contentText.Text = contentText ?? "";
            tipView.Title = title ?? "";
            tipView.Buttons = buttons ?? new string[] { };
            tipView.Tag = tag;
            tipView.DataContext = tipView;
            tipView.buts.Children.Clear();

            foreach (var item in tipView.Buttons)
            {
                Button button = new Button()
                {
                    Content = item,
                    Margin = new Thickness(5),
                };
                button.Click += (s, e) =>
                {
                    rInfo = (s as Button)?.Content?.ToString() ?? "";
                    tipView.ClickButton = rInfo;
                    //Clicked?.Invoke(tipView);
                    tipView.Close();
                };

                tipView.buts.Children.Add(button);
            }

            var ownerWindow = owner ?? WindowHelper.GetActiveOrMainWindow();
            var ownerIsNull = ownerWindow is null;

            //tipView.Owner = ownerWindow;
            tipView.WindowStartupLocation = ownerIsNull ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            tipView.Topmost = ownerIsNull;
            if (Showing?.Invoke(tipView) ?? true)
            {
                //SystemSounds.Asterisk.Play();
                Showed?.Invoke(tipView);
                await tipView.ShowDialog(ownerWindow);
            }
            tipView = null;
            return rInfo;
        });
        return aaa;
    }
}