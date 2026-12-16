using Avalonia.Data.Converters;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx.Converter
{
    /// <summary>
    /// 集合按逗号分隔为字符串
    /// </summary>
    public class List2StrConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is IEnumerable b ? string.Join(parameter?.ToString() ?? ",", b) : value;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
            //return value is string b ? b.Split(parameter?.ToString() ?? ",") : value;
        }
    }
}
