using Avalonia.Controls;
using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 权限转换器（转为bool）
    /// </summary>
    public class AuthConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (Design.IsDesignMode)
                return true;

            return IsAuth(parameter);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// 是否有权限
        /// </summary>
        /// <param name="value">认证项</param>
        /// <returns></returns>
        public static bool IsAuth(object value)
        {
            if (value == null)
                return false;
            if (LocalStatic.UserInfo.User != null && LocalStatic.UserInfo.User.IsAdmin)
                return true;

            if (LocalStatic.UserInfo.User == null)
                return false;
            if (LocalStatic.UserInfo.Roles == null || !LocalStatic.UserInfo.Roles.Any())
                return false;
            if (LocalStatic.UserInfo.Auths == null || !LocalStatic.UserInfo.Auths.Any())
                return false;

            return LocalStatic.UserInfo.Auths.Any(o => o.AuthId == (int)value);
        }
    }
}
