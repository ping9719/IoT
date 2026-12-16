using Avalonia.Controls;
using Ping9719.AvaloniaEx;
using System;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class MainDemoWindow : Window
    {
        MainViewModel viewModel = new MainViewModel();
        public MainDemoWindow()
        {
            InitializeComponent();
            this.DataContext = viewModel;
        }

        private void Window_Loaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (Design.IsDesignMode)
                return;

            viewModel.Init();
        }
    }
}