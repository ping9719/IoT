using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace Ping9719.IoT.Common
{
    /// <summary>
    /// json解析
    /// 优先级：用户设置的 DeserializeFunc/SerializeFunc → System.Text.Json → Newtonsoft.Json → DataContractJsonSerializer
    /// </summary>
    public class JsonParse
    {
        /// <summary>
        /// 将字符串解析为json对象的函数
        /// </summary>
        public static Func<string, object> DeserializeFunc = null;
        /// <summary>
        /// 将对象解析为json字符串的函数
        /// </summary>
        public static Func<object, string> SerializeFunc = null;

        /// <summary>
        /// 将字符串解析为json对象
        /// </summary>
        public static T DeserializeObject<T>(string json)
        {
            if (DeserializeFunc != null)
                return (T)DeserializeFunc.Invoke(json);

            return (T)JsonImpl.Deserialize(json, typeof(T));
        }

        /// <summary>
        /// 将对象解析为json字符串
        /// </summary>
        public static string SerializeObject(object obj)
        {
            if (SerializeFunc != null)
                return SerializeFunc.Invoke(obj);

            return JsonImpl.Serialize(obj);
        }

        private static class JsonImpl
        {
            private static readonly MethodInfo stjDeserializeMethod;
            private static readonly MethodInfo stjSerializeMethod;
            private static readonly object stjOptions;

            private static readonly MethodInfo newtonsoftDeserializeMethod;
            private static readonly MethodInfo newtonsoftSerializeMethod;

            static JsonImpl()
            {
                //1. System.Text.Json
                try
                {
                    Type serializerType = Type.GetType("System.Text.Json.JsonSerializer, System.Text.Json", false);
                    Type optionsType = Type.GetType("System.Text.Json.JsonSerializerOptions, System.Text.Json", false);
                    if (serializerType != null && optionsType != null)
                    {
                        var deserialize = serializerType.GetMethod("Deserialize", new[] { typeof(string), typeof(Type), optionsType });
                        var serialize = serializerType.GetMethod("Serialize", new[] { typeof(object), typeof(Type), optionsType });
                        if (deserialize != null && serialize != null)
                        {
                            stjDeserializeMethod = deserialize;
                            stjSerializeMethod = serialize;
                            stjOptions = CreateStjOptions(optionsType);
                        }
                    }
                }
                catch
                {
                    stjDeserializeMethod = null;
                    stjSerializeMethod = null;
                    stjOptions = null;
                }

                //2. Newtonsoft.Json
                if (stjDeserializeMethod == null || stjSerializeMethod == null)
                {
                    try
                    {
                        Type jsonConvertType = Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json", false);
                        if (jsonConvertType != null)
                        {
                            newtonsoftDeserializeMethod = jsonConvertType.GetMethod("DeserializeObject", new[] { typeof(string), typeof(Type) });
                            newtonsoftSerializeMethod = jsonConvertType.GetMethod("SerializeObject", new[] { typeof(object) });
                        }
                    }
                    catch
                    {
                        newtonsoftDeserializeMethod = null;
                        newtonsoftSerializeMethod = null;
                    }
                }
            }

            public static object Deserialize(string json, Type type)
            {
                //System.Text.Json
                if (stjDeserializeMethod != null)
                    return stjDeserializeMethod.Invoke(null, new object[] { json, type, stjOptions });

                //Newtonsoft.Json
                if (newtonsoftDeserializeMethod != null)
                    return newtonsoftDeserializeMethod.Invoke(null, new object[] { json, type });

                //System.Runtime.Serialization.Json
                var serializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(type);
                using (Stream readStream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    return serializer.ReadObject(readStream);
                }
            }

            public static string Serialize(object obj)
            {
                //System.Text.Json
                if (stjSerializeMethod != null)
                    return (string)stjSerializeMethod.Invoke(null, new object[] { obj, obj?.GetType() ?? typeof(object), stjOptions });

                //Newtonsoft.Json
                if (newtonsoftSerializeMethod != null)
                    return (string)newtonsoftSerializeMethod.Invoke(null, new object[] { obj });

                //System.Runtime.Serialization.Json
                var serializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(obj.GetType());
                using (MemoryStream stream = new MemoryStream())
                {
                    serializer.WriteObject(stream, obj);
                    return Encoding.UTF8.GetString(stream.ToArray());
                }
            }

            private static object CreateStjOptions(Type optionsType)
            {
                try
                {
                    object options = Activator.CreateInstance(optionsType);

                    //编码器：UnsafeRelaxedJsonEscaping（解决中文转义问题）
                    try
                    {
                        Type encoderType = Type.GetType("System.Text.Encodings.Web.JavaScriptEncoder, System.Text.Encodings.Web", false);
                        var encoderProp = encoderType?.GetProperty("UnsafeRelaxedJsonEscaping", BindingFlags.Public | BindingFlags.Static);
                        if (encoderProp != null)
                            TrySetProperty(optionsType, options, "Encoder", encoderProp.GetValue(null, null));
                    }
                    catch { }

                    //不忽略 null 值（Never 为枚举默认值 0）
                    TrySetEnumProperty(optionsType, options, "DefaultIgnoreCondition", "Never");
                    //保持属性命名原样
                    TrySetProperty(optionsType, options, "PropertyNamingPolicy", null);
                    //忽略属性名称大小写
                    TrySetProperty(optionsType, options, "PropertyNameCaseInsensitive", true);
                    //允许将字符串 "123" 反序列化为 int 类型
                    TrySetEnumProperty(optionsType, options, "NumberHandling", "AllowReadingFromString");
                    //跳过注释
                    TrySetEnumProperty(optionsType, options, "ReadCommentHandling", "Skip");
                    //允许结尾多余的逗号
                    TrySetProperty(optionsType, options, "AllowTrailingCommas", true);

                    return options;
                }
                catch
                {
                    return null;
                }
            }

            private static void TrySetProperty(Type optionsType, object options, string name, object value)
            {
                try
                {
                    var prop = optionsType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                    if (prop == null || !prop.CanWrite)
                        return;
                    if (value != null && !prop.PropertyType.IsInstanceOfType(value))
                        return;
                    prop.SetValue(options, value, null);
                }
                catch { }
            }

            private static void TrySetEnumProperty(Type optionsType, object options, string name, string enumValueName)
            {
                try
                {
                    var prop = optionsType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                    if (prop == null || !prop.CanWrite || !prop.PropertyType.IsEnum)
                        return;
                    prop.SetValue(options, Enum.Parse(prop.PropertyType, enumValueName), null);
                }
                catch { }
            }
        }
    }
}