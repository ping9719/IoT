using CommunityToolkit.Mvvm.ComponentModel;
using FreeSql;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using Ping9719.AvaloniaEx;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Ping9719.IoT.Demo
{
    public partial class DataChartViewModel : ViewModelBase
    {
        [ObservableProperty]
        public partial bool IsLoad { get; set; }

        #region 筛选
        /// <summary>
        /// 所有年
        /// </summary>
        [ObservableProperty]
        public partial List<int> YearAll { get; set; } = new List<int>();

        private int? Year_;
        /// <summary>
        /// 年
        /// </summary>
        public int? Year { get => Year_; set { SetProperty(ref Year_, value); UpdataMonth(); } }

        /// <summary>
        /// 所有月
        /// </summary>
        [ObservableProperty]
        public partial List<int> MonthAll { get; set; } = new List<int>();

        private int? Month_;
        /// <summary>
        /// 月
        /// </summary>
        public int? Month { get => Month_; set { SetProperty(ref Month_, value); StatChart(); } }
        #endregion

        #region 图表
        public ISeries[] Series { get; set; } = new ISeries[]
        {
            new LineSeries<int> { Stroke=new SolidColorPaint(SKColors.DeepSkyBlue),Name = "数量", Values = null  },
            new LineSeries<int> { Stroke=new SolidColorPaint(SKColors.Crimson),Name = "不合格", Values = null  },
            new LineSeries<int> { Stroke=new SolidColorPaint(SKColors.LimeGreen),Name = "合格", Values = null  },
        };

        public Axis[] XAxes { get; set; } = new Axis[]
        {
            new Axis{ Name = "日期",MinStep=1, Labels=new string[]{ }}
        };

        public Axis[] YAxes { get; set; } = new Axis[]
        {
            new Axis{ Name = "",MinLimit=0}
        };
        #endregion

        #region 方法
        /// <summary>
        /// 更新年
        /// </summary>
        public async Task UpdataYear()
        {
            try
            {
                IsLoad = true;
                YearAll = await DataDb.db.Select<MyTestTable>()
                    .GroupBy(o => o.Time.Year)
                    .OrderByDescending(o => o.Key)
                    .ToListAsync<int>(o => o.Key);
            }
            catch (Exception ex)
            {
                YearAll = new List<int>();
                WindowNotification.Error("刷新数据失败：" + ex.Message);
            }
            finally
            {
                Year = YearAll?.FirstOrDefault();
            }
        }

        /// <summary>
        /// 更新月
        /// </summary>
        public async void UpdataMonth()
        {
            try
            {
                IsLoad = true;
                if (!YearAll.Any() || Year == null)
                    return;

                var dt1 = new DateTime(Year.Value, 1, 1);
                var dt2 = dt1.AddYears(1);
                MonthAll = await DataDb.db.Queryable<MyTestTable>()
                    .Where(o => o.Time > dt1 && o.Time < dt2)
                    .GroupBy(o => o.Time.Month)
                    .OrderBy(o => o.Key)
                    .ToListAsync<int>(o => o.Key);
            }
            catch (Exception ex)
            {
                MonthAll = new List<int>();
                WindowNotification.Error("刷新数据失败：" + ex.Message);
            }
            finally
            {
                Month = MonthAll?.LastOrDefault();
            }
        }

        /// <summary>
        /// 点击刷新
        /// </summary>
        public void ButStatChart()
        {
            if (IsLoad)
            {
                WindowNotification.Info("有任务正在进行");
                return;
            }

            if (!YearAll.Any() || !MonthAll.Any() || Year == null || Month == null)
            {
                WindowNotification.Info("没有选择年份或月份");
                return;
            }

            StatChart();
        }

        /// <summary>
        /// 刷新统计信息
        /// </summary>
        public async void StatChart()
        {
            try
            {
                if (!YearAll.Any() || !MonthAll.Any() || Year == null || Month == null)
                {
                    Series[0].Values = null;
                    Series[1].Values = null;
                    Series[2].Values = null;
                    return;
                }

                IsLoad = true;
                await Task.Delay(200);

                var year = Year.Value;
                var month = Month.Value;

                var dt1 = new DateTime(year, month, 1);
                var dt2 = dt1.AddMonths(1);

                //从数据库中查询、统计数量
                var dbdata = await DataDb.db.Select<MyTestTable>()
                .Where(o => o.Time > dt1 && o.Time < dt2)
                .OrderBy(o => o.Time.Day)
                .GroupBy(o => o.Time.Day)
                .ToListAsync(o => new
                {
                    day = o.Key,
                    count = SqlExt.AggregateCount(o.Value.Id),
                    okCount = SqlExt.AggregateCount(o.Value.Status == "合格" ? "" : null),
                    notCount = SqlExt.AggregateCount(o.Value.Status != "合格" ? "" : null),
                });

                XAxes[0].Labels = dbdata.Select(o => o.day.ToString()).ToArray();
                Series[0].Values = dbdata.Select(o => o.count).ToArray();
                Series[1].Values = dbdata.Select(o => o.notCount).ToArray();
                Series[2].Values = dbdata.Select(o => o.okCount).ToArray();
            }
            catch (Exception ex)
            {
                WindowNotification.Error("刷新数据失败：" + ex.Message);
            }
            finally
            {
                IsLoad = false;
            }
        }
        #endregion
    }
}
