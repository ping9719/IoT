using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Reactive;
using Avalonia.Styling;
using Avalonia.Threading;
using LiveChartsCore.VisualElements;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo;

public partial class DeviceView : UserControlBase
{
    DeviceViewModel viewModel = new DeviceViewModel();
    string dotPath;

    public DeviceView()
    {
        InitializeComponent();
        this.DataContext = viewModel;
    }

    private void load(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        //支持多个PLC，请更改这里
        viewModel.plc = LocalStatic.Plc;//plc对象
        dotPath = LocalStatic.PlcDotPath;//plc文档
        if (!System.IO.File.Exists(dotPath))
        {
            WindowNotification.Info($"没有找到文档[{dotPath}]，请联系管理员。");
            return;
        }

        //读Excel
        viewModel.DataReads = ExcelDeviceReadModel.GetDatas(dotPath);
        viewModel.DataWrites = ExcelDeviceWriteModel.GetDatas(dotPath);
        viewModel.DataUrns = ExcelDeviceUrnModel.GetDatas(dotPath);

        //加载页面
        ReadUi(viewModel.DataReads);
        WriteUi(viewModel.DataWrites);
        UrnUi(viewModel.DataUrns);

        //展示限制
        viewModel.IsVisRead = viewModel.DataReads.Any();
        viewModel.IsVisWrite = viewModel.DataWrites.Any();
        viewModel.IsVisUrn = viewModel.DataUrns.Any();

        viewModel.DeviceView = this;
        Task.Run(viewModel.WhileRead);
    }

    #region 渲染页面
    void ReadUi(IEnumerable<DeviceReadModel> data)
    {
        stackPanel1.Children.Clear();
        if (data == null || !data.Any())
            return;

        var moren = data.Where(o => string.IsNullOrWhiteSpace(o.ExcelTag.组名));
        var group = data.Where(o => !string.IsNullOrWhiteSpace(o.ExcelTag.组名)).GroupBy(o => o.ExcelTag.组名);

        if (moren.Any())
        {
            WrapPanel wrapPanel = new WrapPanel();
            foreach (var item in moren)
            {
                item.Value = item.ExcelTag.类型.Trim().ToLower() == "bool" ? false : "-";
                item.IsExpanded = true;

                StateInfo iotState = new StateInfo();
                iotState.DataContext = item;
                iotState.Bind(StateInfo.HeaderProperty, new Binding(nameof(item.Name)));
                iotState.Bind(StateInfo.ValueProperty, new Binding(nameof(item.Value)));
                iotState.Bind(StateInfo.PostfixProperty, new Binding($"{nameof(item.ExcelTag)}.{nameof(item.ExcelTag.单位)}"));

                wrapPanel.Children.Add(iotState);
            }
            stackPanel1.Children.Add(wrapPanel);
        }
        if (group.Any())
        {
            foreach (var item in group)
            {
                Expander expander = new Expander();
                expander.Header = item.Key;
                expander.Tag = item;

                //expander.Classes.Add("In");
                if (TryGetResource("ExpanderSimp", ThemeVariant.Default, out var expanderTheme) && expanderTheme is ControlTheme expanderStyle)
                    expander.Theme= expanderStyle;

                expander.Expanded += (s, e) =>
                {
                    var c = (IGrouping<string, DeviceReadModel>)((Expander)s).Tag;
                    foreach (var item in c)
                    {
                        item.IsExpanded = true;
                    }
                };
                expander.Collapsed += (s, e) =>
                {
                    var c = (IGrouping<string, DeviceReadModel>)((Expander)s).Tag;
                    foreach (var item in c)
                    {
                        item.IsExpanded = false;
                    }
                };

                WrapPanel wrapPanel = new WrapPanel();
                foreach (var item2 in item)
                {
                    item2.Value = item2.ExcelTag.类型.Trim().ToLower() == "bool" ? false : "-";

                    StateInfo iotState = new StateInfo();
                    iotState.DataContext = item2;
                    iotState.Bind(StateInfo.HeaderProperty, new Binding(nameof(item2.Name)));
                    iotState.Bind(StateInfo.ValueProperty, new Binding(nameof(item2.Value)));
                    iotState.Bind(StateInfo.PostfixProperty, new Binding($"{nameof(item2.ExcelTag)}.{nameof(item2.ExcelTag.单位)}"));

                    wrapPanel.Children.Add(iotState);
                }
                expander.Content = wrapPanel;
                stackPanel1.Children.Add(expander);
            }
        }
    }

    void WriteUi(IEnumerable<DeviceWriteModel> data)
    {
        if (true)
        {
            stackPanel2.Children.Clear();
            if (data == null || !data.Any())
                return;

            var moren = data.Where(o => string.IsNullOrWhiteSpace(o.ExcelTag.组名));
            var group = data.Where(o => !string.IsNullOrWhiteSpace(o.ExcelTag.组名)).GroupBy(o => o.ExcelTag.组名);

            if (moren.Any())
            {
                WrapPanel wrapPanel = new WrapPanel();
                foreach (var item in moren)
                {
                    item.Value = item.ExcelTag.类型.Trim().ToLower() == "bool" ? false : "-";
                    item.IsExpanded = true;

                    StateInfo iotState = new StateInfo();
                    iotState.DataContext = item;
                    iotState.Click += viewModel.WriteClick;
                    iotState.AddHandler(StateInfo.PointerPressedEvent, viewModel.LeftDown, handledEventsToo: true);
                    iotState.AddHandler(StateInfo.PointerReleasedEvent, viewModel.LeftUp, handledEventsToo: true);
                    iotState.Bind(StateInfo.HeaderProperty, new Binding(nameof(item.Name)));
                    iotState.Bind(StateInfo.ValueProperty, new Binding(nameof(item.Value)));
                    iotState.Bind(StateInfo.PostfixProperty, new Binding($"{nameof(item.ExcelTag)}.{nameof(item.ExcelTag.单位)}"));

                    wrapPanel.Children.Add(iotState);
                }
                stackPanel2.Children.Add(wrapPanel);
            }
            if (group.Any())
            {
                foreach (var item in group)
                {
                    Expander expander = new Expander();
                    expander.Header = item.Key;
                    expander.Tag = item;
                    //expander.Classes.Add("In");
                    if (TryGetResource("ExpanderSimp", ThemeVariant.Default, out var expanderTheme) && expanderTheme is ControlTheme expanderStyle)
                        expander.Theme = expanderStyle;
                    expander.Expanded += (s, e) =>
                    {
                        var c = (IGrouping<string, DeviceWriteModel>)((Expander)s).Tag;
                        foreach (var item in c)
                        {
                            item.IsExpanded = true;
                        }
                    };
                    expander.Collapsed += (s, e) =>
                    {
                        var c = (IGrouping<string, DeviceWriteModel>)((Expander)s).Tag;
                        foreach (var item in c)
                        {
                            item.IsExpanded = false;
                        }
                    };

                    WrapPanel wrapPanel = new WrapPanel();
                    foreach (var item2 in item)
                    {
                        item2.Value = item2.ExcelTag.类型.Trim().ToLower() == "bool" ? false : "-";

                        StateInfo iotState = new StateInfo();
                        iotState.DataContext = item2;
                        iotState.Click += viewModel.WriteClick;
                        iotState.AddHandler(StateInfo.PointerPressedEvent, viewModel.LeftDown, handledEventsToo: true);
                        iotState.AddHandler(StateInfo.PointerReleasedEvent, viewModel.LeftUp, handledEventsToo: true);
                        iotState.Bind(StateInfo.HeaderProperty, new Binding(nameof(item2.Name)));
                        iotState.Bind(StateInfo.ValueProperty, new Binding(nameof(item2.Value)));
                        iotState.Bind(StateInfo.PostfixProperty, new Binding($"{nameof(item2.ExcelTag)}.{nameof(item2.ExcelTag.单位)}"));

                        wrapPanel.Children.Add(iotState);
                    }
                    expander.Content = wrapPanel;
                    stackPanel2.Children.Add(expander);
                }
            }
        }
    }

    void UrnUi(IEnumerable<DeviceUrnModel> data)
    {
        if (true)
        {
            stackPanel3.Children.Clear();
            if (data == null || !data.Any())
                return;

            var moren = data.Where(o => string.IsNullOrWhiteSpace(o.ExcelTag.组名));
            var group = data.Where(o => !string.IsNullOrWhiteSpace(o.ExcelTag.组名)).GroupBy(o => o.ExcelTag.组名);

            if (moren.Any())
            {
                WrapPanel wrapPanel = new WrapPanel();
                foreach (var item in moren)
                {
                    item.IsExpanded = true;

                    PushPullState iotUrn = new PushPullState();
                    iotUrn.DataContext = item;
                    iotUrn.Bind(PushPullState.ContentProperty, new Binding(nameof(item.Name)));
                    iotUrn.Bind(PushPullState.IsBadgePushProperty, new Binding(nameof(item.IsGoTo)));
                    iotUrn.Bind(PushPullState.IsBadgePullProperty, new Binding(nameof(item.IsRetTo)));
                    iotUrn.ButPush.Click += viewModel.Button1_Click;
                    iotUrn.ButPush.AddHandler(StateInfo.PointerPressedEvent, viewModel.But1ClickDown, handledEventsToo: true);
                    iotUrn.ButPush.AddHandler(StateInfo.PointerReleasedEvent, viewModel.But1ClickUp, handledEventsToo: true);
                    iotUrn.ButPush.Content = string.IsNullOrWhiteSpace(item.ExcelTag.推按钮名) ? "推" : item.ExcelTag.推按钮名;
                    iotUrn.ButPull.Click += viewModel.Button2_Click;
                    iotUrn.ButPull.AddHandler(StateInfo.PointerPressedEvent, viewModel.But2ClickDown, handledEventsToo: true);
                    iotUrn.ButPull.AddHandler(StateInfo.PointerReleasedEvent, viewModel.But2ClickUp, handledEventsToo: true);
                    iotUrn.ButPull.Content = string.IsNullOrWhiteSpace(item.ExcelTag.回按钮名) ? "回" : item.ExcelTag.回按钮名;

                    wrapPanel.Children.Add(iotUrn);
                }
                stackPanel3.Children.Add(wrapPanel);
            }
            if (group.Any())
            {
                foreach (var item in group)
                {
                    Expander expander = new Expander();
                    expander.Header = item.Key;
                    expander.Tag = item;
                    //expander.Classes.Add("In");
                    if (TryGetResource("ExpanderSimp", ThemeVariant.Default, out var expanderTheme) && expanderTheme is ControlTheme expanderStyle)
                        expander.Theme = expanderStyle;
                    expander.Expanded += (s, e) =>
                    {
                        var c = (IGrouping<string, DeviceUrnModel>)((Expander)s).Tag;
                        foreach (var item in c)
                        {
                            item.IsExpanded = true;
                        }
                    };
                    expander.Collapsed += (s, e) =>
                    {
                        var c = (IGrouping<string, DeviceUrnModel>)((Expander)s).Tag;
                        foreach (var item in c)
                        {
                            item.IsExpanded = false;
                        }
                    };

                    WrapPanel wrapPanel = new WrapPanel();
                    foreach (var item2 in item)
                    {
                        PushPullState iotUrn = new PushPullState();
                        iotUrn.DataContext = item2;
                        iotUrn.Bind(PushPullState.ContentProperty, new Binding(nameof(item2.Name)));
                        iotUrn.Bind(PushPullState.IsBadgePushProperty, new Binding(nameof(item2.IsGoTo)));
                        iotUrn.Bind(PushPullState.IsBadgePullProperty, new Binding(nameof(item2.IsRetTo)));
                        iotUrn.ButPush.Click += viewModel.Button1_Click;
                        iotUrn.ButPush.AddHandler(StateInfo.PointerPressedEvent, viewModel.But1ClickDown, handledEventsToo: true);
                        iotUrn.ButPush.AddHandler(StateInfo.PointerReleasedEvent, viewModel.But1ClickUp, handledEventsToo: true);
                        iotUrn.ButPush.Content = string.IsNullOrWhiteSpace(item2.ExcelTag.推按钮名) ? "推" : item2.ExcelTag.推按钮名;
                        iotUrn.ButPull.Click += viewModel.Button2_Click;
                        iotUrn.ButPull.AddHandler(StateInfo.PointerPressedEvent, viewModel.But2ClickDown, handledEventsToo: true);
                        iotUrn.ButPull.AddHandler(StateInfo.PointerReleasedEvent, viewModel.But2ClickUp, handledEventsToo: true);
                        iotUrn.ButPull.Content = string.IsNullOrWhiteSpace(item2.ExcelTag.回按钮名) ? "回" : item2.ExcelTag.回按钮名;

                        wrapPanel.Children.Add(iotUrn);
                    }
                    expander.Content = wrapPanel;
                    stackPanel3.Children.Add(expander);
                }
            }
        }
    }

    #endregion

}