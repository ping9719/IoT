# README_AI — Ping9719.IoT.Demo 工程导览与修改约束

本文件面向自动化/AI 维护者，目标是**快速定位代码、理解数据流、在扩展功能时不破坏既有行为**。修改前请先读本文件；涉及具体实现时再按目录打开源文件确认。

---

## 1. 项目定位与技术栈

- 项目：`E:\code\Ping9719.IoT\Ping9719.IoT.Demo`，输出 `Ping9719.IoT.Demo.exe`，版本 `0.14.0`，个人署名 `ping9719`，**不得添加公司/版权信息**。
- 目标框架：`net10.0`，UI：Avalonia 12.2.1 + Fluent，MVVM：CommunityToolkit.Mvvm 8.4.2。
- 数据库：FreeSql 3.5.312 + **FreeSql.Provider.Sqlite**（SQLite WAL）。禁止使用 `Microsoft.Data.Sqlite`。
- 其他包：`Avalonia.Controls.DataGrid`、`LiveChartsCore.SkiaSharpView.Avalonia`、`MiniExcel`、`Avalonia.Fonts.Inter`。
- 项目依赖：`Ping9719.IoT`（通信/协议/设备库）、`Ping9719.IoT.Hid`（HID 串口客户端 `SerialClient`）、`Ping9719.AvaloniaEx`（通用 Avalonia 控件/弹框/通知/日志文本框）。
- 跨平台要求：不要引入 Windows 专属 API（标题栏用 Avalonia 机制，路径用 `Path.Combine` / 环境目录）。

构建（先结束占用进程，必要时清理 `obj/bin`）：

```powershell
Get-Process Ping9719.IoT.Demo -ErrorAction SilentlyContinue | Stop-Process -Force
Set-Location 'E:\code\Ping9719.IoT\Ping9719.IoT.Demo'
dotnet build Ping9719.IoT.Demo.csproj -c Debug --nologo
```

注意：清理 `bin` 会删除运行期的 `data/db/*.db3`、`data/config/jsconfig.json` 与 `logs`，需要保留现场数据时不要整目录删除。`Ping9719.IoT` 与 `Ping9719.AvaloniaEx` 是相邻工程，改库接口需同步编译。

---

## 2. 启动流程与生命周期

入口：`App.axaml.cs` `OnFrameworkInitializationCompleted()`。

1. `GlobalException()` 注册全局异常日志；绑定 `ActualThemeVariantChanged` → `ThemeService.NotifyThemeChanged()`。
2. 读取 `JsConfig.Ui.ThemeMode` 应用主题；`Loc.Init()` + `Loc.SetLanguage(...)` 恢复语言（必须在创建主窗体前），并加载 `Resources/Avalonia/FluentStrings.{zh,en}.xaml` 覆盖内置控件文案。
3. 单实例 `Mutex`（名称含程序名）；注册 `AllEvent()`（`TextBoxLog`、HTTP 日志、弹框/通知日志、配置异常、警告入库）。
4. **立即创建并显示 `MainSimpWindow`**，不等待加载。
5. `Task.Run(() => BackgroundInit(main))` 在后台依次执行：
   - `DataDb.Ini()`、`UserDb.Ini()`、`WarnInfoDb.Ini()`；设置 `Logs.DbSink` 写入 `SysLog`。
   - 恢复登录：`JsConfig.Ui.LastUser` 对应非管理员则 `LocalStatic.UserInfo.Login(user)`，否则 `LoginAdmin()`。
   - `Dispatcher.UIThread.Post(() => Workspace.Instance.RestoreLayout())` 恢复上次标签。
   - 清理过期日志/数据（`SaveLogDay`、`SaveDataDay`，-1 永久）。
   - `ForwardService.Start()` 启动转发后台循环。
6. 退出 `desktop.Exit`：`AcquisitionEngine.StopAsync().Wait(3000)` → `ForwardService.Stop()` → `Workspace.SaveLayout()`。

`MainViewModel.Init()` 启动 1 秒状态栏时钟并更新采集状态/在线设备/告警数/待发数；同时恢复 `ShowToolTree`、主题标记、语言标记。

**启动性能约束**：不要在主窗口 `Show()` 之前做数据库同步、配置清理、用户加载等重活；需要加载/清理的内容放到 `BackgroundInit` 或窗口 `Loaded` 之后。

---

## 3. 目录地图

```
Ping9719.IoT.Demo/
├─ App.axaml(.cs)              应用主题资源引用、启动与后台初始化、全局异常
├─ Program.cs                  入口
├─ LocalStatic.cs              全局静态：AppInfo/UserInfo/WarnInfo/SoftAuthorize、路径、Config
├─ Models/
│  ├─ JsConfig.cs              JsConfig/Sys/Ui 配置模型
│  ├─ JsConfigBase.cs          JSON 配置基类（缓存、原子写入、.bak 恢复、Manager 事件）
│  ├─ AppInfo.cs / UserInfo.cs / AuthEnum.cs / ITreeNode.cs
├─ Db/
│  ├─ DataDb.cs                业务库 FreeSql 初始化/建表/清理
│  ├─ UserDb.cs                用户库初始化/默认用户角色
│  ├─ WarnInfoDb.cs            警告库
│  ├─ Models/AcqModels.cs      全部采集业务实体（见数据表）
│  ├─ Models/UserModels.cs     用户/角色/权限实体
│  └─ FreeEx/                  FreeSql 扩展（Json 字段、分页）
├─ Core/
│  ├─ DeviceFactory.cs         协议/设备描述符 + 传输/协议/设备对象工厂
│  ├─ DeviceSession.cs         单连接生命周期/状态机/日志（调试页与采集共用）
│  ├─ AcquisitionEngine.cs     采集调度、读写点位、实时值、运行统计
│  ├─ HistoryWriter.cs         历史数据有界队列 + 批量落库
│  ├─ AlarmEvaluator.cs        告警规则评估/触发/恢复/确认
│  └─ ForwardService.cs        转发通道、模板渲染、Outbox 队列与发送
├─ Services/
│  ├─ ToolCatalog.cs           左侧工具目录（唯一登记入口）
│  ├─ Workspace.cs             多标签工作区（打开/关闭/拖动/浮动/布局持久化）
│  ├─ FloatingDocumentWindow.cs 拖出后的独立窗口
│  ├─ Localization.cs / LocalizationEnglish.cs / LocExtension.cs 双语
│  ├─ ThemeService.cs          自动/浅色/暗色
├─ ViewModels/
│  ├─ MainWindows/MainViewModel.cs、ToolTreeViewModel.cs
│  ├─ Controls/ConnectionViewModel.cs、ReadWriteViewModel.cs
│  ├─ Assistant/{ProtocolDebug,DeviceDebug,CommRaw,CommServer,CommHttp}ViewModel.cs
│  ├─ Acquisition/{DeviceManage,PointManage,Strategy,Realtime,History,Alarm,Forward}ViewModel.cs + ListViewModelBase
│  ├─ System/LogViewModel.cs、HomeViewModel.cs、SetViewModel.cs、PointRow.cs、ViewModelBase.cs
├─ Views/                      与 ViewModels 同名分目录对应
│  ├─ MainWindows/MainSimpWindow.axaml(.cs)
│  ├─ Controls/ConnectionPanel / ConnectionExtraFields / ReadWritePanel / LogPanel / TabStrip / UserRole/*
│  ├─ Assistant/ModbusPage、PlcPage、DevicePage、CommRawPage、CommServerPage、CommHttpPage
│  ├─ Acquisition/*Page.axaml(.cs)、HomeView、SetView、System/LogPage、Windows/AboutView+SoftAuthView
├─ Styles/AppTheme.axaml、AppStyles.axaml   动态主题资源与全局控件样式
├─ Resources/AppResources.xaml、Avalonia/FluentStrings.{zh,en}.xaml、Fonts/iconfont.ttf、Logo.*
├─ Tool/                       日志、平台、加密、警告容器、JSON 选项等工具
├─ data/config/jsconfig.json   源码内默认配置（运行时使用 bin 下副本）
└─ doc/README.md、README_AI.md
```

命名空间统一根 `Ping9719.IoT.Demo`；子目录代码也使用根命名空间（XAML 用 `local:` 指向根命名空间）。

---

## 4. 配置体系（JsConfig）

- 路径：`LocalStatic.ConfigPath = <AppDir>/data/config/jsconfig.json`；`LocalStatic.Config` 返回缓存的单例。
- **业务数据一律进 SQLite，`JsConfig` 只放应用级设置与界面临时小参数**（例如上次连接参数、布局、主题、语言、分组折叠、筛选记忆）。
- 保存：修改 `LocalStatic.Config.*` 后调用 `LocalStatic.Config.Save()`；`.Save()` 通过 `.tmp` + `File.Replace` 原子替换并保留 `.bak`。配置文件损坏自动尝试 `.bak`。
- `JsSysConfig`：`IsSaveLogin/SaveLogin/SaveLoginCount`、`Powerboot/PowerbootDelay/StartupFull/IsTouch`、`SaveLogDay=30`、`SaveDataDay=365`、`HistoryFlushMs=1000`、`UiRefreshMs=500`、`AllowMultiOpen=false`、`RememberGroupExpand=true`。
- `JsUiConfig`：`LastUser`、`OpenTools`、`ActiveTool`、`ShowToolTree`、`ThemeMode=auto|light|dark`、`Language=zh|en`、`LastDebugParams: ToolKey -> DeviceConfig json`、`CollapsedToolGroups`（一级分组 `GroupSource` 键）、`Memo`（页面临时小参数）。
- `SetViewModel.Update()` 会 `Config.Update()` 重新读盘；系统设置保存时写回 Sys 并 `Save()`，取消“记住分组展开”时清空 `Ui.CollapsedToolGroups`。
- 临时调试参数：协议页/设备页连接成功后把 `DeviceConfig` 序列化到 `Ui.LastDebugParams[toolKey]`，下次打开恢复（仅当当前协议/设备支持该传输方式）。

---

## 5. 工具树、工具目录与工作区

### ToolCatalog（`Services/ToolCatalog.cs`）

- **左侧所有工具都在 `ToolCatalog.Tools` 登记**；`ToolDescriptor` 字段：`Key`、`Title/Group/SubGroup`（`*Source` 为中文原文键，显示属性经 `Loc.T` 翻译）、`Icon`（iconfont 码点）、`Keywords`（搜索别名）、`Auth`（`AuthEnum?`，null 不限制）、`Create`（首次打开才创建页面 `Control`）。
- 分组顺序：`GroupOrder = 主页/调试助手/数据采集/系统`；子分组顺序：`SubGroupOrder = 通信/协议/设备`。
- 当前 Key 约定：
  - 主页 `home`
  - 通信 `comm-raw / comm-server / comm-http`
  - 协议 `proto-modbus / proto-s7 / proto-mc / proto-fins / proto-omroncip / proto-abcip / proto-modbus-inovance / proto-keyence`
  - 设备 `dev-airtight / dev-mark / dev-rfid / dev-robot / dev-scanner / dev-screw / dev-weld`
  - 采集 `acq-device / acq-point / acq-strategy / acq-realtime / acq-history / acq-alarm / acq-forward`
  - 系统 `sys-user / sys-role / sys-set / sys-log`
- `PlcPage(protocolKey)` 内部用 `"proto-" + protocolKey` 作为工具 Key/日志 Token，新增协议时 ToolCatalog Key、`DeviceFactory.Protocols[i].Key`、`PlcPage` 参数与 `DeviceFactory.CreateProtocol` 四者对齐。`modbus-inovance` 已从 Modbus 合并页拆出，仅保留独立“汇川 ModbusTCP”页（默认字节序 CDAB），Modbus 合并页只列 TCP/RTU/ASCII。

### ToolTreeViewModel

- `Rebuild()` 按 `ToolCatalog.GroupOrder` 与搜索文本重建分组；搜索匹配标题原文/当前语言标题/Key/子分组/Keywords。
- 一级分组 `ToolGroup.Key` 用不随语言变化的 `GroupSource`；`IsExpanded` 变化触发 `ExpandChanged -> OnGroupExpandedChanged`，仅在 `Sys.RememberGroupExpand` 为 true 时写 `Ui.CollapsedToolGroups`（并保留当前搜索隐藏分组的旧状态）。
- 单击工具 → `Select(node)` 仅高亮；双击 → `Select` + `OpenTool(tool)`。
- `OpenTool` 检查 `tool.Auth`（`AuthConverter.IsAuth`）无权限弹通知；打开时调用 `Workspace.Instance.Open(tool, LocalStatic.Config.Sys.AllowMultiOpen)`。
- 用户登录态 `LocalStatic.UserInfo` 属性变化会刷新节点 `IsEnabled`；`Loc.LanguageChanged` 触发 `Rebuild`。

### Workspace（`Services/Workspace.cs`）

- 单例 `Workspace.Instance`；`Documents` 为主区标签，`floatingDocs` 为拖出窗口标签；`DocumentItem` 含 `Key/ToolKey/Title/Icon/Content/FloatWindow/IsActive/IsFloating/CanClose/IsRenamed`。
- `Open(tool, allowMultiple=false)`：不允许重复时优先激活同 Key 的主区或浮动标签；首次创建内容；写布局到 `Ui.OpenTools/ActiveTool`。`AllowMultiOpen=false` 时重复打开同一工具只激活已有标签。
- `Close` 释放 `IDisposable` 页面并置空 Content；`CloseAll`、`CloseOthers`、`Move`、`Float`（创建 `FloatingDocumentWindow`）、`Dock`、`OnFloatWindowClosed`（关闭浮动窗口时停靠回主区并保留页面/连接）、`Rename`、`ResetLayout`（全部关闭后打开主页）。
- `RestoreLayout()`：无保存记录首次启动打开主页；按 `OpenTools` 顺序逐个 `Open(tool, true)`，再激活 `ActiveTool`。
- 标签 UI 在 `Views/Controls/TabStrip.axaml(.cs)`，窗口由 `MainSimpWindow.xaml` 的 `TabStrip` 与 `Active.Content` 呈现。

### MainSimpWindow

- 顶部菜单：文件/视图/语言/权限/外观/帮助；菜单项通过 Click/Command 调 `MainViewModel` 方法。
- `视图 → 显示工具树` 使用 `Click="ShowToolTree_Click"` 显式取反 `ShowToolTree`，`IsChecked` 用 `Mode=OneWay`（仅靠 MenuItem 内部 toggle 不会回写 VM）；隐藏时左侧栏 `IsVisible=false`，布局第一列使用 `Auto` + Border `Width=190`，隐藏后不占位。
- 左侧工具树宽 190，`GridSplitter` 可调；菜单栏高度紧凑，浅色模式下背景 `AppMenuBar` 与标题栏区分。
- 状态栏：采集状态、在线设备、活动告警、待发数、当前用户、时间；点击可跳到实时监视/告警/转发/登录。

---

## 6. 主题、语言与样式

### 主题（ThemeService）

- `ThemeMode`：`auto`（`RequestedThemeVariant=Default`）/ `light` / `dark`；`ThemeService.Apply(mode)` 设置应用主题，`IsDark` 依据 `Application.Current.ActualThemeVariant`。
- 系统主题变化触发 `App.ActualThemeVariantChanged` → `ThemeService.NotifyThemeChanged()` → `ThemeChanged` 事件；非资源绘制（如 LiveCharts 颜色/坐标轴）需订阅该事件重建。
- 所有颜色使用 `Styles/AppTheme.axaml` 的动态画刷（如 `AppText/AppTextSecondary/AppMuted/AppFaint/AppBorder/AppCard/AppSidebar/AppWorkspace/AppMenuBar/AppMenuBorder/AppStatusHover/AppPrimary` 等），不要硬编码亮/暗色，否则切换失效。
- Fluent 主题内置资源只支持明暗，自动模式由系统实际变体驱动。

### 双语（Loc）

- 中文原文即键；`Loc.T("中文")` / `Loc.F("模板{0}", arg)`；XAML 用 `{local:Loc '中文'}`（`LocExtension` 返回可通知 `LocalizedToken`，切换语言自动刷新）。
- 新增中文文案时必须同步在 `Services/LocalizationEnglish.cs` 的 `Fill()` 增加英文映射，否则会回退中文。
- 动态拼接文本、工具标题、`DeviceSession.StatusText`、`ToolDescriptor` 等通过订阅 `Loc.LanguageChanged` 刷新；`MainViewModel` 会刷新状态栏与标题；`ConnectionViewModel.NotifyLanguageChanged()` 刷新下拉列表显示与 `DeviceLabel`（serial2 为“端口”，hid/ble 为“设备”）。
- Avalonia 内置控件文案：`Resources/Avalonia/FluentStrings.en.xaml`、`FluentStrings.zh.xaml` 为官网 `InvariantResources.xaml` 拆分的副本，构建时复制到输出 `Resources/Avalonia/`；`App.ApplyFluentStrings(lang)` 在语言切换时覆盖 `Application.Current.Resources`。**尽量保留官方 Key 以便升级，不要删改无关 Key**。
- 字体图标：`Resources/Fonts/iconfont.ttf`（`StaticResource IconFont`），新增图标在 iconfont 库导出后替换资源。

### 样式与视觉约束

- 通用样式在 `Styles/AppStyles.axaml`（按钮 `primary/soft`、卡片 `panel`、字段 `lb`、空态 `empty`、标签 `tool`、状态栏等）。协议读写按钮读取/写入统一用 `Classes="soft"`，读取不要用蓝色 `primary`。
- **数据变化不得引发布局跳动**：固定宽度/高度、对齐数值列（如状态栏时间 `Width=60`）、下拉框稳定最小宽度、文本不因长短变化推挤；实时/状态刷新避免整表清空重建。
- 数字输入统一用普通 `TextBox`（连接面板、扩展字段等），避免 `NumericUpDown` 边框裁剪及样式问题；保留单位/提示用 ToolTip。
- 窗体默认尺寸保持小巧但完整，避免过大初始化窗口；新增页面注意最小宽高与滚动。

---

## 7. 连接层与设备工厂

### DeviceFactory（`Core/DeviceFactory.cs`）

- `AllTransports = { "tcp", "udp", "serial", "serial2", "hid", "ble" }`，**全部协议与设备统一支持这 6 种传输**，不要在 ProtocolInfo/DeviceInfo 中缩减。
- `Protocols`：`modbus-tcp / modbus-rtu / modbus-ascii / s7 / mc / fins / omron-cip / ab-cip / modbus-inovance / keyence`；每项含 `NeedStation/NeedEndian/NeedRackSlot/Versions/AddressHelp` 驱动连接扩展字段与读写提示。
- `Devices`：`cosmo / dazu / huapu / beijiafu / dongji / taihesen / wanquan / epson / honeywell / mindeo / mile / jbc`（不含快克）；`Category` 与左侧设备页对应（`气密/打标/RFID/机器人/扫码枪/拧紧/焊接`），`DefaultTransport/DefaultPort/Help` 驱动默认配置。
- `CreateTransport(DeviceConfig c)`：
  - `tcp` → `Ping9719.IoT.Communication.TcpClient(Ip, Port)`
  - `udp` → `UdpClient(Ip, Port, LocalPort)`
  - `serial` → `SerialPortClient(SerialPort, BaudRate, Parity, DataBits, StopBits)`
  - `serial2` → `Ping9719.IoT.Hid.SerialClient(DevicePath)`
  - `hid` → `UsbHidClient(DevicePath)`
  - `ble` → `BleClient(DevicePath)`
- `CreateProtocol(c)`：依据 `ProtocolKey` 创建协议客户端；`modbus-inovance` 使用 `InovanceModbusTcpClient`，若 Endian 是 `ABCD` 自动映射为 `CDAB`；S7 默认型号 `S7_1200`；MC 默认 `Qna_3E`。
- `CreateDevice(deviceKey, c)`：设备库对象构造；`mile` 使用 `new MiLeScrew(transport, endian==ABCD?BADC:endian, station)`（`MiLeScrew` 已新增 `ClientBase` 重载），`jbc` 使用 `new JBCWeld(transport)`；其余设备对象均接受 `ClientBase`。
- `GetClient(instance)` 从 `IClientHost.Client` 取内部传输客户端，否则按 `ClientBase`；`GetDeviceNames(transportKey)` 枚举串口（`SerialPortClient.GetNames`）、串口2（`Hid.SerialClient.GetNames`）、HID（`UsbHidClient.GetNames`）、BLE（`BleClient.GetNames`）。
- 新增协议/设备：在 `Protocols/Devices` 登记 + `CreateProtocol/CreateDevice` 分支 + `ToolCatalog` 登记页面；协议字段显隐在 `ConnectionViewModel.UpdateFlags`（优先按 `ProtocolInfo` 标志）；如需特殊字段在 `ConnectionExtraFields.axaml(.cs)` 增加控件并绑定。

### DeviceSession（`Core/DeviceSession.cs`）

- 统一会话：`Kind="transport|protocol|device"`、`Key`、`Config`、`LogToken`；`Create()` 生成 `Instance/Client/Data` 并挂 `Opened/Closed/Received` 事件；`Open()`/`OpenAsync()`/`Close()`/`Reset()`/`Dispose()`。
- `ConnectionState`：`Disconnected/Connecting/Connected/Reconnecting/WaitingReconnect`；`StatusText` 随语言翻译；状态切换通过 `SetState`（非 UI 线程时 `Dispatcher.UIThread.Post`）确保绑定线程安全。
- `ConnectionMode` 解析：`ConnectionModeKey`（`manual/reconnect/autoopen`，旧配置回退 `AutoReconnect`）；UDP 强制 Manual。
- 健康看门狗每 300ms 检查 `Client.IsOpen`，自动重连模式下断线进入 `WaitingReconnect` 并循环 `Reconnecting`，直到成功或用户关闭。
- 调试页与 `AcquisitionEngine` 共用该会话类型；页面 `Dispose()` 必须释放自身 `DeviceSession`。使用 `TextBoxLog.AddLog(text, LogToken, tag)` 写通信日志（会同步写系统日志）。

### 统一控件

- `Views/Controls/ConnectionPanel.axaml(.cs)` + `ConnectionViewModel`：三行布局——传输方式选择（6 项），外部自定义扩展字段（`ContentControl` 放 `ConnectionExtraFields`），连接参数（连接方式/超时/连接与断开按钮/状态圆点与文字，状态由 `DeviceSession.State` 数据驱动）。串口/HID/BLE/串口2 带刷新按钮；`ShowIp/ShowLocalPort/ShowSerial/ShowDevicePath/ShowStation/ShowRackSlot/ShowVersion/ShowEndian` 控制显隐。所有数字使用 TextBox。连接后 `SaveParams` 回调持久化参数。
- `ConnectionExtraFields.axaml(.cs)`：协议/设备额外字段（站号、字节序、机架/槽号、PLC 型号）；`OneWay` 绑定 + `SelectionChanged`/`Loaded`/`DataContextChanged` 同步选中项，防止语言切换或模板加载后下拉显示错位。
- `ReadWritePanel.axaml(.cs)` + `ReadWriteViewModel`：地址/类型/数量/写入值/读取/写入/周期/定时读取/耗时/结果/请求与响应 Hex。`CheckWriteAuth` 默认 true 时写操作校验 `AuthEnum.调试写入`；读按钮和写按钮统一 `soft` 样式。`ParseValue(type, text)` 是写入值解析唯一入口；支持逗号分隔多值写入。定时读取用 `periodCts`，页面销毁/停止时调用 `StopPeriodic()`。
- `LogPanel.axaml(.cs)`：包装 AvaloniaEx 日志文本框，传入 `Token` 与当前工具 Key 对应。
- `TabStrip.axaml(.cs)`：多标签头、拖动排序、溢出滚动/下拉、右键菜单（重命名/关闭等）、拖出浮动。

---

## 8. 数据模型与数据库

FreeSql 静态实例：`DataDb.db`（`app.db3`）、`UserDb.db`（`User.db3`）、`WarnInfoDb.db`（`WarnInfo.db3`）；`DataDb.IsEnabled` 在 `DataDb.Ini()` 完成后为 true。**任何访问 DataDb 前都要判断 `IsEnabled`**（后台初始化完成前 UI 可能已加载）。

### DataDb 表（`Db/Models/AcqModels.cs`）

| 表名 | 实体 | 要点 |
| --- | --- | --- |
| `AcqDevice` | `DeviceConfig` | 名称、`ProtocolKey`、`TransportKey`、IP/端口、串口参数、`DevicePath`、`Station/Rack/Slot/PlcVersion/Endian/TimeOut/AutoReconnect`、`StrategyId`、`IsEnabled`；`ConnectionModeKey` 与非表字段 `StrategyName/ProtocolName/TransportName/EndpointText` 用 `[Column(IsIgnore=true)]` |
| `AcqPoint` | `PointConfig` | `DeviceId`、名称、分组、地址、`DataType`、`Count`、单位、`Scale`、`Offset`、`IsEnabled`；索引 `idx_point_device` |
| `AcqStrategy` | `StrategyConfig` | 周期 `PeriodMs`、重试 `RetryCount`、`PointDelayMs`、`SaveHistory` |
| `AcqHistory` | `HistoryRecord` | `DeviceId/PointId/PointName/ValueText/ValueNum/Quality/Time`；索引 `idx_history_dp_time`、`idx_history_time` |
| `AcqAlarmRule` | `AlarmRule` | `PointId`（0 表示设备离线规则）、`DeviceId`、`Kind=Compare|Bit|Offline`、`Compare`、`Threshold`、`BitIndex`、级别、建议 |
| `AcqAlarmRecord` | `AlarmRecord` | `RuleId/DeviceName/PointName/Text/Level/Solution/TimeGo/TimeTo?/IsAck/AckBy/AckTime` |
| `AcqForwardChannel` | `ForwardChannel` | `Kind=Http|Tcp|Udp|Serial`、`DeviceId`（0 全部）、`Target`、`HttpMethod`、`Template`、`Bindings`(JSON `[{PointId,Alias}]`)、`PeriodMs`、`TimeOutMs`、`RetryCount`、`IsEnabled` |
| `AcqForwardOutbox` | `ForwardOutbox` | 待发队列 `ChannelId/Payload/RetryCount/NextTime/Status`（0 待发、2 放弃） |
| `AcqForwardLog` | `ForwardLog` | 发送成功/失败日志、耗时 |
| `SysLog` | `SysLog` | 系统审计日志（由 `Logs.DbSink` 写入） |

`DataDb.Ini()` 使用 `CodeFirst.SyncStructure(...)` 同步上述 10 个类型；首启插入默认 3 条策略（默认 1 秒 / 快速 200ms / 慢速 5s）。`DataDb.Clear(TimeSpan)` 按保留时间清理历史/已恢复告警/转发日志/Outbox/系统日志。

UserDb 表：`User`、`Role`、`UserRole`、`RoleAuth`（默认 `admin` 管理员、`czy` 操作员1、角色“操作员”）。`LocalStatic.UserInfo.Auths` 为 `List<RoleAuth>`，`AuthConverter.IsAuth(auth)` 判断当前权限；管理员默认全部权限（登录后从数据库查询或虚拟管理员）。所有权限枚举见 `Models/AuthEnum.cs`，新增权限必须加枚举值并同步用户/角色界面。

WarnInfoDb：`LocalStatic.WarnInfo` 变化时持久化警告项（`WarnInfoItemDb`），用于活动告警展示与状态栏。

---

## 9. 调试助手页面实现

- **ProtocolDebugViewModel**（协议页共用）：字段 `Conn: ConnectionViewModel`、`RW: ReadWriteViewModel`、`ToolKey`、`ProtocolOptions`、`SelectedProtocol`、`ShowProtocolSelector`。`Init(toolKey, protocolKeys, defaultKey)` 从 `Ui.LastDebugParams[toolKey]` 恢复 `DeviceConfig`，`Conn.SaveParams` 保存；`OnSelectedProtocolChanged` 重置会话、`InitProtocol`、按需 `FromConfig`、同步 `RW.Session/AddressHelp`。
  - `ModbusPage` 传 `proto-modbus` 与 `modbus-tcp/modbus-rtu/modbus-ascii`。
  - `PlcPage(protocolKey)` 传 `"proto-"+protocolKey` 与单协议。
  - 页面 XAML 使用 `ConnectionPanel` + `ReadWritePanel` + `LogPanel`。
- **DeviceDebugViewModel**（设备页共用）：`Init(category)` 按 `DeviceFactory.Devices.Category` 选品牌，恢复 `LastDebugParams["dev-"+category]`；`OnSelectedBrandChanged` 重置并 `InitDevice`；`LoadMethods()` 反射设备对象公共方法生成 `MethodItem`（签名+参数模板 JSON）；调用时用 `System.Text.Json` 反序列化参数数组并调用；`Conn.Session.ReceivedRaw` 收集主动推送数据。页面 `IDisposable.Dispose()` 释放 VM（停止/重置会话并解绑事件）。
- **CommRaw**：通用客户端基于 `DeviceSession(Kind=transport)`，传输列表 `DeviceFactory.AllTransports`，用于原始字节发送/接收；`CommServer`、`CommHttp` 为服务监听与 HTTP 请求调试（使用 Ping9719.IoT.Communication.HttpClient 及日志回调）。
- 所有调试页的 `TextBoxLog` Token 必须唯一对应当前工具 Key，便于日志过滤。

---

## 10. 数据采集实现

### AcquisitionEngine（`Core/AcquisitionEngine.cs`）

- 静态服务，`State`（停止/运行/暂停）、`StateChanged`、`Latest: ConcurrentDictionary<long, PointValue>`（**以 PointId 为键**）、`Runtimes: ConcurrentDictionary<long, DeviceRuntime>`（以 DeviceId 为键）、`TotalRounds/TotalOk/TotalFail`。
- `StartAsync()`：检查 `DataDb.IsEnabled`；读取启用设备 + 启用点位 + 策略；`AlarmEvaluator.Reload()`、`ForwardService.ReloadChannels()`、`HistoryWriter.Start()`；清空 `Latest/Runtimes`；每个有启用点位的设备启动独立 `WorkerLoop` 任务（设备间并行）；设置运行状态。无设备/无点位给通知并回退停止。
- `WorkerLoop`：循环等待 `PauseGate`，确保 `DeviceSession` 创建/打开，`ReadRound` → `ForwardService.EnqueueRound(dev, roundValues)` → `AlarmEvaluator.CheckDevice(runtime)`，随后 `Task.Delay(max(50, strategy.PeriodMs))`。同设备点位串行，按 `PointDelayMs` 间隔。
- `ReadRound(session, dev, points, strategy, runtime, saveHistory)`：逐点位按 `DataType` 分支：
  - `string2`：`session.Data.ReadString(Address, max(1,Count), Encoding.UTF8)` → 文本，不参与 Scale/Offset，不设 ValueNum。
  - `string`：`session.Data.Read<string>(Address)`。
  - `datetime`：`session.Data.Read<DateTime>(Address)` → `yyyy-MM-dd HH:mm:ss` 文本。
  - `Count > 1`：`Read(type, Address, Count)` 拼接为 `", "` 文本。
  - 其他：`Read(type, Address)`；数值 `TryToDouble`，若 `Scale!=1 || Offset!=0` 则 `num = num*Scale+Offset` 并用 `0.####` 文本；记录 `ValueNum`。
  - 每点按 `RetryCount` 重试；成功 `Quality="Good"`，失败 `Quality="Bad"` 且 `ValueText=ErrorText ?? "读取失败"`；写 `Latest[point.Id]`、`roundValues`；`saveHistory` 时 `HistoryWriter.Enqueue`；`AlarmEvaluator.CheckPoint(pv)`。
  - 轮次结束后更新 `runtime`（IsOnline = ok>0 || session.IsOpen、LastRoundMs、Ok/Fail、Rounds、LastError、LastTime）与全局计数。
- `ManualRoundAsync(deviceId)`：停止状态下临时建 `DeviceSession` 打开→读取→入队转发→通知；运行中复用已有会话；临时会话 finally 关闭释放。`saveHistory` 固定 true。
- `WritePointAsync(pointId, valueText)`：运行中复用会话，停止时临时建连；`string` 用 `Write<string>`，`string2` 用 `WriteString(Address, value, max(0,Count), UTF8)`，`datetime` 解析后 `Write<DateTime>`，其他走 `Write(type, Address, ParseValue(...))`。失败返回 `IoTResult`。
- `Pause()/Resume()` 通过 `PauseGate`；`StopAsync()` 取消 token、放行暂停、等待 workers、关闭释放所有 sessions、`HistoryWriter.StopAsync()` 落库、`AlarmEvaluator.RecoverAll()`、清空运行标记、置停止。

**关键不变量（防回归）**
- `PointValue.PointId` 必须始终等于点位 Id；`PointRow.UpdateFrom` 开头要 `PointId = pv.PointId`，新创建 `PointRow` 时也要初始化 `PointId`。历史 bug：未赋值导致 `PointId=0`，下一拍按 `ids.Contains(0)` 判断失败把行删掉，界面表现为“暂无实时数据闪烁/消失/停止后数据丢失”。
- 界面读 `AcquisitionEngine.Latest` 时按 `PointId` 过滤；`RealtimeViewModel/HomeViewModel` 维护行缓存并就地更新，不要每拍清空重建；空态可见性由 `ShowEmpty = !HasData && !IsRunning && !isManualReading` 驱动，手动读取用 `isManualReading` + try/finally 防占位闪现。
- `StartAsync/StopAsync` 状态切换受 `stateLock` 保护；避免在 UI 线程同步阻塞等待采集结束（退出事件最多等 3s）。

### HistoryWriter

- `ConcurrentQueue<HistoryRecord>`，上限 200000，超出丢弃最旧；后台按 `Sys.HistoryFlushMs`（最小 200ms）每批最多 2000 条批量 `Insert`；失败写 `Logs.Write(..., DbError)`。
- `StopAsync()` 取消后台任务并排空队列落库，`AcquisitionEngine.StopAsync()` 必须等待它。

### AlarmEvaluator

- 规则缓存 `List<AlarmRule>`（`ruleLock` 保护）；`Active: ConcurrentDictionary<long, AlarmRecord>` 以 `RuleId` 为键避免重复触发。
- `CheckPoint`：坏值跳过阈值判断；`Compare` 数值比较；`Bit` 取整数第 `BitIndex` 位是否为 1；触发 `Trigger` 写入 `AcqAlarmRecord`（`TimeGo`）并加入 `WarnInfo`、通知 `AlarmsChanged`；条件不满足调用 `Recover` 写 `TimeTo` 并移除活动告警。
- `CheckDevice`：`Offline` 规则按 `DeviceId` 判断 `runtime.IsOnline`；`RecoverAll()` 在停止采集时恢复全部活动告警。
- `Ack(recordId, user)` 更新数据库并同步 `Active` 内存记录。

### 转发（ForwardService）

- 静态后台循环每 500ms 处理 `AcqForwardOutbox` 中 `Status==0 && NextTime<=now` 的前 20 条；`ReloadChannels()` 重读通道并清空缓存客户端；`Start()` 在后台初始化里启动。
- `EnqueueRound(dev, roundValues)`：匹配启用通道且 `DeviceId==0 || DeviceId==dev.Id`；按 `PeriodMs` 节流（`lastSend` 字典）；`Render(ch, dev, values)` 替换 `{Device}` `{Time}` 及每个 `ForwardBinding` 的 `{Alias}`（坏值/缺失替换 `null`）；插入 Outbox。
- `ProcessOutboxAsync`：通道删除/停用直接丢弃；`SendPayload` 支持 `Http`（`IoTHttp.Get<string>` 或 POST JSON StringContent）、`Tcp`（`TcpClient` AutoOpen）、`Udp`（`UdpClient` AutoOpen）、`Serial`（`SerialPortClient(ch.Target)` AutoOpen），可缓存客户端；成功删除 Outbox 并记录 `AcqForwardLog`；失败 `RetryCount++`，超过 `ch.RetryCount` 置 `Status=2` 放弃并记失败日志，否则指数退避 `NextTime=now+min(30,2^RetryCount)` 秒。失败移除缓存客户端以便重建。
- `TestSendAsync(ch, payload)` 不进队列直接发送并记日志。
- 新增通道类型：扩展 `SendPayload` 的 `Kind` 分支；`ForwardPage/ForwardViewModel` 增加 Kind 选项/提示；无需改采集引擎。

### 采集页面 ViewModel 惯例

- 列表编辑页继承 `ListViewModelBase<T>`：`DataList`、`IsOpen`、`Dialog`、`DialogHead`、`IsLoad`、抽象 `UpdateList/Delete/Save`，`Add/Edit/Busy`。删除前确认弹框；变更后刷新列表并重载相关内存（如 `ForwardService.ReloadChannels()`、`AlarmEvaluator.Reload()`）。
- 设备/点位/策略/转发筛选的下拉 `DeviceOptions` 第一项是 `Id=0` 的“全部设备”占位（`Loc.T("全部设备")`），具体设备 Id>0；保存设备/点位配置时校验 `Id>0`。新增/编辑弹窗的 ComboBox 绑真实 `DeviceOptions` 避免选到占位项。
- 点位管理字段：名称、设备、分组、地址、类型（`DataTypeItems` 含 `string2/datetime`）、数量、单位、系数/偏移（带 ToolTip 说明）、启用；`string/datetime` 不应用系数/偏移。
- 实时监视/历史/告警/转发等后台刷新注意异常日志（`Logs.Write(..., LogsType.Error)`），不要静默吞异常；界面更新跨线程用 `Dispatcher.UIThread.Post/Invoke`。
- 历史趋势图：`HistoryViewModel.ShowChart()` 全部质量、`ShowChartGood()` 仅 `Quality=="Good"`，取时间范围内最近 500 个 `ValueNum!=null` 记录按时间正序，空数据显示提示；按钮位于时间筛选下方独立行，避免与日期控件挤出裁切。LiveCharts 颜色需随当前实际主题（`ThemeService.IsDark`/`ThemeChanged`）。

---

## 11. 常用扩展配方

### 新增工具页面
1. 在 `ViewModels/<分区>` 与 `Views/<分区>` 建页面（尽量复用统一控件，页面实现 `IDisposable` 释放会话）。
2. 在 `ToolCatalog.Tools` 加 `ToolDescriptor`（Key 唯一、Title/Group 用中文原文键、补 Keywords、按需 Auth、`Create=() => new XxxPage()`）。
3. 补齐 `LocalizationEnglish.cs` 英文词条；`ToolCatalog` 的 `Loc.T` 会自动处理标题/分组翻译。
4. 若需要权限，`AuthEnum` 加枚举并在角色权限树可见（`EnumTree` 特性组织层级）。

### 新增协议
1. `DeviceFactory.Protocols` 加 `ProtocolInfo`（Transports 用 `AllTransports`，按需标志/型号/地址帮助）。
2. `CreateProtocol` 加协议客户端分支（传输对象由 `CreateTransport` 提供）。
3. `ToolCatalog` 加 `proto-xxx` 描述（`PlcPage("xxx")`），若属于 Modbus 系合并页则在 `ModbusPage.axaml.cs` 列表添加而不是新工具。
4. `ConnectionViewModel.UpdateFlags` 检查是否有全新字段；有则在 `ConnectionExtraFields.axaml(.cs)` 与 `ConnectionViewModel` 增属性/绑定；如涉及特殊默认值（字节序等）在 `InitProtocol` 设置。
5. 补翻译与 `DisplayConverter`（若需要显示名映射）。

### 新增设备
1. `DeviceFactory.Devices` 加 `DeviceInfo`（Category 对应已有设备页分组，Transports 用 `AllTransports`）。
2. `CreateDevice` 返回新的库设备对象（确保构造接受 `ClientBase` 或 `IClientHost` 可被 `GetClient` 取到）；若库对象不支持传输基类，先给库加对应构造重载。
3. 若新 Category，`ToolCatalog` 加 `dev-xxx` 页面并传 Category 字符串；补翻译。

### 新增点位数据类型
1. `ReadWriteViewModel.DataTypeItems`、`PointManageViewModel.DataTypeItems` 加类型。
2. `ReadWriteViewModel.ReadAsync/WriteAsync/ParseValue` 与 `AcquisitionEngine.ReadRound/WritePointAsync` 增加读写分支及文本格式化；非数值类型不要计算 Scale/Offset、不设置 `ValueNum`。
3. 点位管理弹窗类型下拉来自 `DataTypeItems`，无需额外 XAML。

### 新增转发方式
扩展 `ForwardService.SendPayload`、`ForwardViewModel` 的 Kind 选项与字段提示；确认 `ForwardChannel.Target` 格式解析与测试发送路径。

### 新增设置项
1. `JsSysConfig`/`JsUiConfig` 加属性（默认值）。
2. `SetView.axaml` 加控件，`SetViewModel.Update()/Save()` 读写并保存；涉及运行时即时生效的（主题、触摸键盘等）在 Save 里同步调用服务。
3. 补英文词条。

### 新增本地化文案
所有新增可见中文：XAML 用 `{local:Loc '文案'}`，代码用 `Loc.T/Loc.F`，并在 `LocalizationEnglish.cs` 增加 `d["中文"] = "English";`。Avalonia 内置字符串优先在 `Resources/Avalonia/FluentStrings.*.xaml` 维护，勿破坏官方 Key 结构。

---

## 12. 修改前检查清单（防回归）

- [ ] 是否引入了会拖慢启动的同步重活？→ 放到 `BackgroundInit` 或显示后。
- [ ] 是否改变了 `DeviceFactory.AllTransports` 的统一 6 传输？→ 不要裁剪，新协议/设备必须继续支持全部 6 种。
- [ ] 是否碰了实时数据行？→ 确认 `PointRow.PointId` 初始化与 `UpdateFrom` 赋值仍在，未每拍清空表格。
- [ ] 是否使用 `DataDb.db` 前未检查 `DataDb.IsEnabled`？→ 补齐 guard。
- [ ] 是否使用 FreeSql SQLite 之外的数据驱动？→ 禁止。
- [ ] 是否把业务配置写进 JsConfig 而不是 SQLite？→ 仅临时/界面参数可进 JsConfig（必要时 Ui.Memo）。
- [ ] 是否给新中文文案补了英文映射和 Fluent 内置资源？
- [ ] 是否硬编码亮/暗颜色或使用非跨平台 API？
- [ ] 是否在数据变化处保持固定尺寸/对齐，避免布局跳动？
- [ ] 页面是否实现 Dispose 释放会话、停止定时器/事件订阅？
- [ ] 是否引入公司/版权信息、旧 Excel 点位导入、内置模拟器或快克界面调试？→ 都不允许。
- [ ] 改完是否实际 `dotnet build` 并运行验证相关页面/流程？