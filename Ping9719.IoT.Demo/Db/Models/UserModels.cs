using FreeSql.DataAnnotations;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 用户
    /// </summary>
    [Table(Name = "User")]
    public class User
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public int Id { get; set; }
        /// <summary>
        /// 用户名
        /// </summary>
        public string UserName { get; set; }
        /// <summary>
        /// 昵称
        /// </summary>
        public string NickName { get; set; }
        /// <summary>
        /// 密码
        /// </summary>
        public string Password { get; set; }
        /// <summary>
        /// 是否为系统默认的超级管理员。不可删除
        /// </summary>
        public bool IsAdmin { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;

        #region 其他信息

        /// <summary>
        /// 显示名称
        /// </summary>
        [Column(IsIgnore = true)]
        public string ShowName => Loc.T(string.IsNullOrWhiteSpace(NickName) ? UserName : NickName);

        [Column(IsIgnore = true)]
        public List<Role> Roles { get; set; }
        [Column(IsIgnore = true)]
        public string RoleStr { get => (Roles == null || !Roles.Any()) ? "" : string.Join(';', Roles.Where(o => o.IsCheck).Select(o => o.Name)); }

        /// <summary>
        /// 用户所属角色
        /// </summary>
        public List<Role> GetRoles()
        {
            var rids = UserDb.db.Select<UserRole>().Where(o => o.UserId == Id).ToList(o => o.RoleId).Distinct();
            if (rids == null || !rids.Any())
                return new List<Role>();

            return UserDb.db.Queryable<Role>().Where(o => rids.Contains(o.Id)).OrderBy(o => o.Id).ToList();
        }

        /// <summary>
        /// 用户所属模块
        /// </summary>
        public List<RoleAuth> GetAuths()
        {
            var rids = UserDb.db.Select<UserRole>().Where(o => o.UserId == Id).ToList(o => o.RoleId).Distinct();
            if (rids == null || !rids.Any())
                return new List<RoleAuth>();

            return UserDb.db.Select<RoleAuth>().Where(o => rids.Contains(o.RoleId)).ToList();
        }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(NickName) ? UserName : $"{NickName}({UserName})";
        }

        #endregion
    }

    /// <summary>
    /// 角色
    /// </summary>
    [Table(Name = "Role")]
    public class Role
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public int Id { get; set; }
        /// <summary>
        /// 角色名
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;

        #region 其他信息
        [Column(IsIgnore = true)]
        public List<RoleAuth> Auths { get; set; }
        [Column(IsIgnore = true)]
        public string AuthStr { get => (Auths == null || !Auths.Any()) ? "" : string.Join(';', Auths.Select(o => o.AuthName)); }

        [Column(IsIgnore = true)]
        public bool IsCheck { get; set; }
        #endregion
    }

    /// <summary>
    /// 模块，功能来源于枚举，使用<see cref="GetAuths"/>方法获取所有模块
    /// </summary>
    public class Auth
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public static List<Auth> GetAuths()
        {
            return EnumHelps.GetEnumDescriptionList(typeof(AuthEnum), true).Select(o => new Auth()
            {
                Id = o.Item1,
                Name = o.Item3
            }).ToList();
        }
    }

    /// <summary>
    /// 用户角色关联表
    /// </summary>
    [Table(Name = "UserRole")]
    public class UserRole
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public int Id { get; set; }
        /// <summary>
        /// 用户Id
        /// </summary>
        public int UserId { get; set; }
        /// <summary>
        /// 角色Id
        /// </summary>
        public int RoleId { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// 角色模块关联表
    /// </summary>
    [Table(Name = "RoleAuth")]
    public class RoleAuth
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public int Id { get; set; }
        /// <summary>
        /// 角色Id
        /// </summary>
        public int RoleId { get; set; }
        /// <summary>
        /// 认证模块Id
        /// </summary>
        public int AuthId { get; set; }
        /// <summary>
        /// 模块名
        /// </summary>
        public string AuthName { get; set; }
        /// <summary>
        /// 分类
        /// </summary>
        public string Type { get; set; } = LocalStatic.AppInfo.Name;
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;


        #region 其他信息
        [Column(IsIgnore = true)]
        public int Level { get; set; }
        #endregion
    }

}
