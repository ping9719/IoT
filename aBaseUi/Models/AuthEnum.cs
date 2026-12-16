using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 认证项
    /// </summary>
    public enum AuthEnum
    {
        /* 注意：枚举的值必须大于0 ，可以标注 [Description("角色")] 来改变显示名称*/

        生产 = 1000,
        调试 = 2000,
        数据 = 3000,

        [EnumTree(new[] { 用户管理, 角色管理 })]
        用户 = 4000,
            [EnumTree( new[] { 用户新增, 用户导出, 用户删除, 用户修改 })]
            用户管理 = 4100,
                用户新增 = 4110, 用户导出, 用户删除, 用户修改,

            [EnumTree(new[] { 角色新增, 角色导出, 角色删除, 角色修改 })]
            角色管理 = 4200,
                角色新增 = 4210, 角色导出, 角色删除, 角色修改,

        设置 = 5000,
    }

    public class EnumTreeAttribute : Attribute
    {
        public EnumTreeAttribute() { }

        public EnumTreeAttribute(AuthEnum parent)
        {
            Parent = parent;
        }

        public EnumTreeAttribute(AuthEnum[] childs)
        {
            Childs = childs;
        }

        public EnumTreeAttribute(AuthEnum parent, AuthEnum[] childs)
        {
            Parent = parent;
            Childs = childs;
        }

        /// <summary>
        /// 父级
        /// </summary>
        public AuthEnum? Parent { get; set; } = null;
        /// <summary>
        /// 子级
        /// </summary>
        public AuthEnum[]? Childs { get; set; } = null;
    }
}
