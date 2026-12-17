using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 设备方法项
    /// </summary>
    public class MethodItem
    {
        public string Name { get; set; }
        public string Signature { get; set; }
        public MethodInfo Method { get; set; }
        public override string ToString() => Signature;
    }

    /// <summary>
    /// 设备调试页：品牌选择 + 统一连接 + 方法调用控制台 + 推送接收。
    /// 通过反射列出设备对象的公共方法，参数用JSON数组传入。
    /// </summary>
    public partial class DeviceDebugViewModel : ViewModelBase, IDisposable
    {
        public ConnectionViewModel Conn { get; } = new ConnectionViewModel();

        public List<DeviceInfo> BrandOptions { get; private set; } = new List<DeviceInfo>();

        [ObservableProperty]
        public partial DeviceInfo SelectedBrand { get; set; }

        [ObservableProperty]
        public partial string HelpText { get; set; } = string.Empty;

        public ObservableCollection<MethodItem> Methods { get; } = new();

        [ObservableProperty]
        public partial MethodItem SelectedMethod { get; set; }

        [ObservableProperty]
        public partial string ArgsText { get; set; } = "[]";

        [ObservableProperty]
        public partial string ResultText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ReceivedText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsBusy { get; set; }

        private string toolKey = string.Empty;
        private DeviceConfig savedConfig;
        private readonly StringBuilder received = new();
        private readonly object recvLock = new object();

        private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        public void Init(string category)
        {
            toolKey = "dev-" + category;
            BrandOptions = DeviceFactory.Devices.Where(o => o.Category == category).ToList();
            OnPropertyChanged(nameof(BrandOptions));

            savedConfig = null;
            try
            {
                if (LocalStatic.Config.Ui.LastDebugParams.TryGetValue(toolKey, out var json) && !string.IsNullOrEmpty(json))
                    savedConfig = JsonSerializer.Deserialize<DeviceConfig>(json);
            }
            catch { }

            SelectedBrand = BrandOptions.FirstOrDefault(o => o.Key == savedConfig?.Name) ?? BrandOptions.FirstOrDefault();

            Conn.SaveParams = c =>
            {
                try
                {
                    c.Name = SelectedBrand?.Key ?? c.Name;
                    LocalStatic.Config.Ui.LastDebugParams[toolKey] = JsonSerializer.Serialize(c);
                    LocalStatic.Config.Save();
                }
                catch { }
            };

            Conn.Session.ReceivedRaw += OnReceived;
        }

        partial void OnSelectedBrandChanged(DeviceInfo value)
        {
            if (value == null)
                return;

            Conn.Session.Reset();
            Conn.InitDevice(value, toolKey);
            if (savedConfig != null && value.Transports.Contains(savedConfig.TransportKey))
                Conn.FromConfig(savedConfig);
            HelpText = value.Help;
            LoadMethods();
        }

        partial void OnSelectedMethodChanged(MethodItem value)
        {
            if (value == null)
                return;
            //按方法参数自动生成 JSON 参数模板，用户只需改值
            var ps = value.Method.GetParameters();
            if (ps.Length == 0)
            {
                ArgsText = "[]";
                return;
            }
            var parts = ps.Select(p =>
            {
                var t = p.ParameterType;
                if (t == typeof(string)) return "\"\"";
                if (t == typeof(bool)) return "false";
                if (t == typeof(byte[])) return "[]";
                if (t.IsEnum) return "\"\"";
                if (t.IsValueType) return "0";
                return "null";
            });
            ArgsText = "[" + string.Join(", ", parts) + "]";
        }

        /// <summary>
        /// 创建设备实例并列出方法
        /// </summary>
        public void LoadMethods()
        {
            Methods.Clear();
            try
            {
                Conn.Session.Config = Conn.ToConfig();
                Conn.Session.Create();
                var instance = Conn.Session.Instance;
                if (instance == null)
                    return;

                var type = instance.GetType();
                var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => !m.IsSpecialName
                                && m.DeclaringType != typeof(object)
                                && m.DeclaringType != typeof(ClientHostBase)
                                && m.DeclaringType != typeof(MarshalByRefObject))
                    .OrderBy(m => m.Name)
                    .ToList();

                foreach (var m in methods)
                {
                    var ps = string.Join(", ", m.GetParameters().Select(p => $"{FriendlyType(p.ParameterType)} {p.Name}" + (p.HasDefaultValue ? $"={p.DefaultValue ?? "null"}" : "")));
                    Methods.Add(new MethodItem
                    {
                        Name = m.Name,
                        Signature = $"{FriendlyType(m.ReturnType)} {m.Name}({ps})",
                        Method = m,
                    });
                }
            }
            catch (Exception ex)
            {
                ResultText = Loc.T("创建设备实例失败：") + ex.Message;
            }
        }

        private static string FriendlyType(Type t)
        {
            if (t == typeof(void)) return "void";
            if (t == typeof(string)) return "string";
            if (t == typeof(int)) return "int";
            if (t == typeof(bool)) return "bool";
            if (t == typeof(byte)) return "byte";
            if (t == typeof(byte[])) return "byte[]";
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IoTResult<>))
                return "IoTResult<" + FriendlyType(t.GetGenericArguments()[0]) + ">";
            return t.Name;
        }

        /// <summary>
        /// 调用方法
        /// </summary>
        public async void Invoke()
        {
            if (SelectedMethod == null)
            {
                WindowNotification.Info(Loc.T("请选择方法。"));
                return;
            }
            if (!AuthConverter.IsAuth((int)AuthEnum.调试写入))
            {
                WindowNotification.Warning(Loc.T("你没有设备操作权限。"));
                return;
            }
            if (IsBusy)
                return;

            IsBusy = true;
            try
            {
                //确保实例与连接配置一致
                Conn.Session.Config = Conn.ToConfig();
                if (Conn.Session.Instance == null)
                    Conn.Session.Create();
                var instance = Conn.Session.Instance;

                var parameters = SelectedMethod.Method.GetParameters();
                object[] args;
                if (parameters.Length == 0)
                {
                    args = Array.Empty<object>();
                }
                else
                {
                    var elements = ParseArgs(ArgsText, parameters.Length);
                    args = new object[parameters.Length];
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        if (i < elements.Count)
                            args[i] = JsonSerializer.Deserialize(elements[i].GetRawText(), parameters[i].ParameterType, jsonOptions);
                        else if (parameters[i].HasDefaultValue)
                            args[i] = parameters[i].DefaultValue;
                        else
                            args[i] = parameters[i].ParameterType.IsValueType ? Activator.CreateInstance(parameters[i].ParameterType) : null;
                    }
                }

                var method = SelectedMethod.Method;
                object result;
                try
                {
                    result = await Task.Run(() => method.Invoke(instance, args));
                }
                catch (TargetInvocationException tie)
                {
                    throw tie.InnerException ?? tie;
                }

                ResultText = result == null ? "(void)" : JsonSerializer.Serialize(result, result.GetType(), jsonOptions);
                TextBoxLog.AddLog($"调用 {SelectedMethod.Name}({ArgsText}) => {(ResultText.Length > 200 ? ResultText.Substring(0, 200) + "..." : ResultText)}", toolKey, tag: LogsType.Device);
            }
            catch (Exception ex)
            {
                ResultText = Loc.T("调用失败：") + ex.Message;
                TextBoxLog.AddLog($"调用 {SelectedMethod?.Name} 异常：{ex.Message}", toolKey, tag: LogsType.Device);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private static List<JsonElement> ParseArgs(string text, int count)
        {
            text = text?.Trim() ?? "";
            if (string.IsNullOrEmpty(text))
                return new List<JsonElement>();

            if (text.StartsWith("["))
            {
                using var doc = JsonDocument.Parse(text);
                return doc.RootElement.EnumerateArray().Select(o => o.Clone()).ToList();
            }

            //单参数允许直接写值
            using var single = JsonDocument.Parse(text);
            return new List<JsonElement> { single.RootElement.Clone() };
        }

        private void OnReceived(byte[] bytes)
        {
            var text = Encoding.UTF8.GetString(bytes);
            lock (recvLock)
            {
                if (received.Length > 200000)
                    received.Clear();
                received.AppendLine($"[{DateTime.Now:HH:mm:ss.fff}] {text}");
                ReceivedText = received.ToString();
            }
        }

        public void ClearReceived()
        {
            lock (recvLock)
            {
                received.Clear();
                ReceivedText = string.Empty;
            }
        }

        public void Dispose()
        {
            Conn.Session.ReceivedRaw -= OnReceived;
            Conn.Session.Reset();
        }
    }
}
