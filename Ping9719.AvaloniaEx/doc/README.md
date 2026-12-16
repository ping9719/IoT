>项目模板版本（v 25.04）  @ 2025

## 介绍
	此项目是用于快速开发跨平台桌面端程序。


## 开始使用
App.axaml
```
<Application>
  <Application.Styles>
    <!--基于 Avalonia.Themes.Fluent -->
    <FluentTheme />
    <!--Ping9719.AvaloniaEx-->
    <StyleInclude Source="avares://Ping9719.AvaloniaEx/Styles.axaml"/>
  </Application.Styles>
</Application>
```

名称空间引用
```csharp
xmlns:aex="using:Ping9719.AvaloniaEx"
```

## 转换器
使用方式 `IsVisible="{Binding IsBool,Converter={StaticResource BoolRevConverter}}"`

|转换器名称|说明|
|---|---|
|BoolRevConverter|布尔值取反|
|List2StrConverter|集合按逗号分隔为字符串|
|Version2StrConverter|版本与字符串转换|

## 形状
使用方式 `<Path Data="{StaticResource CloseGeometry}" Stroke="Black" Width="10" Height="10" Stretch="Uniform" StrokeThickness="1" />`   

也可以使用(不支持线性形状)`<PathIcon Data="{StaticResource BackGeometry}" Foreground="Black" />`   

|名称|说明|
|---|---|
|CloseGeometry|关闭。“✕”|
|BackGeometry|上一页。“◀”|
|NextGeometry|下一页。“▶”|
|UpGeometry|上箭头（线性）。“∧”|
|DownGeometry|下箭头（线性）。“∨”|
|LeftGeometry|左箭头（线性）。“＜”|
|RightGeometry|右箭头（线性）。“＞”|


## 控件、样式、主题
### 自动网格（AutoGrid）

```xml
<!--2行-->
<aex:AutoGrid RowCount="2" RowHeight="35" Columns="100,auto"/>

<!--均匀分布的6x6网格，所有单元格的默认边距为10-->
<aex:AutoGrid ColumnCount="6" ColumnWidth="*" RowHeight="*" RowCount="6" ChildMargin="10" />

<!--网格具有基于相对列宽和固定行高的列-->
<aex:AutoGrid Columns="2*,5*" RowCount="6" RowHeight="25" />
```

### 分组框（GroupBox）
![](img/GroupBox.png)   
```xml
//主题
<GroupBox Theme="{StaticResource GroupBoxMellowTheme}" Header="123" Content="aaa" />
```

### 图片查看器（ImageViewer）
![](img/ImageViewer.png)   
- 图片支持拖动、放大、缩小。
- 点击鼠标右键支持，适应窗口，原图大小。
- 可自定义边框、背景色等属性。
```xml
<aex:ImageViewer Margin="10" Source="C:\test.jpg"/>
```

### 图片监控器（ImageWatcher）
![](img/ImageViewer.png)   
```xml
<aex:ImageWatcher Path="D:\ftp1" Filter="*.png" IsAutoStart="True" IsLoadLast="True" IsAutoTabItem="True"/>
```

### 延迟选项卡（LazyTabControl）
默认的`TabControl`的`OnApplyTemplate`在需要显示的时候在调用。当设置属性 `IsLazyLoad="False"`将不会延迟加载。
```xml
<aex:LazyTabControl IsLazyLoad="False">
	<TabItem Header="选项卡1"/>
	<TabItem Header="选项卡2"/>
</aex:LazyTabControl>
```

### 遮罩弹框（OverlayDialog）
点击确认时执行`ClickOk`事件，也可以直接绑定`Command`。   
![](img/OverlayDialog.png)   

```xml
<aex:OverlayDialog IsOpen="{Binding IsOpen}" DialogHead="{Binding DialogHead}" Command="{Binding Save}">
	<aex:OverlayDialog.DialogContent>
		<TextBlock>弹窗内容</TextBlock>
	</aex:OverlayDialog.DialogContent>
		
	<TextBlock>控件内容</TextBlock>
</aex:OverlayDialog>
```

### 分页控件（Paginator）
全部采用属性驱动的方式。   
![](img/Paginator.png)   

```xml
<aex:Paginator />
<aex:Paginator IsPageSize="False"/>

<!--PageCount = -1 为总页数未知-->
<aex:Paginator PageCount="-1" IsPageSize="False"/>
<aex:Paginator HorizontalAlignment="Center" PageIndex="{Binding PageIndex}" PageCount="{Binding PageCount}" PageSize="{Binding PageSize}" IsAutoHide="True" />
```

### 可弹出窗体控件（PopupControl）
![](img/PopupControl.png)

```xml
<aex:PopupControl Padding="5">
	<StackPanel>
		<Button>按钮1</Button>
		<Button>按钮2</Button>
		<Button>按钮3</Button>
	</StackPanel>
</aex:PopupControl>
```

### 推回状态控件（PushPullState）
![](img/PushPullState.png)

```xml
<aex:PushPullState Content="传感器2"/>
```

### 运行按钮控件（RunButton）
![](img/RunButton.png)

```xml
<aex:RunButton RunState="{Binding RunState}" Command="{Binding RunButton}" CommandParameter="{Binding $self.LastClick}" HorizontalAlignment="Center" IsPause="True" IsRset="True" IsAutoRset="True" />
```

```csharp
private RunState RunState_ = RunState.Stop;
public RunState RunState { get => RunState_; set { SetProperty(ref RunState_, value); } }

public void RunButton(RunButtonClick clickrunState)
{
    if (clickrunState == RunButtonClick.Start)
        RunState = RunState.Run;
    else if (clickrunState == RunButtonClick.Pause)
        RunState = RunState.Pause;
    else if (clickrunState == RunButtonClick.Continue)
        RunState = RunState.Run;
    else if (clickrunState == RunButtonClick.Stop)
        RunState = RunState.Stop;
    else if (clickrunState == RunButtonClick.Rset) { }
}
```

### 状态信息控件（StateInfo）
![](img/StateInfo.png)

```xml
<StackPanel>
	<aex:StateInfo Margin="3" Header="t1" Value="true"/>
	<aex:StateInfo Margin="3" Header="t2" Value="false" Command="{Binding Test}"/>
	<aex:StateInfo Margin="3" Header="t3" Value="abc"/>
	<aex:StateInfo Margin="3" Header="t4" Value="abc" Postfix="m/s" />
</StackPanel>
```

### 文本日志框（TextBoxLog）
较高性能的日志框，支持自动滚动，当滚动上去后不滚动。
```xml
<aex:TextBoxLog PlaceholderText="没有日志信息" Foreground="CornflowerBlue" Token="abc" />
<aex:TextBoxLog PlaceholderText="没有日志信息" Foreground="CornflowerBlue" />
```
```csharp
TextBoxLog.AddLog("日志");
TextBoxLog.AddLog("日志", "abc");//发送到指定Token的日志框
```

### 文本扫码框（TextBoxScanner）
如果不使用`Command`可以使用事件`TextScannerChanged`.   
![](img/TextBoxScanner.png)

```xml
<avaloniaex:TextBoxScanner IsAutoFocus="True" Command="{Binding aaa}" CommandParameter="{Binding $self.ScannerText}"/>
```

```csharp
public void aaa(string ma)
{
    WindowNotification.Info(ma);
}
```

## 窗体、弹框
### 加载主窗体（LoadWindow）
![](img/LoadWindow.png)
```csharp
MainLoadInfo[] tuples2 = new MainLoadInfo[]
{
    new MainLoadInfo()
    {
        Info="链接网络中..",
        InfoErr="链接网络失败，请检查xxx",
        Task=() =>
        {
            //如果里面有错误，会自动获取
            int.Parse("a");
        },
        IsRetry=true,
        IsErrIgnore=true,
    },
};

if (await LoadWindow.Show(tuples2))
    return false;
```

### 消息弹框（MessageBoxTip）
![](img/MessageBoxTip.png)
```csharp
await MessageBoxTip.Show("确认？");
await MessageBoxTip.Show("请选择你要执行的操作：", "选择", new string[] { "跳过", "继续", "停止" });
```

### 消息输入弹框（MessageBoxTipInput）
![](img/MessageBoxTipInput.png)
```csharp
await MessageBoxTipInput.Show("请输入姓名");
await MessageBoxTipInput.Show<int>("请输入年龄", "选择", verify: (a) =>
{
	return a < 18 ? "必须为成年人" : "";
});
```

### 窗体通知（WindowNotification）
![](img/WindowNotification.png)  
```csharp
WindowNotification.Info("消息。");
WindowNotification.Success("导出成功。");
WindowNotification.Error("导出失败：" + ex.Message);
```

## 其他
### 控件帮助（ControlsHelper）
```csharp
//得到滚动条
((Control)abc).GetFindScrollViewer();
//得到控件所在的窗体
((Control)abc).GetWindow();
```

### 窗体帮助（WindowHelper）
```csharp
//得到激活的窗体
WindowHelper.GetActiveWindow();
//得到主窗体
WindowHelper.GetMainWindow();
//得到激活或者主窗体
WindowHelper.GetActiveOrMainWindow();
```