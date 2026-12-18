using Ping9719.IoT.Communication;
using Ping9719.IoT.Device.Airtight;
using Ping9719.IoT.Device.Mark;
using Ping9719.IoT.Device.Rfid;
using Ping9719.IoT.Device.Robot;
using Ping9719.IoT.Device.Scanner;
using Ping9719.IoT.Device.Screw;
using Ping9719.IoT.Device.Weld;
using Ping9719.IoT.Hid;
using Ping9719.IoT.Protocol;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 协议信息
    /// </summary>
    public class ProtocolInfo
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public int DefaultPort { get; set; }
        /// <summary>
        /// 支持的传输方式
        /// </summary>
        public string[] Transports { get; set; }
        /// <summary>
        /// 是否需要站号
        /// </summary>
        public bool NeedStation { get; set; }
        /// <summary>
        /// 是否需要字节序
        /// </summary>
        public bool NeedEndian { get; set; }
        /// <summary>
        /// 是否需要机架槽位
        /// </summary>
        public bool NeedRackSlot { get; set; }
        /// <summary>
        /// 型号可选值（空则不需要）
        /// </summary>
        public string[] Versions { get; set; } = Array.Empty<string>();
        /// <summary>
        /// 地址示例说明
        /// </summary>
        public string AddressHelp { get; set; } = string.Empty;
    }

    /// <summary>
    /// 设备信息
    /// </summary>
    public class DeviceInfo
    {
        public string Key { get; set; }
        public string Name { get; set; }
        /// <summary>
        /// 设备类型分组（气密/打标/RFID/机器人/扫码枪/拧紧/焊接）
        /// </summary>
        public string Category { get; set; }
        public int DefaultPort { get; set; }
        public string[] Transports { get; set; }
        public string DefaultTransport { get; set; } = "tcp";
        public string Help { get; set; } = string.Empty;
    }

    /// <summary>
    /// 设备工厂：按描述符创建 传输客户端 / 协议客户端 / 设备对象。
    /// 新增协议或设备只需在这里登记，不改页面框架。
    /// </summary>
    public static class DeviceFactory
    {
        /// <summary>
        /// 所有协议/设备统一支持的 6 种传输方式
        /// TCP / UDP / 串口 / 串口2（HID 串口）/ USB-HID / 蓝牙 BLE
        /// </summary>
        public static readonly string[] AllTransports = new[] { "tcp", "udp", "serial", "serial2", "hid", "ble" };

        /// <summary>
        /// 全部协议（不含快克系列）
        /// </summary>
        public static readonly ProtocolInfo[] Protocols = new ProtocolInfo[]
        {
            new ProtocolInfo { Key="modbus-tcp", Name="Modbus TCP", DefaultPort=502, Transports=AllTransports, NeedStation=true, NeedEndian=true,
                AddressHelp="寄存器：100；寄存器位：100.1；线圈：bool 100；指定站号功能码：s=2;x=3;100" },
            new ProtocolInfo { Key="modbus-rtu", Name="Modbus RTU", DefaultPort=502, Transports=AllTransports, NeedStation=true, NeedEndian=true,
                AddressHelp="同 Modbus TCP。默认串口，也可走 TCP（RTU over TCP）" },
            new ProtocolInfo { Key="modbus-ascii", Name="Modbus ASCII", DefaultPort=502, Transports=AllTransports, NeedStation=true, NeedEndian=true,
                AddressHelp="同 Modbus TCP。默认串口，也可走 TCP（ASCII over TCP）" },
            new ProtocolInfo { Key="s7", Name="西门子 S7", DefaultPort=102, Transports=AllTransports, NeedRackSlot=true,
                Versions=new[]{"S7_200","S7_200Smart","S7_300","S7_400","S7_1200","S7_1500"},
                AddressHelp="DB块：BD100.0.0（块号.字节偏移.位）；输入：I0.0；输出：Q0.0；中间：M0.0；string 用 ReadString" },
            new ProtocolInfo { Key="mc", Name="三菱 MC", DefaultPort=1500, Transports=AllTransports,
                Versions=new[]{"A_1E","Qna_3E"},
                AddressHelp="D100、W0、M100、X0、Y0；PLC需开启二进制通信与RUN中写入" },
            new ProtocolInfo { Key="fins", Name="欧姆龙 FINS", DefaultPort=9600, Transports=AllTransports,
                AddressHelp="D100、W0、H0、A0；位：D100.1" },
            new ProtocolInfo { Key="omron-cip", Name="欧姆龙 CIP", DefaultPort=44818, Transports=AllTransports,
                AddressHelp="变量名：abc；数组类型需与PLC定义长度一致" },
            new ProtocolInfo { Key="ab-cip", Name="罗克韦尔 AB CIP", DefaultPort=44818, Transports=AllTransports, NeedRackSlot=true,
                AddressHelp="标签名：abc；数组：abc[0]" },
            new ProtocolInfo { Key="modbus-inovance", Name="汇川 ModbusTCP", DefaultPort=502, Transports=AllTransports, NeedStation=true, NeedEndian=true,
                AddressHelp="线圈：M1；寄存器：D1；默认字节序 CDAB" },
            new ProtocolInfo { Key="keyence", Name="基恩士 HostLink", DefaultPort=8501, Transports=AllTransports,
                AddressHelp="DM100、B0、MR0、LR0" },
        };

        /// <summary>
        /// 全部设备（不含快克系列）
        /// </summary>
        public static readonly DeviceInfo[] Devices = new DeviceInfo[]
        {
            new DeviceInfo { Key="cosmo", Name="科斯莫气密", Category="气密", DefaultPort=0, Transports=AllTransports, DefaultTransport="serial", Help="默认串口 9600，流控 RequestToSend" },
            new DeviceInfo { Key="dazu", Name="大族打标", Category="打标", DefaultPort=9001, Transports=AllTransports, Help="加载卡/模板、替换数据、开始刻印、红光预览、查询状态" },
            new DeviceInfo { Key="huapu", Name="华普打标", Category="打标", DefaultPort=2000, Transports=AllTransports },
            new DeviceInfo { Key="beijiafu", Name="倍加福 RFID", Category="RFID", DefaultPort=10000, Transports=AllTransports },
            new DeviceInfo { Key="dongji", Name="东集 RFID", Category="RFID", DefaultPort=10000, Transports=AllTransports },
            new DeviceInfo { Key="taihesen", Name="泰和森 RFID", Category="RFID", DefaultPort=4000, Transports=AllTransports },
            new DeviceInfo { Key="wanquan", Name="万全 RFID", Category="RFID", DefaultPort=502, Transports=AllTransports, Help="地址用 RfidAddress.GetRfidAddressStr 生成，如 ISO15693 区" },
            new DeviceInfo { Key="epson", Name="爱普生机器人", Category="机器人", DefaultPort=5000, Transports=AllTransports },
            new DeviceInfo { Key="honeywell", Name="霍尼韦尔扫码枪", Category="扫码枪", DefaultPort=55256, Transports=AllTransports },
            new DeviceInfo { Key="mindeo", Name="民德扫码枪", Category="扫码枪", DefaultPort=8899, Transports=AllTransports },
            new DeviceInfo { Key="mile", Name="米乐拧紧", Category="拧紧", DefaultPort=0, Transports=AllTransports, DefaultTransport="serial", Help="默认串口 9600，字节序 BADC" },
            new DeviceInfo { Key="jbc", Name="JBC 焊接", Category="焊接", DefaultPort=0, Transports=AllTransports, DefaultTransport="serial", Help="默认串口 500000 Even" },
        };

        public static ProtocolInfo GetProtocol(string key) => Protocols.FirstOrDefault(o => o.Key == key);
        public static DeviceInfo GetDevice(string key) => Devices.FirstOrDefault(o => o.Key == key);

        /// <summary>
        /// 创建传输客户端
        /// </summary>
        public static ClientBase CreateTransport(DeviceConfig c)
        {
            switch (c.TransportKey)
            {
                case "tcp":
                    return new TcpClient(c.Ip, c.Port);
                case "udp":
                    return new UdpClient(c.Ip, c.Port, c.LocalPort);
                case "serial":
                    return new SerialPortClient(c.SerialPort, c.BaudRate, ParseParity(c.Parity), c.DataBits, ParseStopBits(c.StopBits));
                case "serial2":
                    return new SerialClient(c.DevicePath);
                case "hid":
                    return new UsbHidClient(c.DevicePath);
                case "ble":
                    return new BleClient(c.DevicePath);
                default:
                    throw new NotSupportedException($"不支持的传输方式[{c.TransportKey}]");
            }
        }

        /// <summary>
        /// 创建协议客户端
        /// </summary>
        public static IClientData CreateProtocol(DeviceConfig c)
        {
            var endian = ParseEndian(c.Endian);
            var transport = CreateTransport(c);
            switch (c.ProtocolKey)
            {
                case "modbus-tcp":
                    return new ModbusTcpClient(transport, endian, c.Station);
                case "modbus-rtu":
                    return new ModbusRtuClient(transport, endian, c.Station);
                case "modbus-ascii":
                    return new ModbusAsciiClient(transport, endian, c.Station);
                case "modbus-inovance":
                    return new InovanceModbusTcpClient(transport, endian == EndianFormat.ABCD ? EndianFormat.CDAB : endian, c.Station);
                case "s7":
                    var sv = Enum.TryParse<SiemensVersion>(c.PlcVersion, out var s7v) ? s7v : SiemensVersion.S7_1200;
                    return new SiemensS7Client(sv, transport, c.Slot, c.Rack);
                case "mc":
                    var mv = Enum.TryParse<MitsubishiVersion>(c.PlcVersion, out var mcv) ? mcv : MitsubishiVersion.Qna_3E;
                    return new MitsubishiMcClient(mv, transport);
                case "fins":
                    return new OmronFinsClient(transport);
                case "omron-cip":
                    return new OmronCipClient(transport, c.Slot);
                case "ab-cip":
                    return new AllenBradleyCipClient(transport, c.Slot);
                case "keyence":
                    return new KeyenceHostLinkClient(transport);
                default:
                    throw new NotSupportedException($"不支持的协议[{c.ProtocolKey}]");
            }
        }

        /// <summary>
        /// 创建设备对象
        /// </summary>
        public static object CreateDevice(string deviceKey, DeviceConfig c)
        {
            var transport = CreateTransport(c);
            switch (deviceKey)
            {
                case "cosmo":
                    return new CosmoAirtight(transport);
                case "dazu":
                    return new DaZhuMark(transport);
                case "huapu":
                    return new HuaPuMark(transport);
                case "beijiafu":
                    return new BeiJiaFuRfid(transport);
                case "dongji":
                    return new DongJiRfid(transport);
                case "taihesen":
                    return new TaiHeSenRfid(transport);
                case "wanquan":
                    return new WanQuanRfid(WanQuanRfidVer.IR610P_HF, transport, c.Station);
                case "epson":
                    return new EpsonRobot(transport);
                case "honeywell":
                    return new HoneywellScanner(transport);
                case "mindeo":
                    return new MindeoScanner(transport);
                case "mile":
                    return new MiLeScrew(transport, ParseEndian(c.Endian) == EndianFormat.ABCD ? EndianFormat.BADC : ParseEndian(c.Endian), c.Station);
                case "jbc":
                    return new JBCWeld(transport);
                default:
                    throw new NotSupportedException($"不支持的设备[{deviceKey}]");
            }
        }

        /// <summary>
        /// 获取对象内部的客户端
        /// </summary>
        public static ClientBase GetClient(object instance) => (instance as IClientHost)?.Client;

        public static EndianFormat ParseEndian(string s) => Enum.TryParse<EndianFormat>(s, out var v) ? v : EndianFormat.ABCD;
        public static Parity ParseParity(string s) => Enum.TryParse<Parity>(s, out var v) ? v : Parity.None;
        public static StopBits ParseStopBits(string s) => Enum.TryParse<StopBits>(s, out var v) ? v : StopBits.One;

        /// <summary>
        /// 刷新可用设备名（串口/HID/蓝牙）
        /// </summary>
        public static string[] GetDeviceNames(string transportKey)
        {
            try
            {
                switch (transportKey)
                {
                    case "serial": return SerialPortClient.GetNames.OrderBy(o => o).ToArray();
                    case "serial2": return SerialClient.GetNames.OrderBy(o => o).ToArray();
                    case "hid": return UsbHidClient.GetNames;
                    case "ble": return BleClient.GetNames;
                    default: return Array.Empty<string>();
                }
            }
            catch
            {
                return Array.Empty<string>();
            }
        }
    }
}