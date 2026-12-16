using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Platform.Storage;
using BaseUi;
using CommunityToolkit.Mvvm.ComponentModel;
using FreeSql;
using FreeSql.Internal.Model;
using MiniExcelLibs;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    public partial class DataListWarnInfoViewModel : ViewModelBase
    {
        /// <summary>
        /// 列表数据
        /// </summary>
        [ObservableProperty]
        public partial List<WarnInfoItemDb> DataList { get; set; } = new List<WarnInfoItemDb>();

        [ObservableProperty]
        public partial bool IsLoad { get; set; } = false;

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

        [ObservableProperty]
        public partial string Info3 { get; set; }
        #endregion

        #region 页码
        private int PageSize_ = 30;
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
                    SuggestedFileName = "警告信息记录",
                    FileTypeChoices = new FilePickerFileType[]
                    {
                    new FilePickerFileType("Excel文档"){ Patterns=new string[]{"*.xlsx" } },
                    new FilePickerFileType("CSV文档"){ Patterns=new string[]{ "*.csv" } },
                    },
                    DefaultExtension = "xlsx",
                    ShowOverwritePrompt = true,
                });

                if (file == null || file.Path == null)
                    return;

                string path = file.Path.LocalPath;
                
                //1.查询数据库，加入筛选条件，并按照时间倒序排序，并导出指定列
                var dbData = WarnInfoDb.db.Select<WarnInfoItemDb>()
                .WhereIf(TimeGo != null, o => o.TimeGo > TimeGo)
                .WhereIf(TimeTo != null, o => o.TimeGo < TimeTo)
                .WhereIf(!string.IsNullOrWhiteSpace(Info1), o => o.Source.StartsWith(Info1.Trim()))
                .WhereIf(!string.IsNullOrWhiteSpace(Info2), o => o.Level.StartsWith(Info2.Trim()))
                .WhereIf(!string.IsNullOrWhiteSpace(Info3), o => o.Text.Contains(Info3.Trim()))
                .OrderByDescending(o => o.TimeGo)
                .ToSql(o => new
                {
                    来源 = o.Source,
                    文本信息 = o.Text,
                    级别 = o.Level,
                    解决方案 = o.Solution,
                    警告类型 = o.WarnType,
                    开始时间 = o.TimeGo.ToString("yyyy-MM-dd HH:mm:ss"),
                    结束时间 = o.TimeTo.HasValue ? o.TimeTo.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                }, FieldAliasOptions.AsProperty);

                //2.导出为Excel，使用内存缓存的方式，防止数据量过大导致内存泄露
                await WarnInfoDb.db.Ado.ExecuteReaderAsync((a) =>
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
                await Task.Delay(200);

                //1.查询数据库，加入筛选条件，并按照时间倒序排序
                var dbData = WarnInfoDb.db.Queryable<WarnInfoItemDb>()
                .WhereIf(TimeGo != null, o => o.TimeGo > TimeGo)
                .WhereIf(TimeTo != null, o => o.TimeGo < TimeTo)
                .WhereIf(!string.IsNullOrWhiteSpace(Info1), o => o.Source.StartsWith(Info1.Trim()))
                .WhereIf(!string.IsNullOrWhiteSpace(Info2), o => o.Level.StartsWith(Info2.Trim()))
                .WhereIf(!string.IsNullOrWhiteSpace(Info3), o => o.Text.Contains(Info3.Trim()))
                .OrderByDescending(o => o.TimeGo);

                //2.开始分页（方式1）
                PagingInfo pagingInfo = new PagingInfo(PageIndex, PageSize);
                DataList = await dbData.Page(pagingInfo).ToListAsync();
                PageCount = pagingInfo.PageCount;

                //2.开始分页（方式2）高效率
                //DataList = await dbData.Page(PageIndex, PageSize).ToListAsync();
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
    }
}
