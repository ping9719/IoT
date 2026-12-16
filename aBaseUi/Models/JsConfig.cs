using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// json配置文件
    /// </summary>
    public class JsConfig : JsConfigBase<JsConfig>
    {
        /// <summary>
        /// sql链接字符串
        /// </summary>
        public string Sql { get; set; }
        /// <summary>
        /// api地址
        /// </summary>
        public string Api { get; set; }
        /// <summary>
        /// plc地址
        /// </summary>
        public string Plc { get; set; }
        /// <summary>
        /// 系统配置
        /// </summary>
        public JsSysConfig Sys { get; set; } = new JsSysConfig();
    }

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
        /// 延迟启动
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
        public int SaveDataDay { get; set; } = 1095;
    }
}
