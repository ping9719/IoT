using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 日志类型
    /// </summary>
    public enum LogsType
    {
        //软件
        Info, Warning, Error,
        //数据库
        DbInfo, DbError,

        //设备、配置文件、接口、弹框、通知
        Device,
        Config,
        Api, 
        Dialog, 
        Notification,
        //采集、转发
        Acquisition,
        AcquisitionError,
        Forward,
        ForwardError,
    }

    /// <summary>
    /// 日志
    /// </summary>
    public static class Logs
    {
        static readonly Dictionary<LogsType, object> locks = new Dictionary<LogsType, object>();
        static Logs()
        {
            var fields = typeof(LogsType).GetFields(BindingFlags.Static | BindingFlags.Public) ?? new FieldInfo[] { };
            foreach (var field in fields)
            {
                locks.Add((LogsType)Enum.Parse(typeof(LogsType), field.Name), new object());
            }
        }

        const string logExtension = ".log";
        /// <summary>
        /// 写入日志失败
        /// </summary>
        public static Action<IEnumerable<string>, DateTime, LogsType, Exception> OnWriteErr;

        /// <summary>
        /// 写入日志
        /// </summary>
        /// <param name="content">内容</param>
        /// <param name="type">类型</param>
        /// <param name="dt">时间，默认当前时间</param>
        public static void Write(IEnumerable<string> content, LogsType type = LogsType.Info, DateTime? dt = null)
        {
            if (content == null)
                return;

            dt ??= DateTime.Now;

            try
            {
                if (!content.Any())
                    return;

                string hms = dt.Value.ToString("HH:mm:ss.fff");
                string path = Path.Combine(LocalStatic.LogDir, type.ToString(), $"{(dt.Value.ToString("yyyyMMdd"))}{logExtension}");
                List<string> lines = new List<string>(content.Count());
                foreach (var item in content)
                    lines.AddRange($"[{hms}]{item}".Split(new string[] { Environment.NewLine }, StringSplitOptions.None));

                lock (locks[type])
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.AppendAllLines(path, lines, Encoding.UTF8);
                }

                //写入数据库（审计）。排除数据库自身的日志，避免递归。
                if (DbSink != null && type != LogsType.DbInfo && type != LogsType.DbError)
                {
                    try { DbSink.Invoke(string.Join(Environment.NewLine, content), type.ToString(), dt.Value); }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                OnWriteErr?.Invoke(content, dt.Value, type, ex);
            }
        }

        /// <summary>
        /// 数据库日志写入委托（内容，类型，时间）。在数据库初始化后挂接。
        /// </summary>
        public static Action<string, string, DateTime> DbSink;

        public static void Write(string content, LogsType type = LogsType.Info, DateTime? dt = null) => Write(new string[] { content }, type, dt);
        public static void Write(object content, LogsType type = LogsType.Info, DateTime? dt = null) => Write(ToJson(content), type, dt);
        public static void Write(object content, string contentTitle, LogsType type = LogsType.Info, DateTime? dt = null) => Write($"{contentTitle} {ToJson(content)}", type, dt);
        public static void Write(Exception ex, LogsType type = LogsType.Error, DateTime? dt = null) => Write(ex.ToString(), type, dt);
        public static void Write(Exception ex, string content, LogsType type = LogsType.Error, DateTime? dt = null) => Write($"{content}{Environment.NewLine}{ex.ToString()}", type, dt);
        public static void Write(Exception ex, object content, LogsType type = LogsType.Error, DateTime? dt = null) => Write($"{ToJson(content)}{Environment.NewLine}{ex.ToString()}", type, dt);

        /// <summary>
        /// 把sql压成一行：回车换行等连续空白换成一个空格
        /// </summary>
        /// <param name="sql">原sql，只影响显示的文本，不改数据库要执行的命令</param>
        public static string Sql(string sql) => string.IsNullOrEmpty(sql) ? sql : string.Join(" ", sql.Split(new char[0], StringSplitOptions.RemoveEmptyEntries));

        static string ToJson(object content)
        {
            try
            {
                return JsonSerializer.Serialize(content, JsonOption.Options);
            }
            catch (Exception ex)
            {
                return $"[{content?.GetType().Name}]序列化失败：{ex.Message}";
            }
        }

        /// <summary>
        /// 清除日志
        /// </summary>
        /// <param name="time">保留时间</param>
        /// <returns>清理的大小（字节）</returns>
        public static long Clear(TimeSpan time)
        {
            long size = 0;
            var rs = EnumHelps.GetEnumNames(typeof(LogsType));
            foreach (var item in rs)
            {
                try
                {
                    var path = Path.Combine(LocalStatic.LogDir, item);
                    DirectoryInfo directoryInfo = new DirectoryInfo(path);
                    if (!directoryInfo.Exists)
                        continue;

                    var files = directoryInfo.GetFiles($"**{logExtension}", SearchOption.TopDirectoryOnly);
                    //当天的文件不清理
                    var fileDel = files.Where(o => o.CreationTime.Date != DateTime.Now.Date & o.CreationTime < (DateTime.Now - time));
                    foreach (var item2 in fileDel)
                    {
                        size += item2.Length;
                        item2.Delete();
                    }
                }
                catch (Exception)
                {

                }
            }
            return size;
        }
    }
}