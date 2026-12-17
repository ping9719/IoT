using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 历史数据批量写入：有界队列 + 后台批量事务，磁盘慢不阻塞采集。
    /// </summary>
    public static class HistoryWriter
    {
        private static readonly ConcurrentQueue<HistoryRecord> queue = new();
        private static CancellationTokenSource cts;
        private static Task worker;
        private const int MaxQueue = 200000;

        public static int QueueCount => queue.Count;

        public static void Enqueue(HistoryRecord record)
        {
            if (queue.Count >= MaxQueue)
            {
                //丢弃最旧，防止内存无限增长
                queue.TryDequeue(out _);
            }
            queue.Enqueue(record);
        }

        public static void Start()
        {
            if (worker != null && !worker.IsCompleted)
                return;

            cts = new CancellationTokenSource();
            var token = cts.Token;
            worker = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(Math.Max(200, LocalStatic.Config.Sys.HistoryFlushMs), token);
                    }
                    catch (OperationCanceledException) { break; }
                    await FlushAsync();
                }
            }, token);
        }

        /// <summary>
        /// 批量落库
        /// </summary>
        public static async Task FlushAsync()
        {
            if (queue.IsEmpty || !DataDb.IsEnabled)
                return;

            var list = new List<HistoryRecord>(2000);
            while (list.Count < 2000 && queue.TryDequeue(out var r))
                list.Add(r);

            if (!list.Any())
                return;

            try
            {
                await Task.Run(() => DataDb.db.Insert(list).ExecuteAffrows());
            }
            catch (Exception ex)
            {
                Logs.Write(ex, $"历史数据写入失败{list.Count}条", LogsType.DbError);
            }
        }

        public static async Task StopAsync()
        {
            try { cts?.Cancel(); } catch { }
            if (worker != null)
            {
                try { await worker; } catch { }
                worker = null;
            }
            //收尾：全部落库
            while (!queue.IsEmpty)
                await FlushAsync();
        }
    }
}