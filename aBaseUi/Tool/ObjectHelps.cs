using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public static class ObjectHelps
    {
        /// <summary>
        /// 深拷贝
        /// </summary>
        public static T? DeepCopy<T>(this object? obj) 
            => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(obj, JsonOption.Options), JsonOption.Options);

        /// <summary>
        /// 深拷贝
        /// </summary>
        public static T? DeepCopy<T>(this T? obj)
            => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(obj, JsonOption.Options), JsonOption.Options);
    }
}
