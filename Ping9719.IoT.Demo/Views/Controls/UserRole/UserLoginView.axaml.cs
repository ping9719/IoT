using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;
using System;
using System.Linq;

namespace Ping9719.IoT.Demo;

public partial class UserLoginView : Window
{
    public UserLoginView()
    {
        InitializeComponent();
        WindowTheme.Attach(this);
        this.DataContext = LocalStatic.UserInfo;
    }

    private void load(object? sender, RoutedEventArgs e)
    {
        if (Design.IsDesignMode)
            return;

        //登录记忆
        if (LocalStatic.Config.Sys.IsSaveLogin && LocalStatic.Config.Sys.SaveLogin.Any())
        {
            ComboBoxId.ItemsSource = LocalStatic.Config.Sys.SaveLogin;
            ComboBoxId.SelectedIndex = 0;
        }
        else
            ComboBoxId.Text = "admin";
    }

    private void Button_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var loginName = ComboBoxId?.Text?.Trim() ?? "";
            var pass = PasswordBoxPass?.Text?.ToString() ?? "";

            if (string.IsNullOrEmpty(loginName))
            {
                MessageBoxTip.Show(Loc.T("请输入账号！"), Loc.T("提示"));
                return;
            }
            if (string.IsNullOrEmpty(pass))
            {
                //MessageBoxTip.Show("请输入密码！", "提示");
                //return;
            }

            var user = UserDb.db.Select<User>().Where(o => o.UserName == loginName).First();
            if (user == null)
            {
                MessageBoxTip.Show(Loc.T("账号不存在！"), Loc.T("提示"));
                return;
            }
            if (!string.IsNullOrEmpty(user.Password) && user.Password != pass)
            {
                MessageBoxTip.Show(Loc.T("密码错误！"), Loc.T("提示"));
                return;
            }

            if (user.IsAdmin)
            {
                LocalStatic.UserInfo.LoginAdmin();
            }
            else
            {
                LocalStatic.UserInfo.Login(user);
            }

            //登录记忆
            if (LocalStatic.UserInfo.IsLogin && LocalStatic.Config.Sys.IsSaveLogin)
            {
                LocalStatic.Config.Sys.SaveLogin.RemoveAll(t => t == loginName);
                LocalStatic.Config.Sys.SaveLogin.Insert(0, loginName);
                LocalStatic.Config.Sys.SaveLogin = LocalStatic.Config.Sys.SaveLogin.Take(LocalStatic.Config.Sys.SaveLoginCount).ToList();
                LocalStatic.Config.Save();
            }

            this.Close();
        }
        catch (Exception ex)
        {
            MessageBoxTip.Show(ex.Message, Loc.T("错误"));
            return;
        }
    }

    private void Window_KeyDown(object? sender, Avalonia.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Button_Click(null, null);
        }
        else if (e.Key == Key.Escape)
        {
            this.Close();
        }
    }
}