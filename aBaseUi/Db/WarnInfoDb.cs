using FreeSql;
using FreeSql.Aop;
using FreeSql.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 警告信息数据库
    /// </summary>
    public static class WarnInfoDb
    {
        public static IFreeSql db;
        /// <summary>
        /// 是否启用
        /// </summary>
        public static bool IsEnabled = false;
        static WarnInfoDb()
        {
            var fsql = new FreeSqlBuilder()
                .UseMonitorCommand(cmd => { })
                .UseAdoConnectionPool(true)
                .UseConnectionString(DataType.Sqlite, $"Data Source={Path.Combine(LocalStatic.DbDir, "WarnInfo.db3")};Version=3;journal_mode=WAL;")
                .UseAutoSyncStructure(false) //自动同步实体结构到数据库，只有CRUD时才会生成表
                .Build();

            fsql.Aop.CommandAfter += (s, e) =>
            {
                if (e.Exception != null)
                {
                    Logs.Write($"{nameof(WarnInfoDb)}\r\nMessage:{e.Exception.Message}\r\nStackTrace:{e.Exception.StackTrace}\r\nCommandText:{e.Command.CommandText}\r\n", LogsType.DbError);
                }
            };
            fsql.Aop.CurdAfter += (s, e) =>
            {
                if (e != null && e.CurdType != CurdType.Select)
                    Logs.Write($"{nameof(WarnInfoDb)}[{e.CurdType}]({e.ElapsedMilliseconds}ms) {FreeSqlEx.GetNoneParamaterSql(db, e.Sql, e.DbParms, true)}", LogsType.DbInfo);
            };
            db = fsql;
        }

        /// <summary>
        /// 初始化数据
        /// </summary>
        public static void Ini()
        {
            //创建表根据实体类
            db.CodeFirst.SyncStructure(typeof(WarnInfoItemDb));
            IsEnabled = true;
        }

        /// <summary>
        /// 清除数据
        /// </summary>
        /// <param name="time">保留时间</param>
        /// <returns>清理的数量</returns>
        public static int Clear(TimeSpan time)
        {
            try
            {
                if (!IsEnabled)
                    return 0;

                var dt = DateTime.Now.Date.AddDays(1) - time;
                return WarnInfoDb.db.Delete<WarnInfoItemDb>().Where(o => o.TimeGo < dt).ExecuteAffrows();
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }

    /// <summary>
    /// 警告信息
    /// </summary>
    [Table(Name = "WarnInfoItem")]
    [Index("index_TimeGo", nameof(WarnInfoItemDb.TimeGo), false)]
    public class WarnInfoItemDb
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public string Id { get; set; }
        /// <summary>
        /// 来源
        /// </summary>
        [Column(IsNullable = true)]
        public string Source { get; set; }
        /// <summary>
        /// 文本信息
        /// </summary>
        [Column(StringLength = -2, IsNullable = true)]
        public string Text { get; set; }
        /// <summary>
        /// 级别（提示、警告、错误、致命）
        /// </summary>
        [Column(IsNullable = true)]
        public string Level { get; set; }
        /// <summary>
        /// 解决方案
        /// </summary>
        [Column(StringLength = -2, IsNullable = true)]
        public string Solution { get; set; }
        /// <summary>
        /// 警告类型
        /// </summary>
        public string WarnType { get; set; }
        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime TimeGo { get; set; }
        /// <summary>
        /// 结束时间
        /// </summary>
        [Column(IsNullable = true)]
        public DateTime? TimeTo { get; set; }
        /// <summary>
        /// 持续时间
        /// </summary>
        public string DuraTime { get; set; }

        public static List<WarnInfoItemDb> GetList(IEnumerable<WarnInfoItem> warnInfos)
        {
            return warnInfos.Select(o => new WarnInfoItemDb()
            {
                Id = o.Id,
                Source = o.Source,
                Text = o.Text,
                Level = o.Level,
                Solution = o.Solution,
                WarnType = o.WarnType == WarnInfoType.AlwayWarn ? "常驻错误" : "循环错误",
                TimeGo = o.TimeGo,
                TimeTo = o.TimeTo,
                DuraTime = o.TimeTo.HasValue ? $"{((int)(o.TimeTo.Value - o.TimeGo).TotalHours).ToString().PadLeft(2, '0')}:{(o.TimeTo.Value - o.TimeGo).Minutes.ToString().PadLeft(2, '0')}:{(o.TimeTo.Value - o.TimeGo).Seconds.ToString().PadLeft(2, '0')}" : ""
            }).ToList();
        }
    }
}
