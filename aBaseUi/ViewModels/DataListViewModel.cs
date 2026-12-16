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
    public partial class DataListViewModel : ViewModelBase
    {
        /// <summary>
        /// 列表数据
        /// </summary>
        [ObservableProperty]
        public partial List<MyTestTable> DataList { get; set; } = new List<MyTestTable>();

        #region 进度
        [ObservableProperty]
        public partial bool IsLoad { get; set; }
        #endregion

        #region 筛选
        /// <summary>
        /// 开始时间（默认只显示今天开始的数据）
        /// </summary>
        [ObservableProperty]
        public partial DateTime? TimeGo { get; set; } = DateTime.Now.Date;

        /// <summary>
        /// 结束时间
        /// </summary>
        [ObservableProperty]
        public partial DateTime? TimeTo { get; set; }

        [ObservableProperty]
        public partial string Info1 { get; set; }

        [ObservableProperty]
        public partial string Info2 { get; set; }
        #endregion

        #region 页码
        private int PageSize_ = 20;
        /// <summary>
        /// 页大小
        /// </summary>
        public int PageSize { get => PageSize_; set { SetProperty(ref PageSize_, value); Query(); } }

        private int PageIndex_ = 1;
        /// <summary>
        /// 当前页
        /// </summary>
        public int PageIndex { get => PageIndex_; set { SetProperty(ref PageIndex_, value); Query(); } }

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
                WindowNotification.Info("有任务正在进行，请稍等片刻。");
                return;
            }

            IsLoad = true;
            try
            {
                var topLevel = TopLevel.GetTopLevel(WindowHelper.GetActiveOrMainWindow());
                if (topLevel == null)
                {
                    WindowNotification.Info("没有发现窗体。");
                    return;
                }

                var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = "保存文件",
                    SuggestedFileName = $"信息记录{DateTime.Now.ToString("yyMMddHHmm")}",
                    FileTypeChoices = new FilePickerFileType[]
                    {
                    new FilePickerFileType("Excel文档"){ Patterns=new string[]{"*.xlsx" } },
                    new FilePickerFileType("CSV文档"){ Patterns=new string[]{ "*.csv" } },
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
                var dbData = QueryWhere(true)
                .ToSql(o => new
                {
                    信息1 = o.Info1,
                    信息2 = o.Info2,
                    状态结果 = o.Status,
                    创建时间 = o.Time.ToString("yyyy-MM-dd HH:mm:ss"),
                }, FieldAliasOptions.AsProperty);

                //2.导出为Excel，使用内存缓存的方式，防止数据量过大导致内存泄露
                await DataDb.db.Ado.ExecuteReaderAsync((a) =>
                {
                    return MiniExcel.SaveAsAsync(path, a.Object, overwriteFile: true);
                }, dbData);

                WindowNotification.Success("导出成功。");
            }
            catch (Exception ex)
            {
                WindowNotification.Error("导出失败：" + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }

        }

        /// <summary>
        /// 更新信息
        /// </summary>
        public async void Query()
        {
            if (IsLoad)
            {
                WindowNotification.Info("有任务正在进行，请稍等片刻。");
                return;
            }
            IsLoad = true;

            try
            {
                DeleteIds.Clear();
                await Task.Delay(200);

                //开始分页（方式1）
                PagingInfo pagingInfo = new PagingInfo(PageIndex, PageSize);
                DataList = await QueryWhere(false).Page(pagingInfo).ToListAsync();
                PageCount = pagingInfo.PageCount;

                //2.开始分页（方式2）高效率
                //DataList = await QueryWhere(false).Page(PageIndex, PageSize).ToListAsync();
                //PageCount = -1;
            }
            catch (Exception ex)
            {
                WindowNotification.Error("加载数据失败：" + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        /// <summary>
        /// 查询数据库，加入筛选条件，并按照时间倒序排序
        /// </summary>
        private ISelect<MyTestTable> QueryWhere(bool isExport = false)
        {
            return DataDb.db.Queryable<MyTestTable>()
            .WhereIf(TimeGo != null, o => o.Time > TimeGo)
            .WhereIf(TimeTo != null, o => o.Time < TimeTo)
            .WhereIf(!string.IsNullOrWhiteSpace(Info1), o => o.Info1.StartsWith(Info1.Trim()))
            .WhereIf(!string.IsNullOrWhiteSpace(Info2), o => o.Info2.StartsWith(Info2.Trim()))
            .OrderByDescending(o => o.Id);
        }

        #region 编辑（增加，删除，保存）
        public void Add()
        {
            if (IsLoad)
            {
                WindowNotification.Info("有任务正在进行，请稍等片刻。");
                return;
            }

            IsLoad = true;
            try
            {
                DataList.Insert(0, new MyTestTable());
                DataList = DataList.ToList();
                WindowNotification.Success("已新增，点击保存生效。");
            }
            catch (Exception ex)
            {
                WindowNotification.Error("新增失败：" + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        public void Save()
        {
            if (IsLoad)
            {
                WindowNotification.Info("有任务正在进行，请稍等片刻。");
                return;
            }

            IsLoad = true;
            var isOk = false;
            try
            {
                DataDb.db.Ado.Transaction(() =>
                {
                    DataDb.db.Update<MyTestTable>().SetSource(DataList.Where(o => o.Id > 0).ToList()).ExecuteAffrows();
                    DataDb.db.Insert<MyTestTable>(DataList.Where(o => o.Id == 0).ToList()).ExecuteAffrows();
                    DataDb.db.Delete<MyTestTable>().Where(o => DeleteIds.Contains(o.Id)).ExecuteAffrows();
                });

                isOk = true;
                WindowNotification.Success("保存成功。");
            }
            catch (Exception ex)
            {
                WindowNotification.Error("保存失败：" + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }

            if (isOk)
                Query();
        }

        private List<long> DeleteIds = new List<long>();
        public void Delete(MyTestTable obj)
        {
            if (IsLoad)
            {
                WindowNotification.Info("有任务正在进行，请稍等片刻。");
                return;
            }

            IsLoad = true;
            try
            {
                if (obj.Id > 0)
                    DeleteIds.Add(obj.Id);

                DataList.Remove(obj);
                DataList = DataList.ToList();
                WindowNotification.Success("已删除，点击保存生效。");
            }
            catch (Exception ex)
            {
                WindowNotification.Error("删除失败：" + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }
        #endregion
    }
}
