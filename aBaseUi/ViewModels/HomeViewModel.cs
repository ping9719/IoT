using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Ping9719.IoT.Demo
{
    public partial class HomeViewModel : ViewModelBase
    {
        CancellationTokenSource cancellationToken = null;//停止
        ManualResetEvent manualReset = null;//暂停、继续

        #region 绑定
        /// <summary>
        /// 错误文本
        /// </summary>
        [ObservableProperty]
        public partial string TextErr { get; set; }

        /// <summary>
        /// 最新一条日志
        /// </summary>
        [ObservableProperty]
        public partial string LastLog { get; set; }

        /// <summary>
        /// 最新一条报警
        /// </summary>
        [ObservableProperty]
        public partial string LastErr { get; set; }

        private bool isOpenMsg = true;
        /// <summary>
        /// 是否展开消息区
        /// </summary>
        public bool IsOpenMsg { get => isOpenMsg; set { if (SetProperty(ref isOpenMsg, value)) MsgRowHeight = value ? new GridLength(2.7, GridUnitType.Star) : GridLength.Auto; } }

        /// <summary>
        /// 消息区行高
        /// </summary>
        [ObservableProperty]
        public partial GridLength MsgRowHeight { get; set; } = new GridLength(2.7, GridUnitType.Star);

        /// <summary>
        /// 切换消息区展开/折叠
        /// </summary>
        public void SwitchMsg() => IsOpenMsg = !IsOpenMsg;

        /// <summary>
        /// 清除信息文本
        /// </summary>
        public void ClearTextInfo()
        {
            TextBoxLog.ClearLog();
        }

        /// <summary>
        /// 清除全部错误文本
        /// </summary>
        public void ClearTextErr()
        {
            LocalStatic.WarnInfo.RemoveAll(WarnInfoType.AlwayWarn);
        }
        #endregion

        #region 页面加载时任务
        /// <summary>
        /// 页面第一次加载时执行的任务
        /// </summary>
        public void LoadTask()
        {
            //展示警告信息
            LocalStatic.WarnInfo.WarnInfoChanged += (all, add, rem) =>
            {
                TextErr = string.Join(Environment.NewLine, all.OrderBy(o => (o.WarnType, o.Source, o.Text)));
                LastErr = all.OrderByDescending(o => o.TimeGo).FirstOrDefault()?.ToString() ?? string.Empty;
            };

            //最新一条日志
            TextBoxLog.TextBoxLogAdd += info => LastLog = info.ToString();

            Task.Run(PlcErrListen);
        }

        /// <summary>
        /// 根据Excel里面的内容监听plc错误信息
        /// </summary>
        async void PlcErrListen()
        {
            //Excel解析的错误格式
            var excelErrAll = ExcelDeviceAlarmModel.GetDatas(LocalStatic.PlcDotPath);
            while (true)
            {
                //在这里传入PLC对象
                List<ExcelDeviceAlarmModel> excelErr = ExcelDeviceAlarmModel.ReadPlcAlarm(excelErrAll, LocalStatic.Plc);

                LocalStatic.WarnInfo.AddOrUpdate(excelErr.Select(o => new WarnInfoItem()
                {
                    Text = o.报警内容,
                    WarnType = WarnInfoType.WhileWarn,
                    Level = o.级别,
                    Solution = o.解决方式
                }), "PLC");

                await Task.Delay(800);
            }
        }
        #endregion

        #region 业务

        /// <summary>
        /// 运行状态
        /// </summary>
        [ObservableProperty]
        public partial RunState RunState { get; set; } = RunState.Stop;

        /// <summary>
        /// 运行状态
        /// </summary>
        public void RunButton(RunButtonClick clickrunState)
        {
            if (clickrunState == RunButtonClick.Start)
            {
                TextBoxLog.AddLog("点击开始");
                Start();
            }
            else if (clickrunState == RunButtonClick.Pause)
            {
                TextBoxLog.AddLog("点击暂停");
                Pause();
            }
            else if (clickrunState == RunButtonClick.Continue)
            {
                TextBoxLog.AddLog("点击继续");
                Continue();
            }
            else if (clickrunState == RunButtonClick.Stop)
            {
                TextBoxLog.AddLog("点击停止");
                Stop();
            }
            else if (clickrunState == RunButtonClick.Rset)
            {

            }
        }

        /// <summary>
        /// 开始
        /// </summary>
        private void Start()
        {
            cancellationToken = new CancellationTokenSource();
            manualReset = new ManualResetEvent(true);
            Task.Run(TaskAll);
            RunState = RunState.Run;
        }

        /// <summary>
        /// 暂停
        /// </summary>
        public void Pause()
        {
            manualReset.Reset();
            RunState = RunState.Pause;
        }

        /// <summary>
        /// 继续
        /// </summary>
        public void Continue()
        {
            manualReset.Set();
            RunState = RunState.Run;
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            cancellationToken?.Cancel();
            RunState = RunState.Stopping;
        }

        private void TaskAll()
        {

            try
            {
                Task.WaitAll(Task1(), Task2());
            }
            catch (Exception ex)
            {
                TextBoxLog.AddLog($"错误：{ex.ToString()}");
            }
            finally
            {
                RunState = RunState.Stop;
                TextBoxLog.AddLog("已停止：全部");
            }
        }

        private async Task Task1()
        {
            try
            {
                for (int i = 0; true; i++)
                {
                    await Task.Delay(500);
                    //监听：开始、暂停、停止
                    While.Wait(cancellationToken.Token, manualReset);

                    TextBoxLog.AddLog($"任务1：{i}");
                }
            }
            catch (OperationCanceledException)
            {
                TextBoxLog.AddLog("已停止1");
            }
            catch (Exception ex)
            {
                TextBoxLog.AddLog($"错误：{ex.ToString()}");
            }
            finally
            {
                cancellationToken?.Cancel();
            }
        }

        private async Task Task2()
        {
            try
            {
                for (int i = 0; true; i++)
                {
                    await Task.Delay(3000);
                    //监听：开始、暂停、停止
                    While.Wait(cancellationToken.Token, manualReset);

                    TextBoxLog.AddLog($"任务2：{i}");
                }
            }
            catch (OperationCanceledException)
            {
                TextBoxLog.AddLog("已停止2");
            }
            catch (Exception ex)
            {
                TextBoxLog.AddLog($"错误：{ex.ToString()}");
            }
            finally
            {
                cancellationToken?.Cancel();
            }
        }
        #endregion
    }
}
