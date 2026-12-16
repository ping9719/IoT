using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx.Converter
{
    /// <summary>
    /// 版本字符串转换器
    /// </summary>
    public class Version2StrConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is Version b ? (int.TryParse(parameter?.ToString() ?? "", out int p) ? b.ToString(p) : b.ToString()) : value;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string b ? Version.Parse(b) : value;
        }
    }
}
