using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// bool → 画刷（true绿/false灰）
    /// </summary>
    public class BoolToBrushConverter : IValueConverter
    {
        public static readonly BoolToBrushConverter Instance = new BoolToBrushConverter();

        public IBrush TrueBrush { get; set; } = new SolidColorBrush(Color.Parse("#22A06B"));
        public IBrush FalseBrush { get; set; } = new SolidColorBrush(Color.Parse("#8A93A4"));

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is true ? TrueBrush : FalseBrush;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// 字符串非空 → true
    /// </summary>
    public class StringNotEmptyConverter : IValueConverter
    {
        public static readonly StringNotEmptyConverter Instance = new StringNotEmptyConverter();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => !string.IsNullOrEmpty(value as string);

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// 质量 → 画刷（Good绿/Bad红）
    /// </summary>
    public class QualityBrushConverter : IValueConverter
    {
        public static readonly QualityBrushConverter Instance = new QualityBrushConverter();

        private static readonly IBrush GoodBrush = new SolidColorBrush(Color.Parse("#22A06B"));
        private static readonly IBrush BadBrush = new SolidColorBrush(Color.Parse("#E5484D"));

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => (value as string) == "Good" ? GoodBrush : BadBrush;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// 统一显示转换：协议/传输/校验/停止位/字节序/告警类型/日志类型等内部 key → 中文/友好名称
    /// </summary>
    public class DisplayConverter : IValueConverter
    {
        public static readonly DisplayConverter Instance = new DisplayConverter();

        private static readonly Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            //传输
            ["tcp"] = "TCP",
            ["udp"] = "UDP",
            ["serial"] = "串口",
            ["serial2"] = "串口2",
            ["hid"] = "USB-HID",
            ["ble"] = "蓝牙 BLE",
            //连接方式
            ["manual"] = "手动",
            ["reconnect"] = "自动重连",
            ["autoopen"] = "自动打开",
            //校验位
            ["None"] = "无校验",
            ["Odd"] = "奇校验",
            ["Even"] = "偶校验",
            ["Mark"] = "Mark",
            ["Space"] = "Space",
            //停止位
            ["One"] = "1 位",
            ["Two"] = "2 位",
            ["OnePointFive"] = "1.5 位",
            //字节序
            ["ABCD"] = "ABCD（大端）",
            ["BADC"] = "BADC（字节交换）",
            ["CDAB"] = "CDAB（字交换）",
            ["DCBA"] = "DCBA（小端）",
            //协议
            ["modbus-tcp"] = "Modbus TCP",
            ["modbus-rtu"] = "Modbus RTU",
            ["modbus-ascii"] = "Modbus ASCII",
            ["modbus-inovance"] = "汇川 ModbusTCP",
            ["s7"] = "西门子 S7",
            ["mc"] = "三菱 MC",
            ["fins"] = "欧姆龙 FINS",
            ["omron-cip"] = "欧姆龙 CIP",
            ["ab-cip"] = "罗克韦尔 AB CIP",
            ["keyence"] = "基恩士 HostLink",
            //PLC 型号
            ["S7_200"] = "S7-200",
            ["S7_200Smart"] = "S7-200 Smart",
            ["S7_300"] = "S7-300",
            ["S7_400"] = "S7-400",
            ["S7_1200"] = "S7-1200",
            ["S7_1500"] = "S7-1500",
            ["A_1E"] = "A-1E",
            ["Qna_3E"] = "QnA-3E",
            //告警规则类型
            ["Compare"] = "阈值比较",
            ["Bit"] = "位判断",
            ["Offline"] = "设备离线",
            //转发类型
            ["Http"] = "HTTP",
            ["Tcp"] = "TCP",
            ["Udp"] = "UDP",
            ["Serial"] = "串口",
            //日志类型
            ["Info"] = "信息",
            ["Warning"] = "警告",
            ["Error"] = "错误",
            ["Acquisition"] = "采集",
            ["Forward"] = "数据转发",
            ["Config"] = "配置",
            ["Dialog"] = "界面交互",
            ["Device"] = "设备通信",
            ["Api"] = "接口",
            ["Notification"] = "通知",
            ["DbInfo"] = "数据库信息",
            ["DbError"] = "数据库错误",
            ["AcquisitionError"] = "采集错误",
            ["ForwardError"] = "转发错误",
        };

        public static string Get(string? key)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;
            return map.TryGetValue(key, out var display) ? Loc.T(display) : key;
        }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var text = value?.ToString();
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            return map.TryGetValue(text, out var display) ? Loc.T(display) : text;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// bool → 是/否（参数为 enable 时显示 启用/停用）
    /// </summary>
    public class BoolTextConverter : IValueConverter
    {
        public static readonly BoolTextConverter Instance = new BoolTextConverter();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var on = value is true;
            if ((parameter as string) == "enable")
                return Loc.T(on ? "启用" : "停用");
            return Loc.T(on ? "是" : "否");
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// bool 取反
    /// </summary>
    public class InvertBoolConverter : IValueConverter
    {
        public static readonly InvertBoolConverter Instance = new InvertBoolConverter();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => !(value is true);

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => !(value is true);
    }

    /// <summary>
    /// 集合为空（或 null）→ true，用于空状态提示
    /// </summary>
    public class IsEmptyConverter : IValueConverter
    {
        public static readonly IsEmptyConverter Instance = new IsEmptyConverter();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null)
                return true;
            if (value is string s)
                return string.IsNullOrEmpty(s);
            if (value is ICollection c)
                return c.Count == 0;
            if (value is IEnumerable e)
            {
                var en = e.GetEnumerator();
                try { return !en.MoveNext(); }
                finally { (en as IDisposable)?.Dispose(); }
            }
            return false;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>
    /// 保留天数下拉项显示：-1 显示“永久”，其余显示“30 天（一月）”
    /// </summary>
    public class RetentionConverter : IValueConverter
    {
        public static readonly RetentionConverter Instance = new RetentionConverter();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is KeyValuePair<int, string> kv)
                return kv.Key < 0 ? Loc.T(kv.Value) : Loc.F("{0} 天（{1}）", kv.Key, Loc.T(kv.Value));
            return value?.ToString() ?? string.Empty;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>
    /// 采集状态文本 → 画刷（运行绿/暂停橙/停止灰）
    /// </summary>
    public class StateBrushConverter : IValueConverter
    {
        public static readonly StateBrushConverter Instance = new StateBrushConverter();

        private static readonly IBrush green = new SolidColorBrush(Color.Parse("#22A06B"));
        private static readonly IBrush orange = new SolidColorBrush(Color.Parse("#E08A00"));
        private static readonly IBrush gray = new SolidColorBrush(Color.Parse("#8A93A4"));
        private static readonly IBrush red = new SolidColorBrush(Color.Parse("#E5484D"));

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var text = value?.ToString() ?? string.Empty;
            if (text.Contains("运行") || text.Contains("Running"))
                return green;
            if (text.Contains("暂停") || text.Contains("重连") || text.Contains("Paused") || text.Contains("Reconnect"))
                return orange;
            if (text.Contains("失败") || text.Contains("错误") || text.Contains("Failed") || text.Contains("Error"))
                return red;
            return gray;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// 连接状态枚举 → 状态画刷
    /// </summary>
    public class ConnectionStateBrushConverter : IValueConverter
    {
        public static readonly ConnectionStateBrushConverter Instance = new ConnectionStateBrushConverter();

        private static readonly IBrush blue = new SolidColorBrush(Color.Parse("#3B7BF0"));
        private static readonly IBrush green = new SolidColorBrush(Color.Parse("#22A06B"));
        private static readonly IBrush orange = new SolidColorBrush(Color.Parse("#E08A00"));
        private static readonly IBrush gray = new SolidColorBrush(Color.Parse("#8A93A4"));

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is ConnectionState state
                ? state switch
                {
                    ConnectionState.Connected => green,
                    ConnectionState.Connecting => blue,
                    ConnectionState.Reconnecting => orange,
                    ConnectionState.WaitingReconnect => orange,
                    _ => gray,
                }
                : gray;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// 告警级别 → 画刷
    /// </summary>
    public class LevelBrushConverter : IValueConverter
    {
        public static readonly LevelBrushConverter Instance = new LevelBrushConverter();

        private static readonly IBrush red = new SolidColorBrush(Color.Parse("#E5484D"));
        private static readonly IBrush orange = new SolidColorBrush(Color.Parse("#E08A00"));
        private static readonly IBrush blue = new SolidColorBrush(Color.Parse("#3B7BF0"));
        private static readonly IBrush gray = new SolidColorBrush(Color.Parse("#8A93A4"));

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return (value as string) switch
            {
                "致命" or "错误" => red,
                "警告" => orange,
                "提示" => blue,
                _ => gray,
            };
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}