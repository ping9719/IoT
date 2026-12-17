using Avalonia.Controls.Shapes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public class UserInfo : ViewModelBase
    {
        private bool isLogin = false;
        /// <summary>
        /// 是否登录
        /// </summary>
        public bool IsLogin { get => isLogin; set { SetProperty(ref isLogin, value); } }

        private User User_;
        /// <summary>
        /// 用户
        /// </summary>
        public User User { get => User_; set { SetProperty(ref User_, value); } }

        private List<Role> Roles_;
        /// <summary>
        /// 角色
        /// </summary>
        public List<Role> Roles { get => Roles_; set { SetProperty(ref Roles_, value); } }

        private List<RoleAuth> Auths_;
        /// <summary>
        /// 认证模块
        /// </summary>
        public List<RoleAuth> Auths { get => Auths_; set { SetProperty(ref Auths_, value); } }

        /// <summary>
        /// 退出登录
        /// </summary>
        /// <summary>当前用户显示名（未登录显示“登录”）</summary>
        public string ShowName => User?.ShowName ?? Loc.T("登录");

        /// <summary>语言切换后刷新显示名绑定</summary>
        public void NotifyLanguageChanged()
        {
            OnPropertyChanged(nameof(User));
            OnPropertyChanged(nameof(ShowName));
        }

        public void LogOut()
        {
            IsLogin = false;
            User = null;
            Roles = new List<Role>();
            Auths = new List<RoleAuth>();
        }

        /// <summary>
        /// 使用最高权限登录
        /// </summary>
        /// <param name="isOnLine">在线模式，true咱数据库里面去找管理员用户，fasle自动虚拟一个管理员用户</param>
        public void LoginAdmin(bool isOnLine = true)
        {
            User = isOnLine ? UserDb.db.Select<User>().Where(o => o.IsAdmin).First() : new User() { Id = 0, UserName = "admin", NickName = "管理员", Password = "", IsAdmin = true };
            Roles = new List<Role>();
            Auths = new List<RoleAuth>();
            IsLogin = true;
            OnPropertyChanged(nameof(ShowName));
        }

        public void Login(User user)
        {
            if (user == null)
                return;

            User = user;
            Roles = User.GetRoles();
            Auths = User.GetAuths();
            IsLogin = true;
            OnPropertyChanged(nameof(ShowName));
        }
    }
}