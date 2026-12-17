using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using BaseUi;
using CommunityToolkit.Mvvm.ComponentModel;
using FreeSql;
using MiniExcelLibs;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class UserViewModel : ViewModelBase
    {
        /// <summary>
        /// 列表数据
        /// </summary>
        [ObservableProperty]
        public partial List<User> DataList { get; set; }

        #region 弹框
        [ObservableProperty]
        public partial bool IsOpen { get; set; } = true;

        [ObservableProperty]
        public partial string DialogHead { get; set; } = Loc.T("用户信息");


        [ObservableProperty]
        public partial User Dialog { get; set; }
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
                var dbData = UserDb.db.Queryable<User>()
                .WhereIf(!string.IsNullOrWhiteSpace(Info1), o => o.NickName.Contains(Info1.Trim()) || o.UserName.Contains(Info1.Trim()))
                .OrderByDescending(o => o.Id)
                .ToSql(o => new
                {
                    用户名 = o.UserName,
                    昵称 = o.NickName,
                    超级管理员 = o.IsAdmin,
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
                var dbData = UserDb.db.Queryable<User>()
                    .WhereIf(!string.IsNullOrWhiteSpace(Info1), o => o.NickName.Contains(Info1.Trim()) || o.UserName.Contains(Info1.Trim()))
                    .OrderByDescending(o => o.Id);

                //2.开始分页（方式1）
                PagingInfo pagingInfo = new PagingInfo(PageIndex, PageSize);
                DataList = await dbData.Page(pagingInfo).ToListAsync();
                PageCount = pagingInfo.PageCount;

                //角色处理
                if (DataList.Any())
                {
                    var ur = UserDb.db.Queryable<UserRole>().Where(o => o.UserId >= DataList.Last().Id && o.UserId <= DataList.First().Id).ToList();
                    var r = UserDb.db.Queryable<Role>().ToList();
                    foreach (var item in DataList)
                    {
                        item.Roles = r.DeepCopy()!;
                        foreach (var item2 in item.Roles)
                        {
                            item2.IsCheck = ur.Any(o => o.UserId == item.Id && o.RoleId == item2.Id);
                        }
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

                Dialog = new User()
                {
                    IsAdmin = false,
                    Roles = UserDb.db.Queryable<Role>().ToList()
                };
                DialogHead = Loc.T("用户信息-新增");
                IsOpen = true;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(ex);
            }
        }

        public void Edit(User obj)
        {
            try
            {
                if (IsLoad)
                {
                    WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                    return;
                }

                Dialog = obj;
                DialogHead = Loc.T("用户信息-编辑");
                IsOpen = true;
            }
            catch (Exception ex)
            {
                WindowNotification.Error(ex);
            }
        }

        public async Task Delete(User obj)
        {
            try
            {
                if (IsLoad)
                {
                    WindowNotification.Info(Loc.T("有任务正在进行，请稍等片刻。"));
                    return;
                }

                if (obj.IsAdmin)
                {
                    WindowNotification.Info(Loc.T("不允许删除此用户。"));
                    return;
                }

                var aa = await MessageBoxTip.Show($"确认删除用户[{obj.ShowName}]吗？", Loc.T("删除"), new string[] { Loc.T("确认"), Loc.T("取消") });
                if (aa == Loc.T("确认"))
                {
                    UserDb.db.Delete<UserRole>().Where(o => o.UserId == obj.Id).ExecuteAffrows();
                    UserDb.db.Delete<User>(obj).ExecuteAffrows();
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
                else if (string.IsNullOrWhiteSpace(Dialog.UserName))
                {
                    WindowNotification.Info(Loc.T("用户名不能为空。"));
                    return;
                }
                else if (Dialog.Id == 0)
                {
                    if (UserDb.db.Select<User>().Any(o => o.UserName == Dialog.UserName))
                    {
                        WindowNotification.Info(Loc.T("此用户已存在。"));
                        return;
                    }
                    UserDb.db.Delete<UserRole>().Where(o => o.UserId == Dialog.Id).ExecuteAffrows();
                    Dialog.Id = (int)UserDb.db.Insert<User>(Dialog).ExecuteIdentity();
                    UserDb.db.Insert<UserRole>(Dialog.Roles.Where(o => o.IsCheck).Select(o => new UserRole()
                    {
                        UserId = Dialog.Id,
                        RoleId = o.Id,
                    })).ExecuteInserted();
                }
                else
                {
                    if (UserDb.db.Select<User>().Any(o => o.Id != Dialog.Id && o.UserName == Dialog.UserName))
                    {
                        WindowNotification.Info(Loc.T("此用户已存在。"));
                        return;
                    }
                    UserDb.db.Delete<UserRole>().Where(o => o.UserId == Dialog.Id).ExecuteAffrows();
                    UserDb.db.Update<User>(Dialog).SetSource(Dialog).ExecuteAffrows();
                    UserDb.db.Insert<UserRole>(Dialog.Roles.Where(o => o.IsCheck).Select(o => new UserRole()
                    {
                        UserId = Dialog.Id,
                        RoleId = o.Id,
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
