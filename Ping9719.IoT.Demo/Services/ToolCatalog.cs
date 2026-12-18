using System;
using System.Collections.Generic;
using System.Linq;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 工具描述符
    /// </summary>
    public class ToolDescriptor
    {
        public string Key { get; set; }
        private string _title = string.Empty;
        public string TitleSource => _title;
        /// <summary>显示标题（随当前语言本地化）</summary>
        public string Title { get => Loc.T(_title); set => _title = value ?? string.Empty; }
        private string _group = string.Empty;
        public string GroupSource => _group;
        /// <summary>
        /// 一级分组（主页/调试助手/数据采集/系统）
        /// </summary>
        public string Group { get => Loc.T(_group); set => _group = value ?? string.Empty; }
        private string _subGroup = string.Empty;
        /// <summary>
        /// 二级分组（通信/协议/设备）
        /// </summary>
        public string SubGroup { get => Loc.T(_subGroup); set => _subGroup = value ?? string.Empty; }
        public string SubGroupSource => _subGroup;
        /// <summary>
        /// 图标字符（iconfont）
        /// </summary>
        public string Icon { get; set; } = "\ue609";
        /// <summary>
        /// 搜索关键字（别名/协议名/英文缩写，便于快速定位工具）
        /// </summary>
        public string Keywords { get; set; } = string.Empty;
        /// <summary>
        /// 所需权限（null不限制）
        /// </summary>
        public AuthEnum? Auth { get; set; }
        /// <summary>
        /// 页面工厂（首次打开才创建）
        /// </summary>
        public Func<Avalonia.Controls.Control> Create { get; set; }
    }

    /// <summary>
    /// 工具目录：左侧工具树的全部内容。新增工具只需在这里登记。
    /// </summary>
    public static class ToolCatalog
    {
        public const string HomeKey = "home";

        public static readonly List<ToolDescriptor> Tools = new List<ToolDescriptor>
        {
            new ToolDescriptor { Key=HomeKey, Title="主页", Group="主页", Icon="\ue625", Keywords="首页 仪表盘 概览 状态 dashboard", Create=() => new HomeView() },

            //调试助手-通信
            new ToolDescriptor { Key="comm-raw", Title="通用客户端", Group="调试助手", SubGroup="通信", Icon="\ue630", Keywords="tcp udp 串口 serial hid usb ble 蓝牙 透传 socket 通信", Auth=AuthEnum.调试, Create=() => new Views.Assistant.CommRawPage() },
            new ToolDescriptor { Key="comm-server", Title="通用服务端", Group="调试助手", SubGroup="通信", Icon="\ue62d", Keywords="server 服务端 tcp http 监听", Auth=AuthEnum.调试, Create=() => new Views.Assistant.CommServerPage() },
            new ToolDescriptor { Key="comm-http", Title="HTTP 客户端", Group="调试助手", SubGroup="通信", Icon="\ue618", Keywords="http https get post 接口 请求 api", Auth=AuthEnum.调试, Create=() => new Views.Assistant.CommHttpPage() },

            //调试助手-协议
            new ToolDescriptor { Key="proto-modbus", Title="Modbus", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="modbus tcp rtu ascii 寄存器 线圈 plc", Auth=AuthEnum.调试, Create=() => new Views.Assistant.ModbusPage() },
            new ToolDescriptor { Key="proto-s7", Title="西门子 S7", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="s7 siemens 西门子 plc 1200 1500 300 400 db", Auth=AuthEnum.调试, Create=() => new Views.Assistant.PlcPage("s7") },
            new ToolDescriptor { Key="proto-mc", Title="三菱 MC", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="mc mitsubishi 三菱 plc fx qna", Auth=AuthEnum.调试, Create=() => new Views.Assistant.PlcPage("mc") },
            new ToolDescriptor { Key="proto-fins", Title="欧姆龙 FINS", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="fins omron 欧姆龙 plc", Auth=AuthEnum.调试, Create=() => new Views.Assistant.PlcPage("fins") },
            new ToolDescriptor { Key="proto-omroncip", Title="欧姆龙 CIP", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="cip omron 欧姆龙 plc ethernet", Auth=AuthEnum.调试, Create=() => new Views.Assistant.PlcPage("omron-cip") },
            new ToolDescriptor { Key="proto-abcip", Title="罗克韦尔 CIP", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="ab cip allen bradley 罗克韦尔 plc", Auth=AuthEnum.调试, Create=() => new Views.Assistant.PlcPage("ab-cip") },
            new ToolDescriptor { Key="proto-modbus-inovance", Title="汇川 ModbusTCP", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="汇川 inovance modbus tcp plc", Auth=AuthEnum.调试, Create=() => new Views.Assistant.PlcPage("modbus-inovance") },
            new ToolDescriptor { Key="proto-keyence", Title="基恩士 HostLink", Group="调试助手", SubGroup="协议", Icon="\ue678", Keywords="keyence 基恩士 hostlink plc", Auth=AuthEnum.调试, Create=() => new Views.Assistant.PlcPage("keyence") },

            //调试助手-设备（不含快克系列）
            new ToolDescriptor { Key="dev-airtight", Title="气密测试", Group="调试助手", SubGroup="设备", Icon="\ue638", Keywords="气密 airtight cosmo 科斯莫 检漏", Auth=AuthEnum.调试, Create=() => new Views.Assistant.DevicePage("气密") },
            new ToolDescriptor { Key="dev-mark", Title="激光打标", Group="调试助手", SubGroup="设备", Icon="\ue60c", Keywords="打标 mark 激光 dazu 大族 huapu 华普", Auth=AuthEnum.调试, Create=() => new Views.Assistant.DevicePage("打标") },
            new ToolDescriptor { Key="dev-rfid", Title="RFID 读写", Group="调试助手", SubGroup="设备", Icon="\ue60e", Keywords="rfid 读写器 标签 wanquan 万全 beijiafu 倍加福 dongji 东集 taihesen", Auth=AuthEnum.调试, Create=() => new Views.Assistant.DevicePage("RFID") },
            new ToolDescriptor { Key="dev-robot", Title="机器人", Group="调试助手", SubGroup="设备", Icon="\ue60d", Keywords="机器人 robot epson 爱普生", Auth=AuthEnum.调试, Create=() => new Views.Assistant.DevicePage("机器人") },
            new ToolDescriptor { Key="dev-scanner", Title="扫码枪", Group="调试助手", SubGroup="设备", Icon="\ue60e", Keywords="扫码枪 scanner 条码 honeywell 霍尼韦尔 mindeo 民德", Auth=AuthEnum.调试, Create=() => new Views.Assistant.DevicePage("扫码枪") },
            new ToolDescriptor { Key="dev-screw", Title="拧紧枪", Group="调试助手", SubGroup="设备", Icon="\ue607", Keywords="拧紧 screw 扭矩 mile 米乐", Auth=AuthEnum.调试, Create=() => new Views.Assistant.DevicePage("拧紧") },
            new ToolDescriptor { Key="dev-weld", Title="焊接", Group="调试助手", SubGroup="设备", Icon="\ue65a", Keywords="焊接 weld jbc 焊台", Auth=AuthEnum.调试, Create=() => new Views.Assistant.DevicePage("焊接") },

            //数据采集
            new ToolDescriptor { Key="acq-device", Title="设备管理", Group="数据采集", Icon="\ue605", Keywords="设备 device 采集 配置", Auth=AuthEnum.设备管理, Create=() => new Views.Acquisition.DeviceManagePage() },
            new ToolDescriptor { Key="acq-point", Title="点位管理", Group="数据采集", Icon="\ue6dd", Keywords="点位 point 参数 地址 寄存器", Auth=AuthEnum.点位管理, Create=() => new Views.Acquisition.PointManagePage() },
            new ToolDescriptor { Key="acq-strategy", Title="采集策略", Group="数据采集", Icon="\ue63a", Keywords="策略 strategy 周期 重试", Auth=AuthEnum.采集策略, Create=() => new Views.Acquisition.StrategyPage() },
            new ToolDescriptor { Key="acq-realtime", Title="实时监视", Group="数据采集", Icon="\uec66", Keywords="实时 realtime 监视 监控 写值 手动采集", Auth=AuthEnum.实时监视, Create=() => new Views.Acquisition.RealtimePage() },
            new ToolDescriptor { Key="acq-history", Title="历史数据", Group="数据采集", Icon="\ue63b", Keywords="历史 history 趋势 图表 查询 导出 excel", Auth=AuthEnum.历史数据, Create=() => new Views.Acquisition.HistoryPage() },
            new ToolDescriptor { Key="acq-alarm", Title="告警记录", Group="数据采集", Icon="\ue602", Keywords="告警 alarm 报警 规则 记录 阈值", Auth=AuthEnum.告警记录, Create=() => new Views.Acquisition.AlarmPage() },
            new ToolDescriptor { Key="acq-forward", Title="转发设置", Group="数据采集", Icon="\ue639", Keywords="转发 forward http tcp udp 串口 推送 上报 outbox", Auth=AuthEnum.数据转发, Create=() => new Views.Acquisition.ForwardPage() },

            //系统
            new ToolDescriptor { Key="sys-user", Title="用户管理", Group="系统", Icon="\ue649", Keywords="用户 user 账号 密码", Auth=AuthEnum.用户管理, Create=() => new UserView() },
            new ToolDescriptor { Key="sys-role", Title="角色管理", Group="系统", Icon="\ue612", Keywords="角色 role 权限", Auth=AuthEnum.角色管理, Create=() => new RoleView() },
            new ToolDescriptor { Key="sys-set", Title="系统设置", Group="系统", Icon="\ue64b", Keywords="设置 setting 配置 参数 options", Auth=AuthEnum.设置, Create=() => new SetView() },
            new ToolDescriptor { Key="sys-log", Title="日志审计", Group="系统", Icon="\ue61d", Keywords="日志 log 审计 记录", Auth=AuthEnum.日志审计, Create=() => new Views.System.LogPage() },
        };

        public static ToolDescriptor Find(string key) => Tools.FirstOrDefault(o => o.Key == key);

        public static string TitleOf(string key) => Find(key)?.Title ?? key;

        /// <summary>
        /// 分组顺序
        /// </summary>
        public static readonly string[] GroupOrder = { "主页", "调试助手", "数据采集", "系统" };
        public static readonly string[] SubGroupOrder = { "通信", "协议", "设备" };
    }
}