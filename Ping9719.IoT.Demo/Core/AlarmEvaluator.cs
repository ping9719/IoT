using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 告警评估：阈值比较 / 位判断 / 通讯中断；触发与恢复都记录。
    /// </summary>
    public static class AlarmEvaluator
    {
        private static List<AlarmRule> rules = new List<AlarmRule>();
        private static readonly object ruleLock = new object();

        /// <summary>
        /// 活动告警（RuleId -> 记录）
        /// </summary>
        public static readonly ConcurrentDictionary<long, AlarmRecord> Active = new();

        public static event Action AlarmsChanged;

        /// <summary>
        /// 重新加载规则（启动采集或规则变更后调用）
        /// </summary>
        public static void Reload()
        {
            try
            {
                if (!DataDb.IsEnabled)
                    return;
                var list = DataDb.db.Select<AlarmRule>().Where(o => o.IsEnabled).ToList();
                lock (ruleLock)
                    rules = list;
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "加载告警规则失败", LogsType.Error);
            }
        }

        /// <summary>
        /// 点位值评估
        /// </summary>
        public static void CheckPoint(PointValue pv)
        {
            List<AlarmRule> snapshot;
            lock (ruleLock)
                snapshot = rules;

            foreach (var rule in snapshot)
            {
                if (rule.PointId != pv.PointId || rule.Kind == "Offline")
                    continue;

                bool trigger = false;
                string text = string.Empty;

                try
                {
                    if (pv.Quality != "Good")
                        continue;//坏值不参与阈值判断

                    if (rule.Kind == "Compare")
                    {
                        if (!pv.ValueNum.HasValue || !double.TryParse(rule.Threshold, out var th))
                            continue;
                        var v = pv.ValueNum.Value;
                        trigger = rule.Compare switch
                        {
                            ">" => v > th,
                            "<" => v < th,
                            ">=" => v >= th,
                            "<=" => v <= th,
                            "==" => Math.Abs(v - th) < 1e-9,
                            "!=" => Math.Abs(v - th) >= 1e-9,
                            _ => false,
                        };
                        text = $"{pv.DeviceName}/{pv.PointName} 值{v} {rule.Compare} {th}";
                    }
                    else if (rule.Kind == "Bit")
                    {
                        if (!pv.ValueNum.HasValue)
                            continue;
                        long lv = (long)pv.ValueNum.Value;
                        trigger = ((lv >> rule.BitIndex) & 1) == 1;
                        text = $"{pv.DeviceName}/{pv.PointName} 位{rule.BitIndex}为1（值{lv}）";
                    }
                }
                catch
                {
                    continue;
                }

                if (trigger)
                    Trigger(rule, pv.DeviceName, pv.PointName, text);
                else
                    Recover(rule);
            }
        }

        /// <summary>
        /// 设备离线评估
        /// </summary>
        public static void CheckDevice(DeviceRuntime rt)
        {
            List<AlarmRule> snapshot;
            lock (ruleLock)
                snapshot = rules;

            foreach (var rule in snapshot)
            {
                if (rule.Kind != "Offline" || rule.DeviceId != rt.DeviceId)
                    continue;

                if (!rt.IsOnline)
                    Trigger(rule, rt.Name, string.Empty, $"{rt.Name} 通讯中断：{rt.LastError}");
                else
                    Recover(rule);
            }
        }

        private static void Trigger(AlarmRule rule, string deviceName, string pointName, string text)
        {
            if (Active.ContainsKey(rule.Id))
                return;

            try
            {
                var rec = new AlarmRecord
                {
                    RuleId = rule.Id,
                    DeviceName = deviceName,
                    PointName = pointName,
                    Text = $"{rule.Name}：{text}",
                    Level = rule.Level,
                    Solution = rule.Solution,
                    TimeGo = DateTime.Now,
                };
                if (DataDb.IsEnabled)
                    rec.Id = DataDb.db.Insert(rec).ExecuteIdentity();
                Active[rule.Id] = rec;
                LocalStatic.WarnInfo.AddAlwayWarn($"alarmrule:{rule.Id}", rec.Text);
                Logs.Write($"告警触发：{rec.Text}", LogsType.Acquisition);
                AlarmsChanged?.Invoke();
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "告警触发记录失败", LogsType.Error);
            }
        }

        private static void Recover(AlarmRule rule)
        {
            if (!Active.TryRemove(rule.Id, out var rec))
                return;

            try
            {
                rec.TimeTo = DateTime.Now;
                if (DataDb.IsEnabled && rec.Id > 0)
                    DataDb.db.Update<AlarmRecord>().SetSource(rec).ExecuteAffrows();
                LocalStatic.WarnInfo.RemoveAll($"alarmrule:{rule.Id}");
                Logs.Write($"告警恢复：{rec.Text}", LogsType.Acquisition);
                AlarmsChanged?.Invoke();
            }
            catch (Exception ex)
            {
                Logs.Write(ex, "告警恢复记录失败", LogsType.Error);
            }
        }

        /// <summary>
        /// 停止采集时恢复全部活动告警
        /// </summary>
        public static void RecoverAll()
        {
            foreach (var key in Active.Keys.ToList())
            {
                if (Active.TryRemove(key, out var rec))
                {
                    try
                    {
                        rec.TimeTo = DateTime.Now;
                        if (DataDb.IsEnabled && rec.Id > 0)
                            DataDb.db.Update<AlarmRecord>().SetSource(rec).ExecuteAffrows();
                        LocalStatic.WarnInfo.RemoveAll($"alarmrule:{key}");
                    }
                    catch { }
                }
            }
            AlarmsChanged?.Invoke();
        }

        /// <summary>
        /// 确认告警
        /// </summary>
        public static void Ack(long recordId, string user)
        {
            if (!DataDb.IsEnabled)
                return;
            DataDb.db.Update<AlarmRecord>()
                .Set(o => o.IsAck, true)
                .Set(o => o.AckBy, user)
                .Set(o => o.AckTime, DateTime.Now)
                .Where(o => o.Id == recordId)
                .ExecuteAffrows();

            foreach (var rec in Active.Values)
            {
                if (rec.Id == recordId)
                {
                    rec.IsAck = true;
                    rec.AckBy = user;
                    rec.AckTime = DateTime.Now;
                }
            }
            AlarmsChanged?.Invoke();
        }
    }
}