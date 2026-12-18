using BaseUi;
using CommunityToolkit.Mvvm.ComponentModel;
using FreeSql;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MiniExcelLibs;
using Ping9719.AvaloniaEx;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 历史数据：条件查询、分页、统计、趋势图、导出
    /// </summary>
    public partial class HistoryViewModel : ViewModelBase
    {
        public List<DeviceConfig> DeviceList { get; private set; } = new();
        public List<PointConfig> PointList { get; private set; } = new();
        public List<string> QualityItems { get; } = new() { Loc.T("全部"), "Good", "Bad" };

        [ObservableProperty]
        public partial DeviceConfig FilterDevice { get; set; }

        [ObservableProperty]
        public partial PointConfig FilterPoint { get; set; }

        [ObservableProperty]
        public partial DateTimeOffset? StartDate { get; set; } = DateTimeOffset.Now.AddDays(-1);

        [ObservableProperty]
        public partial DateTimeOffset? EndDate { get; set; } = DateTimeOffset.Now.AddDays(1);

        [ObservableProperty]
        public partial string QualityFilter { get; set; } = Loc.T("全部");

        [ObservableProperty]
        public partial List<HistoryRecord> DataList { get; set; } = new();

        [ObservableProperty]
        public partial bool IsLoad { get; set; }

        [ObservableProperty]
        public partial string StatsText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial ISeries[] Series { get; set; } = Array.Empty<ISeries>();

        [ObservableProperty]
        public partial Axis[] XAxes { get; set; } = Array.Empty<Axis>();

        [ObservableProperty]
        public partial Axis[] YAxes { get; set; } = Array.Empty<Axis>();

        /// <summary>
        /// 是否选了点位并画出了趋势图
        /// </summary>
        [ObservableProperty]
        public partial bool HasChart { get; set; }

        /// <summary>
        /// 查询结果是否为空
        /// </summary>
        [ObservableProperty]
        public partial bool HasData { get; set; }

        private int PageSize_ = 50;
        public int PageSize { get => PageSize_; set { SetProperty(ref PageSize_, value); Query(); } }

        private int PageIndex_ = 1;
        public int PageIndex { get => PageIndex_; set { SetProperty(ref PageIndex_, value); Query(); } }

        private List<DateTimePoint>? chartValues;
        private string chartUnit = string.Empty;
        private string chartName = string.Empty;

        /// <summary>
        /// 按当前实际主题（浅色/暗色）重建趋势图配色
        /// </summary>
        public void RefreshChartTheme()
        {
            if (chartValues != null && chartValues.Count > 0)
                BuildChart();
        }

        private void ClearChart()
        {
            Series = Array.Empty<ISeries>();
            XAxes = Array.Empty<Axis>();
            YAxes = Array.Empty<Axis>();
            HasChart = false;
        }

        private void BuildChart()
        {
            if (chartValues == null || chartValues.Count == 0)
            {
                ClearChart();
                return;
            }

            var isDark = ThemeService.IsDark;
            var lineColor = SKColor.Parse(isDark ? "#5B8DEF" : "#2F6FED");
            var textColor = SKColor.Parse(isDark ? "#9AA3B2" : "#6B7280");
            var pointFill = SKColor.Parse(isDark ? "#22262E" : "#FFFFFF");
            var unit = chartUnit;

            Series = new ISeries[]
            {
                new LineSeries<DateTimePoint>
                {
                    Values = chartValues,
                    Name = chartName,
                    GeometrySize = 2,
                    LineSmoothness = 0,
                    Fill = null,
                    Stroke = new SolidColorPaint(lineColor, 2),
                    GeometryStroke = new SolidColorPaint(lineColor, 2),
                    GeometryFill = new SolidColorPaint(pointFill),
                }
            };
            XAxes = new[]
            {
                new Axis
                {
                    Labeler = value =>
                    {
                        var ticks = (long)value;
                        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
                            return string.Empty;
                        return new DateTime(ticks).ToString("HH:mm:ss");
                    },
                    UnitWidth = TimeSpan.FromSeconds(1).Ticks,
                    MinStep = TimeSpan.FromSeconds(1).Ticks,
                    LabelsPaint = new SolidColorPaint(textColor),
                    TextSize = 11,
                }
            };
            YAxes = new[]
            {
                new Axis
                {
                    Labeler = value => value.ToString("0.###") + (string.IsNullOrEmpty(unit) ? "" : " " + unit),
                    LabelsPaint = new SolidColorPaint(textColor),
                    TextSize = 11,
                }
            };
            HasChart = true;
        }

        [ObservableProperty]
        public partial int PageCount { get; set; } = 1;

        public void Init()
        {
            if (!DataDb.IsEnabled)
                return;
            var allOption = new DeviceConfig { Id = 0, Name = Loc.T("全部设备") };
            DeviceList = new List<DeviceConfig> { allOption };
            DeviceList.AddRange(DataDb.db.Select<DeviceConfig>().OrderBy(o => o.Id).ToList());
            OnPropertyChanged(nameof(DeviceList));
            FilterDevice = allOption;
            Query();
        }

        partial void OnFilterDeviceChanged(DeviceConfig value)
        {
            PointList = value == null || value.Id <= 0
                ? DataDb.db.Select<PointConfig>().OrderBy(o => o.DeviceId).OrderBy(o => o.Id).ToList()
                : DataDb.db.Select<PointConfig>().Where(o => o.DeviceId == value.Id).OrderBy(o => o.Id).ToList();
            OnPropertyChanged(nameof(PointList));
            FilterPoint = null;
        }

        private FreeSql.ISelect<HistoryRecord> BuildQuery()
        {
            var deviceId = FilterDevice?.Id ?? 0;
            var pointId = FilterPoint?.Id ?? 0;
            var start = StartDate?.DateTime ?? DateTime.MinValue;
            var end = EndDate?.DateTime ?? DateTime.MaxValue;
            var quality = QualityFilter;

            return DataDb.db.Select<HistoryRecord>()
                .WhereIf(deviceId > 0, o => o.DeviceId == deviceId)
                .WhereIf(pointId > 0, o => o.PointId == pointId)
                .Where(o => o.Time >= start && o.Time <= end)
                .WhereIf(quality == "Good" || quality == "Bad", o => o.Quality == quality);
        }

        /// <summary>
        /// 查询
        /// </summary>
        public async void Query()
        {
            if (!DataDb.IsEnabled || IsLoad)
                return;
            IsLoad = true;
            try
            {
                var q = BuildQuery();
                var paging = new PagingInfo(PageIndex, PageSize);
                DataList = await q.OrderByDescending(o => o.Time).Page(paging).ToListAsync();
                PageCount = paging.PageCount;
                HasData = DataList.Count > 0;

                //统计
                var count = paging.Count;
                if (count > 0)
                {
                    var innerSql = BuildQuery().Where(o => o.ValueNum != null).ToSql();
                    var aggSql = $"SELECT COUNT(*) AS Cnt, MIN(ValueNum) AS Min, MAX(ValueNum) AS Max, AVG(ValueNum) AS Avg FROM ({innerSql}) t";
                    var s = await Task.Run(() => DataDb.db.Ado.QuerySingle<StatRow>(aggSql, null));
                    if (count > 0 && (s?.Cnt ?? 0) > 0)
                        StatsText = Loc.F("共 {0} 条；数值样本 {1} 条，最小 {2:F3}，最大 {3:F3}，平均 {4:F3}", count, s.Cnt, s.Min, s.Max, s.Avg);
                    else
                        StatsText = Loc.F("共 {0} 条；无数值样本", count);
                }
                else
                {
                    StatsText = Loc.T("共 0 条");
                }

                //趋势图（选了点位才画；取最近的 500 个数值点，按时间正序）
                if (FilterPoint != null)
                {
                    var records = await BuildQuery().Where(o => o.ValueNum != null)
                        .OrderByDescending(o => o.Time).Take(500).ToListAsync();
                    records.Reverse();
                    ApplyChart(records, FilterPoint.Name, FilterPoint.Unit ?? string.Empty);
                }
                else
                {
                    chartValues = null;
                    ClearChart();
                }
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("查询失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        private void ApplyChart(List<HistoryRecord> records, string name, string unit)
        {
            var values = records.Select(o => new DateTimePoint(o.Time, o.ValueNum ?? 0)).ToList();
            chartValues = values.Count > 0 ? values : null;
            chartUnit = unit ?? string.Empty;
            chartName = name ?? string.Empty;
            BuildChart();
        }

        /// <summary>显示当前点位全部数值点的趋势图</summary>
        public async void ShowChart() => await LoadChartAsync(false);

        /// <summary>仅显示当前点位 Good 数据的趋势图</summary>
        public async void ShowChartGood() => await LoadChartAsync(true);

        private async Task LoadChartAsync(bool goodOnly)
        {
            if (!DataDb.IsEnabled || IsLoad)
                return;
            if (FilterPoint == null)
            {
                WindowNotification.Info(Loc.T("请选择具体点位。"));
                return;
            }
            IsLoad = true;
            try
            {
                var deviceId = FilterDevice?.Id ?? 0;
                var pointId = FilterPoint.Id;
                var start = StartDate?.DateTime ?? DateTime.MinValue;
                var end = EndDate?.DateTime ?? DateTime.MaxValue;
                var records = await DataDb.db.Select<HistoryRecord>()
                    .WhereIf(deviceId > 0, o => o.DeviceId == deviceId)
                    .Where(o => o.PointId == pointId && o.ValueNum != null && o.Time >= start && o.Time <= end)
                    .WhereIf(goodOnly, o => o.Quality == "Good")
                    .OrderByDescending(o => o.Time).Take(500).ToListAsync();
                records.Reverse();
                ApplyChart(records, goodOnly ? FilterPoint.Name + " (Good)" : FilterPoint.Name, FilterPoint.Unit ?? string.Empty);
                if (!HasChart)
                    WindowNotification.Info(Loc.T("没有可绘制的数值数据。"));
            }
            catch (Exception ex)
            {
                WindowNotification.Error(Loc.T("查询失败：") + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }

        /// <summary>
        /// 导出 Excel/CSV
        /// </summary>
        public async void Export()
        {
            if (!AuthConverter.IsAuth((int)AuthEnum.数据导出))
            {
                WindowNotification.Warning(Loc.T("没有数据导出权限。"));
                return;
            }
            if (!DataDb.IsEnabled || IsLoad)
                return;
            IsLoad = true;
            try
            {
                var topLevel = TopLevel.GetTopLevel(WindowHelper.GetActiveOrMainWindow());
                var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = Loc.T("导出历史数据"),
                    SuggestedFileName = $"历史数据{DateTime.Now:yyMMddHHmm}",
                    DefaultExtension = "xlsx",
                    FileTypeChoices = new[]
                    {
                        new FilePickerFileType(Loc.T("Excel文档")){ Patterns = new[]{ "*.xlsx" } },
                        new FilePickerFileType(Loc.T("CSV文档")){ Patterns = new[]{ "*.csv" } },
                    },
                });
                if (file == null)
                    return;

                //按界面选择的设备/点位名称导出，方便阅读
                var sql = BuildQuery().OrderByDescending(o => o.Time).ToSql(o => new
                {
                    时间 = o.Time.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                    设备Id = o.DeviceId,
                    点位 = o.PointName,
                    值 = o.ValueText,
                    数值 = o.ValueNum,
                    质量 = o.Quality,
                }, FieldAliasOptions.AsProperty);

                await DataDb.db.Ado.ExecuteReaderAsync((a) =>
                {
                    return MiniExcel.SaveAsAsync(file.Path.LocalPath, a.Object, overwriteFile: true);
                }, sql);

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

        private class StatRow
        {
            public long Cnt { get; set; }
            public double? Min { get; set; }
            public double? Max { get; set; }
            public double? Avg { get; set; }
        }
    }
}
