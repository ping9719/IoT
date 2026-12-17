using FreeSql;
using FreeSql.DataAnnotations;
using FreeSql.Internal;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace BaseUi
{
    public static class JsonTypeExtensions
    {
        static int _isAoped = 0;
        static readonly ConcurrentDictionary<Type, bool> _dicTypes = new ConcurrentDictionary<Type, bool>();
        static readonly ConcurrentDictionary<Type, ConcurrentDictionary<string, bool>> _dicJsonTypeFluentApi = new ConcurrentDictionary<Type, ConcurrentDictionary<string, bool>>();
        static readonly object _concurrentObj = new object();
        static Func<object, string> _serialize;
        static Func<string, Type, object> _deserialize;

        static readonly MethodInfo _methodSerializeValue = typeof(JsonTypeExtensions).GetMethod(nameof(SerializeValue), BindingFlags.Static | BindingFlags.NonPublic);

        static readonly MethodInfo _methodDeserializeValue = typeof(JsonTypeExtensions).GetMethod(nameof(DeserializeValue), BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>
        /// 基础类型白名单：不允许被 [JsonType] 标记。
        /// 自行维护，避免依赖 FreeSql 内部可变字典（其内容会随 Provider 变化）。
        /// </summary>
        static readonly HashSet<Type> _simpleTypes = new HashSet<Type>
        {
            // 数值
            typeof(int), typeof(long), typeof(short), typeof(byte), typeof(sbyte),
            typeof(uint), typeof(ulong), typeof(ushort),
            typeof(decimal), typeof(double), typeof(float),
            // 布尔 / 字符
            typeof(bool), typeof(char),
            // 字符串 / 二进制
            typeof(string), typeof(byte[]),
            // 时间
            typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan),
            // 标识
            typeof(Guid),
#if NET6_0_OR_GREATER
            typeof(DateOnly), typeof(TimeOnly),
#endif
        };

        static bool IsSimpleType(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return _simpleTypes.Contains(type) || type.IsEnum;
        }

        // 表达式树里通过这两个静态方法间接调用用户委托
        static string SerializeValue(object obj)
        {
            var fn = _serialize ?? throw new InvalidOperationException("未配置 JsonType 序列化器，请先调用 fsql.UseJsonType(serialize, deserialize)。");
            return fn(obj);
        }

        static object DeserializeValue(string json, Type type)
        {
            var fn = _deserialize ?? throw new InvalidOperationException("未配置 JsonType 反序列化器，请先调用 fsql.UseJsonType(serialize, deserialize)。");
            return fn(json, type);
        }

        /// <summary>
        /// Fluent API：标记属性使用 JsonType
        /// </summary>
        public static ColumnFluent JsonType(this ColumnFluent col)
        {
            _dicJsonTypeFluentApi.GetOrAdd(col._entityType, et => new ConcurrentDictionary<string, bool>()).GetOrAdd(col._property.Name, pn => true);
            return col;
        }

        /// <summary>
        /// 开启 JsonType 功能
        /// </summary>
        /// <param name="fsql">FreeSql 实例</param>
        /// <param name="serialize">
        /// 序列化委托：把属性值转成字符串。
        /// 示例：<c>obj =&gt; System.Text.Json.JsonSerializer.Serialize(obj)</c>
        /// </param>
        /// <param name="deserialize">
        /// 反序列化委托：把字符串按指定 Type 还原成对象。
        /// 示例：<c>(json, type) =&gt; System.Text.Json.JsonSerializer.Deserialize(json, type)</c>
        /// </param>
        /// <param name="errorUseDefaultValue">反序列化出错时是否返回类型的默认值（引用类型 null、值类型 default），默认 true；为 false 时原样抛出异常</param>
        public static void UseJsonType(this IFreeSql fsql, Func<object, string> serialize, Func<string, Type, object> deserialize, bool errorUseDefaultValue = true)
        {
            if (fsql == null) throw new ArgumentNullException(nameof(fsql));
            if (serialize == null) throw new ArgumentNullException(nameof(serialize));
            if (deserialize == null) throw new ArgumentNullException(nameof(deserialize));

            // 每次调用都更新委托，支持重新配置
            _serialize = serialize;
            //反序列化出错时：errorUseDefaultValue=true 返回类型默认值，否则原样抛出
            _deserialize = errorUseDefaultValue
                ? (Func<string, Type, object>)((json, type) =>
                {
                    if (string.IsNullOrWhiteSpace(json))
                        return type.IsValueType ? Activator.CreateInstance(type) : null;

                    try
                    {
                        return deserialize(json, type);
                    }
                    catch
                    {
                        return type.IsValueType ? Activator.CreateInstance(type) : null;
                    }
                })
                : deserialize;

            // 全局只注册一次反序列化表达式
            if (Interlocked.CompareExchange(ref _isAoped, 1, 0) == 0)
            {
                Utils.GetDataReaderValueBlockExpressionSwitchTypeFullName.Add(
                    (LabelTarget returnTarget, Expression valueExp, Type type) =>
                    {
                        if (!_dicTypes.ContainsKey(type)) return null;

                        return Expression.IfThenElse(
                            // 已是目标类型 → 直接返回
                            Expression.TypeIs(valueExp, type),
                            Expression.Return(returnTarget, valueExp),
                            // 否则当作 string 反序列化
                            Expression.Return(returnTarget, Expression.Convert(Expression.Call(_methodDeserializeValue, Expression.Convert(valueExp, typeof(string)), Expression.Constant(type)), type)));
                    });
            }

            fsql.Aop.ConfigEntityProperty += (s, e) =>
            {
                // 1. 识别是否为 JsonType 属性
                var isJsonType = e.Property.GetCustomAttributes(typeof(JsonTypeAttribute), false).Any() || (_dicJsonTypeFluentApi.TryGetValue(e.EntityType, out var tryjmfu) && tryjmfu.ContainsKey(e.Property.Name));
                if (!isJsonType) return;

                // 2. 基础类型不允许标记 JsonType（自维护白名单，不依赖 FreeSql 内部集合）
                if (IsSimpleType(e.Property.PropertyType))
                    return;

                // 3. 判断用户是否显式指定了 DbType。
                //    注意：AOP 触发时 e.ModifyResult.DbType 可能尚未合并 ColumnAttribute，
                //    所以必须显式读取 ColumnAttribute.DbType；同时检查 ModifyResult 以覆盖 FluentApi 场景。
                var columnAttr = e.Property.GetCustomAttribute<ColumnAttribute>();
                var userSpecifiedDbType =
                    !string.IsNullOrEmpty(columnAttr?.DbType) ||
                    !string.IsNullOrEmpty(e.ModifyResult.DbType);

                if (!userSpecifiedDbType)
                {
                    // 用户未指定 → 统一使用长文本（StringLength = -2 由各 Provider 自动映射：
                    //   PostgreSQL → text, MySQL → longtext, SQL Server → nvarchar(max),
                    //   Oracle → clob, SQLite → text 等）
                    e.ModifyResult.StringLength = -2;
                }
                // 用户指定了 DbType → 不再设置 StringLength，避免覆盖用户的类型

                // 4. MapType：统一走 string 作为 ADO 层桥接
                if (e.ModifyResult.MapType == null)
                    e.ModifyResult.MapType = typeof(string);

                // 5. 每种属性类型只注册一次序列化表达式
                if (_dicTypes.TryAdd(e.Property.PropertyType, true))
                {
                    lock (_concurrentObj)
                    {
                        Utils.dicExecuteArrayRowReadClassOrTuple[e.Property.PropertyType] = true;
                        Utils.GetDataReaderValueBlockExpressionObjectToStringIfThenElse.Add(
                            (LabelTarget returnTarget, Expression valueExp, Expression elseExp, Type type) =>
                            {
                                return Expression.IfThenElse(
                                    Expression.TypeIs(valueExp, e.Property.PropertyType),
                                    Expression.Return(returnTarget, Expression.Call(_methodSerializeValue, Expression.Convert(valueExp, typeof(object))), typeof(object)), elseExp);
                            });
                    }
                }
            };
        }
    }
}
