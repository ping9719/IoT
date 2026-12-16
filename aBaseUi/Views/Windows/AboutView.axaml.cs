using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Ping9719.IoT.Demo;

public partial class AboutView : Window
{
    public AboutView()
    {
        InitializeComponent();
        this.DataContext = LocalStatic.AppInfo;
    }
}