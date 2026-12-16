# 语言选择
[简体中文](README.md) || [English](README_en-US.md) 

# 目录
<!-- TOC-->
- [字节数据(ByteData) `beta`](#字节数据bytedata-beta)
  - [批量解析PLC的数据](#批量解析plc的数据)
  - [字节转换器](#字节转换器)
- [通讯 (Communication)](#通讯-communication)
  - [客户端基类(ClientBase)（建议必读！！！）](#客户端基类clientbase建议必读)
    - [三种连接模式（ConnectionMode）](#三种连接模式connectionmode)
    - [接收数据与接收模式（ReceiveMode）](#接收数据与接收模式receivemode)
    - [收发数据与数据处理器(IDataProcessor)](#收发数据与数据处理器idataprocessor)
    - [主动心跳与被动心跳（Heartbeat）](#主动心跳与被动心跳heartbeat)
  - [服务端基类(ServiceBase) `beta`](#服务端基类servicebase-beta)
  - [TcpClient](#tcpclient)
  - [TcpServer](#tcpserver)
  - [UdpClient](#udpclient)
  - [SerialPortClient ; SerialClient（串口）](#serialportclient--serialclient串口)
  - [HttpClient](#httpclient)
  - [HttpServer](#httpserver)
  - [UsbHidClient (USB)](#usbhidclient-usb)
  - [BleClient (蓝牙)](#bleclient-蓝牙)
- [协议（Protocol）](#协议protocol)
  - [Modbus](#modbus)
  - [PLC类型对照表](#plc类型对照表)
  - [罗克韦尔 (AllenBradleyCipClient)](#罗克韦尔-allenbradleycipclient)
  - [基恩士 (KeyenceHostLinkClient)](#基恩士-keyencehostlinkclient)
  - [汇川 (InovanceModbusTcpClient)](#汇川-inovancemodbustcpclient)
  - [三菱 (MitsubishiMcClient)](#三菱-mitsubishimcclient)
  - [欧姆龙 (OmronFinsClient)](#欧姆龙-omronfinsclient)
  - [欧姆龙 (OmronCipClient)](#欧姆龙-omroncipclient)
  - [西门子 (SiemensS7Client)](#西门子-siemenss7client)
- [算法 (Algorithm)](#算法-algorithm)
  - [仿射变换（AffineTransform）](#仿射变换affinetransform)
  - [平均点位（AveragePoint）](#平均点位averagepoint)
  - [CRC](#crc)
  - [LRC](#lrc)
  - [傅立叶滤波(FFTFilter)](#傅立叶滤波fftfilter)
  - [稳定婚姻配对(GaleShapleyAlgorithm)](#稳定婚姻配对galeshapleyalgorithm)
  - [线性回归(LinearRegression)](#线性回归linearregression)
- [设备和仪器 (Device)](#设备和仪器-device)
  - [无协议设备(RawDevice)](#无协议设备rawdevice)
  - [气密检测 (Airtight)](#气密检测-airtight)
  - [激光刻印 (Mark)](#激光刻印-mark)
  - [无线射频 (Rfid)](#无线射频-rfid)
  - [机器人 (Robot)](#机器人-robot)
  - [扫码枪 (Scanner)](#扫码枪-scanner)
  - [螺丝机 (Screw)](#螺丝机-screw)
  - [焊接机 (Weld)](#焊接机-weld)
- [常用工具 (Common)](#常用工具-common)
  - [数据转换 (DataConvert)](#数据转换-dataconvert)
  - [数据帮助 (DataHelp)](#数据帮助-datahelp)
  - [集合扩展 (EnumerableExtension)](#集合扩展-enumerableextension)
  - [URL解析 (HttpUrl)](#url解析-httpurl)
  - [JSON解析 (JsonParse)](#json解析-jsonparse)
- [常见问题](#常见问题)
  - [1.如何使用自定义协议？](#1如何使用自定义协议)
  - [2.如何自定义Json解析？](#2如何自定义json解析)
  - [3.通讯的速度怎么样？](#3通讯的速度怎么样)
  - [4.如何在运行中切换通讯方式？](#4如何在运行中切换通讯方式)
<!-- TOC -->

# 字节数据(ByteData) `beta`
> 请注意：字节数据功能为 `beta` 版本，可能会有较大改动。

字节数据是字节数组（`byte[]`）和各种数据（数字、类、数组等）之间互相转换的工具。

常用例子：
```CSharp
public class test
{
    public Int16 aa { get; set; }
    public Int16 bb { get; set; }

    [IoT(IsIgnore = true)]
    public Int16 cc { get; set; }
}

var testArr = new byte[] { 0, 1, 0, 2, 0, 3, 0, 4 };

//添加自定义转换器（如果需要）
Dictionary<Type, IByteConverter> converterDict = new Dictionary<Type, IByteConverter>()
{
    { typeof(bool), new BoolBitByteConverter()}
};

//解析单个
var int16 = ByteData.GetValue<Int16>(testArr, EndianFormat.ABCD, converterDict);//1
var obj = ByteData.GetValue<test>(testArr, EndianFormat.ABCD, converterDict);//{"aa":1,"bb":2,"cc":0}
//解析全部
var int16s = ByteData.GetValue<Int16[]>(testArr, EndianFormat.ABCD, converterDict);//[1,2,3,4]
var objs = ByteData.GetValue<test[]>(testArr, EndianFormat.ABCD, converterDict);//[{"aa":1,"bb":2,"cc":0},{"aa":3,"bb":4,"cc":0}]
//解析指定个数
var int16ss = ByteData.GetValues<Int16>(testArr, 2, EndianFormat.ABCD, converterDict);//[1,2]
var objss = ByteData.GetValues<test>(testArr, 2, EndianFormat.ABCD, converterDict);//[{"aa":1,"bb":2,"cc":0},{"aa":3,"bb":4,"cc":0}]
//反向解析
var bs = ByteData.ToBytes(obj, EndianFormat.ABCD);//[0,1,0,2]

//特殊情况（1byte=8bool）
var bools = ByteData.GetValues<bool>(testArr, 1, EndianFormat.ABCD, converterDict);//[F,F,F,F,F,F,F,F]
```

## 批量解析PLC的数据
```CSharp
var client = new SiemensS7Client(SiemensVersion.S7_1200, "127.0.0.1");
var plcdata = client.Read<byte>("BD100.0.0", 100);//读100个原始数据

ByteData byteD = new ByteData(plcdata.Value, client.Format);
var v1 = byteD.GetValue<Int16>(0);//读第1个数据
var v2 = byteD.GetValue<Int16>(2);//读第2个数据
var v3 = byteD.GetValue<Int16>(4);//读第3个数据
```

## 字节转换器
内置转换器分为“基础的”和“特殊的”。  
基础的会在 `ByteData` 初始化时自带；特殊的不会自带。

**基础的：**

| 名称 | 说明   | 
| ----------------  | --------- |
| ByteByteConverter |  Byte |
| SByteByteConverter | SByte  |
| Int16ByteConverter | Int16  |
| UInt16ByteConverter |UInt16   |
| Int32ByteConverter | Int32  |
| UInt32ByteConverter | UInt32  |
| Int64ByteConverter | Int64  |
| UInt64ByteConverter |UInt64   |
| SingleByteConverter | Single  |
| DoubleByteConverter | Double  |

**特殊的：**
>需通过 `byteData.ByteConverterDict.Add(typeof(Int16), new Int16ByteConverter())` 这种方式加入。

| 名称 | 说明   | 
| ----------------------- | --------- |
| BoolByteConverter | 1byte = 1bool |
| BoolBitByteConverter | 1byte = 8bool |
| StringByteConverter | 字符串转换器，Encoding 为 null 则使用十六进制字符串 |

**自定义转换器：**

```CSharp
//类实现接口`IByteConverter`
//示例：Int16的转换器
public class Int16ByteConverter : IByteConverter
{
    public int ByteLength => 2;
    public object ToObject(IEnumerable<byte> bytes, EndianFormat format) => BitConverter.ToInt16(DataConvert.EndianToNet(bytes, format, 0, ByteLength), 0);
    public byte[] ToBytes(object data, EndianFormat format) => DataConvert.EndianToNet(BitConverter.GetBytes((short)data), format);
}
```

使用：
```CSharp
var testArr = new byte[] { 0, 1, 0, 2, 0, 3, 0, 4 };
ByteData byteData = new ByteData(testArr, EndianFormat.CDAB);
//添加自定义转换器（如果需要）
byteData.ByteConverterDict.Add(typeof(Int16), new Int16ByteConverter());
```

# 通讯 (Communication)
## 客户端基类(ClientBase)（建议必读！！！）
目前可用于`TcpClient`,`UdpClient`,`SerialPortClient`,`SerialClient`,`BleClient`,`UsbHidClient`,`HttpClient`。

### 三种连接模式（ConnectionMode）

1. ==手动==（通用场景）。需要自己打开和关闭，此方式比较灵活。     
2. ==自动打开==（适用短连接）。没有执行 `Open()` 时，每次发送和接收会自动打开和关闭，比较适合需要短连接的场景；如需要临时的长连接，也可以调用 `Open()` 后再 `Close()`。    
3. ==自动断线重连==（适用长连接）。在执行了 `Open()` 后，如果检测到断开，会自动尝试断线重连，比较适合需要长连接的场景。调用 `Close()` 后将不再重连。   

**自动断线重连介绍**
> 1. 当断开连接后进行尝试重连，第一次需等待 1 秒。   
> 2. 如没有成功，就继续增加 1 秒等待时间，直到达到最大重连时间（`MaxReconnectionTime`）。   
> 3. 直到重连成功，或用户手动调用关闭（`Close()`）。

**普通例子**
```CSharp
var client1 = new TcpClient("127.0.0.1", 8080);
client1.ConnectionMode = ConnectionMode.Manual;//手动，系统默认。
client1.ConnectionMode = ConnectionMode.AutoOpen;//自动打开。
client1.ConnectionMode = ConnectionMode.AutoReconnection;//自动断线重连。
client1.MaxReconnectionTime = 10;//最大重连时间，单位秒。默认10秒。
```

**进阶例子（使用 `IsAutoClose` 来发送或接收消息）**
> `IsAutoClose` 默认 `true`。只有在 `AutoOpen` 时生效。   
使用场景：需要在短连接或不知道什么连接情况下连续发送或接收消息。
```CSharp
client1.ConnectionMode = ConnectionMode.AutoOpen;

//不使用 IsAutoClose
client.SendReceive("1/3"); // 打开→发→收→关闭
client.SendReceive("2/3"); // 打开→发→收→关闭
client.SendReceive("3/3"); // 打开→发→收→关闭

//使用 IsAutoClose
client.IsAutoClose = false;
client.SendReceive("1/3"); // 打开→发→收
client.SendReceive("2/3"); // 发→收
client.IsAutoClose = true;
client.SendReceive("3/3"); // 发→收→关闭
```

### 接收数据与接收模式（ReceiveMode）
**接收数据：**   
在客户端中有 2 处可以接收到数据：事件 `Received` 和方法 `Receive()`、`SendReceive()`。其中方法的优先级高于事件，==如果方法接收到了数据，事件将不会再接收到==。
```CSharp
//全局设置接收模式
//在方法中的默认方式
client.ReceiveMode = ReceiveMode.ParseByteAll();
//在事件中的默认方式
client.ReceiveModeReceived = ReceiveMode.ParseByteAll();
```

**接收模式：**   
接收的数据先通过“接收模式”拆分成每一帧，再经过“数据处理器”处理数据。
> 假如对方给你发送字符串“ab\r\n”和“cd\r\n”，它们之间间隔了 100 毫秒。   
> 这里“ab\r\n”为一帧，“a”为一位。    
> 假如每一帧之间相距 100ms，每一位之间相距 1ms。    

```CSharp
//本次接收不采用默认方式，采用指定的方式
client.SendReceive("state", ReceiveMode.ParseToEnd("\r\n"));
client.Receive(ReceiveMode.ParseToEnd("\r\n"));
```

| 代码                                 | 结果      | 说明 | 推荐场景 | 
| ------------------------------------ | --------- |------------ | ------------ | 
| `ReceiveMode.ParseByte(2)`           | ab        | 读取指定的字节数量 | 在通信协议里面已经指定了一帧是固定长度的情况下，或已知道剩余接收长度的情况下 | 
| `ReceiveMode.ParseByteAll()`         | a或ab\r\n | 读取所有立即可用的字节 | 需要高效率又什么都不知道的情况下。TCP 等协议一般一帧是全部信息，串口一般一帧是一位信息 | 
| `ReceiveMode.ParseChar(1)`         | a         | 读取指定的字符数量 | 同 `ParseByte()` | 
| `ReceiveMode.ParseTime(10)`          | ab\r\n    | 在指定时间间隔内没有新消息后结束 | 在什么都不知道的情况下又想获取完整信息的妥协方案，代价是牺牲指定的时间，一般在串口中默认 | 
| `ReceiveMode.ParseToEnd("\r\n") ` | ab\r\n    | 读取到指定的信息后结束 | 知道每一帧的结尾的情况下 | 

### 收发数据与数据处理器(IDataProcessor)
**收发数据**  
1. 在发送数据时，可以对数据进行统一处理后再发送。  
2. 在接收数据后，可以对数据进行处理后再转发出去。  
3. 数据处理器可以多个叠加，先添加的先处理（因此某些情况下，接收处理器与发送处理器的顺序应相反）。

**数据处理器**
```CSharp
//为发送添加数据处理器
client.SendDataProcessors.Add(new EndAddValueDataProcessor("\r\n", client.Encoding));
//为接收添加数据处理器
client.ReceivedDataProcessors.Add(new EndClearValueDataProcessor("\r\n", client.Encoding));
```
| 名称| 说明 |
| ----------- | -------------- |
| EndAddValueDataProcessor   | 向结尾添加固定的值。比如结尾添加回车换行 |
| EndClearValueDataProcessor | 向结尾移除固定的值。比如结尾移除回车换行 |
| PadLeftDataProcessor   | 向左侧（头部）添加固定的值达到指定的长度。 |
| PadRightDataProcessor | 向右侧（尾部）添加固定的值达到指定的长度。 |
| StartAddValueDataProcessor   | 向开头添加固定的值 |
| StartClearValueDataProcessor | 向开头移除固定的值 |
| TrimDataProcessor   | 移除前后指定的匹配项。 |
| TrimEndDataProcessor   | 移除结尾指定的匹配项。 |
| TrimStartDataProcessor | 移除开头指定的匹配项。 |

**自定义数据处理器**   

```CSharp
//实现接口`IDataProcessor`
//一个没有任何处理的数据处理器
public class NullDataProcessor : IDataProcessor
{
    public byte[] DataProcess(byte[] data) => data;
}
```

使用：
```CSharp
client1.SendDataProcessors.Add(new NullDataProcessor());
client1.ReceivedDataProcessors.Add(new NullDataProcessor());
```
### 主动心跳与被动心跳（Heartbeat）
> 注意：在 `ConnectionMode.AutoOpen` 模式下不生效心跳。

**主动心跳**  
>主动发送（循环）- 接收=》ok   
```CSharp
client1.HeartbeatTime = 5000;//间隔。设置为0可以暂停发送心跳
//每次发送“1”并告知心跳结果。
client1.Heartbeat = (a) =>
{
    var aa = a.Send("1");
    return aa.IsSucceed;
};

client1.Open();//打开，在打开前处理属性和事件
```
**被动心跳**   
>被动接收=》ok  
```CSharp
client1.HeartbeatReceiveTime = 5000;//检测间隔。
client1.Open();//打开，在打开前处理属性和事件
```

## 服务端基类(ServiceBase) `beta`

目前可用于 `TcpServer` ，请参考他的文档。

## TcpClient
`TcpClient : ClientBase`
```CSharp
ClientBase client1 = new TcpClient("127.0.0.1", 502);
client1.Encoding = Encoding.UTF8;

//1：连接模式。断线重连用得比较多
client1.ConnectionMode = ConnectionMode.Manual;//手动，系统默认。需要自己去打开和关闭，此方式比较灵活。
client1.ConnectionMode = ConnectionMode.AutoOpen;//自动打开。没有执行Open()时每次发送和接收会自动打开和关闭，比较适合需要短连接的场景，如需要临时的长连接也可以调用Open()后再Close()。
client1.ConnectionMode = ConnectionMode.AutoReconnection;//自动断线重连。在执行了Open()后，如果检测到断开后会自动打开，比较适合需要长连接的场景。调用Close()将不再重连。

//2：接收模式。以您认为最好的方式来处理粘包问题
client1.ReceiveMode = ReceiveMode.ParseByteAll();
client1.ReceiveModeReceived = ReceiveMode.ParseByteAll();

//3：数据处理器。可在发送时加入换行，接收时去掉换行，也可自定义
client1.SendDataProcessors.Add(new EndAddValueDataProcessor("\r\n", client1.Encoding));
client1.ReceivedDataProcessors.Add(new EndClearValueDataProcessor("\r\n", client1.Encoding));

//4：事件驱动。
client1.Opened += (a) => { Console.WriteLine("连接成功。"); };
client1.Closed += (a, b) => { Console.WriteLine($"关闭成功。关闭代码：{b}"); };
client1.Received += (a, b) => { Console.WriteLine($"收到消息：{a.Encoding.GetString(b)}"); };

client1.Open();//打开，在打开前处理属性和事件

//5：简单的发送、接收和发送等待操作。 
client1.Send("abc");//发送
client1.Receive();//接收
client1.Receive(3000);//接收，3秒超时
client1.Receive(ReceiveMode.ParseToEnd("\n", 3000));//接收以\n字符串结尾的数据，超时为3秒 
client1.SendReceive("abc", 3000);//发送并等待接收数据，3秒超时
client1.SendReceive("abc", ReceiveMode.ParseToEnd("\n", 3000));//发送并接收以\n字符串结尾的数据，超时为3秒 
```

## TcpServer
`TcpServer : ServiceBase`
```CSharp
var service = new TcpService("127.0.0.1", 8005);
service.Encoding = Encoding.UTF8;
//接收模式
service.ReceiveMode = ReceiveMode.ParseByteAll();//方法“Receive()”的默认方式
service.ReceiveModeReceived = ReceiveMode.ParseByteAll();//事件“Received”的默认方式
service.Opened += (a) =>
{
    Console.WriteLine($"客户端[{(a as INetwork)?.Socket?.RemoteEndPoint}]连接成功");
};
service.Closed += (a, b) =>
{
    Console.WriteLine($"客户端[{(a as INetwork)?.Socket?.RemoteEndPoint}]关闭成功，关闭代码：{b}");
};
service.Received += (a, b) =>
{
    Console.WriteLine($"客户端[{(a as INetwork)?.Socket?.RemoteEndPoint}]收到消息：" + a.Encoding.GetString(b));
};

//打开连接，设置所有属性必须在打开前
service.Open();

if (service.Clients.Any())
{
    //给第一个客户端发送信息，这里和'TcpClient'使用方式一样，可参考'TcpClient'文档
    service.Clients[0].Send("abc");//发送
    service.Clients[0].Receive();//接收。（服务端接收推荐在事件中处理）
    service.Clients[0].SendReceive("abc", 3000);//发送并等待接收数据，3秒超时。（服务端接收推荐在事件中处理）
}
```

## UdpClient
`UdpClient : ClientBase`
```CSharp
//远程发送为：10.10.1.69:8001
//本地监听为：10.10.1.69:8002
var client = new UdpClient("10.10.1.69", 8001, 8002);
client.Encoding = Encoding.UTF8;
client.ConnectionMode = ConnectionMode.Manual;//UDP不要使用断线重连模式（AutoReconnection）

client.Opened += (a) => { Console.WriteLine("连接成功。"); };
client.Closed += (a, b) => { Console.WriteLine($"关闭成功。错误代码：{b}"); };
client.Received += (a, b) =>
{
    Console.WriteLine($"收到[{(a as INetwork)?.Socket?.RemoteEndPoint}]消息：{a.Encoding.GetString(b)}");
};

client.Open();//打开，在打开前处理属性和事件

client.Send("abc");
var info1 = client.Receive(3000);//接收，3秒超时
var info2 = client.SendReceive("abc");//发送并等待接收

client.Close();
```

## SerialPortClient ; SerialClient（串口）
`SerialPortClient : ClientBase`   
`SerialClient : ClientBase`  
> 串口是点到点传输，所以只有 `SerialPortClient`，没有 `SerialPortService`。使用 2 个 `SerialPortClient` 即可。

区别对照表   

|名称|包|依赖|优缺点|
|--|--|--|--|
|SerialPortClient|Ping9719.IoT|System.IO.Ports|.NET 官方维护支持|
|SerialClient|Ping9719.IoT.Hid|HidSharp|可解决 Linux 有些串口打不开的情况|

在 Linux 中需要加入用户组
```
sudo usermod -a -G dialout $USER   
sudo usermod -a -G uucp $USER
```

使用方式一致，这里以 `SerialPortClient` 为例：
```CSharp
var client1 = new SerialPortClient("COM1", 9600);

//以下是初始化默认属性，可以不设置
client1.ConnectionMode = ConnectionMode.Manual;//手动打开，串口使用断线重连意义不大
client1.Encoding = Encoding.ASCII;//如何解析字符串
client1.TimeOut = 3000;//超时时间
client1.ReceiveMode = ReceiveMode.ParseTime();//方法“Receive()”的默认方式，串口根据时间来接收数据更好
client1.ReceiveModeReceived = ReceiveMode.ParseTime();//事件“Received”的默认方式

//所有事件和TcpClient一样，这里不再重复

//打开连接，设置所有属性必须在打开前
client1.Open();

//所有发送和接收和TcpClient一样，这里不再重复
``` 

## HttpClient
`HttpClient : ClientBase`   

> 想自定义 JSON 解析？请参考 [如何自定义Json解析？](#2如何自定义json解析)。

```CSharp

//1.常用方式

HttpClient.Default.Get<string>("http://www.baidu.com");//http://www.baidu.com
HttpClient.Default.Get<string>(new string[] { "http://www.baidu.com", "s" });//http://www.baidu.com/s
HttpClient.Default.Get<string>("http://www.baidu.com", new { a = 1, b = "ab" });//http://www.baidu.com?a=1&b=ab
HttpClient.Default.Post<User>("http://www.baidu.com", new { id = 1 }, new { a = 1, b = "ab" });//http://www.baidu.com?a=1&b=ab  body:{id:1}

//2.body可根据类型自动设置 Content-Type

//Content-Type: text/plain; charset=utf-8
HttpClient.Default.Post<string>("http://127.0.0.1:8080/a/b", "abc");
//Content-Type: application/octet-stream
HttpClient.Default.Post<string>("http://127.0.0.1:8080/a/b", new byte[] { 1, 2 });
//Content-Type: application/octet-stream
HttpClient.Default.Post<string>("http://127.0.0.1:8080/a/b", new MemoryStream(new byte[] { 1, 2 }));
//Content-Type: application/json; charset=utf-8
HttpClient.Default.Post<string>("http://127.0.0.1:8080/a/b", new byte[] { 1, 2 }.ToList());
//Content-Type: application/json; charset=utf-8
HttpClient.Default.Post<string>("http://127.0.0.1:8080/a/b", new { a = 1, b = 2 });

//3.使用表单（multipart/form-data）上传文件

var formData = new MultipartFormDataContent();
var filePath = @"D:\123.png";
formData.Add(new StreamContent(File.OpenRead(filePath)), "file", Path.GetFileName(filePath));//上传名字为file的文件
formData.Add(new StringContent("18"), "age");//添加年龄字符串
//提交
HttpClient.Default.Post<string>("http://127.0.0.1:8080/a/b", content: formData);
```

## HttpServer
`HttpServer : ServiceBase`   

1. 使用 `System.Net.HttpListener` 实现，某些情况下需要管理员权限运行。   

```CSharp
HttpService service = new HttpService(8090);
//错误处理（Received中的错误会在这里）
service.ReceivedException = (request, response, err) =>
{
    return "{\"info\":\"" + err.Message + "\"}";
};
//处理客户端数据
service.Received = (request, response, data) =>
{
    //请求
    var method = request.HttpMethod;
    var urlAbs = request.Url?.AbsolutePath;
    var urlQue = request.Url?.Query;
    //响应
    response.ContentType = "application/json";

    if (method == HttpMethod.Get.Method)
    {
        //主页
        if (urlAbs == "/")
        {
            return "{\"info\":\"欢迎 welcome\"}";
        }
        else if (urlAbs == "/a/b/c")
        {
            return "{\"info\":\"ok\"}";
        }
    }
    else if (method == HttpMethod.Post.Method)
    {

    }

    response.StatusCode = (int)HttpStatusCode.NotFound;
    return "{\"info\":\"没有找到 Not Found\"}";
};
service.Open();
```

## UsbHidClient (USB)
`UsbHidClient : ClientBase`   

> 需要安装包 `Ping9719.IoT.Hid`    
> 获取报告信息：`UsbHidClient.GetReportDescriptor(UsbHidClient.GetNames[0])`    
>> 1.报告类型：Input, Output, Feature   
>> 2.报告 ID：一般在帧头，默认值为 `0x00`。可以使用“数据处理器”来处理。    
>> 3.报告长度：要求的固定长度，不足一般末尾添加 `0x00` 补齐（低速 8，全速 64，高速 1024）。可以使用“数据处理器”来处理。    

```CSharp
var names = UsbHidClient.GetNames;//获取所有Usb设备
var client = new UsbHidClient(names[0]);//访问第一个设备

//使用数据处理器来处理报告
{
    //加入报告ID（实际需要看文档）
    client.SendDataProcessors.Add(new StartAddValueDataProcessor(0));
    //加入报告长度补齐（实际需要看文档）
    client.SendDataProcessors.Add(new PadRightDataProcessor(64));
    //清除报告ID（实际需要看文档）
    client.ReceivedDataProcessors.Add(new StartClearValueDataProcessor(0));
    //清除报告长度补齐（实际需要看文档）
    client.ReceivedDataProcessors.Add(new TrimEndDataProcessor(0));
}
```

## BleClient (蓝牙)
`BleClient : ClientBase`  

> 需要安装包 `Ping9719.IoT.Hid` 
```CSharp
var names = BleClient.GetNames;//获取所有蓝牙设备
var client = new BleClient(names[0]);//访问第一个设备
```

# 协议（Protocol）
## Modbus
`ModbusRtuClient : IClientData`   
`ModbusTcpClient : IClientData`   
`ModbusAsciiClient : IClientData`   

Modbus RTU：`站号` + `功能码` + `地址` + `长度` + `校验码`   
Modbus TCP：`消息号` + `0x0000` + `后续字节长度` + `站号` + `功能码` + `地址` + `长度`   

```CSharp
var client = new ModbusRtuClient("COM1", 9600, format: EndianFormat.ABCD);
var client = new ModbusRtuClient(new TcpClient("127.0.0.1", 502), format: EndianFormat.ABCD);//ModbusRtu协议走TCP
var client = new ModbusTcpClient("127.0.0.1", 502, format: EndianFormat.ABCD);
var client = new ModbusTcpClient(new SerialPortClient("COM1", 9600), format: EndianFormat.ABCD);//ModbusTcp协议走串口
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连。TCP推荐断线重连，串口推荐另外两种
client.Client.Open();//打开

client.Read<Int16>("100");//读寄存器
client.Read<bool>("100.1");//读寄存器中的位
client.Read<Int16>("s=2;x=3;100");//读寄存器，对应站号，功能码，地址
client.Read<bool>("100");//读线圈
client.Read<bool>("100", 10);//读多个线圈
client.Read<bool>("100.1", 10);//读寄存器中的位

client.Write<Int16>("100", 100);//写寄存器
client.Write<Int16>("100", 100, 110);//写多个寄存器

client.ReadString("100", 5, Encoding.ASCII);//读字符串
client.ReadString("100", 5, null);//读字符串，以十六进制方式
client.WriteString("500", "abcd", 10, Encoding.ASCII);//写字符串，数量>0且不足时会自动在结尾补充0x00
```

## PLC类型对照表
> 带 * 号的为常用类型，一般情况下没有特殊说明就是全部支持的。

| C#</br>.Net | 西门子S7</br>SiemensS7 | 三菱MC</br>MitsubishiMc | 欧姆龙Fins</br>OmronFins |欧姆龙Cip</br>OmronCip |汇川</br>Inovance |
| ----------- | ---------------------- | ----------------------- | ------------------------ | --------------------- | ---------------- |
| Bool        |Bool|||BOOL||
| Byte        |Byte|||BYTE||
| Float *     |Real|||REAL||
| Double *    |LReal|||LREAL||
| Int16 *     |Int|||INT||
| Int32 *     |DInt|||DINT||
| Int64 *     ||||LINT||
| UInt16 *    |Word|||UINT||
| UInt32 *    |DWord|||UDINT||
| UInt64 *    ||||ULINT||
| string      |String|||STRING||
| DateTime    |Date|||DATE_AND_TIME||
| TimeSpan    |Time|||||
| Char        |Char|||||

## 罗克韦尔 (AllenBradleyCipClient)
`AllenBradleyCipClient : IClientData`  

此协议目前测试较少，请测试后再用于生产环境。    
发现部分型号也可使用 `OmronCipClient` 来替代。
```CSharp
AllenBradleyCipClient client = new AllenBradleyCipClient("127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

client.Read<bool>("abc");//读
client.Write<bool>("abc",true);//写
```

## 基恩士 (KeyenceHostLinkClient)
`KeyenceHostLinkClient : IClientData`  

```CSharp
KeyenceHostLinkClient client = new KeyenceHostLinkClient("127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

client.Read<bool>("B0");//读
client.Write<bool>("B0",true);//写
```

## 汇川 (InovanceModbusTcpClient)
`InovanceModbusTcpClient : IClientData`  
```CSharp
var client = new InovanceModbusTcpClient("127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

client.Read<bool>("M1");//读
client.Read<Int16>("D1",5);//读取5个
client.Write<bool>("M1",true);//写
client.Write<Int16>("D1",new Int16[]{1,2});//写多个
```

## 三菱 (MitsubishiMcClient)
`MitsubishiMcClient : IClientData`  
测试覆盖表

| 类型         | 单点读写         | 批量读写      |
|--------------|------------------|---------------|
| bool         | ✔️               | ✔️（内部循环） |
| short        | ✔️               | ✔️            |
| int32        | ✔️               | ✔️            |
| float        | ✔️               | ✔️            |
| double       | ✔️               | ✔️            |
| string       | ✔️               | ✔️            |

> 注：bool 数组批量写入采用循环单点写入方式，速度相对较慢。
>
> 还支持 byte、sbyte、ushort、uint32、int64、uint64 类型。由于用到的情况较少，请自行测试。
>
> 如果发现读写失败或超时，可能是因为没有设置 IP、端口或通信数据代码。   
> 以 GX Works2 为例：   
> [参数]-[PLC参数]-[内置以太网端口设置]-[IP地址设置] 这里检查 IP。   
> [参数]-[PLC参数]-[内置以太网端口设置]-[打开设置] 这里检查端口。   
> [参数]-[PLC参数]-[内置以太网端口设置]-[通信数据代码设置] 必须勾选二进制码通信。   
> [参数]-[PLC参数]-[内置以太网端口设置]-[允许RUN中写入] 必须勾选。   
> 以 GX Works3 为例：   
> [参数]-[模块参数]-[以太网端口] 这里检查 IP、端口。

```CSharp
//
var client = new MitsubishiMcClient(MitsubishiVersion.Qna_3E, "127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

client.Read<Int16>("W0");//读
client.Read<Int16>("W0",5);//读取5个
client.Write<Int16>("W0",10);//写
client.Write<Int16>("W0",new Int16[]{1,2});//写多个
```

## 欧姆龙 (OmronFinsClient)
`OmronFinsClient : IClientData`  
```CSharp
OmronFinsClient client = new OmronFinsClient("127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

client.Read<Int16>("W0");//读
client.Read<bool>("D100",10);//读取10个bool
client.Write<Int16>("W0",10);//写
client.Write<Int16>("W0",new Int16[]{1,2});//写多个
```

## 欧姆龙 (OmronCipClient)
`OmronCipClient : IClientData` 
```CSharp
OmronCipClient client = new OmronCipClient("127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

//读写
client.Read<bool>("abc");//读
client.Write<bool>("abc",true);//写

//读写数组。
//注意：PLC的类型为‘ARRAY[0..4] OF INT’时，表示为长度为5的Int16数组，
//注意：读必然会返回5个；写也必须写5个
client.Read<Int16[]>("abc");
client.Read<bool[]>("abc",5);//读数组，并截取前5个
client.Write<Int16>("abc", new Int16[] { 1, 2, 0, 5,2 });//类型和长度必须与PLC中一致
```

## 西门子 (SiemensS7Client)
`SiemensS7Client : IClientData` 
```CSharp
var client = new SiemensS7Client(SiemensVersion.S7_1200, "127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

//支持常用类型(int,float...)
client.Read<Int16>("BD100.0.0");//读
client.Write<Int16>("BD100.0.0",10);//写

//支持特殊类型(string、DateTime、TimeSpan、Char)
client.Read<DateTime>("BD100.0.0");//读
client.Write<DateTime>("BD100.0.0",DateTime.Now);//写

//支持超长的读和写
client.Read<Int16>("BD100.0.0",9999);//连续读9999个数据，大概只需百毫秒
client.Write<Int16>("BD100.0.0",new Int16[]{1,2,3});//连续写多个数据，大概只需百毫秒
client.Write<bool>("BD100.0.0", new bool[] { true, false, true, true, false, false, false, false });//bool类型只支持8的整数倍

//字符串说明
client.Read<string>("BD100.0.0");//PLC的类型必须为string，只支持字母数字等ASCII编码
client.ReadString("BD100.0.0");//PLC的类型必须为WString，支持中文等UTF16编码，
//特殊PLC类型：String[3]
client.ReadString("BD100.0.0", 3, Encoding.ASCII);
client.WriteString("BD100.0.0", "abc", 3, Encoding.ASCII);
```

# 算法 (Algorithm)
## 仿射变换（AffineTransform）
>一般用于相机坐标和机器人坐标之间的双向转换
```CSharp
var converter = new AffineTransform();
// 添加标定坐标对（相机坐标xy + 机器人坐标xy）
converter.AddCalibration(100, 150, 50, 75);
converter.AddCalibration(200, 250, 100, 125);
converter.AddCalibration(300, 350, 150, 175);
converter.AddCalibration(400, 450, 200, 225);
var isok = converter.Calibrate();
//转换（相机坐标=》机器人坐标）
var p1 = converter.Transform(250, 300);
//逆转换（机器人坐标=》相机坐标）
var p2 = converter.TransformInverse(125, 150);                  
```

## 平均点位（AveragePoint）
使用场景：   
1. 机器人均匀的放/取场景   
2. 伺服均匀的移动场景

> 假如：已知开头为2；结尾为8；共4个点    
> 2--[?]--[?]--8    
> 2--[4]--[6]--8   
> 目测可知，第二个为4，第三个为6

```CSharp
//单组
//2,4,6,8
var aaa1 = AveragePoint.Start(2, 8, 4);

//多组
//1,2,3,4
//2,4,6,8
var aaa2 = AveragePoint.Start("1,2", "4,8", 4);
```

## CRC
```CSharp
byte[] bytes = new byte[] { 1, 2 };
//CRC 算法
var c1 = CRC.Crc8(bytes);
var c2 = CRC.Crc8Itu(bytes);
var c3 = CRC.Crc8Rohc(bytes);
var c4 = CRC.Crc16(bytes);
var c5 = CRC.Crc16Usb(bytes);
var c6 = CRC.Crc16Modbus(bytes);
var c7 = CRC.Crc32(bytes);
var c8 = CRC.Crc32Q(bytes);
var c9 = CRC.Crc32Sata(bytes);
//CRC 验证
CRC.CheckCrc8(c1);
CRC.CheckCrc8Itu(c2);
CRC.CheckCrc8Rohc(c3);
CRC.CheckCrc16(c4);
CRC.CheckCrc16Usb(c5);
CRC.CheckCrc16Modbus(c6);
CRC.CheckCrc32(c7);
CRC.CheckCrc32Q(c8);
CRC.CheckCrc32Sata(c9);
```
## LRC
```CSharp
LRC.GetLRC(bytes);
LRC.CheckLRC(bytes);
```

## 傅立叶滤波(FFTFilter)
傅立叶滤波（自动并行）100W个点耗时430ms 
```CSharp
double[] result1 = FFTFilterOptimized.FilterFFT(data, 0.005);    //使用默认并行数6
double[] result2 = FFTFilterOptimized.FilterFFT(data, 0.005, 8); //使用8个并行任务
double[] result3 = FFTFilterOptimized.FilterFFT(data, 0.005, 1); //禁用并行计算
```


## 稳定婚姻配对(GaleShapleyAlgorithm)
使用场景：   
1.将相似的物品进行配对的场景   

>假如偏好关系如下（越喜欢的越靠前）：<br/>
M0❤W1,W0<br/>M1❤W0,W1<br/>M2❤W0,W1,W2,W3,W4<br/>M3❤W3<br/>M4❤W3

```CSharp
//1.参与配对的所有人
var ms = new string[] { "M0", "M1", "M2", "M3", "M4", };
var ws = new string[] { "W0", "W1", "W2", "W3", "W4", };
//2.转为项
var msi = ms.Select(o => new GaleShapleyItem<string>(o)).ToList();
var wsi = ws.Select(o => new GaleShapleyItem<string>(o)).ToList();
//3.配置偏好列表。假如喜欢关系如下：（喜欢程度从高到低）
//M0❤W1,W0   M1❤W0,W1   M2❤W0,W1,W2,W3,W4   M3❤W3   M4❤W3
msi[0].Preferences = new List<GaleShapleyItem<string>>() { wsi[1], wsi[0] };
msi[1].Preferences = new List<GaleShapleyItem<string>>() { wsi[0], wsi[1] };
msi[2].Preferences = new List<GaleShapleyItem<string>>() { wsi[0], wsi[1], wsi[2], wsi[3], wsi[4] };
msi[3].Preferences = new List<GaleShapleyItem<string>>() { wsi[3] };
msi[4].Preferences = new List<GaleShapleyItem<string>>() { wsi[3] };
//4.开始计算
GaleShapleyAlgorithm.Run(msi);
//5.打印结果
foreach (var item in msi)
{
    //M0❤W1   M1❤W0   M2❤W2   M3❤W3   M4❤null
    Console.Write($"{item.Item}❤{(item.Match?.Item) ?? "null"}   ");
}
```


## 线性回归(LinearRegression)
使用场景：   
1.传感器（温度、压力、流量）输出值与真实值的转换   
>温度传感器：电压值(mV) → 温度(°C)   
 实测数据：10mV→25°C, 30mV→75°C, 50mV→125°C  
 推测数据：20mV→50°C    
 
2.根据历史数据预测未来销售额     
3.产品价格变化对销量的影响   
4.健康指标与疾病风险的关系  
等....

```CSharp
var regression = LinearRegression.Fit("10,30,50", "25,75,125");
double result = regression.Project(20);//50
```


# 设备和仪器 (Device)
1. 请先读取 `客户端基类(ClientBase)` 目录里面的内容。   
2. 请先打开后再使用，或者设置自动打开模式。   

## 无协议设备(RawDevice)
>无协议设备 `RawDevice`，可用来加载不同的管道收发数据。

```CSharp
//无协议设备`RawDevice`的简单使用
RawDevice rd = new RawDevice(new TcpClient("127.0.0.1", 502));
rd.Client.Encoding = Encoding.UTF8;
rd.Client.ConnectionMode = ConnectionMode.AutoReconnection;
rd.Client.Received += (a, b) =>
{
    //切换前后不影响接收数据
    Console.WriteLine(a.Encoding.GetString(b));
};
rd.Client.Open();
rd.Client.Send("123");

//运行中切换为串口再发送数据
rd.SetClient(new SerialPortClient("COM2", 9600));
rd.Client.Send("123");
```

## 气密检测 (Airtight)
```CSharp
//科斯莫气密检测
CosmoAirtight dev1 = new CosmoAirtight("COM1");
```

## 激光刻印 (Mark)
```CSharp
DaZhuMark dev1 = new DaZhuMark("127.0.0.1");//大族
HuaPuMark dev2 = new HuaPuMark("127.0.0.1");//华普
```
## 无线射频 (Rfid)
```CSharp
BeiJiaFuRfid rfid1 = new BeiJiaFuRfid("127.0.0.1");//倍加福
DongJiRfid rfid2 = new DongJiRfid("127.0.0.1");//东集
TaiHeSenRfid rfid3 = new TaiHeSenRfid("127.0.0.1");//泰和森
WanQuanRfid rfid4 = new WanQuanRfid("127.0.0.1");//万全

//万全使用方式 
rfid4.ReadString(RfidAddress.GetRfidAddressStr(RfidArea.ISO15693, null, 1), 2, EncodingEnum.ASCII.GetEncoding());
rfid4.WriteString(RfidAddress.GetRfidAddressStr(RfidArea.ISO15693, null, 1), "A001", 2, EncodingEnum.ASCII.GetEncoding());
```

<details><summary style="padding:10px;border:1px solid silver;border-radius:4px;">🖥️ WPF</summary>
<div style="padding:5px;margin-top:8px;border:1px solid silver;border-radius:4px;">

```CSharp
//命名空间
xmlns:piIoT="https://github.com/ping9719/IoT"
//假如是Rfid，则为：RfidView
<piIoT:RfidView DeviceData="{Binding Dev1}" Area="ISO15693" IsReadPara="True" Encoding="ASCII" ReadCount="2" WriteVal="A001"/>
```
![](img/RfidView.png)

</div></details>

## 机器人 (Robot)
`EpsonRobot : IClient` 
```CSharp
//爱普生机器人
EpsonRobot client = new EpsonRobot("127.0.0.1");
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;//断线重连
client.Client.Open();//打开

client.Start();
client.Pause();
```

## 扫码枪 (Scanner)
```CSharp
HoneywellScanner dev1 = new HoneywellScanner("127.0.0.1");//霍尼韦尔
MindeoScanner dev2 = new MindeoScanner("127.0.0.1");//民德
```
## 螺丝机 (Screw)
```CSharp
MiLeScrew dev1 = new MiLeScrew("127.0.0.1");//米勒
```

## 焊接机 (Weld)
```CSharp
//JBC焊接机
JBCWeld jBCWeld = new JBCWeld("COM5");
jBCWeld.Client.Open();
while (true)
{
    var assa = jBCWeld.ReadInfo();
    Console.WriteLine(assa.IsSucceed ? assa.Value : assa.ErrorText);
    Thread.Sleep(200);
}
```

# 常用工具 (Common)
> 命名空间：`Ping9719.IoT.Common`　为静态工具类，直接调用即可。

## 数据转换 (DataConvert)
字节数组与十六进制、ASCII、二进制、大小端、基础类型之间的互相转换。

| API | 说明 |
|--|--|
| `BytesToHexString(sepa = " ")` | 字节数组转16进制字符串 |
| `HexStringToBytes(sepa = " ")` | 16进制字符串转字节数组 |
| `Replace(oldBytes, newBytes)` | 替换字节数组中的片段 |
| `AsciiBytesToBytes()` | ASCII字节数组转字节数组（如 30 31 → 00 01） |
| `BytesToAsciiBytes()` | 字节数组转ASCII字节数组（如 00 01 → 30 31） |
| `ByteToBin(...)` | Byte转二进制bool数组（支持单个字节/字节数组） |
| `EndianToNet(format, offset, count)` | 目标字节顺序与Net顺序（DCBA）互转，支持2/4/8字节 |
| `EndianToObj<T>(format, ...)` | 字节数组批量转指定类型数组（bool/byte/数字/浮点） |
| `EndianToByte<T>(format)` | 指定类型数组批量转字节数组 |

## 数据帮助 (DataHelp)
类型尺寸查询、字节数组判断、位操作。

| API | 说明 |
|--|--|
| `GetByteCount<T>()` | 获取类型占用的字节数（不支持的返回0） |
| `GetWordCount<T>()` | 获取类型占用的字数（1字=2字节） |
| `ArrayEquals(arr)` | 字节数组是否相等 |
| `StartsWith(arr)` | 数组开头是否匹配 |
| `EndsWith(arr)` | 数组结尾是否匹配 |
| `GetBit(value, index)` | 取整数的某一位（自右至左，0-7） |
| `SetBit(value, index, newValue)` | 将整数的某一位设为0或1 |

## 集合扩展 (EnumerableExtension)
IEnumerable 的分块扩展。

| API | 说明 |
|--|--|
| `Chunk(size, isInsufficientDiscard)` | 按size分块，不足的块可丢弃 |
| `ChunkSuppl(size, isSupplEnd, supplVal, isReverse)` | 按size分块，不足的块自动补默认值 |

## URL解析 (HttpUrl)
URL 路径与 Query 参数拼接。

| API | 说明 |
|--|--|
| `AppendPathSegments(segments)` | 追加路径片段（自动处理 `/`） |
| `SetQueryParams(values)` | 设置Query参数，支持字典和匿名对象 |

## JSON解析 (JsonParse)
Json 解析在运行时按以下优先级查找：
1. 用户自定义的 `DeserializeFunc` / `SerializeFunc`
2. `System.Text.Json`（应用程序已引用时自动使用，采用忽略属性大小写、中文不转义、允许字符串数字、允许注释和尾逗号等配置）
3. `Newtonsoft.Json`
4. `System.Runtime.Serialization.Json`

如需固定使用某个 Json 库或指定序列化配置，可自定义 Json 解析：
```CSharp
//在程序入口处设置，只需要设置一次就可以了
JsonParse.SerializeFunc = (obj) => Newtonsoft.Json.JsonConvert.SerializeObject(obj);
JsonParse.DeserializeFunc = (json) => Newtonsoft.Json.JsonConvert.DeserializeObject(json);
```

# 常见问题
## 1.如何使用自定义协议？
以海康通用扫码枪为例：
```CSharp
/// <summary>
/// 海康通用扫码枪
/// </summary>
public class ScanCode : ClientHostBase
{
    public ScanCode(ClientBase client)
    {
        Client = client;
        Client.Encoding = Encoding.UTF8;
    }

    public ScanCode(string ip, int port = 1500) : this(new TcpClient(ip, port)) { }

    public IoTResult<string> ReadCode()
    {
        //读码：发送start
        //成功“码内容”，失败“NoRead”
        var code = Client.SendReceive("start");
        return code.IsSucceed && code.Value == "NoRead" ? code.AddError(code.Value) : code;
    }
}
```
使用：
```CSharp
ScanCode scanCode = new ScanCode("192.168.0.1", 5200);
scanCode.Client.ConnectionMode = ConnectionMode.AutoOpen;//扫码枪不需要断线重连
//scanCode.Client.Open();//自动打开模式下不需要手动打开

//读取码内容
scanCode.ReadCode();
```

## 2.如何自定义Json解析？
Json 解析在运行时按以下优先级查找可用实现（各目标框架行为一致，无需额外引用 Json 包）：
1. 用户自定义的 `DeserializeFunc` / `SerializeFunc`
2. `System.Text.Json`（应用程序已引用时自动使用，采用忽略属性大小写、中文不转义、允许字符串数字、允许注释和尾逗号等配置）
3. `Newtonsoft.Json`
4. `System.Runtime.Serialization.Json`（`DataContractJsonSerializer`）

如需固定使用某个 Json 库或指定序列化配置，可自定义 Json 解析：
```CSharp
//在程序入口处设置，只需要设置一次就可以了
JsonParse.SerializeFunc = (obj) => Newtonsoft.Json.JsonConvert.SerializeObject(obj);
JsonParse.DeserializeFunc = (json) => Newtonsoft.Json.JsonConvert.DeserializeObject(json);
```
> AOT/裁剪发布时默认的反射序列化不可用，请通过 `DeserializeFunc` / `SerializeFunc` 指定 AOT 兼容的实现（如 `System.Text.Json` 源生成）。

## 3.通讯的速度怎么样？
1. 以下是通过TCP进行的ModbusTcp协议的速度对此，此方法可以测试基于`ClientBase`的设计能力
2. 使用HslCommunicationDemo提供的Modbus Server作为服务端，各个客户端使用for循环读地址为100的寄存器int16类型1位，值越小越好

通讯速度位于市场中间水平。
| 框架                 | 版本     | 平均耗时(毫秒) |
| ------------------ | ------ | -------- |
| NModbus            | 3.0.83 | 0.17     |
| HslCommunication   | 13.0.0 | 0.25     |
| Ping9719.IoT       | 0.13.0 | 0.25     |
| TouchSocket.Modbus | 4.3.9  | 0.44     |

## 4.如何在运行中切换通讯方式？
>只要是继承了 `ClientProviderBase` 的都可以进行切换
```CSharp
//采用串口方式来进行 ModbusRtu 协议通信
var client = new ModbusRtuClient(new SerialPortClient("COM1", 9600));
client.Client.ConnectionMode = ConnectionMode.AutoReconnection;
client.Client.Open();

//切换为 TCP 方式来进行 ModbusRtu 协议通信。
//会采用旧的属性，如果旧的打开了会自动关闭旧的，打开新的
client.SetClient(new TcpClient("127.0.0.1", 502));
```