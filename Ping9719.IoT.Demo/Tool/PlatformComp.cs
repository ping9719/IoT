using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 各个平台的兼容性操作
    /// </summary>
    public class PlatformComp
    {
        public const string Argument = "--Autorun";

        /// <summary>
        /// 开机启动（需管理员权限运行）
        /// </summary>
        /// <param name="isPowerboot">是否开机启动</param>
        public static bool SetAutoStartup(bool enable, string name, string path)
        {
            try
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                    SetWindowsStartup(enable, name, path);
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                    SetMacOSLaunchAgent(enable, name, path);
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                    SetLinuxAutostart(enable, name, path);
                else
                    throw new PlatformNotSupportedException("不支持的操作系统");

                return true;
            }
            catch (Exception)
            {
                return false;
            }

        }

        /// <summary>
        /// 设置用户项
        /// </summary>
        public static void SetCurrentUser(string name, string value)
        {
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name);
            System.IO.File.WriteAllText(appDataPath, value);
        }

        /// <summary>
        /// 获取用户项
        /// </summary>
        public static string GetCurrentUser(string name)
        {
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name);
            return System.IO.File.ReadAllText(appDataPath);
        }

        /// <summary>
        /// 启动进程
        /// </summary>
        /// <param name="name">名称</param>
        /// <param name="arguments">参数</param>
        public static void StartProcess(string name, string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = name,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            Process process = new Process();
            process.StartInfo = psi;
            try
            {
                process.Start();
            }
            finally
            {
                process?.Close();
            }
        }

        /// <summary>
        /// 打开目录
        /// </summary>
        /// <param name="path">目录路径，文件夹或文件（比如：C:\Users\Administrator\）</param>
        public static void OpenFolder(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            string cmd;
            string arg;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                cmd = "explorer.exe";
                arg = File.Exists(path) ? $"/select,\"{path}\"" : $"\"{path}\"";
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                cmd = "open";
                arg = File.Exists(path) ? $"\"{System.IO.Path.GetDirectoryName(path)}\"" : $"\"{path}\"";
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                cmd = "xdg-open";
                arg = File.Exists(path) ? $"\"{System.IO.Path.GetDirectoryName(path)}\"" : $"\"{path}\"";
            }
            else
                throw new PlatformNotSupportedException("不支持的操作系统");

            StartProcess(cmd, arg);
        }

        [SupportedOSPlatform("windows")]
        private static void SetWindowsStartup(bool enable, string name, string path)
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null) 
                return;

            if (enable)
                key.SetValue(name, $"\"{path}\" {Argument}");
            else
                key.DeleteValue(name, false);
        }

        private static void SetMacOSLaunchAgent(bool enable, string name, string path)
        {
            string plistName = $"{name}.plist";
            string plistPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "LaunchAgents", plistName);

            if (enable)
            {
                string plistContent = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist PUBLIC ""-//Apple//DTD PLIST 1.0//EN"" ""http://www.apple.com/DTDs/PropertyList-1.0.dtd"">
<plist version=""1.0"">
<dict>
    <key>Label</key>
    <string>{name}</string>
    <key>ProgramArguments</key>
    <array>
        <string>{path}</string>
        <string>{Argument}</string>
    </array>
    <key>RunAtLoad</key>
    <true/>
    <key>KeepAlive</key>
    <false/>
</dict>
</plist>";

                Directory.CreateDirectory(Path.GetDirectoryName(plistPath)!);
                File.WriteAllText(plistPath, plistContent);
            }
            else
            {
                if (File.Exists(plistPath))
                    File.Delete(plistPath);
            }
        }

        private static void SetLinuxAutostart(bool enable, string name, string path)
        {
            try
            {
                var autostartDir = Path.Combine(
Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
".config/autostart");

                Directory.CreateDirectory(autostartDir);

                var desktopFilePath = Path.Combine(autostartDir, $"{name}.desktop");

                if (enable)
                {
                    var desktopFileContent = $@"[Desktop Entry]
Type=Application
Name={name}
Exec={path} {Argument}
Hidden=false
NoDisplay=false
X-GNOME-Autostart-enabled=true";

                    File.WriteAllText(desktopFilePath, desktopFileContent);
                }
                else
                {
                    if (File.Exists(desktopFilePath))
                    {
                        File.Delete(desktopFilePath);
                    }
                }
               
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("未能启用 Linux 自动启动功能", ex);
            }
        }
    }
}