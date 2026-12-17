using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BaseUi;
using CommunityToolkit.Mvvm.ComponentModel;
using FreeSql;
using MiniExcelLibs;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class RoleViewModel : ViewModelBase
    {
        /// <summary>
        /// 列表数据
        /// </summary>
        [ObservableProperty]
        public partial List<Role> DataList { get; set; }

        #region 弹框
        [ObservableProperty]
        public partial bool IsOpen { get; set; } = true;

        [ObservableProperty]
        public partial string DialogHead { get; set; } = Loc.T("角色信息");


        [ObservableProperty]
        public partial Role Dialog { get; set; }

        [ObservableProperty]
        public partial List<RoleTreeViewModel> AuthTree { get; set; }
        #endregion

        #region 进度
        [ObservableProperty]
        public partial bool IsLoad { get; set; }
        #endregion

        #region 筛选
        [ObservableProperty]
        public partial string Info1 { get; set; }
        #endregion

        #region 页码
        private int PageSize_ = 20;
        /// <summary>
        /// 页大小
        /// </summary>
        public int PageSize { get => PageSize_; set { SetProperty(ref PageSize_, value); UpdateList(); } }

        private int PageIndex_ = 1;
        /// <summary>
        /// 当前页
        /// </summary>
        public int PageIndex { get => PageIndex_; set { SetProperty(ref PageIndex_, value); UpdateList(); } }

        /// <summary>
        /// 最大页数
        /// </summary>
        [ObservableProperty]
        public partial int PageCount { get; set; }
        #endregion

        /// <summary>
        /// 导出为excel
        /// </summary>
        public async void ExportExcel()
        {
            if (IsLoad)
            {
                WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                return;
            }

            IsLoad = true;
            try
            {
                var topLevel = TopLevel.GetTopLevel(WindowHelper.GetActiveOrMainWindow());
                if (topLevel == null)
                {
                    WindowNotification.Info(Loc.T("没有发现窗体。"));
                    return;
                }

                var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = Loc.T("保存文件"),
                    SuggestedFileName = $"信息记录{DateTime.Now.ToString("yyMMddHHmm")}",
                    FileTypeChoices = new FilePickerFileType[]
                    {
                    new FilePickerFileType(Loc.T("Excel文档")){ Patterns=new string[]{"*.xlsx" } },
                    new FilePickerFileType(Loc.T("CSV文档")){ Patterns=new string[]{ "*.csv" } },
                    },
                    DefaultExtension = "xlsx",
                    ShowOverwritePrompt = true,
                });

                if (file == null || file.Path == null)
                {
                    IsLoad = false;
                    return;
                }

                string path = file.Path.LocalPath;

                //1.查询数据库，加入筛选条件，并按照时间倒序排序，并导出指定列
                var dbData = UserDb.db.Queryable<Role>()
                .WhereIf(!string.IsNullOrWhiteSpace(Info1), o => o.Name.Contains(Info1.Trim()))
                .OrderByDescending(o => o.Id)
                .ToSql(o => new
                {
                    角色名 = o.Name,
                    创建时间 = o.Time.ToString("yyyy-MM-dd HH:mm:ss"),
                }, FieldAliasOptions.AsProperty);

                //2.导出为Excel，使用内存缓存的方式，防止数据量过大导致内存泄露
                await WarnInfoDb.db.Ado.ExecuteReaderAsync((a) =>
                {
                    return MiniExcel.SaveAsAsync(path, a.Object, overwriteFile: true);
                }, dbData);

                WindowNotification.Success(Loc.T("导出成功。"));
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("导出失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }

        }

        /// <summary>
        /// 更新信息
        /// </summary>
        public async void UpdateList()
        {
            if (IsLoad)
            {
                WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                return;
            }
            IsLoad = true;

            try
            {
                await Task.Delay(200);

                //1.查询数据库，加入筛选条件，并按照时间倒序排序
                var dbData = UserDb.db.Queryable<Role>()
                    .WhereIf(!string.IsNullOrWhiteSpace(Info1), o => o.Name.Contains(Info1.Trim()))
                    .OrderByDescending(o => o.Id);

                //2.开始分页（方式1）
                PagingInfo pagingInfo = new PagingInfo(PageIndex, PageSize);
                DataList = await dbData.Page(pagingInfo).ToListAsync();
                PageCount = pagingInfo.PageCount;

                //模块处理
                if (DataList.Any())
                {
                    //var ra = UserDb.db.Queryable<RoleAuth>().Where(o => o.RoleId >= DataList.Last().Id && o.RoleId <= DataList.First().Id).ToList();
                    //var a = Auth.GetAuths();
                    //foreach (var item in DataList)
                    //{
                    //    item.Auths = a.Select(o => new RoleAuth()
                    //    {
                    //        Id = ra.FirstOrDefault(p => p.RoleId == item.Id && p.AuthId == o.Id)?.Id ?? 0,
                    //        RoleId = item.Id,
                    //        AuthId = o.Id,
                    //        AuthName = o.Name,
                    //        IsCheck = ra.Any(p => p.RoleId == item.Id && p.AuthId == o.Id),
                    //    }).ToList();
                    //}
                    var ra = UserDb.db.Queryable<RoleAuth>().Where(o => o.RoleId >= DataList.Last().Id && o.RoleId <= DataList.First().Id).ToList();
                    foreach (var item in DataList)
                    {
                        item.Auths = ra.Where(p => p.RoleId == item.Id).ToList();
                    }
                }

                //2.开始分页（方式2）高效率
                //DataList = await dbData.Page(PageIndex, PageSize).ToListAsync();
                //PageCount = -1;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("加载数据失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        public void Add()
        {
            try
            {
                if (IsLoad)
                {
                    WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                    return;
                }

                Dialog = new Role()
                {
                    Time = DateTime.Now,
                };
                AuthTree = RoleTreeViewModel.GetTreeViewModel();
                DialogHead = Loc.T("角色信息-新增");
                IsOpen = true;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(ex);
            }
        }

        public void Edit(Role obj)
        {
            try
            {
                if (IsLoad)
                {
                    WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                    return;
                }

                AuthTree = RoleTreeViewModel.GetTreeViewModel(obj.Auths.Select(o => o.AuthId));
                Dialog = obj;
                DialogHead = Loc.T("角色信息-编辑");
                IsOpen = true;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(ex);
            }
        }

        public async Task Delete(Role obj)
        {
            try
            {
                if (IsLoad)
                {
                    WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                    return;
                }

                var aa = await MessageBoxTip.Show($"确认删除角色[{obj.Name}]吗？", Loc.T("删除"), new string[] { Loc.T("确认"), Loc.T("取消") });
                if (aa == Loc.T("确认"))
                {
                    UserDb.db.Delete<RoleAuth>().Where(o => o.RoleId == obj.Id).ExecuteAffrows();
                    UserDb.db.Delete<Role>(obj).ExecuteAffrows();
                    WindowNotification.Success(Loc.T("删除成功。"));
                    UpdateList();
                }
            }
            catch (Exception ex)
            {
                WindowNotification.Error(ex);
            }

        }

        public void Save()
        {
            try
            {
                if (IsLoad)
                {
                    WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                    return;
                }

                if (Dialog == null)
                {
                    IsOpen = false;
                    return;
                }
                else if (string.IsNullOrWhiteSpace(Dialog.Name))
                {
                    WindowNotification.Info(Loc.T("角色名不能为空。"));
                    return;
                }
                else if (Dialog.Id == 0)
                {
                    if (UserDb.db.Select<Role>().Any(o => o.Name == Dialog.Name))
                    {
                        WindowNotification.Info(Loc.T("此名称已存在。"));
                        return;
                    }
                    UserDb.db.Delete<RoleAuth>().Where(o => o.RoleId == Dialog.Id).ExecuteAffrows();
                    Dialog.Id = (int)UserDb.db.Insert<Role>(Dialog).ExecuteIdentity();
                    UserDb.db.Insert<RoleAuth>(AuthTree.ToTreeNode<RoleTreeViewModel, int>().Where(o => o.IsSelect).Select(o => new RoleAuth()
                    {
                        RoleId = Dialog.Id,
                        AuthId = o.Id,
                        AuthName = o.Name,
                    })).ExecuteInserted();
                }
                else
                {
                    if (UserDb.db.Select<Role>().Any(o => o.Id != Dialog.Id && o.Name == Dialog.Name))
                    {
                        WindowNotification.Info(Loc.T("此名称已存在。"));
                        return;
                    }
                    UserDb.db.Delete<RoleAuth>().Where(o => o.RoleId == Dialog.Id).ExecuteAffrows();
                    UserDb.db.Update<Role>(Dialog).SetSource(Dialog).ExecuteAffrows();
                    UserDb.db.Insert<RoleAuth>(AuthTree.ToTreeNode<RoleTreeViewModel, int>().Where(o => o.IsSelect).Select(o => new RoleAuth()
                    {
                        RoleId = Dialog.Id,
                        AuthId = o.Id,
                        AuthName = o.Name,
                    })).ExecuteInserted();
                }

                IsOpen = false;
                WindowNotification.Success(Loc.T("成功。"));
                UpdateList();
            }
            catch (Exception ex)
            {
                WindowNotification.Error(ex);
            }
        }

    }
}
