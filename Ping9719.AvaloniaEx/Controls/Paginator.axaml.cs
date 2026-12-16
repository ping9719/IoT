using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using System;

namespace Ping9719.AvaloniaEx;

public class Paginator : TemplatedControl
{
    private Control? PanelPag;
    private Button? ButTop;
    private Button? ButNext;
    private Button? ButEnd;
    private TextBox? tBoxPageIndex;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // 获取模板中的控件
        PanelPag = e.NameScope.Find<Control>("PanelPag");
        ButTop = e.NameScope.Find<Button>("ButTop");
        ButNext = e.NameScope.Find<Button>("ButNext");
        ButEnd = e.NameScope.Find<Button>("ButEnd");
        tBoxPageIndex = e.NameScope.Find<TextBox>("tBoxPageIndex");

        UpdateState();

        if (ButTop != null)
        {
            int num = 0;
            ButTop.Click += async (_, _) =>
            {
                if (PageIndex > 1)
                {
                    num++;
                    if (num == 1)
                    {
                        //双击检测
                        await Task.Delay(300);

                        if (num == 1)
                            PageIndex--;
                        else if (num > 1)
                            PageIndex = 1;
                        num = 0;
                    }
                }
            };
        }

        if (ButNext != null)
        {
            int num = 0;
            ButNext.Click += async (_, _) =>
            {
                if (PageCount < 0)
                {
                    PageIndex++;
                }
                else if (PageIndex < PageCount)
                {
                    num++;
                    if (num == 1)
                    {
                        //双击检测
                        await Task.Delay(300);

                        if (num == 1)
                            PageIndex++;
                        else if (num > 1)
                            PageIndex = PageCount;
                        num = 0;
                    }
                }
            };
        }

        if (ButEnd != null)
        {
            ButEnd.Click += (_, _) =>
            {
                if (PageIndex != PageCount)
                    PageIndex = PageCount;
            };
        }

        if (tBoxPageIndex != null)
        {
            tBoxPageIndex.KeyDown += (_, b) =>
            {
                if (b.Key == Key.Enter)
                {
                    if (int.TryParse(tBoxPageIndex.Text, out int val1))
                        PageIndex = val1;
                }
            };
        }
    }

    /// <summary>
    /// 当前页码
    /// </summary>
    public int PageIndex { get => GetValue(PageIndexProperty); set => SetValue(PageIndexProperty, value); }
    public static readonly StyledProperty<int> PageIndexProperty = AvaloniaProperty.Register<Paginator, int>(nameof(PageIndex), 1, coerce: PageIndexChanged, defaultBindingMode: BindingMode.TwoWay);
    private static int PageIndexChanged(AvaloniaObject a, int val)
    {
        if (a is Paginator tbl)
        {
            if (val <= 0)
                val = 1;
            if (tbl.PageCount >= 0 && val > tbl.PageCount)
                val = tbl.PageCount;
        }
        return val;
    }

    /// <summary>
    /// 总页码，如果填写-1为没有总页码模式
    /// </summary>
    public int PageCount { get => GetValue(PageCountProperty); set => SetValue(PageCountProperty, value); }
    public static readonly StyledProperty<int> PageCountProperty = AvaloniaProperty.Register<Paginator, int>(nameof(PageCount), 1, coerce: PageCountChanged);
    private static int PageCountChanged(AvaloniaObject a, int val)
    {
        if (val == 0)
            val = 1;

        return val;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PageCountProperty)
        {
            if (PageCount < 0)
                IsPageCount = false;

            if (PageCount >= 0 && PageIndex > PageCount)
                PageIndex = PageCount;

            UpdateState();
        }
        else if (change.Property == PageIndexProperty || change.Property == IsAutoHideProperty)
        {
            UpdateState();
        }
    }

    private void UpdateState()
    {
        if (PanelPag != null)
            PanelPag.IsVisible = !(IsAutoHide && (PageCount == 1));
    }

    /// <summary>
    /// 是否自动隐藏，当<see cref="PageCount"/>=1 时隐藏
    /// </summary>
    public bool IsAutoHide { get => GetValue(IsAutoHideProperty); set => SetValue(IsAutoHideProperty, value); }
    public static readonly StyledProperty<bool> IsAutoHideProperty = AvaloniaProperty.Register<Paginator, bool>(nameof(IsAutoHide), false);

    /// <summary>
    /// 页大小集合
    /// </summary>
    public List<int> PageSizeList { get => GetValue(PageSizeListProperty); set => SetValue(PageSizeListProperty, value); }
    public static readonly StyledProperty<List<int>> PageSizeListProperty = AvaloniaProperty.Register<Paginator, List<int>>(nameof(PageSizeList), new List<int>() { 10, 20, 30, 50, 80, 100 });

    /// <summary>
    /// 页大小，默认20
    /// </summary>
    public int PageSize { get => GetValue(PageSizeProperty); set => SetValue(PageSizeProperty, value); }
    public static readonly StyledProperty<int> PageSizeProperty = AvaloniaProperty.Register<Paginator, int>(nameof(PageSize), 20, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// 是否显示页大小下拉框
    /// </summary>
    public bool IsPageSize { get => GetValue(IsPageSizeProperty); set => SetValue(IsPageSizeProperty, value); }
    public static readonly StyledProperty<bool> IsPageSizeProperty = AvaloniaProperty.Register<Paginator, bool>(nameof(IsPageSize), true);

    /// <summary>
    /// 是否显示总页码模式
    /// </summary>
    public bool IsPageCount { get => GetValue(IsPageCountProperty); set => SetValue(IsPageCountProperty, value); }
    public static readonly StyledProperty<bool> IsPageCountProperty = AvaloniaProperty.Register<Paginator, bool>(nameof(IsPageCountProperty), true);

}