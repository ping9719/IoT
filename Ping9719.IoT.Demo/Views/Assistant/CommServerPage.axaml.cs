using Avalonia.Controls;
using System;

namespace Ping9719.IoT.Demo.Views.Assistant;

public partial class CommServerPage : UserControl, IDisposable
{
    CommServerViewModel viewModel = new CommServerViewModel();

    public CommServerPage()
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    public void Dispose() => viewModel.Dispose();
}