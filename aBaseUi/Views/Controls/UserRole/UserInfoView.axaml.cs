using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using System.Collections.Generic;

namespace Ping9719.IoT.Demo;

public partial class UserInfoView : Window
{
    public UserInfoView()
    {
        InitializeComponent();
        this.DataContext = LocalStatic.UserInfo;
    }

    private void tcdl(object sender, RoutedEventArgs e)
    {
        LocalStatic.UserInfo.LogOut();
        this.Close();
    }

}