using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 软件授权
    /// </summary>
    public class SoftAuthorize
    {
        public SoftAuthorize(bool isActive)
        {
            IsActive = isActive;
        }

        /// <summary>
        /// 是否激活授权功能
        /// </summary>
        public bool IsActive { get; set; }
        /// <summary>
        /// 文件存储的路径
        /// </summary>
        public string? FileSavePath { get; set; }
        /// <summary>
        /// 注册表秘钥
        /// </summary>
        public string? RegistryPass { get; set; }
        /// <summary>
        /// ID码（可以是机器码或用户企业等组合）
        /// </summary>
        public string[]? IdCodes { get; set; }
        /// <summary>
        /// 提醒次数或者天数（默认15）
        /// </summary>
        public int WarnNum { get; set; } = 15;

        /// <summary>
        /// 获取ID码
        /// </summary>
        /// <returns></returns>
        public string GetIdCode()
        {
            return Cryptography.MD5Hash(string.Join(",", IdCodes));
        }

        /// <summary>
        /// 获取ID码
        /// </summary>
        /// <returns></returns>
        public static string GetIdCode(string[] IdCodes)
        {
            return Cryptography.MD5Hash(string.Join(",", IdCodes));
        }

        /// <summary>
        /// 得到授权秘钥
        /// </summary>
        /// <param name="Type">授权方式</param>
        /// <param name="Num">次数或者剩余天数</param>
        /// <param name="Date">到期时间</param>
        /// <param name="MaxVer">允许最大版本</param>
        /// <param name="func">加密方式</param>
        /// <returns></returns>
        public static string GetCode(string idCode, SoftAuthorizeType Type, int Num, DateTime Date, Version MaxVer, Func<string, string> func)
        {
            //0用户 1方式 2生成时间 3随机数 4信息
            string[] ma = new string[5] { "", "", "", "", "" };
            ma[0] = idCode;
            ma[1] = ((int)Type).ToString();
            ma[2] = DateTime.Now.Date.ToString("yyyyMMdd");
            ma[3] = new Random(Guid.NewGuid().GetHashCode()).Next(999999).ToString();
            if (Type == SoftAuthorizeType.永久授权)
                ma[4] = "0";
            else if (Type == SoftAuthorizeType.按次授权)
                ma[4] = Num.ToString();
            else if (Type == SoftAuthorizeType.按使用天数授权)
                ma[4] = Num.ToString();
            else if (Type == SoftAuthorizeType.倒计时授权)
                ma[4] = Date.ToString("yyyyMMdd");
            else if (Type == SoftAuthorizeType.按软件版本授权)
                ma[4] = MaxVer.ToString(3);

            return func.Invoke(string.Join(",", ma));
        }

        /// <summary>
        /// 保存授权秘钥
        /// </summary>
        /// <param name="code"></param>
        public void SaveCode(string code, Func<string, string> func)
        {
            string[] ma = func.Invoke(code).Split(',');
            var scsj = DateTime.ParseExact(ma[2], "yyyyMMdd", CultureInfo.InvariantCulture);
            if (scsj.Date > DateTime.Now.Date)
                throw new Exception("本地时间不是正确的北京时间，请先校对。");

            var Type = (SoftAuthorizeType)Convert.ToInt32(ma[1]);
            File.WriteAllBytes(FileSavePath, Convert.FromBase64String(code));

            if (RegistryPass == null)
                throw new Exception("缺少注册表密码");

            var userin = GetIdCode();
            if (Type == SoftAuthorizeType.永久授权)
                PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt("0", RegistryPass));
            else if (Type == SoftAuthorizeType.按次授权)
                PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt("0", RegistryPass));//次数
            else if (Type == SoftAuthorizeType.按使用天数授权)
                PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt($"{DateTime.Now.ToString("yyyyMMdd")},0", RegistryPass));//最新时间,使用天数
            else if (Type == SoftAuthorizeType.倒计时授权)
                PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt($"{DateTime.Now.ToString("yyyyMMdd")},0", RegistryPass));//当前时间,使用天数
            else if (Type == SoftAuthorizeType.按软件版本授权)
                PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt("0.0.0", RegistryPass));
        }

        /// <summary>
        /// 验证授权秘钥
        /// </summary>
        /// <param name="func">解密方式</param>
        /// <param name="isMain">是否为启动软件</param>
        /// <returns></returns>
        public bool VerifyCode(Func<string, string> func, bool isMain, Version appVer)
        {
            try
            {
                if (!IsActive)
                    return true;

                if (!File.Exists(FileSavePath))
                    return false;

                var code = Convert.ToBase64String(File.ReadAllBytes(FileSavePath));
                code = func.Invoke(code);
                string[] ma = code.Split(',');
                if (ma.Length < 3)
                    return false;

                var userin = GetIdCode();
                if (ma[0] != userin)
                    return false;
                var type = (SoftAuthorizeType)Convert.ToInt32(ma[1]);
                if (type == SoftAuthorizeType.永久授权)
                    return true;
                else if (type == SoftAuthorizeType.按软件版本授权)
                {
                    return appVer <= Version.Parse(ma[4]);
                }
                //需要注册表再次验证
                else
                {
                    var mw = ma[4];
                    var zcb = PlatformComp.GetCurrentUser(userin)?.ToString();
                    if (string.IsNullOrEmpty(mw) || string.IsNullOrEmpty(zcb))
                        return false;
                    if (RegistryPass == null || zcb == null)
                        return false;

                    zcb = Cryptography.DESDecrypt(zcb, RegistryPass);

                    if (type == SoftAuthorizeType.按次授权)
                    {
                        var val1 = Convert.ToInt32(mw);
                        var val2 = Convert.ToInt32(zcb);
                        if (isMain)
                        {
                            val2++;
                            PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt($"{val2}", RegistryPass));
                        }
                        return val1 >= val2;
                    }
                    else if (type == SoftAuthorizeType.按使用天数授权)
                    {
                        var val1 = Convert.ToInt32(mw);
                        var val2 = DateTime.ParseExact(zcb.Split(',')[0], "yyyyMMdd", CultureInfo.InvariantCulture);
                        var val3 = Convert.ToInt32(zcb.Split(',')[1]);

                        if (DateTime.Now.Date != val2.Date)
                        {
                            val3++;
                            PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt($"{DateTime.Now.ToString("yyyyMMdd")},{val3}", RegistryPass));
                        }
                        return val1 >= val3;
                    }
                    else if (type == SoftAuthorizeType.倒计时授权)
                    {
                        var scsj = DateTime.ParseExact(ma[2], "yyyyMMdd", CultureInfo.InvariantCulture);//生成时间
                        var daoqsj = DateTime.ParseExact(mw, "yyyyMMdd", CultureInfo.InvariantCulture);//到期时间
                        var mbtianshu = (daoqsj - scsj).TotalDays;//最大天数

                        var danqsj = DateTime.ParseExact(zcb.Split(',')[0], "yyyyMMdd", CultureInfo.InvariantCulture);//当前时间
                        var ts = Convert.ToInt32(zcb.Split(',')[1]); //使用天数
                        var syts = mbtianshu - ts < 0 ? 0 : mbtianshu - ts;//最大天数（可用）

                        bool isUp = false;
                        if (DateTime.Now.Date > danqsj)
                        {
                            danqsj = DateTime.Now.Date;
                            ts++;
                            isUp = true;
                        }
                        //非正常时间
                        if (isMain && DateTime.Now.Date < danqsj)
                        {
                            ts++;
                            isUp = true;
                        }
                        if (isUp)
                        {
                            PlatformComp.SetCurrentUser(userin, Cryptography.DESEncrypt($"{danqsj.ToString("yyyyMMdd")},{ts}", RegistryPass));
                        }
                        return danqsj <= daoqsj && ts <= syts;
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 得到临期提示
        /// </summary>
        /// <param name="func"></param>
        /// <returns>1是否临期 2临期次/天 3建议提示文本</returns>
        public Tuple<bool, int, string> GetDueText(Func<string, string> func)
        {
            try
            {
                if (!IsActive)
                    return Tuple.Create(false, 0, "");

                if (!File.Exists(FileSavePath))
                    return Tuple.Create(false, 0, "");

                var code = Convert.ToBase64String(File.ReadAllBytes(FileSavePath));
                code = func.Invoke(code);
                string[] ma = code.Split(',');
                if (ma.Length < 3)
                    return Tuple.Create(false, 0, "");

                var userin = GetIdCode();
                if (ma[0] != userin)
                    return Tuple.Create(false, 0, "");
                var type = (SoftAuthorizeType)Convert.ToInt32(ma[1]);
                if (type == SoftAuthorizeType.永久授权 || type == SoftAuthorizeType.按软件版本授权)
                    return Tuple.Create(false, 0, "");
                //需要注册表再次验证
                else
                {
                    var mw = ma[4];
                    var zcb = PlatformComp.GetCurrentUser(userin)?.ToString();
                    if (string.IsNullOrEmpty(mw) || string.IsNullOrEmpty(zcb))
                        return Tuple.Create(false, 0, "");
                    if (RegistryPass == null || zcb == null)
                        return Tuple.Create(false, 0, "");

                    zcb = Cryptography.DESDecrypt(zcb, RegistryPass);

                    if (type == SoftAuthorizeType.按次授权)
                    {
                        var val1 = Convert.ToInt32(mw);
                        var val2 = Convert.ToInt32(zcb);

                        var sy = val1 - val2 <= 0 ? 0 : val1 - val2;
                        return sy <= WarnNum ? Tuple.Create(true, sy, $"还剩余{sy}次。") : Tuple.Create(false, sy, $"还剩余{sy}次。");
                    }
                    else if (type == SoftAuthorizeType.按使用天数授权)
                    {
                        var val1 = Convert.ToInt32(mw);
                        var val2 = DateTime.ParseExact(zcb.Split(',')[0], "yyyyMMdd", CultureInfo.InvariantCulture);
                        var val3 = Convert.ToInt32(zcb.Split(',')[1]);

                        var sy = val1 - val3 <= 0 ? 0 : val1 - val3;
                        return sy <= WarnNum ? Tuple.Create(true, sy, $"还剩余{sy}整天。") : Tuple.Create(false, sy, $"还剩余{sy}整天。");
                    }
                    else if (type == SoftAuthorizeType.倒计时授权)
                    {
                        var scsj = DateTime.ParseExact(ma[2], "yyyyMMdd", CultureInfo.InvariantCulture);//生成时间
                        var daoqsj = DateTime.ParseExact(mw, "yyyyMMdd", CultureInfo.InvariantCulture);//到期时间
                        var mbtianshu = (daoqsj - scsj).TotalDays;//最大天数

                        var danqsj = DateTime.ParseExact(zcb.Split(',')[0], "yyyyMMdd", CultureInfo.InvariantCulture);//当前时间
                        var ts = Convert.ToInt32(zcb.Split(',')[1]); //使用天数
                        var syts = mbtianshu - ts < 0 ? 0 : mbtianshu - ts;//最大天数（可用）

                        var sy = (daoqsj - danqsj).TotalDays <= 0 || syts - ts <= 0 ? 0 : (int)Math.Min((daoqsj - danqsj).TotalDays, syts - ts);
                        return sy <= WarnNum ? Tuple.Create(true, sy, $"还剩余{sy}天。") : Tuple.Create(false, sy, $"还剩余{sy}天。");
                    }
                }
                return Tuple.Create(false, 0, "");
            }
            catch (Exception)
            {
                return Tuple.Create(false, 0, "");
            }
        }
    }
    public enum SoftAuthorizeType
    {
        /// <summary>
        /// 永久可以使用
        /// </summary>
        永久授权 = 1,
        /// <summary>
        /// 每次打开软件算一次
        /// </summary>
        按次授权,
        /// <summary>
        /// 每天打开软件算一次
        /// </summary>
        按使用天数授权,
        /// <summary>
        /// 到期时间到了就停止授权
        /// </summary>
        倒计时授权,
        /// <summary>
        /// 指定一个最大可授权版本
        /// </summary>
        按软件版本授权,
    }
}
