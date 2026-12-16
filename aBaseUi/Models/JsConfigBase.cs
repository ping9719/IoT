using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace Ping9719.IoT.Demo
{
	/// <summary>
	/// JSON 配置文件基类，管理配置的加载、保存和更新。
	/// 使用说明：继承此类并定义具体配置类，通过 Ini 方法获取或创建配置实例。
	/// </summary>
	public abstract class JsConfigBase<T> where T : JsConfigBase<T>, new()
	{
		[JsonIgnore]
		private string _configPath;
		[JsonIgnore]
		private static readonly ConcurrentDictionary<string, object> _locks = new ConcurrentDictionary<string, object>();
		[JsonIgnore]
		private static readonly ConcurrentDictionary<string, T> _configs = new ConcurrentDictionary<string, T>();

		/// <summary>
		/// 初始化或获取配置实例
		/// </summary>
		/// <param name="configPath">配置文件路径</param>
		/// <returns>配置实例</returns>
		public static T Ini(string configPath)
		{
			if (string.IsNullOrEmpty(configPath))
				throw new ArgumentNullException(nameof(configPath));

			T instance = _configs.GetOrAdd(configPath, key =>
			{
				var newInstance = new T { _configPath = key };
				newInstance.Update();
				return newInstance;
			});

			return instance;
		}

		/// <summary>
		/// 重新加载配置文件到内存中
		/// </summary>
		public void Update()
		{
			object lockObj = _locks.GetOrAdd(_configPath, _ => new object());
			lock (lockObj)
			{
				try
				{
					if (File.Exists(_configPath))
					{
						string json = File.ReadAllText(_configPath, Encoding.UTF8);
						T? config = JsonSerializer.Deserialize<T>(json, JsonOption.Options);
						if (config == null)
							throw new JsonException("配置反序列化为 null：" + _configPath);
						config._configPath = _configPath;
						_configs[_configPath] = config;
						JsConfigManager.OnUpdate?.Invoke(config, _configPath);
					}
					else
					{
						Save();
						JsConfigManager.OnUpdate?.Invoke(this, _configPath);
					}
				}
				catch (Exception ex)
				{
					JsConfigManager.OnException?.Invoke(this, ex);
					TryLoadBackup();
				}
			}
		}

		/// <summary>
		/// 主文件损坏时尝试加载备份
		/// </summary>
		private void TryLoadBackup()
		{
			try
			{
				string bakPath = _configPath + ".bak";
				if (!File.Exists(bakPath))
					return;
				string json = File.ReadAllText(bakPath, Encoding.UTF8);
				T? config = JsonSerializer.Deserialize<T>(json, JsonOption.Options);
				if (config != null)
				{
					config._configPath = _configPath;
					_configs[_configPath] = config;
					JsConfigManager.OnUpdate?.Invoke(config, _configPath);
				}
			}
			catch (Exception ex)
			{
				JsConfigManager.OnException?.Invoke(this, ex);
			}
		}

		/// <summary>
		/// 保存当前配置到文件到磁盘中
		/// </summary>
		public void Save()
		{
			object lockObj = _locks.GetOrAdd(_configPath, _ => new object());
			lock (lockObj)
			{
				try
				{
					string directory = Path.GetDirectoryName(_configPath);
					if (!Directory.Exists(directory))
						Directory.CreateDirectory(directory);

					object obj = this;//不这么写 直接用this有bug
					var opt = JsonOption.NewOptions();
					opt.WriteIndented = true;
                    string json = JsonSerializer.Serialize(obj, opt);

					//先写临时文件再替换，写入中断不会损坏原文件，并保留上一份为 .bak
					string tmpPath = _configPath + ".tmp";
					File.WriteAllText(tmpPath, json, Encoding.UTF8);
					if (File.Exists(_configPath))
						File.Replace(tmpPath, _configPath, _configPath + ".bak");
					else
						File.Move(tmpPath, _configPath);

					JsConfigManager.OnSave?.Invoke(this, _configPath);
				}
				catch (Exception ex)
				{
					JsConfigManager.OnException?.Invoke(this, ex);
					throw;
				}
			}
		}
	}

	/// <summary>
	/// JSON 配置文件管理器
	/// </summary>
	public static class JsConfigManager
	{
		/// <summary>
		/// 异常事件（触发对象，异常信息）
		/// </summary>
		public static Action<object, Exception> OnException;
		/// <summary>
		/// 加载配置成功完成事件（触发对象，文件路径）
		/// </summary>
		public static Action<object, string> OnUpdate;
		/// <summary>
		/// 保存配置成功完成事件（触发对象，文件路径）
		/// </summary>
		public static Action<object, string> OnSave;
	}
}
