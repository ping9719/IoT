using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 简单的计数器
    /// </summary>
    public class Counter : ViewModelBase
    {
        //内部使用这个
        private int[] data;
        //内部不要使用这个
        public int this[int index]
        {
            get { return data[index]; }
            set
            {
                SetProperty(ref data[index], value);
                if (IsAutoSave && value != data[index])
                    Save();
            }
        }

        /// <summary>
        /// 持久化文件路径，如果为空则不持久化
        /// </summary>
        public string PersistPath { get; set; } = string.Empty;

        private DateTime? Time_;
        /// <summary>
        /// 上个周期的第一条数据记录的时间
        /// </summary>
        public DateTime? Time { get => Time_; private set { SetProperty(ref Time_, value); } }

        private bool IsZeroAll_ = true;
        /// <summary>
        /// 是否所有数据为0
        /// </summary>
        public bool IsZeroAll { get => IsZeroAll_; set { SetProperty(ref IsZeroAll_, value); } }

        /// <summary>
        /// 是否自动保存
        /// </summary>
        public bool IsAutoSave { get; set; } = false;

        /// <summary>
        /// 计数周期字符串，没有想好怎么做，可能会参考 Cron 来做
        /// [分 时 日 月 星期]
        /// </summary>
        public string Period { get; set; } = "* * ? * *";

        public Counter(int leng, string persistPath = null, int def = 0)
        {
            PersistPath = persistPath;
            data = new int[leng];
            for (int i = 0; i < leng; i++)
                data[i] = def;

            IsZeroAll = def == 0;
        }

        /// <summary>
        /// 加载上次的计数
        /// </summary>
        public bool Load()
        {
            try
            {
                if (string.IsNullOrEmpty(PersistPath))
                    return false;
                if (!System.IO.File.Exists(PersistPath))
                    return false;

                var ddd = System.IO.File.ReadAllLines(PersistPath);
                if (DateTime.TryParse(ddd.FirstOrDefault(), out DateTime dt))
                    Time = dt;
                else
                    Time = null;

                var vals = ddd.Skip(1).Select(o => int.TryParse(o, out int v) ? v : 0).ToArray();
                for (int i = 0; i < data.Length; i++)
                {
                    SetProperty(ref data[i], vals.ElementAtOrDefault(i), "Item");
                }
                IsZeroAll = data == null || data.All(o => o == 0);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 保存当前的计数
        /// </summary>
        public void Save()
        {
            if (string.IsNullOrEmpty(PersistPath))
                return;

            List<string> lines = new List<string>(data.Select(o => o.ToString()));
            lines.Insert(0, Time?.ToString() ?? "");

            System.IO.File.WriteAllLines(PersistPath, lines);
            IsZeroAll = data == null || data.All(o => o == 0);
        }

        /// <summary>
        /// 重新计数，计为一个新的周期
        /// </summary>
        public void Rest()
        {
            Time = DateTime.Now;
            for (int i = 0; i < data.Length; i++)
            {
                SetProperty(ref data[i], 0, "Item");
            }
            IsZeroAll = data == null || data.All(o => o == 0);
        }

        /// <summary>
        /// 检查周期
        /// </summary>
        public void CheckPeriod()
        {
            //使用计数周期字符串来灵活应对，但还没有想好
            //[分 时 日 月 星期]
            //* * * * *

            //按照每天算作新的周期
            if (Period == "* * ? * *")
            {
                if (!Time.HasValue)
                    Time = DateTime.Now;
                else if (Time.Value.Date != DateTime.Now.Date)
                    Rest();
            }
            //每个星期
            else if (Period == "* * * * ?")
            {
                if (!Time.HasValue)
                    Time = DateTime.Now;
                else if (!IsSameWeek(Time.Value, DateTime.Now))
                    Rest();
            }
        }

        public static bool IsSameWeek(DateTime date1, DateTime date2, CalendarWeekRule weekRule = CalendarWeekRule.FirstFourDayWeek, DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
        {
            var calendar = CultureInfo.CurrentCulture.Calendar;

            int week1 = calendar.GetWeekOfYear(date1, weekRule, firstDayOfWeek);
            int week2 = calendar.GetWeekOfYear(date2, weekRule, firstDayOfWeek);

            int year1 = calendar.GetYear(date1);
            int year2 = calendar.GetYear(date2);

            return year1 == year2 && week1 == week2;
        }
    }
}
