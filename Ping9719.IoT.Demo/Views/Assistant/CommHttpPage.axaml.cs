using Avalonia.Controls;

namespace Ping9719.IoT.Demo.Views.Assistant;

public partial class CommHttpPage : UserControl
{
    public CommHttpPage()
    {
        InitializeComponent();
        DataContext = new CommHttpViewModel();
    }
}