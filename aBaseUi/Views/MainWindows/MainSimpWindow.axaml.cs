using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo;

public partial class MainSimpWindow : Window
{
    MainViewModel viewModel = new MainViewModel();
    ToolTreeViewModel treeViewModel = new ToolTreeViewModel();

    public MainSimpWindow()
    {
        InitializeComponent();
        WindowTheme.Attach(this);
        this.DataContext = viewModel;
        leftPanel.DataContext = treeViewModel;
    }

    private void Window_Loaded(object? sender, RoutedEventArgs e)
    {
        if (Design.IsDesignMode)
            return;

        viewModel.Init();
    }

    private void Tool_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is ToolNode node)
            treeViewModel.OpenTool(node.Tool);
        else if ((sender as Control)?.DataContext is ToolDescriptor tool)
            treeViewModel.OpenTool(tool);
    }

    private void Home_Click(object? sender, RoutedEventArgs e)
    {
        treeViewModel.OpenTool(treeViewModel.Home.Tool);
    }

    private void ClearSearch_Click(object? sender, RoutedEventArgs e)
    {
        treeViewModel.ClearSearch();
        searchBox?.Focus();
    }

    private void ThemeAuto_Click(object? sender, RoutedEventArgs e) => viewModel.SetTheme(ThemeService.Auto);

    private void ThemeLight_Click(object? sender, RoutedEventArgs e) => viewModel.SetTheme(ThemeService.Light);

    private void ThemeDark_Click(object? sender, RoutedEventArgs e) => viewModel.SetTheme(ThemeService.Dark);

    private void LanguageZh_Click(object? sender, RoutedEventArgs e) => viewModel.SetLanguage("zh");

    private void LanguageEn_Click(object? sender, RoutedEventArgs e) => viewModel.SetLanguage("en");
}