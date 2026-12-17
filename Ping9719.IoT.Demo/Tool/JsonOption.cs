using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// json转换的选项
    /// </summary>
    public class JsonOption
    {
        /// <summary>
        /// 选项
        /// </summary>
        public static readonly JsonSerializerOptions Options;

        static JsonOption()
        {
            Options = NewOptions();
        }

        /// <summary>
        /// 创建新的选项，可以根据需要进行修改
        /// </summary>
        /// <returns></returns>
        public static JsonSerializerOptions NewOptions()
        {
            JsonSerializerOptions Options = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,//解决中文转义问题
                WriteIndented = false,//格式化输出
                DefaultIgnoreCondition = JsonIgnoreCondition.Never,//不忽略null值
                PropertyNamingPolicy = null,//属性命名策略，保持原样
                PropertyNameCaseInsensitive = true,//忽略属性名称大小写

                NumberHandling = JsonNumberHandling.AllowReadingFromString,//允许将字符串 "123" 反序列化为 int 类型
                ReadCommentHandling = JsonCommentHandling.Skip,//跳过注释
                AllowTrailingCommas = true,//允许结尾多余的逗号
            };
            Options.Converters.Add(new JsonDateTimeConverter());
            return Options;
        }

        /// <summary>
        /// json时间转换器
        /// </summary>
        public class JsonDateTimeConverter : JsonConverter<DateTime?>
        {
            private const string Format = "yyyy-MM-dd HH:mm:ss";
            public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (string.IsNullOrWhiteSpace(reader.GetString()))
                    return null;

                return DateTime.ParseExact(reader.GetString(), Format, CultureInfo.InvariantCulture);
            }

            public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
            {
                writer.WriteStringValue(value?.ToString(Format) ?? null);
            }

        }

    }
}
