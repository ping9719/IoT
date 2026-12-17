using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx
{
    public class WindowEx : Window
    {
        public WindowEx() : base()
        {
            IsHitTestVisible = true;
            WindowTheme.Attach(this);
        }

        /// <summary>
        /// 显示对话框
        /// </summary>
        /// <param name="owner"></param>
        /// <returns></returns>
        public new Task ShowDialog(Window owner = null)
        {
            return WindowHelper.ShowDialog(this, owner);
        }
    }
}
