using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView.Painting;
using Ping9719.AvaloniaEx;
using SkiaSharp;

namespace Ping9719.IoT.Demo;

public partial class CounterChartView : UserControlBase
{
    static Counter counter = new Counter(3, System.IO.Path.Combine(LocalStatic.DbDir, "num.txt"));
    static CounterChartData viewModel = new CounterChartData
    {
        Counter = counter,
        Pies = new CounterChartPie[]
        {
            new CounterChartPie("合格", 0),
            new CounterChartPie("失败", 0)
        }
    };
    public CounterChartView()
    {
        InitializeComponent();
        this.DataContext = viewModel;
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
        viewModel.Pies[0].Values[0].Value = counter[1];
        viewModel.Pies[1].Values[0].Value = counter[2];
        counter.Save();
    }

    private void load(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        counter.Load();

        viewModel.Pies[0].Values[0].Value = counter[1];
        viewModel.Pies[1].Values[0].Value = counter[2];
    }

    private void cj(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        counter.Rest();
        viewModel.Pies[0].Values[0].Value = counter[1];
        viewModel.Pies[1].Values[0].Value = counter[2];
        counter.Save();
    }
}

public class CounterChartData
{
    public Counter Counter { get; set; }
    public CounterChartPie[] Pies { get; set; }
}

public class CounterChartPie
{
    public CounterChartPie(string name, double value)
    {
        Name = name;
        Values = new ObservableValue[] { new ObservableValue(value) };
    }

    public string Name { get; set; }
    public ObservableValue[] Values { get; set; }
}