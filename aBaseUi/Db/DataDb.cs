using FreeSql;
using FreeSql.Aop;
using System;
using System.IO;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 业务数据库（设备、点位、策略、历史、告警、转发、系统日志）
    /// </summary>
    public static class DataDb
    {
        public static IFreeSql db;

        /// <summary>
        /// 是否已初始化
        /// </summary>
        public static bool IsEnabled { get; private set; } = false;

        static DataDb()
        {
            var fsql = new FreeSqlBuilder()
                .UseMonitorCommand(cmd => { })
                .UseAdoConnectionPool(true)
                .UseConnectionString(DataType.Sqlite, $"Data Source={Path.Combine(LocalStatic.DbDir, "app.db3")};Version=3;journal_mode=WAL;")
                .UseAutoSyncStructure(false)
                .Build();

            fsql.Aop.CommandAfter += (s, e) =>
            {
                if (e.Exception != null)
                    Logs.Write($"{nameof(DataDb)}\r\nMessage:{e.Exception.Message}\r\nCommandText:{e.Command.CommandText}\r\n", LogsType.DbError);
            };
            fsql.Aop.CurdAfter += (s, e) =>
            {
                if (e != null && e.CurdType != CurdType.Select && e.ElapsedMilliseconds > 200)
                    Logs.Write($"{nameof(DataDb)}[{e.CurdType}]({e.ElapsedMilliseconds}ms) {FreeSqlEx.GetNoneParamaterSql(db, e.Sql, e.DbParms, true)}", LogsType.DbInfo);
            };
            db = fsql;
        }

        /// <summary>
        /// 初始化表结构与默认数据（在主窗体显示后后台执行）
        /// </summary>
        public static void Ini()
        {
            Directory.CreateDirectory(LocalStatic.DbDir);

            db.CodeFirst.SyncStructure(
                typeof(DeviceConfig), typeof(PointConfig), typeof(StrategyConfig),
                typeof(HistoryRecord), typeof(AlarmRule), typeof(AlarmRecord),
                typeof(ForwardChannel), typeof(ForwardOutbox), typeof(ForwardLog), typeof(SysLog));

            //默认采集策略
            if (!db.Select<StrategyConfig>().Any())
            {
                db.Insert(new StrategyConfig[]
                {
                    new StrategyConfig { Name = "默认策略(1秒)", PeriodMs = 1000, RetryCount = 1 },
                    new StrategyConfig { Name = "快速(200毫秒)", PeriodMs = 200, RetryCount = 0 },
                    new StrategyConfig { Name = "慢速(5秒)", PeriodMs = 5000, RetryCount = 2 },
                }).ExecuteAffrows();
            }

            IsEnabled = true;
        }

        /// <summary>
        /// 清除过期数据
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
                int count = 0;
                count += db.Delete<HistoryRecord>().Where(o => o.Time < dt).ExecuteAffrows();
                count += db.Delete<AlarmRecord>().Where(o => o.TimeGo < dt && o.TimeTo != null).ExecuteAffrows();
                count += db.Delete<ForwardLog>().Where(o => o.Time < dt).ExecuteAffrows();
                count += db.Delete<ForwardOutbox>().Where(o => o.Time < dt).ExecuteAffrows();
                count += db.Delete<SysLog>().Where(o => o.Time < dt).ExecuteAffrows();
                return count;
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }
}