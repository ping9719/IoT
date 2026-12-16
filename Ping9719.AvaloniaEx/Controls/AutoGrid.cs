using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using System;
using System.ComponentModel;
using System.Linq;

namespace Ping9719.AvaloniaEx
{
    /// <summary>
    /// 定义一个由列和行组成的灵活网格区域。
    /// 根据方向自动生成行或列，并根据子元素的索引设置其位置。
    /// https://github.com/AvaloniaUI/AvaloniaAutoGrid
    /// </summary>
    public class AutoGrid : Grid
    {
        /// <summary>
        /// 获取或设置子元素的水平对齐方式。
        /// </summary>
        /// <value>子元素的水平对齐方式。</value>
        [Category("Layout"), Description("预设所有子控件的水平对齐方式")]
        public HorizontalAlignment? ChildHorizontalAlignment { get => (HorizontalAlignment?)GetValue(ChildHorizontalAlignmentProperty); set => SetValue(ChildHorizontalAlignmentProperty, value); }

        /// <summary>
        /// 获取或设置子元素的边距。
        /// </summary>
        /// <value>子元素的边距。</value>
        [Category("Layout"), Description("预设所有子控件的边距")]
        public Thickness? ChildMargin { get => (Thickness?)GetValue(ChildMarginProperty); set => SetValue(ChildMarginProperty, value); }

        /// <summary>
        /// 获取或设置子元素的垂直对齐方式。
        /// </summary>
        /// <value>子元素的垂直对齐方式。</value>
        [Category("Layout"), Description("预设所有子控件的垂直对齐方式")]
        public VerticalAlignment? ChildVerticalAlignment { get => (VerticalAlignment?)GetValue(ChildVerticalAlignmentProperty); set => SetValue(ChildVerticalAlignmentProperty, value); }

        /// <summary>
        /// 获取或设置列数。
        /// </summary>
        [Category("Layout"), Description("定义固定数量的列")]
        public int ColumnCount { get => (int)GetValue(ColumnCountProperty); set => SetValue(ColumnCountProperty, value); }

        /// <summary>
        /// 获取或设置固定列宽。
        /// </summary>
        [Category("Layout"), Description("预设使用ColumnCount属性设置的所有列的宽度")]
        public GridLength ColumnWidth { get => (GridLength)GetValue(ColumnWidthProperty); set => SetValue(ColumnWidthProperty, value); }

        /// <summary>
        /// 获取或设置一个值，指示子元素是否自动索引。
        /// <remarks>
        /// 默认为 <c>true</c>。
        /// 请注意，如果子元素已经索引，将此属性设置为 <c>false</c> 不会移除它们的索引。
        /// </remarks>
        /// </summary>
        [Category("Layout"), Description("设置为false以禁用自动布局功能")]
        public bool IsAutoIndexing { get => (bool)GetValue(IsAutoIndexingProperty); set => SetValue(IsAutoIndexingProperty, value); }

        /// <summary>
        /// 获取或设置方向。
        /// <remarks>默认为垂直方向。</remarks>
        /// </summary>
        /// <value>方向。</value>
        [Category("Layout"), Description("定义自动布局的方向。使用垂直方向为列优先布局，水平方向为行优先布局。")]
        public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

        /// <summary>
        /// 获取或设置行数。
        /// </summary>
        [Category("Layout"), Description("定义固定数量的行")]
        public int RowCount { get => (int)GetValue(RowCountProperty); set => SetValue(RowCountProperty, value); }

        /// <summary>
        /// 获取或设置固定行高。
        /// </summary>
        [Category("Layout"), Description("预设使用RowCount属性设置的所有行的高度")]
        public GridLength RowHeight { get => (GridLength)GetValue(RowHeightProperty); set => SetValue(RowHeightProperty, value); }

        /// <summary>
        /// 处理列数更改事件。
        /// </summary>
        private void OnColumnCountChanged(AvaloniaPropertyChangedEventArgs e)
        {
            if ((int)e.NewValue < 0)
                return;

            // 查找现有列定义以获取宽度
            var width = ColumnWidth;
            if (!IsSet(ColumnWidthProperty) && ColumnDefinitions.Count > 0)
                width = ColumnDefinitions[0].Width;

            // 清除并重建
            ColumnDefinitions.Clear();
            for (var i = 0; i < (int)e.NewValue; i++)
                ColumnDefinitions.Add(new ColumnDefinition() { Width = width });
        }

        /// <summary>
        /// 处理固定列宽更改事件。
        /// </summary>
        private void OnColumnWidthChanged(AvaloniaPropertyChangedEventArgs e)
        {
            // 如果缺少列，则添加默认列
            if (ColumnDefinitions.Count == 0)
                ColumnDefinitions.Add(new ColumnDefinition());

            // 将所有现有列设置为新的宽度
            foreach (var column in ColumnDefinitions)
                column.Width = (GridLength)e.NewValue;
        }

        /// <summary>
        /// 处理固定行高更改事件。
        /// </summary>
        private void OnRowHeightChanged(AvaloniaPropertyChangedEventArgs e)
        {
            // 如果缺少行，则添加默认行
            if (RowDefinitions.Count == 0)
                RowDefinitions.Add(new RowDefinition());

            // 将所有现有行设置为新的高度
            foreach (var row in RowDefinitions)
                row.Height = (GridLength)e.NewValue;
        }

        /// <summary>
        /// 处理行数更改事件。
        /// </summary>
        private void OnRowCountChanged(AvaloniaPropertyChangedEventArgs e)
        {
            if ((int)e.NewValue < 0)
                return;

            // 查找现有行以获取高度
            var height = RowHeight;
            if (!IsSet(RowHeightProperty) && RowDefinitions.Count > 0)
                height = RowDefinitions[0].Height;

            // 清除并重建
            RowDefinitions.Clear();
            for (var i = 0; i < (int)e.NewValue; i++)
                RowDefinitions.Add(new RowDefinition() { Height = height });
        }

        /// <summary>
        /// 当子元素水平对齐方式更改时调用。
        /// </summary>
        private static void OnChildHorizontalAlignmentChanged(AvaloniaPropertyChangedEventArgs e)
        {
            var grid = (AutoGrid)e.Sender;
            foreach (var child in grid.Children)
            {
                child.SetValue(HorizontalAlignmentProperty,
                    grid.ChildHorizontalAlignment ?? AvaloniaProperty.UnsetValue);
            }
        }

        /// <summary>
        /// 当子元素边距更改时调用。
        /// </summary>
        private static void OnChildMarginChanged(AvaloniaPropertyChangedEventArgs e)
        {
            var grid = (AutoGrid)e.Sender;
            foreach (var child in grid.Children)
            {
                child.SetValue(MarginProperty, grid.ChildMargin ?? AvaloniaProperty.UnsetValue);
            }
        }

        /// <summary>
        /// 当子元素垂直对齐方式更改时调用。
        /// </summary>
        private static void OnChildVerticalAlignmentChanged(AvaloniaPropertyChangedEventArgs e)
        {
            var grid = (AutoGrid)e.Sender;
            foreach (var child in grid.Children)
            {
                child.SetValue(VerticalAlignmentProperty, grid.ChildVerticalAlignment ?? AvaloniaProperty.UnsetValue);
            }
        }

        /// <summary>
        /// 应用子元素的边距和布局效果，如对齐方式。
        /// </summary>
        private void ApplyChildLayout(Control child)
        {
            if (ChildMargin != null)
            {
                child.SetIfDefault(MarginProperty, ChildMargin.Value);
            }
            if (ChildHorizontalAlignment != null)
            {
                child.SetIfDefault(HorizontalAlignmentProperty, ChildHorizontalAlignment.Value);
            }
            if (ChildVerticalAlignment != null)
            {
                child.SetIfDefault(VerticalAlignmentProperty, ChildVerticalAlignment.Value);
            }
        }

        /// <summary>
        /// 将值限制在最大值内。
        /// </summary>
        private int Clamp(int value, int max)
        {
            return (value > max) ? max : value;
        }

        /// <summary>
        /// 执行行和列索引的网格布局。
        /// </summary>
        private void PerformLayout()
        {
            var fillRowFirst = Orientation == Orientation.Horizontal;
            var rowCount = RowDefinitions.Count;
            var colCount = ColumnDefinitions.Count;

            if (rowCount == 0 || colCount == 0)
                return;

            var position = 0;
            var skip = new bool[rowCount, colCount];
            foreach (var child in Children.OfType<Control>())
            {
                var childIsCollapsed = !child.IsVisible;
                if (IsAutoIndexing && !childIsCollapsed)
                {
                    if (fillRowFirst)
                    {
                        var row = Clamp(position / colCount, rowCount - 1);
                        var col = Clamp(position % colCount, colCount - 1);
                        if (skip[row, col])
                        {
                            position++;
                            row = (position / colCount);
                            col = (position % colCount);
                        }

                        SetRow(child, row);
                        SetColumn(child, col);
                        position += GetColumnSpan(child);

                        var offset = GetRowSpan(child) - 1;
                        while (offset > 0)
                        {
                            skip[row + offset--, col] = true;
                        }
                    }
                    else
                    {
                        var row = Clamp(position % rowCount, rowCount - 1);
                        var col = Clamp(position / rowCount, colCount - 1);
                        if (skip[row, col])
                        {
                            position++;
                            row = position % rowCount;
                            col = position / rowCount;
                        }

                        SetRow(child, row);
                        SetColumn(child, col);
                        position += GetRowSpan(child);

                        var offset = GetColumnSpan(child) - 1;
                        while (offset > 0)
                        {
                            skip[row, col + offset--] = true;
                        }
                    }
                }

                ApplyChildLayout(child);
            }
        }

        // 依赖属性定义
        public static readonly AvaloniaProperty ChildHorizontalAlignmentProperty = AvaloniaProperty.Register<AutoGrid, HorizontalAlignment?>("ChildHorizontalAlignment");

        public static readonly AvaloniaProperty ChildMarginProperty = AvaloniaProperty.Register<AutoGrid, Thickness?>("ChildMargin");

        public static readonly AvaloniaProperty ChildVerticalAlignmentProperty = AvaloniaProperty.Register<AutoGrid, VerticalAlignment?>("ChildVerticalAlignment");

        public static readonly AvaloniaProperty ColumnCountProperty = AvaloniaProperty.Register<AutoGrid, int>("ColumnCount", 1);

        public static readonly AvaloniaProperty ColumnWidthProperty = AvaloniaProperty.Register<AutoGrid, GridLength>("ColumnWidth", GridLength.Auto);

        public static readonly AvaloniaProperty IsAutoIndexingProperty = AvaloniaProperty.Register<AutoGrid, bool>("IsAutoIndexing", true);

        public static readonly AvaloniaProperty OrientationProperty = AvaloniaProperty.Register<AutoGrid, Orientation>("Orientation");

        public static readonly AvaloniaProperty RowCountProperty = AvaloniaProperty.Register<AutoGrid, int>("RowCount", 1);

        public static readonly AvaloniaProperty RowHeightProperty = AvaloniaProperty.Register<AutoGrid, GridLength>("RowHeight", GridLength.Auto);

        static AutoGrid()
        {
            // 这些属性会影响布局测量
            AffectsMeasure<AutoGrid>(
                ChildHorizontalAlignmentProperty,
                ChildMarginProperty,
                ChildVerticalAlignmentProperty,
                ColumnCountProperty,
                ColumnWidthProperty,
                IsAutoIndexingProperty,
                OrientationProperty,
                RowCountProperty,
                RowHeightProperty);

            // 使用 AddClassHandler 注册属性变更处理
            ChildHorizontalAlignmentProperty.Changed.AddClassHandler<AutoGrid>(
                (grid, args) => OnChildHorizontalAlignmentChanged(args));

            ChildMarginProperty.Changed.AddClassHandler<AutoGrid>(
                (grid, args) => OnChildMarginChanged(args));

            ChildVerticalAlignmentProperty.Changed.AddClassHandler<AutoGrid>(
                (grid, args) => OnChildVerticalAlignmentChanged(args));

            ColumnCountProperty.Changed.AddClassHandler<AutoGrid>(
                (grid, args) => grid.OnColumnCountChanged(args));

            RowCountProperty.Changed.AddClassHandler<AutoGrid>(
                (grid, args) => grid.OnRowCountChanged(args));

            ColumnWidthProperty.Changed.AddClassHandler<AutoGrid>(
                (grid, args) => grid.OnColumnWidthChanged(args));

            RowHeightProperty.Changed.AddClassHandler<AutoGrid>(
                (grid, args) => grid.OnRowHeightChanged(args));
        }

        #region 重写方法

        /// <summary>
        /// 测量 <see cref="Grid"/> 的子元素，以便在 <see cref="M:ArrangeOverride"/> 过程中排列它们。
        /// </summary>
        /// <param name="constraint">指示不应超过的上限大小。</param>
        /// <returns>
        /// 	<see cref="Size"/> 表示排列子内容所需的大小。
        /// </returns>
        protected override Size MeasureOverride(Size constraint)
        {
            PerformLayout();
            return base.MeasureOverride(constraint);
        }

        #endregion
    }

    static class DependencyExtensions
    {
        /// <summary>
        /// 仅在尚未显式设置值的情况下设置 <paramref name="property"/> 的值。
        /// </summary>
        public static bool SetIfDefault<T>(this AvaloniaObject o, AvaloniaProperty property, T value)
        {
            var diag = Avalonia.Diagnostics.AvaloniaObjectExtensions.GetDiagnostic(o, property);
            if (diag.Priority == BindingPriority.Unset)
            {
                o.SetValue(property, value);
                return true;
            }

            return false;
        }
    }
}