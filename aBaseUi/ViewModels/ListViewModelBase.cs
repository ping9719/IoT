using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 列表 + 弹框编辑 的通用基类（沿用旧 UserDb 那套交互模式）
    /// </summary>
    public abstract partial class ListViewModelBase<T> : ViewModelBase where T : class, new()
    {
        [ObservableProperty]
        public partial List<T> DataList { get; set; } = new List<T>();

        [ObservableProperty]
        public partial bool IsOpen { get; set; }

        [ObservableProperty]
        public partial string DialogHead { get; set; } = Loc.T("编辑");

        [ObservableProperty]
        public partial T Dialog { get; set; }

        [ObservableProperty]
        public partial bool IsLoad { get; set; }

        /// <summary>
        /// 刷新列表
        /// </summary>
        public abstract void UpdateList();

        public virtual void Add()
        {
            if (IsLoad)
                return;
            Dialog = new T();
            DialogHead = Loc.T("新增");
            IsOpen = true;
        }

        public virtual void Edit(T obj)
        {
            if (IsLoad)
                return;
            Dialog = obj;
            DialogHead = Loc.T("编辑");
            IsOpen = true;
        }

        public abstract Task Delete(T obj);

        public abstract void Save();

        protected bool Busy()
        {
            if (IsLoad)
            {
                WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                return true;
            }
            return false;
        }
    }
}
