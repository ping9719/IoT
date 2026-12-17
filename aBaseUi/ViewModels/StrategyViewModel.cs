using Ping9719.AvaloniaEx;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 采集策略
    /// </summary>
    public partial class StrategyViewModel : ListViewModelBase<StrategyConfig>
    {
        public override async void UpdateList()
        {
            if (Busy())
                return;
            IsLoad = true;
            try
            {
                DataList = await Task.Run(() => DataDb.db.Select<StrategyConfig>().OrderBy(o => o.Id).ToList());
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("加载策略失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        public override void Save()
        {
            if (Busy())
                return;
            try
            {
                if (Dialog == null)
                {
                    IsOpen = false;
                    return;
                }
                if (string.IsNullOrWhiteSpace(Dialog.Name))
                {
                    WindowNotification.Info(Loc.T("策略名称不能为空。"));
                    return;
                }
                if (Dialog.PeriodMs < 50)
                {
                    WindowNotification.Info(Loc.T("采集周期不能小于50毫秒。"));
                    return;
                }

                if (Dialog.Id == 0)
                    DataDb.db.Insert(Dialog).ExecuteAffrows();
                else
                    DataDb.db.Update<StrategyConfig>().SetSource(Dialog).ExecuteAffrows();

                IsOpen = false;
                WindowNotification.Success(Loc.T("保存成功。"));
                UpdateList();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("保存失败：") + ex.Message);
            }
        }

        public override async Task Delete(StrategyConfig obj)
        {
            if (Busy())
                return;
            if (DataDb.db.Select<DeviceConfig>().Any(o => o.StrategyId == obj.Id))
            {
                WindowNotification.Info(Loc.T("有设备正在使用该策略，不能删除。"));
                return;
            }
            var ok = await MessageBoxTip.Show($"确认删除策略[{obj.Name}]吗？", Loc.T("删除"), new[] { Loc.T("确认"), Loc.T("取消") });
            if (ok != Loc.T("确认"))
                return;
            try
            {
                DataDb.db.Delete<StrategyConfig>(obj).ExecuteAffrows();
                WindowNotification.Success(Loc.T("删除成功。"));
                UpdateList();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("删除失败：") + ex.Message);
            }
        }
    }
}
