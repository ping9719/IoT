using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public class AppInfo
    {
        /// <summary>
        /// 程序名
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// 公司名
        /// </summary>
        public string Company { get; set; }
        /// <summary>
        /// pc用户
        /// </summary>
        public string UserName { get; set; }
        /// <summary>
        /// 版本
        /// </summary>
        public Version Ver { get; set; }
        /// <summary>
        /// 版权
        /// </summary>
        public string Legal { get; set; }
        /// <summary>
        /// 备注（备注里面填写备注厂家，可以进行软件授权等操作）
        /// </summary>
        public string Comments { get; set; }
        /// <summary>
        /// 使用者
        /// </summary>
        public string UserIn { get => string.IsNullOrWhiteSpace(Comments) ? UserName : Comments; }

        public static AppInfo GetAppInfo()
        {
            AppInfo appInfo = new AppInfo();
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                appInfo.Name = assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "";
                appInfo.Company = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "";
                appInfo.UserName = Environment.UserName;
                appInfo.Legal = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? ""; ;
                appInfo.Comments = assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description ?? "";
                appInfo.Ver = assembly.GetName().Version ?? new Version("1.0.0");
            }
            catch (Exception)
            {

            }
            return appInfo;
        }
    }
}
