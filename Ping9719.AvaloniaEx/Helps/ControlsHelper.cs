using Avalonia.Controls;
using Avalonia.VisualTree;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx
{
    public static class ControlsHelper
    {
        /// <summary>
        /// 得到滚动条
        /// </summary>
        /// <param name="control"></param>
        /// <returns></returns>
        public static ScrollViewer? GetFindScrollViewer(this Control control)
        {
            foreach (var child in control.GetVisualDescendants())
            {
                if (child is ScrollViewer scrollViewer)
                {
                    return scrollViewer;
                }
            }
            return null;
        }

        /// <summary>
        /// 得到所在的窗体
        /// </summary>
        /// <param name="control"></param>
        /// <returns></returns>
        public static Window? GetWindow(this Control control)
        {
            var parent = control.GetVisualParent();
            while (parent != null)
            {
                if (parent is Window window)
                {
                    return window;
                }
                parent = parent.GetVisualParent();
            }
            return null;
        }

    }
}
