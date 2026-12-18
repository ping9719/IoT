using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 统一读写控件的视图模型（协议调试共用）
    /// </summary>
    public partial class ReadWriteViewModel : ViewModelBase
    {
        public DeviceSession Session { get; set; }
        public string LogToken { get; set; } = string.Empty;

        /// <summary>
        /// 是否检查“调试写入”权限（采集页有自己的权限门）
        /// </summary>
        public bool CheckWriteAuth { get; set; } = true;

        /// <summary>
        /// 地址示例说明
        /// </summary>
        [ObservableProperty]
        public partial string AddressHelp { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Address { get; set; } = "100";

        [ObservableProperty]
        public partial string DataType { get; set; } = "int16";

        [ObservableProperty]
        public partial int Count { get; set; } = 1;

        [ObservableProperty]
        public partial string ValueText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial int PeriodMs { get; set; } = 1000;

        [ObservableProperty]
        public partial bool IsPeriodic { get; set; }

        [ObservableProperty]
        public partial bool IsBusy { get; set; }

        [ObservableProperty]
        public partial string ResultText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string RequestHex { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ResponseHex { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ElapsedText { get; set; } = string.Empty;

        public List<string> DataTypeItems { get; } = new List<string>
        {
            "bool","byte","int16","uint16","int32","uint32","int64","uint64","float","double","string","string2","datetime"
        };

        private CancellationTokenSource periodCts;

        public void Log(string text)
        {
            if (!string.IsNullOrEmpty(LogToken))
                TextBoxLog.AddLog(text, LogToken, tag: LogsType.Device);
        }

        private bool EnsureData()
        {
            if (Session?.Data == null)
            {
                WindowNotification.Info(Loc.T("请先连接设备。"));
                return false;
            }
            return true;
        }

        /// <summary>
        /// 读取（Count>1为批量）
        /// </summary>
        public async Task ReadAsync()
        {
            if (!EnsureData() || IsBusy)
                return;
            IsBusy = true;
            try
            {
                var addr = Address?.Trim() ?? "";
                var type = DataType;
                var count = Math.Max(1, Count);
                IoTResult result;
                string text;

                if (type == "string2")
                {
                    var r = await Task.Run(() => Session.Data.ReadString(addr, count, Encoding.UTF8));
                    result = r;
                    text = r.IsSucceed ? r.Value : r.ErrorText;
                }
                else if (count > 1)
                {
                    var r = await Task.Run(() => Session.Data.Read(type, addr, count));
                    result = r;
                    text = r.IsSucceed ? string.Join(", ", r.Value ?? Enumerable.Empty<object>()) : r.ErrorText;
                }
                else
                {
                    var r = await Task.Run(() => Session.Data.Read(type, addr));
                    result = r;
                    text = r.IsSucceed ? r.Value?.ToString() ?? "" : r.ErrorText;
                }

                ShowResult(result, text);
                Log($"读[{type}][{addr}]x{count} => {text}");
            }
            catch (Exception ex)
            {
                ResultText = ex.Message;
                Log(Loc.T("读异常：") + ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 写入（值含逗号为批量）
        /// </summary>
        public async Task WriteAsync()
        {
            if (!EnsureData() || IsBusy)
                return;
            if (CheckWriteAuth && !AuthConverter.IsAuth((int)AuthEnum.调试写入))
            {
                WindowNotification.Warning(Loc.T("你没有写入权限，请联系管理员。"));
                return;
            }

            IsBusy = true;
            try
            {
                var addr = Address?.Trim() ?? "";
                var type = DataType;
                var val = ValueText ?? "";
                IoTResult result;

                if (type == "string2")
                {
                    result = await Task.Run(() => Session.Data.WriteString(addr, val, Math.Max(0, Count), Encoding.UTF8));
                }
                else if (val.Contains(',') || val.Contains('，'))
                {
                    var parts = val.Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries);
                    var objs = parts.Select(o => ParseValue(type, o.Trim())).ToArray();
                    result = await Task.Run(() => Session.Data.Write(type, addr, objs));
                }
                else
                {
                    var obj = ParseValue(type, val.Trim());
                    result = await Task.Run(() => Session.Data.Write(type, addr, obj));
                }

                ShowResult(result, result.IsSucceed ? Loc.T("写入成功") : result.ErrorText);
                Log($"写[{type}][{addr}] <= {val} => {(result.IsSucceed ? Loc.T("成功") : result.ErrorText)}");
            }
            catch (Exception ex)
            {
                ResultText = ex.Message;
                Log(Loc.T("写异常：") + ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ShowResult(IoTResult result, string text)
        {
            ResultText = text;
            RequestHex = result.RequestHexText;
            ResponseHex = result.ResponseHexText;
            ElapsedText = result.TimeConsuming.HasValue ? $"{result.TimeConsuming.Value.TotalMilliseconds:F1} ms" : "";
        }

        /// <summary>
        /// 开始定时读取（IsPeriodic 已由绑定置为 true）
        /// </summary>
        public void StartPeriodic()
        {
            if (!EnsureData())
            {
                IsPeriodic = false;
                return;
            }

            periodCts?.Cancel();
            periodCts = new CancellationTokenSource();
            var token = periodCts.Token;
            IsPeriodic = true;
            Log($"开始定时读取，周期{PeriodMs}ms。");
            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        await ReadAsync();
                    }
                    catch { }
                    try { await Task.Delay(Math.Max(50, PeriodMs), token); }
                    catch (OperationCanceledException) { break; }
                }
            }, token);
        }

        public void StopPeriodic()
        {
            periodCts?.Cancel();
            periodCts = null;
            IsPeriodic = false;
        }

        /// <summary>
        /// 解析输入值
        /// </summary>
        public static object ParseValue(string type, string text)
        {
            switch (type.ToLower())
            {
                case "bool":
                    if (bool.TryParse(text, out var b)) return b;
                    if (text == "1") return true;
                    if (text == "0") return false;
                    throw new FormatException($"无法解析bool值[{text}]，可用 true/false/1/0");
                case "byte": return byte.Parse(text, CultureInfo.InvariantCulture);
                case "int16": return short.Parse(text, CultureInfo.InvariantCulture);
                case "uint16": return ushort.Parse(text, CultureInfo.InvariantCulture);
                case "int32": return int.Parse(text, CultureInfo.InvariantCulture);
                case "uint32": return uint.Parse(text, CultureInfo.InvariantCulture);
                case "int64": return long.Parse(text, CultureInfo.InvariantCulture);
                case "uint64": return ulong.Parse(text, CultureInfo.InvariantCulture);
                case "float": return float.Parse(text, CultureInfo.InvariantCulture);
                case "double": return double.Parse(text, CultureInfo.InvariantCulture);
                case "string":
                case "string2":
                    return text;
                case "datetime":
                    if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out var dt))
                        return dt;
                    if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out dt))
                        return dt;
                    throw new FormatException($"无法解析DateTime值[{text}]，可用 yyyy-MM-dd HH:mm:ss");
                default: throw new NotSupportedException($"不支持的类型[{type}]");
            }
        }
    }
}
