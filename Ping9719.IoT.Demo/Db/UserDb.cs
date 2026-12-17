using FreeSql;
using FreeSql.Aop;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 用户权限数据库
    /// </summary>
    public static class UserDb
    {
        public static IFreeSql db;
        static UserDb()
        {
            var fsql = new FreeSqlBuilder()
                .UseMonitorCommand(cmd => { })
                .UseAdoConnectionPool(true)
                .UseConnectionString(DataType.Sqlite, $"Data Source={Path.Combine(LocalStatic.DbDir, "User.db3")};Version=3;journal_mode=WAL;")
                .UseAutoSyncStructure(false) //自动同步实体结构到数据库，只有CRUD时才会生成表
                .Build();

            fsql.Aop.CommandAfter += (s, e) =>
            {
                if (e.Exception != null)
                {
                    Logs.Write($"{nameof(UserDb)}\r\nMessage:{e.Exception.Message}\r\nStackTrace:{e.Exception.StackTrace}\r\nCommandText:{e.Command.CommandText}\r\n", LogsType.DbError);
                }
            };
            fsql.Aop.CurdAfter += (s, e) =>
            {
                if (e != null && e.CurdType != CurdType.Select)
                    Logs.Write($"{nameof(UserDb)}[{e.CurdType}]({e.ElapsedMilliseconds}ms) {FreeSqlEx.GetNoneParamaterSql(db, e.Sql, e.DbParms, true)}", LogsType.DbInfo);
            };

            db = fsql;
        }

        /// <summary>
        /// 初始化数据
        /// </summary>
        public static void Ini()
        {
            //创建表根据实体类
            db.CodeFirst.SyncStructure(typeof(User), typeof(Role), typeof(UserRole), typeof(RoleAuth));
            //初始化数据
            if (!db.Queryable<User>().Any())
            {
                var dt = DateTime.Now;
                var users = new List<User>()
                {
                    new User ()
                    {
                        Id = 1,
                        UserName = "admin",
                        NickName = "管理员",
                        Password = "",
                        IsAdmin = true,
                        Time = dt,
                    },
                    new User ()
                    {
                        Id = 2,
                        UserName = "czy",
                        NickName = "操作员1",
                        Password = "",
                        IsAdmin = false,
                        Time = dt,
                    },
                };
                var roles = new List<Role>()
                {
                    new Role ()
                    {
                        Id = 1,
                        Name = "操作员",
                        Time = dt,
                    },
                };

                var userRoles = new List<UserRole>()
                {
                    new UserRole ()
                    {
                        Id = 1,
                        UserId = 2,
                        RoleId = 1,
                        Time = dt,
                    },
                };

                db.Insert(users).ExecuteAffrows();
                db.Insert(roles).ExecuteAffrows();
                db.Insert(userRoles).ExecuteAffrows();
            }
        }
    }
}
