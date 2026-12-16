using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class DeviceViewModel : ViewModelBase
    {
        //循环间隙时间
        int whileSleep = 1500;
        /// <summary>
        /// 是否繁忙。繁忙状态下不在进行定时刷新操作。
        /// </summary>
        public bool IsBusy { get; set; } = false;
        public dynamic plc;//请将类型改为“IClientData”

        #region 属性
        public UserControlBase DeviceView;
        /// <summary>
        /// 监听
        /// </summary>
        public IEnumerable<DeviceReadModel> DataReads { get; set; }
        /// <summary>
        /// 控制
        /// </summary>
        public IEnumerable<DeviceWriteModel> DataWrites { get; set; }
        /// <summary>
        /// 气缸
        /// </summary>
        public IEnumerable<DeviceUrnModel> DataUrns { get; set; }

        #region 是否展示
        [ObservableProperty]
        public partial bool IsVisRead { get; set; } = true;

        [ObservableProperty]
        public partial bool IsVisWrite { get; set; } = true;

        [ObservableProperty]
        public partial bool IsVisUrn { get; set; } = true;

        [ObservableProperty]
        public partial bool IsVisServo { get; set; } = true;
        #endregion

        #region 是否折叠
        [ObservableProperty]
        public partial bool IsVisExpRead { get; set; } = true;

        [ObservableProperty]
        public partial bool IsVisExpWrite { get; set; } = true;

        [ObservableProperty]
        public partial bool IsVisExpUrn { get; set; } = false;

        [ObservableProperty]
        public partial bool IsVisExpServo { get; set; } = false;
        #endregion

        #endregion

        /// <summary>
        /// 循环读取数据
        /// </summary>
        public async void WhileRead()
        {
            while (true)
            {
                try
                {
                    if (IsBusy || plc == null || DeviceView?.IsTreeAndParentVisible != true)
                        continue;

                    //在窗体中是否可用
                    {
                        var parentWindow = ControlsHelper.GetWindow(DeviceView);
                        var IsWindowBusy = Dispatcher.UIThread.Invoke(() =>
                        {
                            return parentWindow == null || !parentWindow.IsVisible || parentWindow.WindowState == WindowState.Minimized;
                        });
                        if (IsWindowBusy)
                            continue;
                    }

                    //监控
                    if (DataReads != null && IsVisExpRead)
                    {
                        foreach (var item in DataReads)
                        {
                            if (!item.IsExpanded)
                                continue;

                            var plcAdd = item.ExcelTag;
                            if (string.IsNullOrWhiteSpace(plcAdd.地址))
                                continue;

                            var datab = plc?.Read(plcAdd.类型.Trim(), plcAdd.地址);
                            item.Value = datab?.IsSucceed == true ? datab.Value : "-";
                        }
                    }

                    //控制
                    if (DataWrites != null && IsVisExpWrite)
                    {
                        foreach (var item in DataWrites)
                        {
                            if (!item.IsExpanded)
                                continue;

                            var plcAdd = item.ExcelTag;
                            if (string.IsNullOrWhiteSpace(plcAdd.读地址))
                                continue;

                            var ts = plcAdd.类型.Trim().ToLower();
                            var datab = plc?.Read(plcAdd.类型.Trim(), plcAdd.读地址);
                            item.Value = datab?.IsSucceed == true ? datab.Value : "-";
                        }
                    }

                    //气缸
                    if (DataUrns != null && IsVisExpUrn)
                    {
                        foreach (var item in DataUrns)
                        {
                            if (!item.IsExpanded)
                                continue;

                            var plcAdd = item.ExcelTag;
                            if (!string.IsNullOrWhiteSpace(plcAdd.推到位地址))
                            {
                                var data1 = plc?.Read<bool>(plcAdd.推到位地址);
                                item.IsGoTo = data1?.IsSucceed == true ? data1.Value : false;
                            }
                            if (!string.IsNullOrWhiteSpace(plcAdd.回到位地址))
                            {
                                var data2 = plc?.Read<bool>(plcAdd.回到位地址);
                                item.IsRetTo = data2?.IsSucceed == true ? data2.Value : false;
                            }
                        }
                    }
                }
                catch (Exception)
                {

                }
                finally
                {
                    await Task.Delay(whileSleep);
                }
            }
        }

        #region 操作控制
        //单击
        public async void WriteClick(object sender, RoutedEventArgs e)
        {
            var data = (DeviceWriteModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (dataExcel.类型.Trim().ToLower() == "bool" && mode.StartsWith("切换"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    var boolval = data.Value is true;
                    plc?.Write(dataExcel.写地址, !boolval);
                    data.Value = !boolval;
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "控制", Funct = string.Empty, Val = data.Value, Mode = mode });
                });
            }
            else if (dataExcel.类型.Trim().ToLower() != "bool")
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }

                var ts = dataExcel.类型.Trim().ToLower();
                var val =await MessageBoxTipInput.ShowByType(dataExcel.类型.Trim(), $"请输入新的[{dataExcel.名称}]值：", "修改值", "请输入值");
                if (val == null)
                    return;

                plc?.Write(dataExcel.类型.Trim(), dataExcel.写地址, val);
                IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "控制", Funct = string.Empty, Val = val, Mode = "" });
            }
        }

        //按下左键
        public void LeftDown(object? sender, PointerPressedEventArgs e)
        {
            if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
                return;

            var data = (DeviceWriteModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (dataExcel.类型.Trim().ToLower() == "bool" && mode.StartsWith("点动"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }

                Task.Run(() =>
                {
                    plc?.Write(dataExcel.写地址, true);
                    data.Value = true;
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "控制", Funct = string.Empty, Val = data.Value, Mode = mode });
                });
            }
        }

        //放开左键
        public void LeftUp(object? sender, PointerReleasedEventArgs e)
        {
            if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased)
                return;

            var data = (DeviceWriteModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (dataExcel.类型.Trim().ToLower() == "bool" && mode.StartsWith("点动"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.写地址, false);
                    data.Value = false;
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "控制", Funct = string.Empty, Val = data.Value, Mode = mode });
                });
            }
        }
        #endregion

        #region 操作气缸
        //按钮1单击
        public void Button1_Click(object sender, RoutedEventArgs e)
        {
            var data = (DeviceUrnModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (mode.StartsWith("切换"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.推地址, true);
                    plc?.Write(dataExcel.回地址, false);
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "推", Val = true, Mode = mode });
                });
            }
            else if (mode.StartsWith("单控"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.推地址, true);
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "推", Val = true, Mode = mode });
                });
            }
        }

        //按钮1按下
        public void But1ClickDown(object sender, PointerPressedEventArgs e)
        {
            if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
                return;

            var data = (DeviceUrnModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (mode.StartsWith("点动"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.推地址, true);
                    data.IsGoTo = true;
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "推", Val = true, Mode = mode });
                });
            }
        }

        //按钮1松开
        public void But1ClickUp(object sender, PointerReleasedEventArgs e)
        {
            if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased)
                return;

            var data = (DeviceUrnModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (mode.StartsWith("点动"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.推地址, false);
                    data.IsGoTo = false;
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "推", Val = false, Mode = mode });
                });
            }
        }

        //按钮2单击
        public void Button2_Click(object sender, RoutedEventArgs e)
        {
            var data = (DeviceUrnModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (mode.StartsWith("切换"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.推地址, false);
                    plc?.Write(dataExcel.回地址, true);
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "回", Val = true, Mode = mode });
                });
            }
            else if (mode.StartsWith("单控"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.回地址, false);
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "回", Val = false, Mode = mode });
                });
            }
        }

        //按钮2按下
        public void But2ClickDown(object sender, PointerPressedEventArgs e)
        {
            if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
                return;

            var data = (DeviceUrnModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (mode.StartsWith("点动"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.回地址, true);
                    data.IsRetTo = true;
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "回", Val = true, Mode = mode });
                });
            }
        }

        //按钮2松开
        public void But2ClickUp(object sender, PointerReleasedEventArgs e)
        {
            if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased)
                return;

            var data = (DeviceUrnModel)((Visual)sender).DataContext;
            var dataExcel = data.ExcelTag;
            var mode = dataExcel.控制模式?.Trim() ?? "";

            if (mode.StartsWith("点动"))
            {
                if (!dataExcel.IsAuth())
                {
                    WindowNotification.Warning($"你没有权限操作此块，请联系管理员。");
                    return;
                }
                Task.Run(() =>
                {
                    plc?.Write(dataExcel.回地址, false);
                    data.IsRetTo = false;
                    IotDevice.UserChange?.Invoke(new IotDevice() { Name = data.Name, Type = "气缸", Funct = "回", Val = false, Mode = mode });
                });
            }
        }
        #endregion
    }

    public partial class DeviceReadModel : ViewModelBase
    {
        #region 属性
        public string Name { get; set; }
        //private string Name_;
        ///// <summary>
        ///// 名称
        ///// </summary>
        //public string Name { get => Name_; set { SetProperty(ref Name_, value); } }

        /// <summary>
        /// 值
        /// </summary>
        [ObservableProperty]
        public partial object Value { get; set; }

        /// <summary>
        /// 是否可见
        /// </summary>
        public bool IsExpanded { get; set; }

        /// <summary>
        /// Excel原始数据
        /// </summary>
        public ExcelDeviceReadModel ExcelTag { get; set; }
        #endregion
    }

    public partial class DeviceWriteModel : ViewModelBase
    {
        #region 属性
        public string Name { get; set; }
        //private string Name_;
        ///// <summary>
        ///// 名称
        ///// </summary>
        //public string Name { get => Name_; set { SetProperty(ref Name_, value); } }

        /// <summary>
        /// 是否合格
        /// </summary>
        [ObservableProperty]
        public partial object Value { get; set; }

        /// <summary>
        /// 是否可见
        /// </summary>
        public bool IsExpanded { get; set; }

        /// <summary>
        /// Excel原始数据
        /// </summary>
        public ExcelDeviceWriteModel ExcelTag { get; set; }
        #endregion
    }

    public partial class DeviceUrnModel : ViewModelBase
    {
        #region 属性
        public string Name { get; set; }
        //private string Name_;
        ///// <summary>
        ///// 名称
        ///// </summary>
        //public string Name { get => Name_; set { SetProperty(ref Name_, value); } }

        /// <summary>
        /// 是否推到位
        /// </summary>
        [ObservableProperty]
        public partial bool IsGoTo { get; set; }

        /// <summary>
        /// 是否回到位
        /// </summary>
        [ObservableProperty]
        public partial bool IsRetTo { get; set; }

        /// <summary>
        /// 是否可见
        /// </summary>
        public bool IsExpanded { get; set; }

        /// <summary>
        /// 自定义数据
        /// </summary>
        public ExcelDeviceUrnModel ExcelTag { get; set; }
        #endregion
    }
}
