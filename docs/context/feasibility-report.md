---
title: "Windows 外设电量监控与插件化研究：技术可行性与开源项目调研"
date: 2026-10-26
platform: Windows 10/11
language: zh-CN
stack: "C# + .NET 11（STS）+ WinForms"
audience: agent / developer
---

> 本文件为供开发 Agent 和工程实现直接阅读的 Markdown 版本。设备兼容性以真机验证为准；不要把协议家族推断描述为已验证支持。

## Agent 执行摘要

- **目标设备**：vivo TWS 3i、iQOO TWS 2、VALKYRIE M1。
- **产品形态**：Windows 托盘应用；右键菜单打开设置、设备列表、插件管理、日志、刷新、退出。
- **核心设计**：独立的电量 Provider/插件；每个适配器声明传输方式、识别规则、协议版本、支持的电量部件和证据状态。
- **推荐栈**：C#、.NET 11（STS）、WinForms `NotifyIcon`；Windows Bluetooth/WinRT、HID transport、JSON 配置、xUnit 测试。
- **耳机首要路线**：研究并移植 [TWS-Pods-PC](https://github.com/Zhaoyi-ya/TWS-Pods-PC) 的 vivo/iQOO GAIA/RFCOMM 只读电量查询，但必须分别在 TWS 3i 与 iQOO TWS 2 实测。
- **鼠标首要路线**：先采集实机蓝牙属性、USB VID/PID、HID 描述符与报告长度；先尝试标准电池接口，再用 USBPcap 分析主机与接收器的 USB 交换。
- **安全规则**：新生成的实验性插件默认禁用、独立进程隔离、默认只读、离线 fixture 测试、人工确认后安装；`AssemblyLoadContext` 不是安全沙箱。
- **关键限制**：抓到 USB 侧的报告不等于看到 2.4GHz 空口；TWS 盒电量可能只在某些状态下广播或查询可得；不能假造未知电量为 `0%`。

## 验收摘要

1. vivo TWS 3i 左耳、右耳、充电盒电量分开读取和展示。
2. iQOO TWS 2 左耳、右耳、充电盒电量分开读取和展示。
3. VALKYRIE M1 的 Bluetooth 与 2.4GHz 模式分别做可读性判断，并对确实支持的模式读取电量。
4. 未读到数据时显示未知/过期/断连原因，不得显示伪造百分比；每次读数包含来源、时间与证据等级。
5. 插件可以安装、禁用、启用、卸载、升级失败回滚；一个插件失败不能崩溃托盘程序。
6. 连续运行至少 24 小时，UI 不冻结、日志不无限增长；验证睡眠/唤醒、断连、拔接收器和异常响应。

---

## 目录与结论摘要

- 1. 目标、边界与总体可行性
- 2. GitHub 项目调研和取舍
- 3. 三款现有外设的实施判断
- 4. Windows 数据通道与抓包/逆向策略
- 5. 推荐的软件架构与插件机制
- 6. Agent 辅助开发工作流
- 7. 分阶段路线、验收标准与风险
- 8. 参考资料与证据等级
### 结论摘要

建议自建一套轻量 C# 托盘主程序，不建议直接移植某个完整项目作为最终产品。以 BT Charge Indicator 的 Windows 蓝牙读数方式、BatteryTray 的 Provider 分层、BatteryMonitor 的受限插件设计，以及 TWS-Pods-PC 的 vivo/iQOO 协议记录作为组合参考。

| 结论项 | 判断 | 理由 |
| --- | --- | --- |
| 整体开发可行性 | 高 | 托盘 UI、配置、日志、标准蓝牙电量、插件生命周期均可采用成熟 .NET 模式。 |
| vivo TWS 3i 左/右/盒电量 | 中高，需实测 | 已有 vivo TWS 3e GAIA 协议与组件电量格式参考；目标型号未见同等强度的真机验证。 |
| iQOO TWS 2 左/右/盒电量 | 中等，需实测 | 可按 vivo/iQOO 家族私有 RFCOMM 通道进行候选探测，但模型清单及 Profile 不能直接视为已支持。 |
| VALKYRIE M1 蓝牙模式 | 中高，取决于系统暴露 | 优先尝试 Windows 设备电量属性、HID Battery Strength 或标准 BLE Battery Service。 |
| VALKYRIE M1 2.4GHz 模式 | 中等偏不确定 | 未检索到可确认适用此型号的公开电量协议；需从接收器 USB/HID 报告开始验证。 |
| Agent 自动生成插件 | 可实现半自动流程 | 采集触发、日志归档、差分分析、代码模板、编译和测试可自动化；设备状态控制与最终验证仍应有人确认。 |

> **最关键的产品决定**  
> 插件应是“电量读取适配器”，而不是要求每种设备都遵循同一传输方式。统一接口只统一读数结果和生命周期；蓝牙、RFCOMM、BLE 广播、USB HID、厂商驱动 IPC 可以完全独立。

## 1. 目标、边界与总体可行性

### 1.1 需求转为工程约束

- 只做 Windows 系统托盘常驻程序：点击/悬停查看已识别设备，右键打开设置、刷新、插件管理、日志和退出。
- 外设包括耳机、键盘、鼠标，连接可能是标准蓝牙、经典蓝牙私有控制通道、BLE 或 2.4GHz USB 接收器。
- 每个设备/协议有独立适配器；可添加、禁用、卸载插件，单个插件故障不得使托盘主程序崩溃。
- 耳机状态模型必须支持左耳、右耳、充电盒分别读数，以及充电中、缺席/未知、断连和上次成功读取时间。
- 你个人使用，允许基于自有设备采集协议数据；但默认只实现只读查询，不发送降噪、配对、按键等配置命令。
### 1.2 “自动抓包/逆向”的可达范围

可将操作自动化成一条研究流水线，但不宜承诺无交互的完全自动逆向。Agent 能够读取现有协议文档、执行采集脚本、比较不同状态下的帧、提出字段解释、生成解析代码和测试向量。要让数据具备可解释性，仍需要把设备置于可控状态，例如打开/关闭充电盒、耳机单独取出、在 2.4G 鼠标上改变电量或触发厂商软件查询。

“抓到包”也不等于“看到无线空口所有内容”：Windows 上的 USB 抓包主要看主机与接收器之间的 USB/HID 交互，不会自动还原鼠标和 2.4GHz 接收器之间的空中协议。蓝牙链路的空口数据通常经过加密；优先采集系统/HCI 层日志或直接连接设备控制服务，而不是一开始购买无线嗅探设备。

> **可行性边界**  
> 本项目可做到“按已知通道读取、按设备单独扩展、按证据等级显示”。不能预先保证每款设备都把充电盒电量公开给 PC，也不能保证某些接收器存在可读电量命令。

## 2. GitHub 项目调研和取舍

调研重点是能复用的技术模式，而非只看项目名称或 README 宣称支持。下表按“和你的目标距离”排序；“已验证”只指上游明确披露的设备/路径，不能自动推导为支持你的型号。

| 项目（链接） | 实现方式 / 值得借鉴 | 局限与建议 |
| --- | --- | --- |
| BT Charge Indicator<br>L1GHTSHAPER/BT-Charge-Indicator<br>C# / WinForms / .NET 9 | 纯 C# 托盘；系统设备属性；经典蓝牙 HFP/PnP；BLE GATT；Fast Pair 广播；Nothing/CMF 私有通道；支持一些 TWS 左/右/盒数据。 | 最适合参考标准蓝牙与托盘 UI。不是通用动态插件宿主；Fast Pair/私有协议只对相应设备生效。其支持列表未确认 TWS 3i 或 iQOO TWS 2。 |
| BatteryTray<br>qu1ncky/BatteryTray<br>C# / WPF | Provider 接口 + 多个独立提供器；蓝牙、标准 HID Battery Strength、Logitech HID++、Razer、SteelSeries、Rongyuan 接收器等。 | 最适合借鉴设备读取分层和故障隔离。默认把 Provider 写死在 ProviderList；可迁移接口设计，但需补动态插件发现/安装机制。 |
| BatteryMonitor<br>JKWTCN/BatteryMonitor<br>C++ / Qt 6 / QuickJS | 多个 Provider；HID 2.4G；托盘；有受限 QuickJS 插件目录，可免重新编译增加 HID 查询协议；支持多款接收器与部分 TWS 多部件电量。 | 最贴近“换外设就加插件”的产品理念，但主程序不是 C#。其 JS 插件 API 针对 USB HID，不能直接覆盖 Bluetooth GATT/RFCOMM；适合借鉴插件产品设计，而非照搬技术栈。 |
| TWS-Pods-PC<br>Zhaoyi-ya/TWS-Pods-PC<br>Python / Windows RFCOMM | 有 vivo/iQOO、Huawei、Moondrop、小米私有协议目录；vivo 使用 GAIA/RFCOMM，记录握手、查询命令、帧解析与三部件电量。 | 与你的耳机最相关。文档明确标注 vivo TWS 3e 真机验证；不是 TWS 3i / iQOO TWS 2 的已验证支持声明。仓库定位为测试原型且已归档，适合协议参考，需做 C# 移植和目标机验证。 |
| OppoPodsWindows<br>3295074384/OppoPodsWindows<br>C# / .NET 8 / WinUI 3 | Core、Session、RFCOMM transport、协议 framer/parser、JSON 型号注册表、单元测试分层清晰。 | 可借鉴 C# 私有 RFCOMM、半包/粘包处理、会话与模型注册，但它的控制协议属于 OPPO/HeyMelody，不能直接用于 vivo/iQOO。仓库 GPL-3.0，复用源码前需检查许可义务。 |
| HyperEars<br>silverpoetry/HyperEars<br>Android 集成模块 | 有 vivo/iQOO、OPPO 等 TWS 的兼容性矩阵，明确区分型号实测、公开实现、参考协议和家族推断。 | 不是 Windows 应用；适合查找型号目录、证据层级和协议家族关系，不建议把 Android/Xposed 代码直接移植。 |
| Pods-Protocol-Reverse-Engineering<br>Star-ZER0/Pods-Protocol-Reverse-Engineering | 跨品牌耳机协议分析记录，可作为帧格式、命令语义和抓包研究补充。 | 更像资料库而非可直接部署的托盘产品；对目标型号仍要做实测确认。 |

### 2.1 组合取舍建议

1. 托盘和系统蓝牙：优先阅读 BT Charge Indicator 的 BluetoothBatteryService、FastPairBatteryService 和托盘应用上下文。

2. HID 与 2.4GHz：用 BatteryTray 的 IBatteryProvider、设备识别、Logitech HID++/Razer 等提供器作为 C# 代码组织参考；用 BatteryMonitor 的 JS 插件指南学习“插件管理 + 限制 API”的用户体验。

3. vivo/iQOO：先读 TWS-Pods-PC/vivo/PROTOCOL.md 和 vivo_protocol.py，并对照 HyperEars 兼容性矩阵；基于 C# transport 独立实现，只移植与电量查询必要的逻辑。

4. 不要把所有读取方式统统塞入一个万能类，也不要把任何开源项目的“理论支持”一律变成应用中的“已验证”。

## 3. 三款现有外设的实施判断

### 3.1 vivo TWS 3i

公开资料确认 vivo TWS 3i 是 2024 年发布的蓝牙 TWS 耳机，但在本次检索到的协议项目中，找到的强证据是 vivo TWS 3e 的 GAIA 电量命令，而不是 TWS 3i 真机通过测试。因而这是“已有协议线索、需验证型号 Profile”，不能表述为直接兼容。

TWS-Pods-PC 的 vivo 协议文档记录了一个优先测试方向：私有 RFCOMM UUID 为 00000837-d102-11e1-9b23-00025b00a5a5；握手命令 0x0300；电量查询 0x0207；电量响应/通知命令 0x8207。文档给出的样例载荷可以表达左耳、右耳、充电盒以及充电位。上述细节来源于目标不同的 TWS 3e/相关家族分析，只应作为探测假设；首次实现时设置超时、无副作用及诊断日志。

### 3.2 iQOO TWS 2

iQOO TWS 2 是 vivo/iQOO 产品家族中的蓝牙耳机，但已检索到的 vivo 协议型号清单包含 iQOO TWS Air Pro、Air、1 等名称，并没有把 iQOO TWS 2 标成实测支持。建议沿用家族识别作为候选规则，但不能只凭名称匹配就认定 GAIA Profile 一定正确。

插件应按协议响应验证能力：先枚举该设备的服务；发现目标 RFCOMM UUID 后尝试只读握手；收到合法握手响应，再发电量查询；只有收到长度、命令码和百分比范围均符合预期的电量报文，才公开“vivo/iQOO 私有电量”能力。若失败，保留通用 Windows 电量回退并输出可解释原因。

### 3.3 VALKYRIE M1 鼠标

公开的二手说明/手册页面把 VALKYRIE M1 描述为有线、2.4GHz 和蓝牙三模鼠标，带无线接收器/充电底座。由于本次没有找到可确认适用于该型号的公开电量协议实现，第一步不是猜命令，而是先确认你手中接收器的实际 USB VID/PID、接口数量、HID 报告描述符和 Windows 是否已经暴露电量属性。请以设备管理器或 USBTreeView 读取的实机值为准，不要直接采用网上某个相似型号的硬编码 ID。

| 连接模式 | 首选路线 | 成功条件 / 失败分支 |
| --- | --- | --- |
| Bluetooth | 读 Windows 设备电量属性；检查标准 HID 电池能力或 BLE Battery Service。 | 若系统/设备没有公开电量，尝试厂商特定 BLE/Classic 控制通道；不要假定蓝牙连接就一定有电量。 |
| 2.4GHz 接收器 | 识别 VID/PID 与 HID collections；先尝试标准 HID Battery Strength，再看 Feature/Output/Input Reports。 | 若厂商查询帧可从官方软件的 USB 交互中观察，则实现只读命令。若只有接收器内部空中协议且没有主机可见的电量接口，工作量显著增加。 |
| USB 有线 / 底座 | 判断鼠标是否暴露独立 HID 接口或底座/鼠标的不同 PID。 | 可作为对照组；有线模式不一定报告电量，某些设备插线只报告充电状态。 |

> **推荐顺序**  
> 先验证两款耳机的私有 RFCOMM 查询；与此同时把 M1 的 Bluetooth 模式和 2.4GHz 接收器身份采集起来。鼠标协议未知不应阻塞主程序和插件系统开发。

## 4. Windows 数据通道与抓包/逆向策略

### 4.1 优先级从低成本到高成本

| 级别 | 技术路径 | 适用对象 | 局限 |
| --- | --- | --- | --- |
| P0 | Windows 设备属性（如 System.Devices.BatteryLife、Bluetooth battery PnP property） | 系统可识别电池的蓝牙耳机、键鼠 | 可能只有聚合电量；设备断连后属性可能仍保留，必须另行检查连接状态。 |
| P1 | BLE GATT Battery Service（标准服务 UUID 0x180F） | 提供标准电池服务的 BLE 外设 | 很多经典蓝牙音频设备并不暴露此服务；左右耳/盒子也不一定是独立特征实例。 |
| P2 | BLE 广播解析（例如 Google Fast Pair Battery Notification） | 确实广播并满足对应数据格式的 TWS | 只有设备实际使用此格式时才有效；厂商自称“快速配对”不等于支持 Google Fast Pair 电池扩展。 |
| P3 | 私有 Bluetooth Classic RFCOMM/SPP 或专有 GATT 控制通道 | vivo/iQOO 等具有私有控制通道的耳机 | 需要 UUID、握手、帧格式、命令与响应匹配；不同代际可能使用不同 Profile。 |
| P4 | USB HID Feature/Output/Input reports 或厂商驱动 IPC | 2.4GHz 鼠标、键盘、接收器 | 必须先找到实际设备 ID、报告长度及请求格式；同品牌也可能有不同协议。 |
| P5 | 蓝牙/2.4G 空口层逆向或固件分析 | 前述路径没有公开可读接口时 | 成本最高；空口加密、专用硬件和固件差异可能使其无法经济地完成。 |

### 4.2 TWS 抓包与验证策略

1. 先通过现有源码做协议探测：检查已配对设备的 RFCOMM 服务，重点验证 vivo 私有 UUID 0837；记录设备地址、服务发现结果、连接错误、握手超时和返回原始帧。

2. 如必须重新逆向，先在 Android 官方应用端启用可用的 Bluetooth HCI snoop 日志，再控制变量：单独打开充电盒、只放左耳、只放右耳、耳机播放/充电、盒子关闭。配合 adb/bugreport 取得日志时，具体日志路径会随系统版本变化。

3. 在 Wireshark 中解析已有 HCI/btsnoop 日志，按操作时间关联命令和回应；将原始样本保存为脱敏测试夹具（fixture），逐个构建帧解析测试。能从 PC 主动请求到电量时，运行时优先采用主动查询或设备主动通知，而非长期依赖抓包。

4. 先只复现电量查询命令，不复现降噪、手势、EQ 等可改变设备状态的命令。若协议有版本/厂商 ID/校验和，全部验证后再接受读数。

### 4.3 M1 2.4GHz 抓包与差分

1. 在 Windows 设备管理器查看硬件 ID；记录 `VID_xxxx&PID_yyyy`、HID 接口/Collection、Input/Output/Feature report 长度，以及接收器是否同时呈现键鼠和厂商私有接口。

2. 先尝试标准 HID 电池页面（Battery System / Battery Strength usage）及 Windows 设备属性。若有厂商配置软件，比较鼠标电量变化时的软件查询与返回；必要时用 Wireshark + USBPcap 观察 PC—USB 接收器方向的报告。

3. 对比不同电量与充电状态的原始报告：尽量收集 100%、中等电量、低电量、充电中等样本；通过按键或官方软件触发读取，识别 request/reply 的变化字节和校验规则。

4. 用自动生成的测试向量验证解析器；未知响应不应映射为 0%，也不应发送猜测的设置命令。若 USB 侧没有可读取的电量交换，再评估专用接收器或空口分析成本。

## 5. 推荐的软件架构与插件机制

### 5.1 技术栈

| 部分 | 推荐选型 | 原因 |
| --- | --- | --- |
| 运行时 | C# / .NET 11（STS，Windows x64） | 截至 2026-11-15 为当前版本（STS），官方策略支持到 2028-11-14；.NET 8/9 已结束支持。 |
| UI | WinForms + NotifyIcon（托盘为主），设置窗口可用 WinForms | 功能简单，适合托盘图标、右键 ContextMenuStrip、开机启动、设置对话框；无需常驻浏览器或 WebView。 |
| Bluetooth / RFCOMM | Windows Bluetooth WinRT API 封装为独立 Transport | 复用系统配对及 RFCOMM 服务发现能力；每个设备插件只描述协议行为。 |
| HID / USB | HidSharp 或受控 P/Invoke HID transport | 统一设备枚举、报告长度、Feature/Output/Input report 操作；应限制目标 VID/PID 和报告大小。 |
| 配置 | JSON（设置、插件清单、设备别名） | 人可读、容易备份，适合 agent 自动生成模型/Profile 数据。 |
| 日志 / 测试 | Microsoft.Extensions.Logging 或简单结构化日志 + xUnit | 原始帧、解析结果和超时可以复现；协议解析器应该先由离线单元测试覆盖。 |

### 5.2 推荐解决方案目录

```text
BatteryMonitor.sln
  src/
    BatteryMonitor.App/          # NotifyIcon、右键菜单、设置、开机启动
    BatteryMonitor.Contracts/    # 统一读取结果与插件接口
    BatteryMonitor.Windows/      # 蓝牙、RFCOMM、GATT、HID 的安全传输封装
    BatteryMonitor.PluginHost/   # 隔离运行实验性/AI 生成插件
    BatteryMonitor.Diagnostics/  # 设备探测、日志导出、抓包元数据
  plugins/
    bluetooth-windows/manifest.json
    vivo-iqoo-gaia/manifest.json
    valkyrie-m1-2g/manifest.json
  tests/
    ProtocolFixtures/             # 原始字节样本与预期解析结果
    BatteryMonitor.ProtocolTests/
```

### 5.3 统一读取接口与多部件电量模型

建议“统一接口、独立传输、独立协议解析器”：同一个设备有多个读取渠道时，主程序可按优先级选择来源；一个插件仅负责自己的识别、握手、命令、解析和能力声明。

```csharp
public interface IBatteryProvider
{
    string Id { get; }
    ProviderMetadata Metadata { get; }
    Task<IReadOnlyList<DeviceReading>> PollAsync(CancellationToken ct);
}

public sealed record BatteryComponent(
    string ComponentId, string DisplayName,
    int? Percent, bool? IsCharging);

public sealed record DeviceReading(
    string StableId, string Name, string Connection,
    IReadOnlyList<BatteryComponent> Components,
    DateTimeOffset ObservedAt, string EvidenceLevel,
    string Source, bool IsConnected);
```

重要语义：`Percent=null` 表示未知/未提供；0 表示确实读到 0%。每个部件拥有自己的更新时间和充电状态；显示层不得把耳机聚合电量复制给充电盒。建议 Source 字段显示“Windows property / RFCOMM GAIA / BLE GATT / USB HID”等来源，EvidenceLevel 显示“已验证、候选、实验性”。

### 5.4 插件发现、安装、卸载与隔离

- 插件包至少包含 manifest.json：id、version、适用 VID/PID/蓝牙服务 UUID、所需权限/能力、入口程序集、最低宿主版本、校验哈希、来源与证据等级。
- 设置菜单提供：浏览插件、安装本地包、启用/禁用、卸载、查看日志、重置配置、打开插件文件夹、回滚上一版本。更改插件后只需重启对应 AdapterHost 或触发重载。
- 核心应用只负责设备状态和 UI；适配器崩溃、超时、解析异常由 PluginHost 处理并隔离。对读取设备有权限的插件应始终限定在指定设备/服务/报告范围。
- 微软 .NET 文档明确提醒：不能把不可信代码安全地加载到受信任的 .NET 进程。因此，`AssemblyLoadContext` 主要解决依赖隔离/加载问题，不应被当成安全沙箱。对 agent 生成的插件，推荐独立进程 + 限制性 IPC；审核通过的稳定插件才考虑作为内置可信组件。
> **一个实用的两级插件策略**  
> Built-in（已验证、宿主可内置）与 Experimental（Agent 生成，单独进程运行）。新的实验性插件默认关闭，经过离线解析测试、实机只读验证和人工批准后，才标为“已验证”。

## 6. Agent 辅助开发工作流

### 6.1 目标体验

用户输入设备型号和连接方式后，系统先给出“候选适配器与检测计划”，再采集真实数据、提出协议假设、生成插件、运行测试并等待批准。不能让 agent 仅凭产品名就直接生成一个被标为可用的插件。

| 阶段 | Agent/工具做什么 | 用户确认 / 输出物 |
| --- | --- | --- |
| A. 设备识别 | 读取 Windows Bluetooth 设备、USB VID/PID、HID collection、设备属性；匹配 GitHub 既有适配器和协议文档。 | 用户确认具体设备、连接模式、接收器/驱动状态；生成 DeviceProfile.json。 |
| B. 选择采集计划 | 按候选通道推荐系统属性读取、RFCOMM 服务发现、BLE watcher、HID report 探测或 USBPcap 采集。 | 用户触发充电盒开合、电量状态变化或厂商软件查询；生成捕获清单和样本。 |
| C. 归档与差分 | 按时间和操作标注样本，解析字段、长度、命令码、校验、百分比与充电位变化；识别噪声字段。 | 检查关键假设是否有多个样本支撑；保存原始证据、预期结果与未知项。 |
| D. 生成插件 | 从固定 C# 模板生成协议 Parser、Adapter、manifest、离线测试用例；禁止自行增加无关写命令。 | 运行格式检查、构建和单元测试；生成插件包及差异摘要。 |
| E. 验证与安装 | PluginHost 以只读能力运行插件；记录读取耗时、超时、异常和结果；支持回滚。 | 明确确认安装；只有三部件电量经状态变化验证后才升为已验证。 |
| F. 维护 | 固件/系统更新后重跑 fixture；失败时把插件降级为实验性并保留日志。 | 保存版本、设备固件/OS 环境和测试结论。 |

### 6.2 建议强制的安全/质量门禁

- 默认只读：禁止未经明确授权发送设置、配对、固件更新、按键映射或降噪切换命令。
- 先离线测试：Agent 必须提供原始帧样本、预期字段、边界值、未知字段处理和失败测试；协议解码器不能只凭一条样本通过。
- 受限设备范围：以实际 VID/PID、服务 UUID 或设备实例 ID 限定目标；插件不能无界扫描并向全部设备发包。
- 安装确认和回滚：显示插件源、权限、哈希、文件变化和测试状态；异常连续触发时自动停用。
- 尊重协议/许可证：优先独立实现已观察到的只读行为；若直接移植 GPL 项目代码，需先理解对应许可证对分发/衍生作品的要求。
## 7. 分阶段路线、验收标准与风险

### 7.1 推荐实施顺序

| 阶段 | 内容 | 完成定义 / 主要不确定性 |
| --- | --- | --- |
| M0：底座 | 建立 .NET 11 WinForms 托盘、设备列表、设置持久化、日志、接口和样例插件。 | 右键托盘能打开设置；设备读取后台异步、不会冻结 UI；读取失败显示原因。 |
| M1：标准蓝牙 | 实现 Windows battery/PnP properties、标准 BLE GATT Battery Service；可选 Fast Pair 广播监听。 | 支持所有系统已暴露电量的已连接设备；不会把断连残留电量误显示为实时值。 |
| M2：vivo/iQOO | 将 TWS-Pods-PC 的必要只读查询协议移植为 C# RFCOMM adapter；分别测试 vivo TWS 3i、iQOO TWS 2。 | 每款分别验证左耳、右耳、充电盒；如某项协议未提供则如实显示未知而非伪造。 |
| M3：M1 识别与标准读取 | 收集实际 USB VID/PID 和 Bluetooth 电量暴露情况；实现标准 HID 电池回退。 | 完成 Bluetooth 与 2.4G 两个模式的可读性对比和设备标识档案。 |
| M4：M1 私有协议 | 根据 HID 描述符/USB 抓包差分生成独立 plugin；加入离线样本和超时/重试。 | 只读查询在 2.4G 模式多次稳定返回电量；否则明确记录阻塞原因。 |
| M5：Agent 工具链 | 自动选择采集脚本、生成 parser/adapter、编译测试、产出插件包，接入安装/回滚。 | 新插件从草稿到实验性插件可重复执行；已验证/实验性状态有清楚区分。 |

### 7.2 建议验收用例

- 三款目标设备各自测试 Bluetooth/2.4G/有线等适用模式；模式切换后设备 ID 不重复、不串读。
- 耳机状态：左右耳都在盒中、只拿出左耳、只拿出右耳、双耳取出、盒子合盖/开盖、耳机充电、盒子充电（设备支持时）。
- 对每个部件验证 100%、中等电量、低电量和未知/缺席；不能把“没有数据”显示成 0%。
- 断连、系统睡眠/唤醒、蓝牙关闭、接收器拔出、插件超时、畸形响应、插件崩溃后恢复。
- 插件禁用、启用、卸载、升级失败回滚；禁用后不应再向设备发送读包。
- 至少连续运行 24 小时，验证无持续 CPU 占用、UI 卡顿和无限增长日志。
### 7.3 主要风险与应对

| 风险 | 影响 | 缓解措施 |
| --- | --- | --- |
| 目标耳机协议与已知型号不同 | 握手不回、查询返回不识别；不能读全三部件 | 支持多个独立 Profile；按命令/载荷验证而不是只按名称猜；必要时补充目标机抓包。 |
| 充电盒电量非持续广播 | 盒子关闭后读取不到最新百分比 | 缓存最后一次值并显示更新时间/来源；对设备生命周期做明确“未知/过期”状态。 |
| USB 接收器没有标准电池报告 | Windows 属性与标准 HID 查询无电量 | 观察厂商软件 USB 通信；判断接收器是否支持私有查询；空口逆向作为最后选择。 |
| 多个通道争用设备 | 官方手机 App 和 PC 同时连接导致服务不可用 | 研究时一次只保留一个控制客户端；运行时加锁、重试和用户提示。 |
| Agent 生成错误/恶意插件 | 设备异常、崩溃或数据伪造 | 实验性插件独立进程、限制性 IPC、静态检查、离线测试、人工确认、版本签名/哈希与回滚。 |
| 上游项目许可不匹配 | 未来公开发布时产生合规问题 | 记录每个复用文件/算法的来源与许可证；优先复用协议事实并独立实现，不随意复制 GPL 代码。 |

## 8. 最佳开发路线：最终建议

> **推荐路线**  
> 以“自建 C# .NET 11 托盘核心 + 每设备/协议独立适配器 + Agent 生成的实验插件独立进程执行”为主线。先用已有 vivo/iQOO 协议缩短第一款插件验证时间，再通过 M1 的真实 HID 信息推进 2.4GHz 研究。

### 具体先后顺序

1. 搭建托盘核心和统一 `DeviceReading` 模型；先将插件管理与电量来源抽象做好，别等待逆向完成才写主程序。

2. 从 TWS-Pods-PC/vivo/PROTOCOL.md 抽取必要协议事实，写 C# RFCOMM transport 和 GAIA 电量只读命令；先验证握手、再确认 0x8207 结构。

3. 分别在 vivo TWS 3i 和 iQOO TWS 2 上测试，不能因为一个通过就把另一个自动标为兼容；将左/右/盒数据的每个字段单独验收。

4. 采集 VALKYRIE M1 的 USB VID/PID、HID 描述符与蓝牙模式电量属性；先标准 HID、后厂商私有报告；用 USBPcap 差分，避免一开始投入空口嗅探。

5. 最后完成 agent 工作流：提示生成、样本归档、fixture、代码编译测试、隔离运行、用户批准、插件启用/卸载/回滚。

### 一个可落地的产品原则

插件不按“品牌名”绑定，而按“协议 + 传输 + 型号匹配规则”绑定。例如 vivo/iQOO 可能共享 GAIA 协议，但每个型号使用不同初始化序列或 Profile；同一 M1 也应将 Bluetooth provider 与 2.4GHz receiver provider 作为不同适配器。这样你未来更换耳机或鼠标时，主程序无需改动，只需新增或更新对应插件。

## 参考资料与证据等级

以下链接均在 2026-10-26 调研。公开项目状态、代码结构和兼容性会变化；报告中对设备可用性的判断应以实际运行验证为最终依据。

[R1] BatteryMonitor（Qt/C++，多个蓝牙与 HID 2.4G Provider；MIT）  <https://github.com/JKWTCN/BatteryMonitor>

[R2] BatteryMonitor JS 插件开发指南（受限 QuickJS HID API）  <https://github.com/JKWTCN/BatteryMonitor/blob/master/docs/js-plugin.md>

[R3] BatteryTray（C# WPF，Bluetooth/HID/厂商 Provider）  <https://github.com/qu1ncky/BatteryTray>

[R4] BT Charge Indicator（C# WinForms；Windows battery properties/GATT/Fast Pair 等）  <https://github.com/L1GHTSHAPER/BT-Charge-Indicator>

[R5] TWS-Pods-PC（vivo/iQOO/Huawei/Moondrop/Xiaomi 私有协议原型；GPL-3.0）  <https://github.com/Zhaoyi-ya/TWS-Pods-PC>

[R6] TWS-Pods-PC vivo 协议逆向记录（TWS 3e 实测路径、GAIA/RFCOMM、电量载荷）  <https://github.com/Zhaoyi-ya/TWS-Pods-PC/blob/main/vivo/PROTOCOL.md>

[R7] HyperEars 兼容性矩阵（区分型号实测与家族外推）  <https://github.com/silverpoetry/HyperEars/blob/main/docs/compatibility.md>

[R8] OppoPodsWindows（C# .NET 8；Core/Session/RFCOMM/Parser/Tests；GPL-3.0）  <https://github.com/3295074384/OppoPodsWindows>

[R9] Pods-Protocol-Reverse-Engineering（跨品牌耳机协议资料）  <https://github.com/Star-ZER0/Pods-Protocol-Reverse-Engineering>

[R10] Microsoft .NET 支持策略（.NET 11 STS 支持至 2028-11-14）  <https://dotnet.microsoft.com/en-us/platform/support/policy>

[R11] Microsoft .NET 插件教程（AssemblyLoadContext；不可信代码隔离警告）  <https://learn.microsoft.com/en-us/dotnet/core/tutorials/creating-app-with-plugin-support>

[R12] Windows `System.Devices.BatteryLife` 设备属性  <https://learn.microsoft.com/en-us/windows/win32/properties/props-system-devices-batterylife>

[R13] Google Fast Pair Battery Notification 规范（左耳/右耳/盒电量字段）  <https://developers.google.com/nearby/fast-pair/specifications/extensions/batterynotification>

[R14] Windows Bluetooth LE Advertisement Watcher 文档  <https://learn.microsoft.com/en-us/uwp/api/windows.devices.bluetooth.advertisement.bluetoothleadvertisementwatcher>

[R15] vivo TWS 3i 官方发布信息  <https://m.vivo.com.cn/brand/news/detail?id=1266>

[R16] iQOO TWS 2 官方产品页  <https://www.vivo.com.cn/vivo/param/iqootws2>

[R17] VALKYRIE M1 用户手册/规格页面（二手文档镜像；三模规格需以实机为准）  <https://manuals.plus/ae/1005008979699573>

### 证据口径说明

“官方资料”仅证明公开规格或通用 API，不证明某外设实现了相应电量通道；“项目实测”只对应项目明确报告的具体型号，不能自动推广到同品牌其他型号；“项目理论/家族候选”仍需通过合法响应与真实电量变化验证；“本次未检索到”仅表示本次目标化检索未发现可确认公开实现，不代表相关代码绝对不存在。

## Agent 实施检查清单（执行时逐项勾选）

- [ ] 建立 WinForms `NotifyIcon` 托盘骨架、右键菜单、设置窗口和单实例机制。
- [ ] 定义 `DeviceReading`、`BatteryComponent`、`ProviderMetadata` 与插件 manifest schema。
- [ ] 建立只读的 Windows Bluetooth/PnP 电量 Provider，区分连接状态与过期缓存。
- [ ] 建立 `vivo-iqoo-gaia` 实验插件：服务发现、握手、请求电量、响应验证、左右耳/盒解析。
- [ ] 将 vivo TWS 3i 与 iQOO TWS 2 分开测试，不因一个型号成功而自动宣称另一型号支持。
- [ ] 归档 VALKYRIE M1 的蓝牙标识、USB VID/PID、HID descriptor、报告长度与连接模式测试结果。
- [ ] 建立 `valkyrie-m1-2g` 实验插件；未取得可靠协议前不发送猜测的 HID 写请求。
- [ ] 每个协议有离线原始帧 fixture 和通过/失败/异常/边界测试。
- [ ] 实验性插件在独立进程运行，权限限缩到声明的设备/通道，默认禁用。
- [ ] 安装前显示来源、哈希、能力、证据状态与测试结果；支持禁用、卸载和回滚。
- [ ] 实机验证通过后方可将插件状态改为 `verified`，并记录 Windows 版本、设备固件、连接模式和测试日期。
