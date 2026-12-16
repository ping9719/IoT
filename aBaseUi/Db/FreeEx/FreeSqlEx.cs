using FreeSql.Internal.CommonProvider;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public static class FreeSqlEx
    {
        /// <summary>
        /// 获取不包含参数的SQL语句
        /// </summary>
        public static string GetNoneParamaterSql(IFreeSql db, string sql, DbParameter[] dbParms, bool isCompress)
        {
            if (string.IsNullOrEmpty(sql) || db == null || dbParms == null) return sql;

            try
            {
                var sql2 = sql;
                var utils = ((BaseDbProvider)db).InternalCommonUtils;
                foreach (var p in dbParms.OrderByDescending(a => a.ParameterName.Length))
                {
                    var val = p.Value == DBNull.Value ? null : p.Value;
                    sql2 = sql2.Replace(p.ParameterName, utils.GetNoneParamaterSqlValue(null, null, null, val?.GetType(), val));
                }
                return isCompress ? sql2.Replace("\r\n", " ") : sql2;
            }
            catch (Exception)
            {
                return sql;
            }
        }
    }
}
