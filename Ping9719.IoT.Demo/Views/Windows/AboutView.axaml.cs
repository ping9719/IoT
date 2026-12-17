using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;

namespace Ping9719.IoT.Demo;

public partial class AboutView : Window
{
    public AboutView()
    {
        InitializeComponent();
        WindowTheme.Attach(this);
        this.DataContext = LocalStatic.AppInfo;
    }
}