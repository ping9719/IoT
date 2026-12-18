using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 实时点位显示行：绑定到界面并在原位刷新，避免定时清空重填导致闪烁与选中丢失
    /// </summary>
    public partial class PointRow : ObservableObject
    {
        public long DeviceId { get; set; }
        public long PointId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string PointName { get; set; } = string.Empty;
        public string Group { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ValueText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial double? ValueNum { get; set; }

        [ObservableProperty]
        public partial string Quality { get; set; } = "Good";

        [ObservableProperty]
        public partial DateTime Time { get; set; }

        /// <summary>
        /// 用最新值刷新（仅变更时触发通知）
        /// </summary>
        public void UpdateFrom(PointValue pv)
        {
            PointId = pv.PointId;
            if (DeviceId != pv.DeviceId) DeviceId = pv.DeviceId;
            if (DeviceName != pv.DeviceName) { DeviceName = pv.DeviceName; OnPropertyChanged(nameof(DeviceName)); }
            if (PointName != pv.PointName) { PointName = pv.PointName; OnPropertyChanged(nameof(PointName)); }
            if (Group != pv.Group) { Group = pv.Group; OnPropertyChanged(nameof(Group)); }
            if (Unit != pv.Unit) { Unit = pv.Unit; OnPropertyChanged(nameof(Unit)); }

            if (ValueText != pv.ValueText) ValueText = pv.ValueText;
            if (ValueNum != pv.ValueNum) ValueNum = pv.ValueNum;
            if (Quality != pv.Quality) Quality = pv.Quality;
            if (Time != pv.Time) Time = pv.Time;
        }
    }

    /// <summary>
    /// 设备运行统计显示行（原位刷新）
    /// </summary>
    public partial class RuntimeRow : ObservableObject
    {
        public long DeviceId { get; set; }
        public string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsOnline { get; set; }

        [ObservableProperty]
        public partial double LastRoundMs { get; set; }

        [ObservableProperty]
        public partial long OkCount { get; set; }

        [ObservableProperty]
        public partial long FailCount { get; set; }

        [ObservableProperty]
        public partial string OkFailText { get; set; } = "0 / 0";

        [ObservableProperty]
        public partial string LastError { get; set; } = string.Empty;

        public void UpdateFrom(DeviceRuntime rt)
        {
            if (Name != rt.Name) { Name = rt.Name; OnPropertyChanged(nameof(Name)); }
            if (IsOnline != rt.IsOnline) IsOnline = rt.IsOnline;
            if (Math.Abs(LastRoundMs - rt.LastRoundMs) > 0.5) LastRoundMs = rt.LastRoundMs;
            if (OkCount != rt.OkCount) OkCount = rt.OkCount;
            if (FailCount != rt.FailCount) FailCount = rt.FailCount;
            var okFail = $"{OkCount} / {FailCount}";
            if (OkFailText != okFail) OkFailText = okFail;
            if (LastError != rt.LastError) LastError = rt.LastError;
        }
    }
}