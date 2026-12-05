# MAP

目录、版本、配置与部署位置的必要关系。只写有依据的关系；未落地的一律标注"计划"。定位要改的对象或运行位置时读本文件。

## 1. 仓库现状（实测 2026-12-06）

```text
D:/code/wireless-battery/            # git 仓库根，分支 main
├─ .git/                             # 仅一个历史提交：ebb24b1 初始化仓库
├─ .gitignore                        # 排除构建产物与本地配置
├─ global.json                       # SDK 锁定 11.0.100
├─ Directory.Build.props             # 仓库级 TargetFramework=net11.0-windows
├─ AGENTS.md                         # 长期规则
├─ PROJECT_INDEX.md                  # 路由索引
└─ docs/
   └─ context/
      ├─ NOW.md                      # 当前状态（权威）
      ├─ MAP.md                      # 本文件
      ├─ RUNBOOK.md                  # 操作与执行状态
      ├─ DECISIONS.md                # 决策记录
      ├─ RISKS.md                    # 风险登记
      ├─ development-plan.md         # 开发方案（计划）
      ├─ feasibility-report.md       # 可行性报告（调研）
      └─ history/
         └─ README.md                # 归档索引
```

不存在：`src/`、`tests/`、`plugins/`、`templates/`、`packaging/`、`testdata/`、任何 `.sln` 与 `.csproj`、`README.md`。根级构建约束（`global.json`、`Directory.Build.props`）已就位，但尚无项目可应用。

## 2. 计划目录（未创建）

来源：`development-plan.md` §3.3。项目名按 `DECISIONS.md` D-010 定为 `BatteryMonitor`（方案原文写的 `PeripheralBatteryMonitor` 已作废）。落地时如与本表不同，以实际目录为准并修订本节。

```text
BatteryMonitor/
├─ BatteryMonitor.sln
├─ Directory.Build.props / global.json / .gitignore / README.md
├─ src/
│  ├─ BatteryMonitor.App/          # WinForms、NotifyIcon、菜单、设置
│  ├─ BatteryMonitor.Core/         # 电量模型、调度、去重、过期
│  ├─ BatteryMonitor.Windows/      # BT/BLE/HID/PnP 封装
│  ├─ BatteryMonitor.PluginHost/   # Worker 生命周期 + JSONL IPC
│  ├─ BatteryMonitor.PluginSdk/    # manifest、模型、契约
│  └─ BatteryMonitor.Diagnostics/  # 设备清单、日志打包、脱敏
├─ plugins/{builtin, vivo-tws-3i, iqoo-tws-2, valkyrie-m1-2p4g, aula-f87pro}/
├─ templates/DevicePlugin.Template/
├─ tests/                             # Core / Windows / Protocol / PluginHost / HardwareTests
├─ testdata/{sanitized-packets, expected-readings}/
└─ packaging/{publish.ps1, install.ps1}
```

依赖方向（计划）：`App → Core → PluginSdk`，`App → Windows`，`App → PluginHost → PluginSdk`；插件不得反向引用 `App`/`Windows`。

## 3. 版本与工具链（实测）

| 项 | 值 | 证据 |
| --- | --- | --- |
| 操作系统 | Windows `10.0.26300`（Windows 11 内核版本号） | `cmd /c ver`，2026-12-06 |
| .NET SDK | `11.0.100`（`C:\Program Files\dotnet\sdk`） | `dotnet --list-sdks`，2026-12-06 |
| .NET 运行时 | `Microsoft.NETCore.App 11.0.0`、`Microsoft.WindowsDesktop.App 11.0.0`（另装 5.0–10.0 多个版本） | `dotnet --list-runtimes`，2026-12-06 |
| 目标框架 | `net11.0-windows`，x64；由根级 `Directory.Build.props` 统一设置，项目可覆盖 | `Directory.Build.props`；DECISIONS D-009 |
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
