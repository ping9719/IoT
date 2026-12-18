using System.Collections.Generic;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// json配置文件（应用级配置 + 临时小参数。业务数据一律存 SQLite）
    /// </summary>
    public class JsConfig : JsConfigBase<JsConfig>
    {
        /// <summary>
        /// 系统配置
        /// </summary>
        public JsSysConfig Sys { get; set; } = new JsSysConfig();

        /// <summary>
        /// 界面与临时小参数
        /// </summary>
        public JsUiConfig Ui { get; set; } = new JsUiConfig();
    }

    /// <summary>
    /// 系统配置
    /// </summary>
    public class JsSysConfig
    {
        /// <summary>
        /// 是否保存登录历史
        /// </summary>
        public bool IsSaveLogin { get; set; } = true;
        /// <summary>
        /// 登录历史
        /// </summary>
        public List<string> SaveLogin { get; set; } = new List<string>();
        /// <summary>
        /// 登录历史数量
        /// </summary>
        public int SaveLoginCount { get; set; } = 5;
        /// <summary>
        /// 开机启动
        /// </summary>
        public bool Powerboot { get; set; } = false;
        /// <summary>
        /// 延迟启动（秒）
        /// </summary>
        public int PowerbootDelay { get; set; } = 0;
        /// <summary>
        /// 启动全屏
        /// </summary>
        public bool StartupFull { get; set; } = false;
        /// <summary>
        /// 使用触摸屏
        /// </summary>
        public bool IsTouch { get; set; } = false;
        /// <summary>
        /// 日志保存天数
        /// </summary>
        public int SaveLogDay { get; set; } = 30;
        /// <summary>
        /// 记录保存天数
        /// </summary>
        public int SaveDataDay { get; set; } = 365;
        /// <summary>
        /// 历史数据批量写入间隔（毫秒）
        /// </summary>
        public int HistoryFlushMs { get; set; } = 1000;
        /// <summary>
        /// 实时界面刷新间隔（毫秒）
        /// </summary>
        public int UiRefreshMs { get; set; } = 500;
        /// <summary>
        /// 是否允许同一工具打开多个标签页（默认不允许多开）
        /// </summary>
        public bool AllowMultiOpen { get; set; } = false;
        /// <summary>
        /// 是否记住左侧工具树一级分组的展开/折叠状态
        /// </summary>
        public bool RememberGroupExpand { get; set; } = true;
    }

    /// <summary>
    /// 界面与临时小参数（记住用户上次的选择等）
    /// </summary>
    public class JsUiConfig
    {
        /// <summary>
        /// 上次登录的用户名（空则默认超级管理员）
        /// </summary>
        public string LastUser { get; set; } = string.Empty;
        /// <summary>
        /// 上次打开的工具（按顺序）
        /// </summary>
        public List<string> OpenTools { get; set; } = new List<string>();
        /// <summary>
        /// 上次激活的工具
        /// </summary>
        public string ActiveTool { get; set; } = string.Empty;
        /// <summary>
        /// 是否显示左侧工具树
        /// </summary>
        public bool ShowToolTree { get; set; } = true;
        /// <summary>
        /// 外观主题：auto（自动/跟随系统）/ light（浅色）/ dark（暗色）
        /// </summary>
        public string ThemeMode { get; set; } = "auto";
        /// <summary>
        /// 界面语言：zh（中文）/ en（English）
        /// </summary>
        public string Language { get; set; } = "zh";
        /// <summary>
        /// 各调试页上次使用的连接参数（工具Key -> DeviceConfig 的 json）
        /// </summary>
        public Dictionary<string, string> LastDebugParams { get; set; } = new Dictionary<string, string>();
        /// <summary>
        /// 左侧工具树处于折叠状态的一级分组（GroupSource 键）
        /// </summary>
        public List<string> CollapsedToolGroups { get; set; } = new List<string>();
        /// <summary>
        /// 各页面临时小参数（如筛选条件、列宽等，Key -> 值）
        /// </summary>
        public Dictionary<string, string> Memo { get; set; } = new Dictionary<string, string>();
    }
}