using FreeSql;
using FreeSql.Aop;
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
    /// 默认数据库
    /// </summary>
    public static class DataDb
    {
        public static IFreeSql db;
        static DataDb()
        {
            var fsql = new FreeSqlBuilder()
                .UseMonitorCommand(cmd => { })
                .UseAdoConnectionPool(true)
                //包名                             类型名        链接字符串
                //FreeSql.Provider.Sqlite          Sqlite        Data Source=D:\data.db3;Version=3;journal_mode=WAL;
                //FreeSql.Provider.PostgreSQL      PostgreSQL    Host=127.0.0.1;Port=5432;Username=postgres;Password=123456;Database=db1;ArrayNullabilityMode=Always;Pooling=true;Maximum Pool Size=2
                //FreeSql.Provider.MySqlConnector  MySql         server=localhost;Database=db1;Uid=root;Pwd=123456;Convert Zero Datetime=True
                .UseConnectionString(DataType.Sqlite, $"Data Source={Path.Combine(LocalStatic.DbDir, "data.db3")};Version=3;journal_mode=WAL;")
                .UseAutoSyncStructure(false) //自动同步实体结构到数据库，只有CRUD时才会生成表
                .Build();

            fsql.Aop.CommandAfter += (s, e) =>
            {
                if (e.Exception != null)
                {
                    Logs.Write($"{nameof(DataDb)}\r\nMessage:{e.Exception.Message}\r\nStackTrace:{e.Exception.StackTrace}\r\nCommandText:{e.Command.CommandText}\r\n", LogsType.DbError);
                }
            };
            fsql.Aop.CurdAfter += (s, e) =>
            {
                if (e != null && e.CurdType != CurdType.Select)
                    Logs.Write($"{nameof(DataDb)}[{e.CurdType}]({e.ElapsedMilliseconds}ms) {FreeSqlEx.GetNoneParamaterSql(db, e.Sql, e.DbParms, true)}", LogsType.DbInfo);
            };
            db = fsql;
        }

        /// <summary>
        /// 初始化数据
        /// </summary>
        public static void Ini()
        {
            //创建表根据实体类
            db.CodeFirst.SyncStructure(typeof(MyTestTable));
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
                var dt = DateTime.Now.Date.AddDays(1) - time;
                //return db.Delete<MyTestTable>().Where(o => o.Time < dt).ExecuteAffrows();
                return 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

    }
}
