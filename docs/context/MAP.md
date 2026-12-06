# MAP

目录、版本、配置与部署位置的必要关系。只写有依据的关系；未落地的一律标注"计划"。定位要改的对象或运行位置时读本文件。

## 1. 仓库现状（实测 2026-12-06）

```text
D:/code/wireless-battery/            # git 仓库根，分支 main
├─ .gitignore                        # 排除构建产物与本地配置
├─ global.json                       # SDK 锁定 11.0.100
├─ Directory.Build.props             # 仓库级 TargetFramework=net11.0-windows / x64
├─ BatteryMonitor.sln                # 经典格式（SDK 默认生成 .slnx，已改回）
├─ AGENTS.md                         # 长期规则
├─ PROJECT_INDEX.md                  # 路由索引
├─ docs/context/                     # NOW/MAP/RUNBOOK/DECISIONS/RISKS/DEVICE_SUPPORT/
│                                    # KICKOFF_PLAN + 两份基线文档 + history/README.md
└─ src/
   ├─ BatteryMonitor.App/            # Program, TrayIcon, PopoverForm, DeviceRow, TrayGlyph, Theme, DemoBatterySource(仅 Debug)
   ├─ BatteryMonitor.Core/           # DeviceReading, DeviceState, IBatterySource, ReadingMerger, RefreshScheduler, DeviceKind, AppPaths, AppLog
   └─ BatteryMonitor.Providers/      # PnpBatterySource, PercentParser, DeviceKindGuesser
tests/
   └─ BatteryMonitor.Tests/          # ReadingMergerTests + ProvidersTests（xUnit）
```

不存在：`plugins/`、`templates/`、`packaging/`、`testdata/`、`README.md`。`gatt`/`hid` 源在 M0.4 加入同一个 `Providers` 项目。

已引入的 NuGet 包（仅测试项目）：`Microsoft.NET.Test.Sdk 17.11.1`、`xunit 2.9.2`、`xunit.runner.visualstudio 2.8.2`。运行时代码零依赖。

## 2. 计划目录（部分已创建）

来源：`KICKOFF_PLAN.md` §2（架构权威）与 `DECISIONS.md` D-013。方案 §3.3 的六项目结构（Windows / PluginHost / PluginSdk / Diagnostics）**已被 D-013 取代**，不要按它建项目。

```text
BatteryMonitor/
├─ BatteryMonitor.sln              # 已存在
├─ src/
│  ├─ BatteryMonitor.App/          # 已存在：托盘、弹层、行绘制、图标、主题
│  ├─ BatteryMonitor.Core/         # 已存在：模型、契约、路径
│  └─ BatteryMonitor.Providers/    # 未创建（M0.3：pnp / gatt / hid 三个只读源）
├─ tests/BatteryMonitor.Tests/     # 已存在：ReadingMergerTests（xUnit）
└─ packaging/publish.ps1           # 未创建（M0.5：x64 自包含发布）
```

依赖方向（计划）：`App → Core → PluginSdk`，`App → Windows`，`App → PluginHost → PluginSdk`；插件不得反向引用 `App`/`Windows`。

## 3. 版本与工具链（实测）

| 项 | 值 | 证据 |
| --- | --- | --- |
| 操作系统 | Windows `10.0.26300`（Windows 11 内核版本号） | `cmd /c ver`，2026-12-06 |
| .NET SDK | `11.0.100`（`C:\Program Files\dotnet\sdk`） | `dotnet --list-sdks`，2026-12-06 |
| .NET 运行时 | `Microsoft.NETCore.App 11.0.0`、`Microsoft.WindowsDesktop.App 11.0.0`（另装 5.0–10.0 多个版本） | `dotnet --list-runtimes`，2026-12-06 |
| 目标框架 | `net11.0-windows10.0.26100.0`，x64；由根级 `Directory.Build.props` 统一设置，项目可覆盖 | `Directory.Build.props`；DECISIONS D-009 / D-021 |
| 平台下限 | `TargetPlatformMinVersion` 与派生的 `SupportedOSPlatformVersion` 均为 `10.0.26100.0`；仅 Windows 11 24H2+ | `-getProperty` 实测 2026-12-06；DECISIONS D-022 |
| WinRT 投影包 | `WindowsSdkPackageVersion` 固定 `10.0.26100.87` | 同上 |
| 应用清单 | `src/BatteryMonitor.App/app.manifest`：`supportedOS` + `maxversiontested 10.0.26100.0` | 文件；D-022 |
| SDK 锁定 | `global.json` → `11.0.100`（`rollForward: latestFeature`）；仓库根 `dotnet --version` 返回 `11.0.100` | 实测 2026-12-06 |
| git 远程 / 分支 | `origin` = github.com/MCfywb/wireless-battery，`main` | `git remote -v`，2026-12-06 |
| 蓝牙适配器型号/驱动 | 待核实 | 未采集 |

注意：SDK 存在只证明可以编译，不证明 WinRT RFCOMM / BLE API 在 WinForms 桌面项目里可用——那是 Phase 0 spike 的结论，见 `RUNBOOK.md`。

## 4. 配置与运行位置（计划）

| 位置 | 内容 | 依据 / 状态 |
| --- | --- | --- |
| `%LocalAppData%/BatteryMonitor/` | 用户设置、设备别名、插件安装记录 | 计划；`development-plan.md` §5.1（原写 `PeripheralBatteryMonitor`） |
| `%LocalAppData%/BatteryMonitor/plugins/<plugin-id>/` | 已安装插件 | 计划 |
| 日志目录 | 未定路径，需支持保留天数与导出 | 计划；`development-plan.md` §6.3、§12 |
| 注册表 / 开机启动 | 当前用户范围，免管理员 | 计划；§6.3 |

以上均为计划值，代码落地后必须按实际实现修订，不得沿用未验证路径当作事实。

## 5. 外部依赖关系（计划）

- Windows 蓝牙：WinRT `Windows.Devices.Bluetooth`（RFCOMM/GATT）或 Winsock `AF_BTH`，二选一待 spike 决定。
- HID：HidSharp 或受控 P/Invoke，限制目标 VID/PID 与报告长度。
- 抓包工具（仅研究期）：USBPcap + Wireshark（USB 侧）、Android HCI snoop（耳机侧）。

工具与命令的执行状态记录在 `RUNBOOK.md`，不要在此重复。
