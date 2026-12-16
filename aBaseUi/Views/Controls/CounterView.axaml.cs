using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo;

/// <summary>
/// 计数器页面
/// </summary>
public partial class CounterView : UserControlBase
{
    static Counter counter = new Counter(3, System.IO.Path.Combine(LocalStatic.DbDir, "num.txt"));
    public CounterView()
    {
        InitializeComponent();
        this.DataContext = counter;
    }

    /// <summary>
    /// 添加数据
    /// </summary>
    /// <param name="ok">合格的数量</param>
    /// <param name="ng">不合格的数量</param>
    public static void AddData(int ok, int ng)
    {
        if (ok == 0 && ng == 0)
            return;

        counter.CheckPeriod();
        counter[0] += ok + ng;
        counter[1] += ok;
        counter[2] += ng;
        counter.Save();
    }

    private void load(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        counter.Load();
    }

    private void cj(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        counter.Rest();
        counter.Save();
    }
}