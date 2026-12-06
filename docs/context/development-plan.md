# Windows 外设电量监控软件：详细开发方案

> **面向对象：** 编码 Agent / 软件开发者  
> **文档版本：** 1.0  
> **制定日期：** 2026-10-26  
> **目标平台：** Windows 10 / Windows 11 x64  
> **技术栈：** C#、.NET 11（STS）、WinForms 托盘宿主；Windows Bluetooth / HID API；独立进程设备插件  
> **使用范围：** 个人本机使用，优先支持 vivo TWS 3i、iQOO TWS 2、VALKYRIE M1

---

> **项目侧更新（2026-12-06，非本方案原文）**
> 项目名已定为 `BatteryMonitor`：文中出现的 `PeripheralBatteryMonitor.sln`、`PeripheralBatteryMonitor.*` 项目名、`%LocalAppData%/PeripheralBatteryMonitor/` 路径，一律按 `BatteryMonitor` 理解（依据 `DECISIONS.md` D-010）。
> 设备范围已扩为 4 款，新增 AULA F87 Pro 键盘：§1.2 的设备表是 2026-10-26 基线，**当前范围与逐型号验证状态以 `DEVICE_SUPPORT.md` 为准**（依据 D-011）。
> 平台下限已锁定 Windows 11 24H2（10.0.26100）及以上：文中"Windows 10 / Windows 11 x64"的双系统兼容表述不再适用（依据 D-022）。

## 0. 给编码 Agent 的总指令

你正在实现一个 Windows 设备电量托盘应用，不是一个通用设备管理套件。首要目标是可靠地显示当前拥有的三款外设电量，并使未来新增设备的协议读取办法可以独立开发、测试、启用、禁用和卸载。

按以下顺序推进：

1. **先做技术探针（spike），再铺开产品代码。** 在开发完整 UI 前，确认 Windows 能否连接到两款耳机的目标控制通道，并从 VALKYRIE M1 的实际 2.4GHz 接收器采集到 HID 设备信息。不要把开源项目中对其他型号的支持当作本机已经可用。
2. 建立统一电量数据模型和插件契约，再写各设备适配器。托盘 UI 不得直接依赖具体型号、HID 报告或蓝牙私有协议。
3. 默认只读。未经用户明确批准，设备插件不得发送设置、配对、固件、按键映射、降噪等修改命令。
4. Agent 生成的插件必须先编译、通过离线协议测试、在独立进程中运行，并经用户批准后才能安装启用。
5. 绝不编造电量。设备未报告、报告超时、读取失败、已断连、数据过期必须与真实的 `0%` 区分开。
6. 每一款型号独立跟踪验证状态：`未知`、`候选`、`抓包确认`、`协议确认`、`真机验证`。不能因品牌或协议家族相同而宣称兼容。
7. 每个开发阶段必须运行构建和测试，并更新 `docs/STATUS.md`；不要只提交代码而不写明哪些硬件验证还未完成。

遇到无法在当前环境完成的实机步骤时，生成可执行的采集说明、诊断导出和测试替身，明确标记 `BLOCKED: requires physical device`，不得伪造硬件测试结果。

---

## 1. 产品目标与边界

### 1.1 主要目标

- 应用启动后驻留 Windows 系统托盘，不显示常驻主窗口。
- 右键托盘图标打开菜单；菜单显示已配置设备的电量状态，并可打开设置、插件管理、诊断与退出。
- 支持耳机左耳、右耳、充电盒三个独立电量字段；不支持或读不到某个部件时显示“未知”，不得用单一耳机电量冒充三个值。
- 支持鼠标、键盘、耳机等外设；同一种设备可通过蓝牙、BLE、USB 有线或 2.4GHz 接收器接入。
- 对每一种型号/协议实现一个独立适配器。允许添加、禁用、启用、更新、卸载适配器，而不需要修改托盘 UI 和核心调度器。
- 后续可以让 Agent 根据型号、连接方式、系统枚举信息及抓包样本研究协议、生成插件、编译测试并提交给用户批准安装。
- 个人使用优先，本机处理，默认不上传设备标识、抓包和日志，不强制依赖厂商常驻软件。

### 1.2 第一阶段设备目标

| 设备 | 连接方式 | 第一阶段目标 | 当前证据状态 |
|---|---|---|---|
| vivo TWS 3i | 先按 Windows 蓝牙配对设备处理；实测确认控制通道类型 | 左耳、右耳、充电盒百分比及充电状态 | **待实机验证**；可参考 vivo TWS 家族协议研究，但未确认该型号 |
| iQOO TWS 2 | 先按 Windows 蓝牙配对设备处理；实测确认控制通道类型 | 左耳、右耳、充电盒百分比及充电状态 | **待实机验证**；不可假定与某个 vivo Profile 一致 |
| VALKYRIE M1 | 优先确认 2.4GHz 接收器；另行验证蓝牙模式（若该版本支持） | 鼠标电量、充电状态（设备实际可报告的字段） | **待硬件枚举和协议探测** |

### 1.3 非目标（第一阶段不做）

- 不开发完整耳机控制面板；第一阶段只读电量。
- 不保证支持所有第三方硬件；支持范围以具体设备的能力、协议和实机测试为准。
- 不通过电压或时间模型猜测精确百分比。将来如需估算，必须标记为估计值，并与设备实际报告值区分。
- 不默认把任意远程下载的插件直接加载到宿主进程。
- 不要求为了读取电量而安装厂商 GUI。若某设备必须依赖厂商驱动/服务，必须在设置和兼容性说明里明确展示。
- 不在第一阶段自行实现 2.4GHz 无线射频解调。先观察 Windows/USB/HID 层；只有 USB 侧信息不足时，才评估专用射频抓包设备。

---

## 2. 关键技术决策

### ADR-001：主程序使用 WinForms + .NET 11（STS）

**决策：** 采用 `net11.0-windows` WinForms，实现 `NotifyIcon`、右键上下文菜单、设置窗口和 Windows 通知。应用发布为 x64 自包含版本，减少最终使用者安装运行时的步骤。

**理由：** 项目核心是托盘和 Windows 原生设备接口，而不是复杂 UI。WinForms 对托盘功能简单直接，依赖少；2026-11-15 起采用 .NET 11（STS），官方策略支持至 2028-11-14。新版本应根据 Microsoft 支持政策核对安全更新周期。

**注意事项：** 若 WinRT RFCOMM / BLE API 在当前桌面项目中的可用性或打包要求有差异，先通过 spike 验证引用、权限、服务发现与读写，再决定采用 WinRT 投影还是 Winsock/Win32 API。不要在还未连上真机之前就固定所有底层实现。

官方参考：

- [.NET 支持策略](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET 11 下载与 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)
- [WinForms NotifyIcon](https://learn.microsoft.com/dotnet/api/system.windows.forms.notifyicon)

### ADR-002：核心 Provider 与可卸载设备插件分层

**决策：** 核心内置两个常用采集能力：

1. Windows 标准蓝牙 / BLE 电量读取；
2. 标准 HID 电池报告读取（仅在标准用法确实存在时）。

特定型号或私有协议使用独立设备插件，例如：

- `vivo-tws-3i`
- `iqoo-tws-2`
- `valkyrie-m1-2p4g`

可为多个型号复用通用传输和协议库，但每个型号应有各自的 Profile、匹配规则、能力声明、测试夹具与验证状态。删除某个型号插件不能影响其他适配器。

### ADR-003：插件默认通过独立 Worker 进程运行

**决策：** 插件包由 `manifest.json`、独立 `.NET` Worker 程序及依赖、配置 Schema、测试与说明组成。宿主通过 stdin/stdout JSON Lines 请求 Worker，Worker 的 stderr 写日志。

**原因：** Agent 生成的任意 .NET DLL 在宿主进程内执行并不安全；`AssemblyLoadContext` 解决程序集加载/依赖隔离，不是安全沙箱。独立进程更容易超时、终止、重启、禁用和诊断。

**约束：** Worker 进程也不是绝对沙箱，但相较于宿主内加载可降低故障扩散。第一版 Worker 只允许本地设备 API 与文件系统访问所必需的最小路径，不给它网络能力或任意命令执行能力；插件安装由宿主完成，Agent 不直接改安装目录。

官方参考：

- [.NET 插件支持教程](https://learn.microsoft.com/dotnet/core/tutorials/creating-app-with-plugin-support)
- [AssemblyLoadContext 机制说明](https://learn.microsoft.com/dotnet/core/dependency-loading/understanding-assemblyloadcontext)

### ADR-004：优先复用开源协议证据，不直接照搬整套应用

首要研究以下项目；先检查其最新源码、协议文档、许可证和具体设备验证状态，再按所需文件小范围复用或独立实现：

| 项目 | 用途 | 复用/参考原则 |
|---|---|---|
| [TWS-Pods-PC](https://github.com/Zhaoyi-ya/TWS-Pods-PC) | vivo/iQOO TWS 私有协议资料、GAIA 电量查询、Windows RFCOMM 传输研究 | 优先复用协议知识；README/协议文档提到的实测机型不是目标型号，必须单独验证。项目有 GPL-3.0 许可；若复制代码到本项目，需要评估并遵守许可条件 |
| [OppoPodsWindows](https://github.com/3295074384/OppoPodsWindows) | C# RFCOMM 传输、帧解析、会话/型号注册、单元测试架构 | 其目标是 OPPO/OnePlus/realme，不代表 vivo 协议可以直接使用；许可证 GPL-3.0，代码复用前先进行许可证审查 |
| [BT-Charge-Indicator](https://github.com/L1GHTSHAPER/BT-Charge-Indicator) | C# WinForms 托盘、Windows 蓝牙电量、Fast Pair TWS 电量、测试组织 | 其开源许可证为 MIT；优先研究 Windows 电量读取与 TWS 多部件电量的代码边界 |
| [BatteryTray](https://github.com/qu1ncky/BatteryTray) | C# Provider 接口、设备统一模型、HID/厂商适配器、托盘交互 | 适合参考统一 Provider API；README 中的“支持”区分已测试和未测试，不能只依据型号列表就视为保证支持 |
| [BatteryMonitor](https://github.com/JKWTCN/BatteryMonitor) | 多 Provider、2.4GHz HID 协议和 JavaScript 插件管理思路 | 项目为 Qt/C++，可借鉴架构和协议文档，不应为了一个小型个人应用直接引入整套 Qt/QuickJS；许可证 MIT，第三方依赖需另行核查 |

参考协议文档：

- [vivo TWS 私有协议记录](https://github.com/Zhaoyi-ya/TWS-Pods-PC/blob/main/vivo/PROTOCOL.md)
- [TWS-Pods-PC transport.py](https://github.com/Zhaoyi-ya/TWS-Pods-PC/blob/main/vivo/transport.py)
- [BatteryMonitor 插件开发指南](https://github.com/JKWTCN/BatteryMonitor/blob/master/docs/js-plugin.md)
- [BT Charge Indicator 蓝牙电量服务](https://github.com/L1GHTSHAPER/BT-Charge-Indicator/blob/main/Services/BluetoothBatteryService.cs)
- [BatteryTray Provider 接口](https://github.com/qu1ncky/BatteryTray/blob/main/Providers/IBatteryProvider.cs)

许可证策略：优先采用自有实现和 MIT/Apache-2.0 许可代码；若需复用 GPL-3.0 项目代码，先记录复用范围、依赖和分发义务，由项目所有者明确选择。纯粹参考协议行为不等于可以复制源码；对任何上游文件保留来源与许可证记录。

---

## 3. 系统架构

### 3.1 高层架构图

```mermaid
flowchart TB
    Tray[Tray UI / NotifyIcon]
    Settings[Settings & Plugin Manager]
    Service[Device Monitor Service]
    Registry[Plugin Registry & Manifest Validator]
    Common[Built-in Providers\nWindows BT / BLE / Standard HID]
    WorkerHost[Plugin Worker Host]
    Worker1[Vivo TWS 3i Worker]
    Worker2[iQOO TWS 2 Worker]
    Worker3[VALKYRIE M1 Worker]
    Model[Unified Battery Model]
    Store[Local Settings / State / Logs]
    Agent[Agent Research Workflow]
    Bundle[Research Bundle + Plugin Package]

    Tray --> Service
    Settings --> Registry
    Settings --> Store
    Service --> Common
    Service --> Registry
    Registry --> WorkerHost
    WorkerHost --> Worker1
    WorkerHost --> Worker2
    WorkerHost --> Worker3
    Common --> Model
    WorkerHost --> Model
    Model --> Tray
    Model --> Store
    Agent --> Bundle
    Bundle --> Registry
    Agent -. user approval required .-> Registry
```

### 3.2 分层职责

| 层 | 职责 | 不应承担的职责 |
|---|---|---|
| Tray UI | 显示设备、低电量提示、设置菜单、插件管理入口、退出 | 不解析原始蓝牙/HID 数据包，不按型号写协议逻辑 |
| Core | 统一模型、状态合并、刷新调度、过期判断、日志接口、配置接口 | 不直接调用某设备私有命令 |
| Windows Provider | Windows 蓝牙设备发现、标准电量属性、BLE GATT 标准 Battery Service、标准 HID 电池用法 | 不推断设备不支持标准接口的电量 |
| Plugin Manager | 清单校验、启用/禁用、安装/卸载、版本兼容、安全提示、健康状态 | 不让插件自行更新宿主或绕过审批安装 |
| Worker Host | 启动/停止 Worker、JSON Lines IPC、超时、崩溃恢复、请求去重 | 不信任 Worker 的任意输出；必须校验数据与长度 |
| Device Worker | 某个型号或协议族的发现、连接、查询、原始响应解析、重连策略 | 不绘制 UI、不修改主程序配置、不在默认情况下写设备设置 |
| Agent Workflow | 收集诊断、组织研究上下文、生成/构建/测试插件包，向用户提交安装审批 | 不自动宣称逆向成功；不默认自动发送设备写入命令 |

### 3.3 建议代码目录

```text
PeripheralBatteryMonitor/
├─ PeripheralBatteryMonitor.sln
├─ Directory.Build.props
├─ global.json
├─ README.md
├─ AGENTS.md
├─ docs/
│  ├─ development-plan.md
│  ├─ STATUS.md
│  ├─ architecture.md
│  ├─ plugin-sdk.md
│  ├─ device-support-matrix.md
│  ├─ protocols/
│  │  ├─ vivo-tws-3i.md
│  │  ├─ iqoo-tws-2.md
│  │  └─ valkyrie-m1.md
│  ├─ decisions/
│  │  ├─ ADR-001-winforms-dotnet.md
│  │  ├─ ADR-002-plugin-worker-process.md
│  │  └─ ADR-003-protocol-capture.md
│  └─ hardware-tests/
├─ src/
│  ├─ PeripheralBattery.App/          # WinForms、NotifyIcon、菜单、设置
│  ├─ PeripheralBattery.Core/         # 电量模型、调度、去重、过期、接口
│  ├─ PeripheralBattery.Windows/      # BT/BLE/HID/PnP Windows 封装
│  ├─ PeripheralBattery.PluginHost/   # Worker 生命周期与 JSONL IPC
│  ├─ PeripheralBattery.PluginSdk/    # manifest、模型、契约和校验
│  └─ PeripheralBattery.Diagnostics/  # 设备清单、日志打包、敏感字段脱敏
├─ plugins/
│  ├─ builtin/                        # 宿主内置 Provider 的资源/配置
│  ├─ vivo-tws-3i/
│  │  ├─ manifest.json
│  │  ├─ worker/                      # 独立 Worker 项目/输出
│  │  ├─ profiles/
│  │  └─ tests/
│  ├─ iqoo-tws-2/
│  └─ valkyrie-m1-2p4g/
├─ templates/
│  └─ DevicePlugin.Template/          # Agent/开发者新建插件模板
├─ tests/
│  ├─ PeripheralBattery.Core.Tests/
│  ├─ PeripheralBattery.Windows.Tests/
│  ├─ PeripheralBattery.Protocol.Tests/
│  ├─ PeripheralBattery.PluginHost.Tests/
│  └─ PeripheralBattery.HardwareTests/ # 手动/实机测试说明，默认不在 CI 假装硬件存在
├─ testdata/
│  ├─ sanitized-packets/
│  └─ expected-readings/
└─ packaging/
   ├─ publish.ps1
   └─ install.ps1
```

每个插件目录应自包含其协议文档、样本包和测试说明；共享代码应放进显式的公共库，避免复制后悄悄分叉。

---

## 4. 统一电量数据模型

### 4.1 `BatteryReading`

核心模型字段建议：

```csharp
public enum BatteryComponent
{
    Main,
    LeftEarbud,
    RightEarbud,
    ChargingCase,
    Receiver,
    Unknown
}

public enum ReadingQuality
{
    Reported,      // 设备直接报告
    Estimated,     // 估算值；UI 必须标记，不作为精确实测值
    Stale,         // 曾经有效但现已过期，不得显示成在线实时值
    Unavailable    // 当前不可获取
}

public sealed record BatteryReading(
    string DeviceId,
    string DeviceName,
    string PluginId,
    BatteryComponent Component,
    int? Percentage,
    bool? IsCharging,
    bool? IsConnected,
    ReadingQuality Quality,
    DateTimeOffset ObservedAtUtc,
    DateTimeOffset? LastSuccessfulReadUtc,
    string Source,
    string? DiagnosticCode = null);
```

### 4.2 数据规则

- `Percentage` 只能是 `null` 或 `0..100`。任何解析到范围外的数值都是无效数据，应记录诊断而不是钳制成 100。
- `0%` 是真实电量；`null` 是未知或不可获取；两者必须严格区分。
- `IsCharging` 和 `IsConnected` 使用 nullable bool，因为协议可能不报告这些字段。
- 耳机三个部件必须分别返回；如果某一帧只包含一只耳机的值，其他部件不能继承该帧中的未知值。允许在明确短暂超时策略下保留最后一次值，但 UI 必须显示更新时间和过期标记。
- 合并多种 Provider 对同一物理设备的读数时，使用稳定设备 ID 及部件 ID 去重。蓝牙地址和 USB 路径可用于本地匹配，但默认不得写入导出的匿名诊断包。
- 读数必须保留来源，如 `Windows.DeviceProperty`、`GATT:BatteryService`、`RFCOMM:vivo-gaia`、`HID:VendorReport`，便于诊断。
- 最后一条成功读数和当前连接状态分开保存。设备断开后不可以继续显示旧数字为“实时电量”。可以显示“上次：78%（12 分钟前）”。

---

## 5. 插件系统设计

### 5.1 插件包布局

每个插件一个目录或 ZIP 包，安装后放在 `%LocalAppData%/PeripheralBatteryMonitor/plugins/<plugin-id>/`。首版只接受本地包导入；以后若做在线仓库，必须启用显式信任、哈希校验和版本回滚。

```text
plugins/vivo-tws-3i/
├─ manifest.json
├─ README.md
├─ worker/
│  ├─ VivoTws3i.Worker.exe
│  ├─ *.dll
│  └─ runtimeconfig.json
├─ profiles/
│  └─ default.json
├─ tests/
│  ├─ fixtures/
│  └─ expected.json
└─ LICENSES/
```

### 5.2 Manifest 草案

```json
{
  "manifestVersion": 1,
  "id": "vivo-tws-3i",
  "name": "vivo TWS 3i 电量适配器",
  "version": "0.1.0",
  "minHostVersion": "0.1.0",
  "worker": "worker/VivoTws3i.Worker.exe",
  "transports": ["bluetooth-classic-rfcomm"],
  "deviceMatchers": {
    "bluetoothNamePrefixes": ["vivo TWS 3i"],
    "serviceUuids": [],
    "usbVidPid": []
  },
  "capabilities": {
    "batteryComponents": ["leftEarbud", "rightEarbud", "chargingCase"],
    "readOnly": true,
    "requiresAdministrator": false,
    "usesNetwork": false
  },
  "verification": {
    "status": "experimental",
    "testedModels": [],
    "testedFirmware": [],
    "notes": "必须完成真机验证后才可标记 verified"
  }
}
```

此 JSON 仅作 Schema 样例；`transports` 与匹配规则要根据采集结果调整，不能仅依据设备显示名称做唯一身份判断。`verification.status` 的枚举建议为 `unknown`、`candidate`、`captured`、`protocol-verified`、`hardware-verified`。

Manifest 校验要求：

- `id` 仅允许小写字母、数字和连字符；不允许 `..`、绝对路径或目录跳出。
- `worker` 规范化后必须位于插件目录内。
- 拒绝缺失字段、未知不兼容版本、过大的 JSON、外部符号链接和重复 Plugin ID。
- 安装前展示插件名称、版本、来源、读写能力、是否网络访问、是否需要管理员和验证状态。
- 除非某个将来协议确有写命令需求并由用户显式批准，所有首期设备插件都声明 `readOnly: true`。

### 5.3 Worker JSON Lines IPC

宿主启动 Worker 后，通过 stdin 写一行 JSON、从 stdout 读一行 JSON；每行一个独立消息，最大消息长度首版限制 256 KiB。stderr 只用于诊断日志，stdout 不得夹杂非 JSON 文本。每个请求使用 `requestId`。

请求样例：

```json
{"protocolVersion":1,"requestId":"r-001","method":"discover"}
{"protocolVersion":1,"requestId":"r-002","method":"poll","deviceId":"bt:local-device-token"}
{"protocolVersion":1,"requestId":"r-003","method":"diagnostics"}
{"protocolVersion":1,"requestId":"r-004","method":"shutdown"}
```

成功的 `poll` 响应：

```json
{
  "protocolVersion": 1,
  "requestId": "r-002",
  "ok": true,
  "readings": [
    {"component":"leftEarbud","percentage":72,"charging":false,"connected":true,"quality":"reported","source":"vivo-gaia"},
    {"component":"rightEarbud","percentage":69,"charging":false,"connected":true,"quality":"reported","source":"vivo-gaia"},
    {"component":"chargingCase","percentage":84,"charging":null,"connected":true,"quality":"reported","source":"vivo-gaia"}
  ],
  "diagnostics": []
}
```

错误响应：

```json
{"protocolVersion":1,"requestId":"r-002","ok":false,"error":{"code":"DEVICE_NOT_CONNECTED","message":"设备当前未连接"},"readings":[]}
```

协议细则：

- 所有输出由宿主校验；`percentage` 越界、未知 component、无效时间戳、重复 device ID、超长错误信息均视为错误。
- 支持 `discover`、`poll`、`diagnostics`、`shutdown`。后续再按需要加 `capture`，不得在第一版给插件任意 shell/网络 API。
- 超时需要分级：普通 `poll` 初始建议 3 秒；连接/发现可有更长的独立超时。具体值由实测调优，不能一个超时阻塞其他设备。
- 单个插件崩溃不允许使宿主退出。连续失败达到阈值后进入熔断状态，通知 UI 并可由用户重启。
- Worker 使用固定可执行路径和参数；不能根据设备名字直接拼接 shell 命令。
- 禁止自动提交密码、蓝牙配对密钥、序列号、MAC 地址或原始抓包到云端。

### 5.4 插件管理能力

设置中的插件管理应支持：

- 查看已安装插件、版本、最后一次成功读取、验证状态、错误摘要。
- 单独启用/禁用插件和全局关闭插件执行。
- 从本地 `.zip` 导入插件包；安装前显示 manifest 内容和 SHA-256。
- 更新插件前备份旧版本；更新失败回滚。
- 卸载插件时先停止 Worker，再删除插件目录；保留用户日志与研究资料，除非用户选择一并删除。
- 已禁用插件不得在后台连接设备或继续轮询。
- 插件更新不能偷偷重置用户选择。
- 卸载一个型号插件时不删除其他插件的共享库；共享库须有依赖引用和版本管理。

---

## 6. Windows 托盘应用规格

### 6.1 托盘主菜单

菜单内容建议：

```text
Peripheral Battery Monitor
────────────────────────────
vivo TWS 3i
  左耳 72%       右耳 69%
  充电盒 84%     已连接

iQOO TWS 2
  左耳 --        右耳 --
  充电盒 --      尚未读取

VALKYRIE M1
  电量 58%       2.4GHz
────────────────────────────
立即刷新
设置…
插件管理…
诊断 / 导出研究包…
打开日志目录
退出
```

以上百分比只是 UI 样例，不是实际设备读数。设备项目应动态创建，不应硬编码三款设备。

### 6.2 托盘图标行为

- 图标用清晰的通用电池图标；可将最低的“当前在线且有效”的百分比作为总体提示，但必须支持关闭数字/状态覆盖，避免图标难以辨识。
- Hover 提示展示三款设备的简短状态和更新时间。
- 右键打开上方菜单；单击左键可以快速显示状态摘要（或同一菜单），双击打开设置；行为需统一并可用键盘导航。
- 退出时先停止所有刷新、取消任务、关闭 Worker、释放 Bluetooth/HID 句柄，再退出进程。
- 使用 Mutex 防止重复启动；第二次启动时通知现有实例打开菜单/设置。

### 6.3 设置项

**通用**
- 开机启动（可在当前用户范围配置，无需管理员）。
- 轮询间隔：默认 30 秒；支持按 Provider 覆盖；连接变化或设备主动上报时可触发刷新。
- 托盘图标模式：最低电量、图标状态、隐藏数值。
- 低电量通知门槛（默认 20%）及通知冷却时间。
- 日志等级、日志文件保留天数、导出诊断。

**设备**
- 启用/禁用某个设备或其读取方法。
- 设备别名、是否显示、低电量通知例外规则。
- 连接方法优先级和最近成功的读取源。
- 最近成功读取时间、最后错误代码。

**插件**
- 清单详情、版本、来源、能力声明、验证状态、启用/禁用、更新、回滚、卸载。
- 对实验性插件突出标示 `Experimental — not hardware-verified`，用户启用时明确确认。

### 6.4 UI 线程与后台任务

- 所有设备 IO 在后台异步执行，不能阻塞 UI 线程。
- 不允许同一插件对同一设备的 `poll` 并行重入；用 `SemaphoreSlim` 或每插件消息队列串行化。
- 所有更新 UI 的操作必须切回 UI Dispatcher / WinForms SynchronizationContext。
- 配置保存使用原子写入：写入临时文件、flush、rename replace；配置格式异常时备份损坏文件并启动默认设置。

---

## 7. Windows 标准蓝牙 / BLE Provider

### 7.1 读取路径优先级

1. 查询 Windows 已暴露的标准设备电量属性。
2. 对 BLE 设备查询标准 GATT Battery Service（服务 UUID `0x180F`，特征 UUID `0x2A19`），前提是设备真正实现并向此连接公开该服务。
3. 对兼容 Fast Pair 的耳机被动监听其电量广播；需按官方公开规范以及目标设备实际报文验证。广播可能只在开盖/连接/电量变化时短暂出现，应缓存最近结果并设置过期时间。
4. 如果 Windows 只展示一个总电量或完全不展示电量，则尝试该型号专属插件；不要将标准 BLE 失败误报为设备没有电量能力。

### 7.2 关键限制

- Windows Settings 显示电量不等于 Windows 一定能把三个 TWS 部件分别暴露给第三方程序。
- BLE GATT 标准电池服务常常只能表达一个电池值；左右耳和盒仓是可选厂商扩展，并非所有设备都实现。
- Bluetooth Classic 耳机可能通过 Hands-Free / PnP 电量属性暴露一个电量；这不等价于读取私有控制通道。
- 设备断连后 Windows 可能保留上次电量属性；只能在确认连接状态和读数时效后把它显示为实时值。
- 授权/能力/系统版本不同会影响 BLE 枚举与 GATT 访问。必须在目标 Windows 版本实测。

### 7.3 验收

- 插入/移除蓝牙设备后列表能更新。
- 对同一设备多个节点合并去重，不重复显示耳机。
- 断连后在合理时间内变为“已断开/上次读取”，不继续表现为当前值。
- GATT 读取失败显示可理解的原因并允许重试，不导致托盘卡死。
- BLE 广播缓存按时间过期，不把开盖时的一次读数永久当作当前读数。

---

## 8. vivo TWS 3i 与 iQOO TWS 2 研究计划

### 8.1 已有线索与不确定性

[TWS-Pods-PC 的 vivo 协议记录](https://github.com/Zhaoyi-ya/TWS-Pods-PC/blob/main/vivo/PROTOCOL.md)描述了一条 vivo TWS 私有 GAIA/RFCOMM 路径：服务 UUID 为 `00000837-d102-11e1-9b23-00025b00a5a5`，电量查询命令记录为 `0x0207`，报告为 `0x8207`，示例报告 payload 为 `[status][left][right][case][charging-bits]`。其文档列出的直接实测包括其他型号（如 TWS 3e 等），**不等于 TWS 3i 或 iQOO TWS 2 已经验证**。必须对每款设备分别确认 UUID、初始化、帧版本、响应 payload 和三个电量字段。

iQOO TWS 2 可能与 vivo 产品家族存在协议重用，也可能使用不同 Profile、服务广播行为、设备名称或固件版本。实现必须支持型号 Profile，而不是通过 `iqoo` 前缀直接固定某套帧格式。

### 8.2 每款型号都独立执行研究步骤

#### 步骤 A：建立基线

1. 记录 Windows 版本、蓝牙适配器名称/驱动、耳机固件版本（如能从官方 App 读取）、连接方式和设备名称。
2. 让官方 App 显示左耳、右耳、盒仓电量，记录时间和百分比；截图可人工留存，不进入默认匿名包。
3. 在 Windows 系统设置中配对并连接耳机，检查是否已提供单电量或多部件电量。
4. 用诊断工具导出已配对设备的匿名标识、服务 UUID、服务类型及连接状态；私人地址默认本地脱敏。
5. 将未确认的信息记为假设，避免直接写进正式协议配置。

#### 步骤 B：先用被动数据和官方 App 抓包

1. 优先使用官方 App 的诊断/蓝牙 HCI snoop 数据或公开协议资料，观察“打开设备页”“刷新电量”“开合盒盖”等单一动作产生的新增数据。
2. 每次只改变一个条件，形成时间对齐的记录：动作、官方 App UI 电量、原始数据帧、耳机连接状态、固件版本。
3. 记录采集来源和限制。HCI 抓包一般能观察到主机协议层的数据，但某些系统/机型限制导出或记录；不要以为任意设备都能无条件自动获得可用抓包。
4. 对抓包文件做隐私清理，不公开 Bluetooth 地址、序列号、账号标识或不相关通知内容。
5. 不要一开始就注入修改命令；只观察读数查询与响应。

#### 步骤 C：Windows 上确认传输方式

- 查找 RFCOMM 服务 UUID / 服务记录；若找到疑似 GAIA 通道，尝试连接后先进行最小握手并记录原始响应。
- 如果只有“连接成功”而没有握手响应，不得判断该型号不支持协议；检查连接是否落在正确的服务通道、帧格式与版本是否匹配，并有限次重试后退出。
- 如果 RFCOMM 不存在，调查 BLE 服务与特征。不要把 RFCOMM 的完整 GAIA 帧格式直接套用到 GATT 写入；两个传输通道可能使用不同包封装。
- 对 WinRT RFCOMM、Winsock AF_BTH 两条路径做小型对照验证，选择成功且可维护的一条。先写 `IRfcommTransport` 抽象，避免协议逻辑绑定 Windows API。
- 所有连接都要支持 cancellation、超时、断连通知、资源释放和重连退避。

#### 步骤 D：协议最小化验证

1. 先实现帧 Decoder / Encoder，处理不完整帧、粘包、非法长度、未知命令和不匹配响应。
2. 对候选查询命令发送最小只读请求；收到响应后保存脱敏 fixture。
3. 确认请求与响应的命令号、厂商 ID、版本、payload 长度和字段语义。
4. 只有在同一型号多个电量状态下都能将解析结果与官方 App 对上，才可以宣称电量字段映射已确认。
5. 通过开盒、合盒、仅左耳、仅右耳、双耳、单耳缺电/缺席等测试确认缺失值语义与充电位。
6. 验证百分比范围、未知值占位、充电状态位和主动上报行为。没有证据时不推断位含义。

#### 步骤 E：Profile 和插件化

每个型号使用配置化 Profile，包含：

- 设备匹配规则及置信度；
- 服务 UUID / 传输方式；
- 帧编码类型和版本；
- 握手/初始化序列；
- 查询间隔、超时、重试及重连策略；
- 电量报告解析规则与充电位定义；
- 真机/固件验证矩阵。

共享 GAIA 帧处理库可以复用，但两个型号分别有自己的 Profile、测试样本和 manifest。不要只维护一个“vivo universal”规则而不记录差异。

### 8.3 推荐初始实现结构

```text
plugins/
├─ vivo-tws-3i/
│  ├─ manifest.json
│  ├─ worker/VivoTws3i.Worker.csproj
│  ├─ profile.json
│  ├─ docs/protocol-notes.md
│  └─ tests/fixtures/
└─ iqoo-tws-2/
   ├─ manifest.json
   ├─ worker/IqooTws2.Worker.csproj
   ├─ profile.json
   ├─ docs/protocol-notes.md
   └─ tests/fixtures/
```

如果后续证实两者兼容同一传输协议，可以共享 `PeripheralBattery.Protocols.VivoGaia` 类库；但型号匹配器、profile 以及实机验证状态仍需独立。

### 8.4 耳机硬件验收矩阵

| 场景 | 预期结果 |
|---|---|
| 双耳连接、盒仓可见 | 左耳/右耳/盒仓分别显示真实报告电量 |
| 只连接一只耳机 | 另一只标记未知/缺席，不沿用之前的值冒充实时值 |
| 盒仓合盖/不可连接 | 盒仓读数按协议定义显示最后值或未知，并显示更新时间 |
| 耳机断连 | 状态更新为断开；停止当作实时值刷新 |
| 电量充电变化 | 轮询或主动报告最终反映新状态；无数据时不估算 |
| 错误 Profile / 未知固件 | 连接失败可诊断、不会卡死；不误判成 `0%` |
| 连续运行 8 小时 | 无持续句柄/进程泄漏；重连成功后恢复读数 |

---

## 9. VALKYRIE M1 2.4GHz / HID 研究计划

### 9.1 先确认具体硬件身份

“VALKYRIE M1”这个商品名不足以确认内部无线平台、接收器 VID/PID 和报告协议。研究第一步是在真实 Windows 主机上采集：

- 鼠标本体连接方式、接收器型号与实际 USB VID/PID；
- HID 接口路径、Usage Page、Usage、Report Descriptor、Input/Output/Feature Report 长度；
- 是否存在多个 HID Collection、是否存在额外厂商自定义接口；
- 蓝牙模式（如支持）与 2.4GHz 模式是否使用相同硬件/协议；
- 厂商软件在读取电量时是否打开了特定 HID 接口或向接收器发送报告。

不能根据 VID/PID 单一字段就直接向设备发送猜测命令；相同 VID/PID 可能有不同固件，接收器可能也不是鼠标本体的电池端点。

### 9.2 探测顺序

1. 检查 Windows 是否通过设备属性或标准 HID Battery Strength usage 提供电量。
2. 记录 USB HID Report Descriptor、所有接口及报告长度，建立只读基线。
3. 如果存在厂商软件，观察其在“打开电量页面”“刷新电量”时产生的 USB/HID I/O。优先使用 USB/HID 层诊断，而不是一开始就尝试空口 2.4GHz 解调。
4. 识别疑似命令与响应后，进行只读的最小请求验证；避免碰撞厂商软件的正在运行会话，避免同时开多个读取进程导致 HID 句柄冲突。
5. 如果标准 HID 输出/特征报告能够取电量，写 `ValkyrieM1Worker` 专属协议解析器并记录 report 长度、命令字节、响应校验和延时要求。
6. 如果 USB/接收器层没有提供相关信息，再评估是否需要专用 2.4GHz 抓包设备、固件逆向或其他方案。该阶段可能成为成本/可行性风险点。

### 9.3 HID 代码要求

- 仅按 VID/PID、Usage/Collection、报告长度和进一步的协议验证选择候选接口；不能仅按产品显示名称打开任意 HID 设备。
- 对每次设备 IO 设置超时和长度上限；遇到读写失败要释放句柄。
- 对可能同时被厂商驱动/软件独占的 HID 接口提供“占用中/访问被拒绝”错误，不要无限重试。
- 只对已确认的读电量命令发送数据。未经用户明确确认，插件不执行写入配置、固件升级、宏录制或其他修改命令。
- 如果使用轮询，间隔要足够低频，默认建议 30–60 秒，再用实测评估；失败时使用退避，不要高频探测导致耗电或设备异常。

### 9.4 验收

- 至少记录真实 VID/PID 与 HID descriptor，并将日志/fixture 脱敏保存。
- 用不同电量（例如高、中、低）和充电/非充电状态对照官方工具或鼠标指示确认字段语义。
- 若鼠标的协议只报告离散电量档位，UI 按离散级别展示，不生成精确百分比。
- 设备睡眠、接收器拔出、鼠标关闭和软件占用时不崩溃，能诊断并恢复。
- 若无法通过可用的 USB/HID 层获取电量，报告明确失败原因与下一步选择，不将猜测协议提交为完成品。

---

## 10. Agent 辅助研究与插件生成流程

用户设想的流程是：“我告诉 Agent 设备型号和连接方式，Agent 分析通信并把读取电量的方法写成插件，安装到程序。”这应设计为一个**有实机工具配合、有验证门禁的半自动工作流**。Agent 的推理能力不能替代真实设备、驱动权限、实际抓包和硬件回归测试。

### 10.1 第一版：外部 Agent + 应用内研究包

先实现与任何特定 LLM 服务解耦的工作流：

1. 用户在“添加设备”向导输入品牌、型号、连接方式和补充信息。
2. 应用调用本地只读诊断器，枚举蓝牙设备、服务 UUID、USB VID/PID、HID descriptor、接口信息和当前 Provider 读取结果。
3. 用户选择是否附上本地抓包、官方工具日志或手动记录；敏感字段先预览脱敏结果。
4. 应用导出 `research-bundle.zip`，包含 `device.json`、`capabilities.json`、脱敏日志、协议 fixture、已知开源参考 URL、验收条件和 `AGENT_TASK.md`。不要自动上传。
5. 外部编码 Agent 读取 bundle，提交插件源码、manifest、测试夹具、协议笔记和构建脚本。
6. 本机验证器检查包结构、manifest、代码构建、测试结果、Worker API 版本、输出 Schema 和 SHA-256。
7. 通过后在插件管理中显示“待用户安装”审核页，列出设备访问能力、网络能力、读写风险、测试结果和未验证项。
8. 用户确认后，安装到插件目录，先以禁用状态安装；用户再明确启用并进行硬件测试。
9. 验证失败时能够卸载或回滚，不影响原有可用插件。

### 10.2 第二版：集成式 Agent（可选）

以后再加入可配置的 Agent Provider。必须显式配置凭据/本地 Agent 连接，解释网络与成本，并提供以下工具级权限：

- `InspectDeviceInventory`：读取设备身份/能力元数据；
- `StartCapture`：用户确认后启动受支持的采集器；
- `ImportCapture`：导入本地抓包；
- `AnalyzeFixture`：对抓包作差分、分类和字段可视化；
- `GeneratePluginDraft`：输出到临时工作区；
- `BuildPlugin`、`RunUnitTests`、`ValidateManifest`；
- `RunIsolatedHardwareTest`：启动候选 Worker 并执行只读轮询；
- `RequestInstallApproval`：显示包信息并等待用户批准；
- `InstallPlugin`：只能由用户批准的安装事务调用；
- `RollbackPlugin`：回到先前版本。

Agent 不应拥有以下默认权限：任意 PowerShell/shell 执行、修改设备设置、发送任意 HID 命令、读取系统凭据、自动上传原始抓包或自行将插件安装为常驻 Worker。若开发阶段确需执行构建命令，应在临时工作区、受控参数和有限文件权限下运行。

### 10.3 协议逆向应采取的顺序

```text
设备信息与能力枚举
   ↓
查找公开协议和相近型号开源项目
   ↓
被动采集 / 官方 App 日志 / 本地 I/O 记录
   ↓
控制变量差分，形成候选协议假设
   ↓
离线解析测试（fixture）
   ↓
实机最小只读查询
   ↓
与官方显示值多轮对照
   ↓
插件代码、协议文档与测试一起生成
   ↓
构建及安全检查
   ↓
用户审核后安装，默认禁用或实验性状态
   ↓
长时间运行与回归测试
```

每个协议结论必须能关联到一个或多个脱敏 fixture；Agent 只给出无来源的“我认为字节 4 是盒仓电量”不能算证据。

### 10.4 研究包建议

```text
research-bundle/
├─ AGENT_TASK.md
├─ device.json
├─ windows.json
├─ bluetooth-services.json
├─ usb-hid.json
├─ captures/                 # 用户显式选择后才添加
├─ observations.csv           # 时间、App 显示值、动作、状态
├─ known-projects.md
├─ constraints.md
└─ privacy-review.json
```

`AGENT_TASK.md` 应明确任务目标、设备、连接方式、已知资料、禁止写命令、需要生成的文件、测试要求和验收标准。Agent 交付物不应只有源代码，至少必须包含 `manifest.json`、协议说明、自动测试、实机验证步骤和版本信息。

---

## 11. 轮询、生命周期与故障处理

### 11.1 刷新策略

- 标准 Bluetooth / HID 读数默认每 30–60 秒刷新；新连接、从断连恢复、用户点“立即刷新”时触发快速读取。
- 对 TWS 的多部件电量，优先用设备主动报告（若该型号协议实测支持）减少重复命令；没有主动报告才轮询。
- 对单个 Worker 设自己的刷新节奏；一个设备慢响应不能拖延其他设备的刷新。
- 加入随机抖动，避免所有插件每隔固定秒数同时查询。
- 同一协议在同一设备上保持一个连接/IO 会话，防止多个 Provider 互相抢资源。

### 11.2 失败策略

建议的错误分类：

- `DEVICE_NOT_FOUND`
- `DEVICE_NOT_CONNECTED`
- `SERVICE_NOT_FOUND`
- `ACCESS_DENIED`
- `PROTOCOL_HANDSHAKE_TIMEOUT`
- `QUERY_TIMEOUT`
- `INVALID_FRAME`
- `INVALID_BATTERY_VALUE`
- `WORKER_CRASHED`
- `PLUGIN_VERSION_INCOMPATIBLE`
- `DEVICE_BUSY`
- `UNSUPPORTED_MODEL`

失败后使用退避，例如 1s、2s、5s、15s、30s，成功后重置；具体策略根据测试调整。不要无休止重试，不要记录成 0%。

### 11.3 资源释放

- 应用退出、插件禁用、设备移除时立即取消任务并发出 Worker `shutdown`，给予短暂退出窗口后再终止 Worker。
- `BluetoothLEDevice`、GATT session、StreamSocket、HID handle 等资源都应在 `finally` / `DisposeAsync` 路径释放。
- 设备断连、蓝牙关闭、USB 拔出、Worker 崩溃都应改变健康状态并在连接恢复时重新建立会话。
- 记录 Worker 启动次数、异常退出次数、最近成功读取和最后错误；设置中应可手动重启插件。

---

## 12. 安全、隐私与本机可靠性

- 默认不需要管理员权限。只有确切证明必须提权的功能才可单独说明，不可为“方便”让整个托盘始终以管理员运行。
- 默认本地存储，不上传遥测；若未来 Agent 接入云服务，发送前先展示上传字段并提供取消。
- 日志默认不记录完整 MAC 地址、设备序列号、账户、配对密钥和未脱敏原始通知流。
- 抓包可能含其他蓝牙设备通信或个人通知元数据。只保留与目标设备和指定动作相关的帧，导出前做隐私预览。
- Worker stdout 必须限制大小并校验；拒绝异常路径、危险文件名、重复请求 ID 和未知消息类型。
- 解压插件 ZIP 时防御 Zip Slip 路径穿越；拒绝目录外写入和符号链接。
- 安装包应包含 SHA-256；哈希用于完整性核验，不代表作者身份。第一版由用户手动确认来源。
- 插件删除/更新前先备份；更新失败恢复旧版本；保留 `plugin-manifest.json` 安装记录。
- 只允许协议插件访问与其声明设备匹配的候选路径；发现越权设备访问尝试应停止 Worker 并记录错误。
- 对私有协议只实现必要只读查询，不尝试绕过系统蓝牙安全、访问其他用户权限或未经许可的第三方数据。

---

## 13. 测试策略

### 13.1 单元测试

**核心模型与调度**

- 电量范围验证、`null` 与 `0` 的区分、过期状态、充电状态缺失、重复读数合并。
- 一个插件读取异常不影响其他插件和托盘 UI。
- 并发刷新去重、取消、重试/退避和熔断。

**协议编解码**

- 正常帧、最短/最长 payload、未知命令、非法长度、坏校验、数据截断、连续多帧、粘包与半包。
- 请求响应匹配、超时、收到不相关报告、主动上报先于请求响应。
- 所有解析器用固定脱敏抓包 fixture 验证输出。

**插件管理**

- manifest JSON 无效、插件 ID 重复、路径越界、worker 不存在、版本不兼容、无权限目录、ZIP 路径穿越、安装失败回滚。
- worker 超时、stdout 非 JSON、输出过大、崩溃重启、请求响应 ID 错配。

### 13.2 集成测试

- 使用 Fake Worker 模拟 `discover`、`poll`、超时、异常退出、无数据和无效数据。
- 模拟设备连接/断开、蓝牙关闭、USB 设备被拔除、插件更新、卸载和应用退出。
- 在托盘菜单中验证设备顺序、未知值、最后读取时间及低电量提示。
- 配置损坏时恢复默认设置并保留备份，不启动失败循环。

### 13.3 真机测试

对每款目标设备分别执行，不因同品牌/同系列省略：

- 首次配对、系统重启、应用重启、睡眠唤醒、蓝牙关闭再打开。
- 多次电量交叉验证，记录系统/官方 App 与插件读数及时间。
- TWS：单耳、双耳、盒盖开/关、盒仓离线、耳机充电/不充电、快速断连重连。
- 鼠标：2.4GHz 接收器拔插、鼠标睡眠/关闭、不同电量状态、充电状态、厂商软件同时打开/关闭。
- 连续运行 8 小时和至少 50 次连接/断连循环；无托盘退出、无永久卡死、句柄增长可控。

### 13.4 验收门禁

插件不能仅凭构建成功标记为“已验证”。状态变更要求：

- `candidate`：存在可行假设或匹配规则；尚未证实解析。
- `captured`：有可重复的原始数据样本或对应传输迹象。
- `protocol-verified`：离线 parser tests 与控制变量验证通过，但可能未在目标机型 Windows 上完整成功。
- `hardware-verified`：在指定型号、连接方式、固件/系统版本上成功读取并与官方参考值多轮一致。

每个 `hardware-verified` 状态都要注明测试日期、Windows 版本、设备固件（如可得）、连接方式、测试者记录和已知限制。

---

## 14. 分阶段实施路线与交付物

### Phase 0 — 硬件侦察与技术探针（最高优先级）

**目标：** 以最小代码尽快找出三款设备真实的可访问途径，降低项目风险。

任务：

- [ ] 新建 Git 仓库、解决方案、`global.json`、nullable、分析器和基础 CI。
- [ ] 编写 `DeviceInventory` 小工具：列出蓝牙配对设备、服务 UUID、USB VID/PID、HID 接口与报告描述符。
- [ ] 检查 BT-Charge-Indicator 的蓝牙属性/GATT/Fast Pair 读取方式，运行或移植小型验证代码。
- [ ] 为 vivo TWS 3i 检查服务发现结果，验证候选 RFCOMM/GATT 控制通道能否建立、能否读到目标响应。
- [ ] 为 iQOO TWS 2 独立执行上述检查，不能共享 TWS 3i 结论。
- [ ] 获取 VALKYRIE M1 实际 USB 接收器 VID/PID、HID descriptor 与各 report 长度；记录是否已有标准电量属性。
- [ ] 将所有发现写入 `docs/device-support-matrix.md` 和协议实验日志。

**交付物：** `DeviceInventory`、匿名诊断导出、三份硬件侦察记录、传输路线决策 ADR。

**Exit gate：** 每款设备都至少明确下一步最可信的读取路径，或有具体 blocker 说明。此阶段不要求三款都已成功读出电量。

### Phase 1 — 主程序最小可用版本

**目标：** 先有可靠托盘和通用状态模型。

任务：

- [ ] 建立 Core、App、Windows Provider、PluginHost、PluginSdk 项目。
- [ ] 实现 `BatteryReading`、设备身份、状态缓存与时间过期规则。
- [ ] 实现 `NotifyIcon` 菜单、状态摘要、设置窗口、单实例、退出清理。
- [ ] 实现配置文件版本、原子写入、恢复默认、日志轮转。
- [ ] 实现 Windows 标准蓝牙设备电量读取和标准 BLE Battery Service 候选路径。
- [ ] 实现统一插件接口但先使用 Fake Worker，不加载硬件逆向代码。
- [ ] 加入低电量通知、设备启用/禁用、立即刷新。

**交付物：** 可启动托盘应用、核心单元测试、`README.md` 与开发运行说明。

**Exit gate：** 没有任何专属设备插件时，应用仍稳定启动、显示可用的 Windows 标准读数，并能正常退出。

### Phase 2 — 插件运行时与生命周期

**目标：** 实现可插拔、可停止、可恢复的设备 Worker。

任务：

- [ ] 实现 manifest schema 与版本兼容检查。
- [ ] 实现 JSON Lines stdin/stdout IPC、请求 ID、数据校验和超时。
- [ ] 实现 worker 启动、单并发 poll、关闭、崩溃恢复、熔断和健康状态。
- [ ] 实现插件管理 UI：导入 ZIP、安装、启用/禁用、卸载、回滚。
- [ ] 实现安全检查：路径遍历、错误 manifest、重复 ID、可执行路径越界、响应体过大。
- [ ] 写一个 Fake Battery Worker，支持所有异常场景，作为生命周期测试对象。
- [ ] 加入 `templates/DevicePlugin.Template` 和插件开发文档。

**交付物：** 插件 SDK、WorkerHost、插件模板、生命周期测试和用户安装流程。

**Exit gate：** 用户可添加/禁用/删除 Fake 插件；插件崩溃不能使宿主退出；卸载后不再运行。

### Phase 3 — 两款耳机电量插件

**目标：** 独立完成 vivo TWS 3i 和 iQOO TWS 2 的设备/Profile。

任务：

- [ ] 提取、对齐目标型号 HCI/官方 App 记录及公开协议资料。
- [ ] 实现通用帧 parser、transport 接口与 fixture 驱动测试。
- [ ] 逐型号确认 RFCOMM/GATT 通道、握手、版本、查询与响应格式。
- [ ] 实现左耳、右耳、盒仓字段及各自充电位映射。
- [ ] 实现每款型号的 profile、重试间隔、缺失部件语义和诊断错误码。
- [ ] 与官方 App 值做多轮交叉验证，写入设备固件/Windows 版本测试记录。
- [ ] 在 Worker 内限制所有请求为白名单只读命令；未知/设置命令拒绝发送。

**交付物：** 两个独立插件、共享协议库（若有必要）、脱敏 fixture、协议文档、真机测试报告。

**Exit gate：** 每款耳机的三部件电量均以实际协议支持程度验收。如果某部件无法报告，明确显示未知，不得以其他值代替。只有完成硬件测试才能将状态标为 `hardware-verified`。

### Phase 4 — VALKYRIE M1 电量插件

**目标：** 在确认 HID 真实信息后实现 2.4GHz 读取。

任务：

- [ ] 根据 Phase 0 的 VID/PID、HID Usage 和 descriptor 固化匹配规则。
- [ ] 先排查标准 HID 电池用法与 Windows 设备属性。
- [ ] 若为厂商私有协议，以 USB/HID I/O 记录找出读电量请求与回应。
- [ ] 为完整协议帧编写 fixture/parser tests；检查校验和、transaction ID、长度和设备回应延时。
- [ ] 实现单独 Worker，避免与其他 USB/HID 插件争用句柄。
- [ ] 验证不同电量状态、充电状态、睡眠、拔插、厂商软件并发运行情形。
- [ ] 如果无法从 USB/HID 层取得电量，形成技术结论与替代路线评估，暂停不安全的猜测性探测。

**交付物：** `valkyrie-m1-2p4g` 插件、descriptor/测试 fixture、真机测试报告。

**Exit gate：** 能将鼠标/接收器返回的值与参考值对照验证；若只支持离散值，按真实能力呈现。

### Phase 5 — Agent 研究包与插件生成流水线

**目标：** 让新增设备的逆向和插件工作可以重复执行，而不依赖手工口头步骤。

任务：

- [ ] 实现“添加设备”向导和研究包导出。
- [ ] 生成标准 `AGENT_TASK.md`，明确读写限制和插件验收标准。
- [ ] 实现脱敏预览，默认去除 Bluetooth MAC、USB 序列号、路径中的用户目录和其他设备数据。
- [ ] 实现插件源码/manifest/fixtures 的结构验证、构建、单元测试、哈希生成。
- [ ] 实现候选 Worker 隔离运行与模拟数据回放。
- [ ] 实现用户审核页面，展示能力、权限、测试报告、验证状态和来源。
- [ ] 实现安装审批、备份和回滚。
- [ ] 集成式 Agent 与 LLM/API 连接作为可选项，不能让基础电量监控依赖云端服务。

**交付物：** 研究包工具、Agent 任务模板、插件校验流水线、人工批准安装流程。

**Exit gate：** Agent 生成的插件可以从研究包开始，经构建、自动测试、安装批准和回滚走完全流程；未经批准不得悄悄安装。

### Phase 6 — 稳定性、发布与维护

任务：

- [ ] 进行 8 小时长稳测试和设备反复断连测试。
- [ ] 检查 CPU、内存、句柄、进程退出、轮询间隔和日志大小。
- [ ] 测试普通用户权限、系统重启、开机启动、蓝牙关闭、设备移除和配置损坏。
- [ ] 为 Windows 10/11 的实际目标版本进行安装/升级测试。
- [ ] 发布自包含 x64 包和卸载脚本；如未进行代码签名，在说明中如实提示 SmartScreen 行为。
- [ ] 更新支持矩阵、CHANGELOG、许可证、第三方通知、数据处理说明。

**交付物：** 发布包、安装/卸载说明、回归测试报告、支持矩阵和已知问题清单。

---

## 15. 里程碑优先级清单

| 优先级 | 工作项 | 依赖 | 验收信号 |
|---|---|---|---|
| P0 | 三款设备 Windows 侦察/身份枚举 | 实际设备与 Windows 主机 | 真实 UUID、VID/PID、HID descriptor 记录齐全 |
| P0 | 两款耳机候选私有通道最小查询 spike | 耳机配对、合适采集资料 | 已确认成功响应或具体失败边界 |
| P0 | 鼠标 2.4GHz HID descriptor 与标准电量检查 | 实际接收器 | 确认标准读取或需要逆向的具体接口 |
| P1 | 托盘和统一模型 | .NET 环境 | 可稳定启动/刷新/退出，空插件时不崩溃 |
| P1 | 插件 Worker 契约 | Core 模型 | Fake Worker 全生命周期测试通过 |
| P1 | 标准蓝牙/BLE Provider | Windows API 验证 | 对实际可报告的设备读取准确、不读旧值作实时值 |
| P2 | vivo TWS 3i Worker | 协议证据和真机 | 三部件字段映射经过多次交叉验证 |
| P2 | iQOO TWS 2 Worker | 独立协议证据和真机 | 独立 profile 和三部件验证通过 |
| P2 | VALKYRIE M1 Worker | HID 协议证据 | 确认电量真实映射与稳定读取 |
| P3 | Agent 研究包与安全安装流程 | 插件系统 | 可重复完成插件生成到用户批准安装 |
| P3 | 长稳与打包 | 以上功能基本完成 | 8 小时测试、安装/卸载与回滚通过 |

不要按“先花大量时间做 UI、最后才看能不能读设备”的顺序实现。P0 是项目可行性的关键闸门。

---

## 16. Definition of Done（完成定义）

一个功能只有满足相关条件才能标记完成：

### 通用代码完成

- [ ] 代码在 Windows x64 的目标 .NET SDK 下通过 Release 构建。
- [ ] 相关自动测试通过；未完成测试项列在 PR/状态文件中。
- [ ] 日志中不会默认输出敏感设备标识或未脱敏 payload。
- [ ] 异常、取消、断连和资源释放均有测试。
- [ ] 没有把真实未知读数转化成 `0%` 或虚构估算值。
- [ ] 更新 `docs/STATUS.md`、支持矩阵和变更记录。

### 插件完成

- [ ] 有 manifest、README、许可证/来源记录和协议说明。
- [ ] 有固定脱敏 fixture 与测试期望值。
- [ ] 有失败、超时、未知设备、非法数据、设备断连测试。
- [ ] Worker stdout 只输出合法协议消息；日志输出 stderr。
- [ ] 具备禁用、停止、卸载与回滚能力。
- [ ] 不执行未经允许的设置/写命令。
- [ ] 验证状态有证据支持。

### 硬件支持完成

- [ ] 在明确型号、固件/系统版本和连接方式上真机成功运行。
- [ ] 至少多个不同电量状态与官方可见数据交叉比对。
- [ ] TWS 左/右/盒仓分别验证。
- [ ] 断连、休眠、重连、充电变化得到覆盖。
- [ ] 读数时间戳、质量、来源和错误状态可从 UI/诊断查看。

---

## 17. 风险登记表

| 风险 | 可能性 | 影响 | 缓解措施 / 决策点 |
|---|---|---|---|
| TWS 3i / iQOO TWS 2 不兼容现有 vivo Profile | 中高 | 高 | 每款独立抓包、Profile 与硬件门禁；先做 P0 |
| Windows 无法暴露私有 RFCOMM 服务 | 中 | 高 | 对比 WinRT 与 Winsock AF_BTH；先验证蓝牙服务发现；保留 BLE 备选 |
| 盒仓电量在合盖或设备断开时不可读取 | 中高 | 中高 | 明确区分上次读数与实时值；记录何时可读；不承诺永久在线 |
| 鼠标 2.4GHz 接收器不提供电量接口 | 中 | 高 | 先检查 descriptor/I/O，之后才评估射频逆向；设定止损门槛 |
| 厂商软件/驱动独占 HID 接口 | 中 | 中高 | 加入访问冲突诊断、最小并发；不要强行抢占设备 |
| Agent 生成错误或恶意插件 | 中 | 高 | 独立 Worker、schema 校验、构建和测试、用户批准、禁用/回滚 |
| 上游协议/代码许可证不适合直接复制 | 中 | 高 | 优先参考行为并自写；复制 GPL-3.0 代码前做许可决策和 NOTICE |
| Windows API 权限或系统版本差异 | 中 | 中 | 在目标 Windows 实机做 spike；抽象 transport/provider |
| 轮询过频影响设备电量或连接稳定性 | 低中 | 中 | 低频轮询、退避、主动报告优先、8 小时测试 |
| 设备电量格式不稳定或固件变更 | 中 | 高 | Profile 和协议版本显式化；未知帧安全拒绝；增加回归 fixture |

---

## 18. 官方技术文档

- [.NET 支持策略](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET 11 下载](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)
- [WinForms NotifyIcon](https://learn.microsoft.com/dotnet/api/system.windows.forms.notifyicon)
- [使用 RFCOMM 发送或接收文件（Windows 蓝牙文档）](https://learn.microsoft.com/windows/uwp/devices-sensors/send-or-receive-files-with-rfcomm)
- [GATT Client 说明](https://learn.microsoft.com/windows/uwp/devices-sensors/gatt-client)
- [Windows HID 文档](https://learn.microsoft.com/windows-hardware/drivers/hid/)
- [.NET 插件支持教程](https://learn.microsoft.com/dotnet/core/tutorials/creating-app-with-plugin-support)
- [AssemblyLoadContext 机制](https://learn.microsoft.com/dotnet/core/dependency-loading/understanding-assemblyloadcontext)
- [Google Fast Pair Battery Notification 规范](https://developers.google.com/nearby/fast-pair/specifications/extensions/batterynotification)

官方文档、开源仓库和设备固件会变化。编码 Agent 在实施时应核对当前仓库默认分支、许可证、API 支持状态与最新源码，不要仅依赖本方案的静态描述。

---

## 19. 给后续 Agent 的开工提示词

可将以下文字写进 `AGENTS.md` 或作为每次开发任务的前置说明：

> 请严格按 `docs/development-plan.md` 执行。先完成 Phase 0，不要直接开发整套应用。所有设备支持声明都必须区分候选、协议确认和真机验证。禁止编造电量，不得默认发送设备配置写命令。采用 C#/.NET 11 WinForms 托盘宿主，核心模型与设备 UI 解耦，专属协议通过独立 Worker 插件运行。每个插件必须有 manifest、脱敏 fixture、单元测试、读写能力说明、协议笔记和验收状态。插件只能经构建、测试、Schema 校验及用户批准后安装。不能完成实机步骤时，写清楚所需操作并标为 blocked，不得声称测试成功。每次提交前运行 Release build 和相关 tests，更新 `docs/STATUS.md` 和设备支持矩阵。

### 初始 `docs/STATUS.md` 模板

```markdown
# Implementation Status

Updated: YYYY-MM-DD

## Environment
- Windows version:
- .NET SDK:
- Bluetooth adapter/driver:

## Device Support
| Device | Transport | Read path | Status | Evidence | Blockers |
|---|---|---|---|---|---|
| vivo TWS 3i | unknown | unknown | unknown | none | requires hardware inventory |
| iQOO TWS 2 | unknown | unknown | unknown | none | requires hardware inventory |
| VALKYRIE M1 | unknown | unknown | unknown | none | requires USB/HID inventory |

## Phase Checklist
- [ ] Phase 0 — Hardware reconnaissance
- [ ] Phase 1 — Tray MVP
- [ ] Phase 2 — Plugin runtime
- [ ] Phase 3 — Earbud workers
- [ ] Phase 4 — Mouse worker
- [ ] Phase 5 — Agent workflow
- [ ] Phase 6 — Hardening/release

## Latest Build/Test
- Build:
- Tests:
- Hardware test:

## Open Risks / Blockers
- None recorded yet.
```

---

## 最终建议

优先做 **Phase 0 技术探针 + Phase 1 托盘骨架**，并尽早确认耳机三个部件的读取路径。将 Agent 的“自动逆向”设计成可复现的研究、测试与审批流水线，不要设计成无门禁的任意命令执行器。对 VALKYRIE M1，先以 USB/HID/接收器协议为主线；只有主机侧证据不足时，才考虑专门的空口 2.4GHz 逆向。这样能把开发风险集中在可测量的硬件问题上，让 UI、插件生命周期和未来扩展不被个别设备协议拖住。
