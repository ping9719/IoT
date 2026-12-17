using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Ping9719.IoT.Demo.Views.Acquisition;

public partial class HistoryPage : UserControl
{
    HistoryViewModel viewModel = new HistoryViewModel();
    bool subscribed;

    public HistoryPage()
    {
        InitializeComponent();
        DataContext = viewModel;

        // 主题切换后趋势图为 Skia 绘制，需要按新配色重建折线与坐标轴画笔
        AttachedToVisualTree += (s, e) =>
        {
            if (!subscribed)
            {
                subscribed = true;
                ThemeService.ThemeChanged += OnThemeChanged;
            }
        };
        DetachedFromVisualTree += (s, e) =>
        {
            if (subscribed)
            {
                subscribed = false;
                ThemeService.ThemeChanged -= OnThemeChanged;
            }
        };
    }

    private void Page_Loaded(object? sender, RoutedEventArgs e) => viewModel.Init();

    private void OnThemeChanged(string mode)
    {
        Dispatcher.UIThread.Post(() => viewModel.RefreshChartTheme());
    }
}