using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 本地全局静态
    /// </summary>
    public static class LocalStatic
    {
        /// <summary>
        /// 第一次使用前初始化
        /// </summary>
        static LocalStatic()
        {
            AppInfo = AppInfo.GetAppInfo();
            UserInfo = new UserInfo();
            WarnInfo = new WarnInfoContainer();
            SoftAuthorize = new SoftAuthorize(false)//true 启用
            {
                FileSavePath = Path.Combine(DataDir, "softauthorize"),
                RegistryPass = AppInfo.Name,
                IdCodes = new string[] { AppInfo.Name, AppInfo.UserIn },
            };
        }

        #region 系统
        /// <summary>
        /// 授权秘钥
        /// </summary>
        public const string SoftAuthorizeKey = "B218B3A20B2D9D87D557E11B589BD3A5FD8D14089A73CA67F554FDD2EACDAD6660D93113E844D074F02B729460B6DBE808D7869297A3764E9E248FD1D59D8875F8B8376B2682267CF32B80DD12231B5EFC43F87426958DBA735C3208C0B932321840EF9A6F9EDAFC73D8537A7DADCD4837F8340126CDCD1F6A25D7F5AAB571AA1A53552EF5EB5BE012D797DB7610B1F1E1CE6AC1AEDA3688F4D508899013578708FAF0C2C67FDFEC763DFAA030F789A19CA3BCB9E72BE1503DF99C416B390793CDD6B0F6CD7F6CAB021F9AEBA029CEED34A1368F8D59DAAED51C2668FFA72E405532B1123EF9C47F44FFA07082AD689AF6FC448E972250678170AD64B8FB478C13E67CD4E521691C540300D4BA1A67CC11D409E3B9C521FB988A504BA079805222C433B0129398617B42116EE7C0F3952FE94BF1422198B252364FFF364B89D96165B83BED6F6389600B2F4A8558F9F99D406ED4B87C0C371E9EFCE98914A87332801FEF18A268A88FC9B6BB3BF56ADE6429911A7A10D283626258F935134382201257BF8CDA0988A454A271BA1C900DADC98699EA4B2F412894694E1DE911CD1BF375634E1931D25B75BB352DB2D7AD08BF3FEC4E10479B1C2B1303C9AE7C609C125BA3C98553DA4CEE035B6C153A486A74BCE18FBDB67C17CB4D0EA534A1F7EF1ECF6970533AFB0D3FD234EC324E794CF973DE8FB2B597FA1FBDE94EAE251E5D64C1AC97E6B93DF6786D4535799DC5A349FA6081F07543548AB904E316F7865F5764C1A34DD3AA5DDAD302183CF11216CE1058688CB6FC8D752A958ED137B82E7586671E36BB0C4B51996C5983B7A6398AF3C7388623267A5E4B5F8FE8A99DED4363096E8867A42F83C866C559CB5DBCFC1FFA4DD686DE53B2820AA7F1DB8312BD3D689B40411200B9F9400FC9DAD888C8CEDF6B9CA9AF4661ED3C53E87430C38B190C444917B3B3C8960FB1C788F2B751013212475C545317DB6BCBC160E53BFA39C15583BEDF7C97A17B82563AFC46F56A6850732023ABA41EF4058DB30CE7938288DE0A791E387B9AA75862533F2497CB562E409DC152D397366D41F4369D51795012110D9C45A60F24FB5DAAC310E33EB094ECFA192D0E9468A2927607D0CF86778E6B82353DC33C7FAF8FD70B4096DDEA79C177A49F79A505AF74667A8D1F413C630E4FB29BD6F8DFF3DBB01D00EAFB4B77346FC3F81498834260D474E657B22945F7E21D497F1DC85558BEA2E161BECB39C131E10F814A95442DD151ACFC59F2CA52FDA1DE9DBCDD9822979AF9F9EF4E7ECB9B25";
        /// <summary>
        /// 应用信息
        /// </summary>
        public static readonly AppInfo AppInfo;
        /// <summary>
        /// 登录用户信息
        /// </summary>
        public static readonly UserInfo UserInfo;
        /// <summary>
        /// 警告、错误等信息
        /// </summary>
        public static readonly WarnInfoContainer WarnInfo;
        /// <summary>
        /// 软件授权信息
        /// </summary>
        public static readonly SoftAuthorize SoftAuthorize;
        #endregion

        #region 文件夹与路径
        /// <summary>
        /// 程序运行名称（BaseUi.exe）
        /// </summary>
        public static readonly string AppName = Path.GetFileName(Environment.ProcessPath) ?? string.Empty;
        /// <summary>
        /// 程序运行目录
        /// </summary>
        public static readonly string AppDir = Path.GetDirectoryName(Environment.ProcessPath) ?? string.Empty;

        /// <summary>
        /// 数据目录
        /// </summary>
        public static readonly string DataDir = Path.Combine(AppDir, "data");
        /// <summary>
        /// 配置目录
        /// </summary>
        public static readonly string ConfigDir = Path.Combine(DataDir, "config");
        /// <summary>
        /// 数据库目录
        /// </summary>
        public static readonly string DbDir = Path.Combine(DataDir, "db");
        /// <summary>
        /// 日志目录
        /// </summary>
        public static readonly string LogDir = Path.Combine(AppDir, "logs");

        /// <summary>
        /// 运行主程序
        /// </summary>
        public static readonly string AppPath = Environment.ProcessPath ?? "";
        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static readonly string ConfigPath = Path.Combine(ConfigDir, "jsconfig.json");
        /// <summary>
        /// 设备手动点位文档路径
        /// </summary>
        public static readonly string PlcDotPath = Path.Combine(DataDir, "设备手动点位.xlsx");
        /// <summary>
        /// 帮助文档路径
        /// </summary>
        public static readonly string DocPath = Path.Combine(DataDir, "操作说明书.docx");
        #endregion

        #region 配置
        /// <summary>
        /// 配置信息
        /// </summary>
        public static JsConfig Config => JsConfig.Ini(ConfigPath);
        #endregion

        public static dynamic Plc;//请将类型改为“IClientData”
    }
}
