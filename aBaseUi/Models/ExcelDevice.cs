using MiniExcelLibs.OpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 设备监控
    /// </summary>
    public class ExcelDeviceReadModel
    {
        public string 名称 { get; set; }
        public string 组名 { get; set; }
        public string 类型 { get; set; }
        public string 地址 { get; set; }
        public string 单位 { get; set; }

        public static List<DeviceReadModel> GetDatas(string excelPath, string sheetName = "设备监控")
        {
            return MiniExcelLibs.MiniExcel.Query<ExcelDeviceReadModel>(excelPath, sheetName)
                .Where(o => !string.IsNullOrWhiteSpace(o.名称))
                .Select(o => new DeviceReadModel()
                {
                    Name = o.名称,
                    ExcelTag = o,
                }).ToList();
        }
    }

    /// <summary>
    /// 设备控制
    /// </summary>
    public class ExcelDeviceWriteModel
    {
        public string 名称 { get; set; }
        public string 组名 { get; set; }
        public string 类型 { get; set; }
        public string 读地址 { get; set; }
        public string 写地址 { get; set; }
        public string 控制模式 { get; set; }
        public string 单位 { get; set; }
        public string 可控角色 { get; set; }
        public string[] 可控角色组 { get => 可控角色?.Split(new char[] { ',', '，', ';', '；', }, StringSplitOptions.RemoveEmptyEntries) ?? new string[] { }; }

        public bool IsAuth()
        {
            if (string.IsNullOrWhiteSpace(可控角色))
                return true;
            else if (!LocalStatic.UserInfo.IsLogin || LocalStatic.UserInfo.User == null)
                return false;
            else if (LocalStatic.UserInfo.User.IsAdmin)
                return true;
            else if (LocalStatic.UserInfo.Roles.Select(o => o.Name).Intersect(可控角色组).Any())
                return true;
            else return false;
        }

        public static List<DeviceWriteModel> GetDatas(string excelPath, string sheetName = "设备控制")
        {
            return MiniExcelLibs.MiniExcel.Query<ExcelDeviceWriteModel>(excelPath, sheetName)
                .Where(o => !string.IsNullOrWhiteSpace(o.名称))
                .Select(o => new DeviceWriteModel()
                {
                    Name = o.名称,
                    ExcelTag = o,
                }).ToList();
        }
    }

    /// <summary>
    /// 设备气缸
    /// </summary>
    public class ExcelDeviceUrnModel
    {
        public string 名称 { get; set; }
        public string 组名 { get; set; }
        public string 推地址 { get; set; }
        public string 回地址 { get; set; }
        public string 推到位地址 { get; set; }
        public string 回到位地址 { get; set; }
        public string 控制模式 { get; set; }
        public string 推按钮名 { get; set; }
        public string 回按钮名 { get; set; }
        public string 可控角色 { get; set; }
        public string[] 可控角色组 { get => 可控角色?.Split(new char[] { ',', '，', ';', '；', }, StringSplitOptions.RemoveEmptyEntries) ?? new string[] { }; }

        public bool IsAuth()
        {
            if (string.IsNullOrWhiteSpace(可控角色))
                return true;
            else if (!LocalStatic.UserInfo.IsLogin || LocalStatic.UserInfo.User == null)
                return false;
            else if (LocalStatic.UserInfo.User.IsAdmin)
                return true;
            else if (LocalStatic.UserInfo.Roles.Select(o => o.Name).Intersect(可控角色组).Any())
                return true;
            else return false;
        }
        public static List<DeviceUrnModel> GetDatas(string excelPath, string sheetName = "设备气缸")
        {
            return MiniExcelLibs.MiniExcel.Query<ExcelDeviceUrnModel>(excelPath, sheetName)
                .Where(o => !string.IsNullOrWhiteSpace(o.名称))
                .Select(o => new DeviceUrnModel()
                {
                    Name = o.名称,
                    ExcelTag = o,
                }).ToList();
        }
    }

    /// <summary>
    /// 设备报警
    /// </summary>
    public class ExcelDeviceAlarmModel
    {
        public string 地址 { get; set; }
        public string 类型 { get; set; }
        public string 触发 { get; set; }
        public string 内容前缀 { get; set; }
        public string 报警内容 { get; set; }
        public string 级别 { get; set; }
        public string 解决方式 { get; set; }

        public static List<ExcelDeviceAlarmModel> GetDatas(string excelPath, string sheetName = "设备报警")
        {
            var excelData = MiniExcelLibs.MiniExcel.Query<ExcelDeviceAlarmModel>(excelPath, sheetName, configuration: new OpenXmlConfiguration()
            {
                FillMergedCells = true,
            }).ToList();

            //未合并单元格数据未写自动填充
            string? d1 = excelData.FirstOrDefault()?.地址, d2 = excelData.FirstOrDefault()?.类型;
            //[合并]的特殊处理
            List<ExcelDeviceAlarmModel> hb = new List<ExcelDeviceAlarmModel>();
            foreach (var item in excelData)
            {
                if (string.IsNullOrWhiteSpace(item.地址))
                    item.地址 = d1;
                if (string.IsNullOrWhiteSpace(item.类型))
                    item.类型 = d2;
                d1 = item.地址;
                d2 = item.类型;

                //对[合并]的特殊处理
                if (item.触发 == "[合并]")
                {
                    var datas = item.报警内容.Split(new char[] { ';', '；' }, StringSplitOptions.RemoveEmptyEntries) ?? new string[] { };
                    foreach (var dd in datas)
                    {
                        var data2 = dd?.Split(new char[] { ':', '：' }, StringSplitOptions.RemoveEmptyEntries) ?? new string[] { };
                        if (data2.Length >= 2)
                        {
                            var newItem = new ExcelDeviceAlarmModel()
                            {
                                地址 = item.地址 ?? "",
                                类型 = item.类型 ?? "",
                                触发 = data2[0],
                                报警内容 = item.内容前缀 + data2[1],
                                级别 = item.级别,
                                解决方式 = item.解决方式,
                            };
                            hb.Add(newItem);
                        }
                    }
                }
                else
                {
                    item.报警内容 = string.IsNullOrWhiteSpace(item.报警内容) ? string.Empty : item.内容前缀 + item.报警内容;
                }
            }

            excelData.RemoveAll(o => o.触发 == "[合并]");
            excelData.AddRange(hb);

            return excelData
                 .Where(o => !string.IsNullOrWhiteSpace(o.地址) && !string.IsNullOrWhiteSpace(o.类型) && !string.IsNullOrWhiteSpace(o.触发) && !string.IsNullOrWhiteSpace(o.报警内容))
                 .ToList();
        }

        /// <summary>
        /// 读取设备中的警报
        /// </summary>
        /// <param name="models">从excel中读取到的所有警告</param>
        /// <param name="plc">设备</param>
        public static List<ExcelDeviceAlarmModel> ReadPlcAlarm(List<ExcelDeviceAlarmModel> models, dynamic? plc)
        {
            if (plc == null)
                return new List<ExcelDeviceAlarmModel>();

            Regex regex = new Regex("([<>]=?|=>|=<|==|=|!=|>|<)");
            List<ExcelDeviceAlarmModel> excelErr = new List<ExcelDeviceAlarmModel>();
            foreach (var item in models.GroupBy(o => o.地址))
            {
                var dType = item.First().类型.ToLower();
                var plcInfo = plc?.Read(dType, item.Key);
                object? val = (plcInfo?.IsSucceed ?? false) ? plcInfo?.Value : null;

                if (val == null)
                    continue;

                string vs = val.ToString()!.ToLower();
                var cf = item.Where(o =>
                {
                    var cf = o.触发.Trim().ToLower();
                    var fh = regex.Match(cf).Value;//符号
                    var zi = cf.Substring(cf.IndexOf(fh) + fh.Length);//值
                    if (dType == "bool")
                    {
                        if (string.IsNullOrEmpty(fh) || fh == "=" || fh == "==")
                            return zi == vs;
                        else if (fh == "!=" || fh == "<>")
                            return zi != vs;
                        else
                            return false;
                    }
                    else if (cf.StartsWith("[bit["))
                    {
                        var jw = cf.IndexOf("]]");
                        if (jw < 0)
                            return false;
                        var sy = cf.Substring(5, jw - 5);//索引的值
                        if (int.TryParse(sy, out int syInt))
                        {
                            if (long.TryParse(vs, out long vsLong))//plc读到的
                            {
                                var zi2 = Convert.ToString(vsLong, 2);//plc读到的二进制
                                if (syInt < 0 || syInt >= zi2.Length)
                                    return false;

                                if (int.TryParse(zi2[zi2.Length - 1 - syInt].ToString(), out int aa) && int.TryParse(zi, out int bb))
                                    return Js(fh, aa, bb);
                                else
                                    return false;
                            }
                            else
                                return false;
                        }
                        else
                            return false;
                    }
                    else
                    {
                        decimal aa;
                        decimal bb;
                        var a1 = decimal.TryParse(vs, out aa);
                        var a2 = decimal.TryParse(zi, out bb);
                        if (a1 == false || a2 == false)
                            return false;

                        return Js(fh, aa, bb);
                    }
                });
                if (cf != null && cf.Any())
                    excelErr.AddRange(cf);
            }
            return excelErr;
        }

        private static bool Js(string fh, decimal aa, decimal bb)
        {
            if (string.IsNullOrEmpty(fh) || fh == "=" || fh == "==")
                return aa == bb;
            else if (fh == "!=" || fh == "<>")
                return aa != bb;
            else if (fh == ">")
                return aa > bb;
            else if (fh == "<")
                return aa < bb;
            else if (fh == ">=" || fh == "=>")
                return aa >= bb;
            else if (fh == "<=" || fh == "=<")
                return aa <= bb;
            else
                return aa == bb;
        }
    }

    public class IotDevice
    {
        public static Action<IotDevice> UserChange;

        /// <summary>
        /// 控件名称
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// 控件类型
        /// </summary>
        public string Type { get; set; }
        /// <summary>
        /// 控件值
        /// </summary>
        public object Val { get; set; }
        /// <summary>
        /// 功能
        /// </summary>
        public string Funct { get; set; }
        /// <summary>
        /// 操作方式（点动、切换）
        /// </summary>
        public string Mode { get; set; }
    }
}
