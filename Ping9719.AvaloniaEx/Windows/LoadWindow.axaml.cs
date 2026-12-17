using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Ping9719.AvaloniaEx;

public partial class LoadWindow : Window
{
    int runi = 0;
    MainLoadInfo[] Funcs;
    bool isHandClose = false;//是否手动关闭

    public LoadWindow()
    {
        InitializeComponent();
        WindowTheme.Attach(this);
    }

    private void Window_Loaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (Design.IsDesignMode)
            return;

        Run();
    }

    private void Button_Click_1(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        isHandClose = true;
        this.Close();
    }

    private void cs(object sender, RoutedEventArgs e)
    {
        Run();
    }

    private void tg(object sender, RoutedEventArgs e)
    {
        runi++;
        Run();
    }

    /// <summary>
    /// 显示并运行
    /// </summary>
    /// <param name="funcs">任务，1正在进行的任务的提示（如：正在进行XX中...），2此任务错误的提示（如：XX失败），3任务</param>
    /// <returns>是否手动关闭</returns>
    public static async Task<bool> Show(params MainLoadInfo[] funcs)
    {
        if (funcs == null || !funcs.Any())
            return true;

        LoadWindow LoadWindow = new LoadWindow();
        LoadWindow.Funcs = funcs;
        LoadWindow.but1.IsVisible = false;
        await LoadWindow.ShowDialog();
        return LoadWindow.isHandClose;
    }

    private void Run()
    {
        Task.Run(() =>
        {
            Dispatcher.UIThread?.Invoke(() =>
            {
                info1.Text = "加载中...";
                but1.IsVisible = false;
                jdt.IsVisible = true;
                csBut.IsVisible = false;
                tgBut.IsVisible = false;
            });

            for (int i = 0; i < Funcs.Length; i++)
            {
                if (runi > i)
                    continue;

                var item = Funcs[i];
                if (item == null)
                    continue;

                var dt1 = DateTime.Now;
                try
                {
                    Dispatcher.UIThread?.Invoke(() =>
                    {
                        info1.Text = item.Info;
                    });

                    item.Task?.Invoke();

                    //视觉停留
                    var dt2 = (int)(DateTime.Now - dt1).TotalMilliseconds;
                    if (dt2 < item.StayTime)
                        Thread.Sleep(item.StayTime - dt2);

                    runi++;
                }
                catch (Exception ex)
                {
                    //视觉停留
                    var dt2 = (int)(DateTime.Now - dt1).TotalMilliseconds;
                    if (dt2 < item.StayTime)
                        Thread.Sleep(item.StayTime - dt2);

                    item.Err = ex;
                    Dispatcher.UIThread?.Invoke(() =>
                    {
                        info1.Text = item.InfoErr;
                        but1.IsVisible = true;
                        jdt.IsVisible = false;
                        csBut.IsVisible = item.IsRetry;
                        tgBut.IsVisible = item.IsErrIgnore;
                    });
                    break;
                }
            }

            if (runi >= Funcs.Length)
                Dispatcher.UIThread?.Invoke(() =>
                {
                    this.Close();
                });
        });
    }

    private async void info1_PointerPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (e.Properties.IsLeftButtonPressed)
        {
            var err = Funcs?.ElementAtOrDefault(runi)?.Err;
            if (err != null)
                await MessageBoxTip.Show(err.ToString());
        }
    }

    private void Window_PointerPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (e.Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }
}

/// <summary>
/// 窗体加载的信息
/// </summary>
public class MainLoadInfo
{
    public MainLoadInfo() { }
    public MainLoadInfo(Action task, string info = "加载中...", string infoErr = "加载失败", bool isRetry = true, bool isErrIgnore = false, int stayTime = 180)
    {
        Task = task;
        Info = info;
        InfoErr = infoErr;
        IsRetry = isRetry;
        IsErrIgnore = isErrIgnore;
        StayTime = stayTime;
    }

    /// <summary>
    /// 加载的任务
    /// </summary>
    public Action Task { get; set; } = null;
    /// <summary>
    /// 提示。默认，加载中...
    /// </summary>
    public string Info { get; set; } = "加载中...";
    /// <summary>
    /// 加载失败显示的提示。默认，加载失败
    /// </summary>
    public string InfoErr { get; set; } = "加载失败";
    /// <summary>
    /// 加载中出现的错误
    /// </summary>
    internal Exception Err { get; set; } = null;
    /// <summary>
    /// 任务失败是否可以点击重试按钮，默认true
    /// </summary>
    public bool IsRetry { get; set; } = true;
    /// <summary>
    /// 是否可以对错误进行忽略并点击继续后继续，默认false
    /// </summary>
    public bool IsErrIgnore { get; set; } = false;
    /// <summary>
    /// 驻留视觉时间，默认180ms（视觉暂留0.1，人眼辨认0.3）
    /// </summary>
    public int StayTime { get; set; } = 180;
}