using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Ping9719.AvaloniaEx;
using System;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo;

public partial class SoftAuthView : Window
{
    public bool IsOk = false;
    static Func<string, string> func = (a) => Cryptography.RSADESDecrypt(a, LocalStatic.SoftAuthorizeKey);

    public SoftAuthView()
    {
        InitializeComponent();
        WindowTheme.Attach(this);
    }

    private void jh(object sender, RoutedEventArgs e)
    {
        try
        {
            LocalStatic.SoftAuthorize.SaveCode(text3.Text, func);
        }
        catch (Exception)
        {
            MessageBoxTip.Show("无效的码。");
            return;
        }

        if (LocalStatic.SoftAuthorize.VerifyCode(func, false, LocalStatic.AppInfo.Ver))
        {
            IsOk = true;
            this.Close();
        }
    }

    private void jh2(object sender, RoutedEventArgs e)
    {
        IsOk = true;
        this.Close();
    }

    /// <summary>
    /// 显示
    /// </summary>
    /// <returns></returns>
    public static async Task<bool> Show(bool isMain)
    {
        if (LocalStatic.SoftAuthorize.VerifyCode(func, isMain, LocalStatic.AppInfo.Ver))
        {
            var yzAuth = LocalStatic.SoftAuthorize.GetDueText(func);
            if (yzAuth.Item1)//临期了
            {
                SoftAuthView? softAuthorizeView = new SoftAuthView();
                softAuthorizeView.text1.Text = string.Join("(", LocalStatic.SoftAuthorize.IdCodes) + ")";
                softAuthorizeView.text2.Text = LocalStatic.SoftAuthorize.GetIdCode();
                softAuthorizeView.text4.Text = yzAuth.Item3;
                softAuthorizeView.but2.IsVisible = true;
                await softAuthorizeView.ShowDialog();
                return softAuthorizeView.IsOk;
            }
            else
            {
                return true;
            }
        }
        else
        {
            SoftAuthView? softAuthorizeView = new SoftAuthView();
            softAuthorizeView.text1.Text = string.Join("(", LocalStatic.SoftAuthorize.IdCodes) + ")";
            softAuthorizeView.text2.Text = LocalStatic.SoftAuthorize.GetIdCode();
            softAuthorizeView.text4.Text = string.Empty;
            softAuthorizeView.but2.IsVisible = false;
            await softAuthorizeView.ShowDialog();
            return softAuthorizeView.IsOk;
        }
    }
}