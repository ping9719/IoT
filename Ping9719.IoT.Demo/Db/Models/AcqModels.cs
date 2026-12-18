using FreeSql.DataAnnotations;
using System;
using System.Collections.Generic;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 设备配置（也用作调试页的临时连接参数模型）
    /// </summary>
    [Table(Name = "AcqDevice")]
    public class DeviceConfig
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 设备名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// 协议标识（modbus-tcp/modbus-rtu/modbus-ascii/modbus-inovance/s7/mc/fins/omron-cip/ab-cip/keyence）
        /// </summary>
        public string ProtocolKey { get; set; } = "modbus-tcp";
        /// <summary>
        /// 传输方式（tcp/serial/udp/hid/ble）
        /// </summary>
        public string TransportKey { get; set; } = "tcp";
        /// <summary>
        /// IP地址
        /// </summary>
        public string Ip { get; set; } = "127.0.0.1";
        /// <summary>
        /// 端口
        /// </summary>
        public int Port { get; set; } = 502;
        /// <summary>
        /// UDP本地监听端口（0自动）
        /// </summary>
        public int LocalPort { get; set; } = 0;
        /// <summary>
        /// 串口号
        /// </summary>
        public string SerialPort { get; set; } = "COM1";
        /// <summary>
        /// 波特率
        /// </summary>
        public int BaudRate { get; set; } = 9600;
        /// <summary>
        /// 校验位（None/Odd/Even/Mark/Space）
        /// </summary>
        public string Parity { get; set; } = "None";
        /// <summary>
        /// 数据位
        /// </summary>
        public int DataBits { get; set; } = 8;
        /// <summary>
        /// 停止位（One/Two/OnePointFive）
        /// </summary>
        public string StopBits { get; set; } = "One";
        /// <summary>
        /// HID/蓝牙设备路径
        /// </summary>
        public string DevicePath { get; set; } = string.Empty;
        /// <summary>
        /// 站号
        /// </summary>
        public byte Station { get; set; } = 1;
        /// <summary>
        /// 机架号（S7）
        /// </summary>
        public byte Rack { get; set; } = 0;
        /// <summary>
        /// 槽号（S7/CIP）
        /// </summary>
        public byte Slot { get; set; } = 0;
        /// <summary>
        /// PLC型号（S7: S7_200/S7_200Smart/S7_300/S7_400/S7_1200/S7_1500；MC: A_1E/Qna_3E）
        /// </summary>
        public string PlcVersion { get; set; } = "S7_1200";
        /// <summary>
        /// 字节序（ABCD/BADC/CDAB/DCBA）
        /// </summary>
        public string Endian { get; set; } = "ABCD";
        /// <summary>
        /// 超时（毫秒）
        /// </summary>
        public int TimeOut { get; set; } = 3000;
        /// <summary>
        /// 断线自动重连
        /// </summary>
        public bool AutoReconnect { get; set; } = true;
        /// <summary>
        /// 连接方式（manual/reconnect/autoopen；仅调试页临时保存，不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string ConnectionModeKey { get; set; } = string.Empty;
        /// <summary>
        /// 采集策略Id
        /// </summary>
        public long StrategyId { get; set; } = 1;
        /// <summary>
        /// 是否启用采集
        /// </summary>
        public bool IsEnabled { get; set; } = true;
        /// <summary>
        /// 备注
        /// </summary>
        [Column(IsNullable = true)]
        public string Remark { get; set; } = string.Empty;
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;

        /// <summary>
        /// 策略名称（显示用，不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string StrategyName { get; set; } = string.Empty;
        /// <summary>
        /// 协议显示名（不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string ProtocolName { get; set; } = string.Empty;
        /// <summary>
        /// 传输方式显示名（不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string TransportName { get; set; } = string.Empty;
        /// <summary>
        /// 连接端点摘要（不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string EndpointText { get; set; } = string.Empty;
    }

    /// <summary>
    /// 点位配置
    /// </summary>
    [Table(Name = "AcqPoint")]
    [Index("idx_point_device", nameof(DeviceId), false)]
    public class PointConfig
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 所属设备Id
        /// </summary>
        public long DeviceId { get; set; }
        /// <summary>
        /// 点位名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// 分组
        /// </summary>
        [Column(IsNullable = true)]
        public string Group { get; set; } = string.Empty;
        /// <summary>
        /// 地址
        /// </summary>
        public string Address { get; set; } = string.Empty;
        /// <summary>
        /// 数据类型（bool/byte/int16/int32/int64/uint16/uint32/uint64/float/double/string）
        /// </summary>
        public string DataType { get; set; } = "int16";
        /// <summary>
        /// 读取数量（字符串为长度）
        /// </summary>
        public int Count { get; set; } = 1;
        /// <summary>
        /// 单位
        /// </summary>
        [Column(IsNullable = true)]
        public string Unit { get; set; } = string.Empty;
        /// <summary>
        /// 系数（值 = 原始值 * 系数 + 偏移）
        /// </summary>
        public double Scale { get; set; } = 1;
        /// <summary>
        /// 偏移
        /// </summary>
        public double Offset { get; set; } = 0;
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; } = true;
        /// <summary>
        /// 备注
        /// </summary>
        [Column(IsNullable = true)]
        public string Remark { get; set; } = string.Empty;
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;

        /// <summary>
        /// 设备名称（显示用，不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string DeviceName { get; set; } = string.Empty;
    }

    /// <summary>
    /// 采集策略
    /// </summary>
    [Table(Name = "AcqStrategy")]
    public class StrategyConfig
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 策略名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// 采集周期（毫秒）
        /// </summary>
        public int PeriodMs { get; set; } = 1000;
        /// <summary>
        /// 单点失败重试次数
        /// </summary>
        public int RetryCount { get; set; } = 1;
        /// <summary>
        /// 点位之间的间隔（毫秒，0不间隔）
        /// </summary>
        public int PointDelayMs { get; set; } = 0;
        /// <summary>
        /// 是否保存历史
        /// </summary>
        public bool SaveHistory { get; set; } = true;
        /// <summary>
        /// 备注
        /// </summary>
        [Column(IsNullable = true)]
        public string Remark { get; set; } = string.Empty;
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// 历史数据
    /// </summary>
    [Table(Name = "AcqHistory")]
    [Index("idx_history_dp_time", nameof(DeviceId) + "," + nameof(PointId) + "," + nameof(Time), false)]
    [Index("idx_history_time", nameof(Time), false)]
    public class HistoryRecord
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 设备Id
        /// </summary>
        public long DeviceId { get; set; }
        /// <summary>
        /// 点位Id
        /// </summary>
        public long PointId { get; set; }
        /// <summary>
        /// 点位名称（冗余，便于查询导出）
        /// </summary>
        [Column(IsNullable = true)]
        public string PointName { get; set; } = string.Empty;
        /// <summary>
        /// 值文本
        /// </summary>
        [Column(IsNullable = true)]
        public string ValueText { get; set; } = string.Empty;
        /// <summary>
        /// 数值（可转数值时）
        /// </summary>
        [Column(IsNullable = true)]
        public double? ValueNum { get; set; }
        /// <summary>
        /// 质量（Good/Bad）
        /// </summary>
        public string Quality { get; set; } = "Good";
        /// <summary>
        /// 采集时间
        /// </summary>
        public DateTime Time { get; set; }
    }

    /// <summary>
    /// 告警规则
    /// </summary>
    [Table(Name = "AcqAlarmRule")]
    public class AlarmRule
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 点位Id（0表示设备离线规则）
        /// </summary>
        public long PointId { get; set; }
        /// <summary>
        /// 设备Id
        /// </summary>
        public long DeviceId { get; set; }
        /// <summary>
        /// 规则名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// 类型（Compare/Bit/Offline）
        /// </summary>
        public string Kind { get; set; } = "Compare";
        /// <summary>
        /// 比较符（&gt; &lt; &gt;= &lt;= == !=）
        /// </summary>
        [Column(IsNullable = true)]
        public string Compare { get; set; } = ">";
        /// <summary>
        /// 阈值
        /// </summary>
        [Column(IsNullable = true)]
        public string Threshold { get; set; } = "0";
        /// <summary>
        /// 位索引（Bit类型）
        /// </summary>
        public int BitIndex { get; set; } = 0;
        /// <summary>
        /// 级别（提示/警告/错误/致命）
        /// </summary>
        public string Level { get; set; } = "警告";
        /// <summary>
        /// 解决方式
        /// </summary>
        [Column(IsNullable = true)]
        public string Solution { get; set; } = string.Empty;
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; } = true;
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;
        /// <summary>
        /// 设备名称（显示用，不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string DeviceName { get; set; } = string.Empty;
        /// <summary>
        /// 点位名称（显示用，不入库）
        /// </summary>
        [Column(IsIgnore = true)]
        public string PointName { get; set; } = string.Empty;
    }

    /// <summary>
    /// 告警记录
    /// </summary>
    [Table(Name = "AcqAlarmRecord")]
    [Index("idx_alarm_timego", nameof(TimeGo), false)]
    public class AlarmRecord
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 规则Id
        /// </summary>
        public long RuleId { get; set; }
        /// <summary>
        /// 设备名称
        /// </summary>
        [Column(IsNullable = true)]
        public string DeviceName { get; set; } = string.Empty;
        /// <summary>
        /// 点位名称
        /// </summary>
        [Column(IsNullable = true)]
        public string PointName { get; set; } = string.Empty;
        /// <summary>
        /// 告警文本
        /// </summary>
        [Column(StringLength = -2, IsNullable = true)]
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// 级别
        /// </summary>
        public string Level { get; set; } = "警告";
        /// <summary>
        /// 解决方式
        /// </summary>
        [Column(IsNullable = true)]
        public string Solution { get; set; } = string.Empty;
        /// <summary>
        /// 触发时间
        /// </summary>
        public DateTime TimeGo { get; set; }
        /// <summary>
        /// 恢复时间（null为活动中）
        /// </summary>
        [Column(IsNullable = true)]
        public DateTime? TimeTo { get; set; }
        /// <summary>
        /// 是否已确认
        /// </summary>
        public bool IsAck { get; set; } = false;
        /// <summary>
        /// 确认人
        /// </summary>
        [Column(IsNullable = true)]
        public string AckBy { get; set; } = string.Empty;
        /// <summary>
        /// 确认时间
        /// </summary>
        [Column(IsNullable = true)]
        public DateTime? AckTime { get; set; }
    }

    /// <summary>
    /// 转发通道
    /// </summary>
    [Table(Name = "AcqForwardChannel")]
    public class ForwardChannel
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 通道名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// 类型（Http/Tcp/Udp/Serial）
        /// </summary>
        public string Kind { get; set; } = "Http";
        /// <summary>
        /// 目标设备Id（0为全部设备）
        /// </summary>
        public long DeviceId { get; set; } = 0;
        /// <summary>
        /// Http：Url；Tcp/Udp：ip:port；Serial：COM1-9600-N-8-1
        /// </summary>
        public string Target { get; set; } = string.Empty;
        /// <summary>
        /// Http方法（GET/POST）
        /// </summary>
        public string HttpMethod { get; set; } = "POST";
        /// <summary>
        /// 报文模板。占位符：{Device} {Time} {点位别名}
        /// </summary>
        [Column(StringLength = -2)]
        public string Template { get; set; } = "{\"device\":\"{Device}\",\"time\":\"{Time}\"}";
        /// <summary>
        /// 点位绑定（json：[{"PointId":1,"Alias":"Temp"}]）
        /// </summary>
        [Column(StringLength = -2)]
        public string Bindings { get; set; } = "[]";
        /// <summary>
        /// 发送周期（毫秒，0为每轮采集都发）
        /// </summary>
        public int PeriodMs { get; set; } = 0;
        /// <summary>
        /// 超时（毫秒）
        /// </summary>
        public int TimeOutMs { get; set; } = 5000;
        /// <summary>
        /// 失败重试次数
        /// </summary>
        public int RetryCount { get; set; } = 3;
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; } = true;
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// 转发点位绑定
    /// </summary>
    public class ForwardBinding
    {
        /// <summary>
        /// 点位Id
        /// </summary>
        public long PointId { get; set; }
        /// <summary>
        /// 模板别名
        /// </summary>
        public string Alias { get; set; } = string.Empty;
    }

    /// <summary>
    /// 待发送队列
    /// </summary>
    [Table(Name = "AcqForwardOutbox")]
    [Index("idx_outbox_status", nameof(Status) + "," + nameof(NextTime), false)]
    public class ForwardOutbox
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 通道Id
        /// </summary>
        public long ChannelId { get; set; }
        /// <summary>
        /// 报文内容
        /// </summary>
        [Column(StringLength = -2)]
        public string Payload { get; set; } = string.Empty;
        /// <summary>
        /// 已重试次数
        /// </summary>
        public int RetryCount { get; set; } = 0;
        /// <summary>
        /// 下次发送时间
        /// </summary>
        public DateTime NextTime { get; set; } = DateTime.Now;
        /// <summary>
        /// 状态（0待发 2失败放弃）
        /// </summary>
        public int Status { get; set; } = 0;
        /// <summary>
        /// 入队时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// 转发日志
    /// </summary>
    [Table(Name = "AcqForwardLog")]
    [Index("idx_forwardlog_time", nameof(Time), false)]
    public class ForwardLog
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 通道Id
        /// </summary>
        public long ChannelId { get; set; }
        /// <summary>
        /// 通道名称
        /// </summary>
        [Column(IsNullable = true)]
        public string ChannelName { get; set; } = string.Empty;
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSucceed { get; set; }
        /// <summary>
        /// 信息（报文或错误）
        /// </summary>
        [Column(StringLength = -2, IsNullable = true)]
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// 耗时毫秒
        /// </summary>
        public int ElapsedMs { get; set; }
        /// <summary>
        /// 时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// 系统日志（审计）
    /// </summary>
    [Table(Name = "SysLog")]
    [Index("idx_syslog_time", nameof(Time), false)]
    public class SysLog
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = "Info";
        /// <summary>
        /// 内容
        /// </summary>
        [Column(StringLength = -2, IsNullable = true)]
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// 时间
        /// </summary>
        public DateTime Time { get; set; } = DateTime.Now;
    }
}