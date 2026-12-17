using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;
using System.Collections.Generic;

namespace Ping9719.IoT.Demo;

public partial class UserInfoView : Window
{
    public UserInfoView()
    {
        InitializeComponent();
        WindowTheme.Attach(this);
        this.DataContext = LocalStatic.UserInfo;
    }

    private void tcdl(object sender, RoutedEventArgs e)
    {
        LocalStatic.UserInfo.LogOut();
        this.Close();
    }

}