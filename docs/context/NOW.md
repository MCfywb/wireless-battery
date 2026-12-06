# NOW

当前状态唯一权威。更新日期：2026-12-06。旧状态被替代时直接修订本文件，不追加矛盾快照；有价值的旧过程归档到 `history/`。

## 当前目标

1. 建立可接续的项目文档底座（已完成）。
2. 按 `KICKOFF_PLAN.md` 推进 Phase 0：M0.1 托盘壳 → M0.2 模型与假数据 → M0.3 PnP 属性源 → M0.4 合并多源 → M0.5 打磨与发布。
3. 硬件侦察与 M0 并行：设备实机采集不阻塞 M0.1–M0.2（空列表即可交付）。

依据：`KICKOFF_PLAN.md`；阶段划分背景见 `development-plan.md` §14 Phase 0、§15 里程碑。

## 已完成（有证据）

| 事项 | 证据 | 日期 |
| --- | --- | --- |
| 文档体系建立 | 本仓库根目录 `AGENTS.md`、`PROJECT_INDEX.md` 与 `docs/context/*` | 2026-12-06 |
| 两份源文档入库 | `docs/context/development-plan.md`、`docs/context/feasibility-report.md`（内容未改动） | 2026-12-06 |
| 仓库基线确认 | 分支 `main`，远程 `origin` = github.com/MCfywb/wireless-battery，此前的提交为 `ebb24b1 chore: 初始化仓库（干净起点）`；建立文档前工作区无代码 | 2026-12-06 |
| 工具链核对 | `dotnet --list-sdks` → `11.0.100`；运行时含 `Microsoft.NETCore.App 11.0.0` 与 `Microsoft.WindowsDesktop.App 11.0.0`；Windows `10.0.26300` | 2026-12-06 |
| 目标框架约束落地 | 根级 `global.json`（SDK `11.0.100`）、`Directory.Build.props`、`.gitignore`；仓库根 `dotnet --version` 返回 `11.0.100`。框架后按 D-021 加入平台版本 | 2026-12-06 |
| 命名与设备范围确定 | 项目名 `BatteryMonitor`（纳入参考项目同名区分约定）；设备范围扩至 4 款，新增 AULA F87 Pro；见 `DECISIONS.md` D-010、D-011 与 `DEVICE_SUPPORT.md` | 2026-12-06 |
| 首次推送完成 | `5beb091` 已推送到 `origin/main`（经本地代理），其后改动尚未推送 | 2026-12-06 |
| 开工计划就绪 | `docs/context/KICKOFF_PLAN.md`（目标/架构/设计规范/里程碑/验证清单）；文案纪律写入 `AGENTS.md` §6.9 与 `DECISIONS.md` D-012 | 2026-12-06 |
| M0.1 托盘壳完成 | `BatteryMonitor.sln` + `src/BatteryMonitor.App`、`src/BatteryMonitor.Core` 共 2 个项目；Release 构建 0 警告 0 错误 | 2026-12-06 |
| 运行时冒烟通过 | 首实例存活 3 秒未崩溃；第二实例立即退出（单实例）；进程数 1；强制结束后残留 0。**未做视觉验收** | 2026-12-06 |
| M0.2 合并与测试完成 | `ReadingMerger`（优先级 hid > gatt > pnp、字段回退、过期只标记不清零、按名排序）+ `RefreshScheduler` + `DeviceState`；xUnit **9 项全绿**；`--demo` 演示源仅 Debug 构建存在 | 2026-12-06 |
| 托盘图标重绘 | `TrayGlyph.cs`：电池轮廓 + 正极凸起，无刻度无数字 | 2026-12-06 |
| M0.3 `pnp` 源代码完成 | `BatteryMonitor.Providers` 项目 + `PnpBatterySource`（AssociationEndpoint 枚举蓝牙设备、读 `System.Devices.BatteryLife`）+ `PercentParser`/`DeviceKindGuesser`；`AppLog` 单文件日志；测试 **24 项全绿**；构建 0 警告 | 2026-12-06 |
| **真机观察：P0 路径对 TWS 3i 无效** | 运行日志 `refresh sources=1 readings=1 devices=1 :: vivo TWS 3i\|null\|on` —— 设备被枚举、连接状态为真，但 `BatteryLife` 属性缺失。**这是该机型的实测证据，不是推测** | 2026-12-06 |
| 验收前自检（规则 §7.8） | 15:04 `dotnet clean` 输出含 4 条错误（控制台编码乱码，内容未能确认）且未清除旧目标框架目录 → 手动删除 `bin`/`obj` 共 8 个目录 → 15:06 Release 构建 **0 警告 0 错误**，测试 **24 通过 / 0 失败**；`BatteryMonitor*.dll` 时间戳均为 15:06，目录只剩 `net11.0-windows10.0.26100.0` | 2026-12-06 |
| 平台下限锁定（D-022） | 仅 Windows 11 24H2+：TFM `net11.0-windows10.0.26100.0`、`TargetPlatformMinVersion=10.0.26100.0`、`WindowsSdkPackageVersion=10.0.26100.87`、`app.manifest` 声明 `maxversiontested 10.0.26100.0`、`Program.Main` 运行时门禁；`-getProperty` 四值实测符合，构建 0 警告 0 错误，测试 **32 通过** | 2026-12-06 |
| 弹层自渲染探针 + 可诊断日志 | `RenderProbe`（仅 Debug，`--shot <dir>` 离屏渲染 PNG，走真实 `ReadingMerger` 路径）；弹层 show/hide 写日志；显示后 250ms 内的失焦不隐藏（防点击托盘闪退）。截图核对：空态「无设备」、断连「—」、过期变淡、按名排序均正确 | 2026-12-06 |
| **修正"假连接"** | `pnp` 源加入无线电门禁：`bt.radio=Off` 时不再信任 `Aep.IsConnected`，返回 0 设备。实测蓝牙关闭时日志 `readings=0 devices=0`，弹层回到「无设备」 | 2026-12-06 |
| 阅读环境诊断模式 | `--diagnose`（仅 Debug）把 `bt.adapter` / `bt.radio` / `bt.aep` / `hid.batteryUsage` / `hid.all` 写入日志；据此识别 M1 为 `VID_3151&PID_402D`（总线描述 `VK M1s`） | 2026-12-06 |

## 未开始（无任何证据，勿当作已完成）

- Release 下数据源只有 `pnp` 一个；其余 3 款设备当前未出现在枚举结果中（未连接或未配对）。
- `gatt` / `hid` 源未实现；`M0.3` 的验收信号（"至少一台设备显示真实百分比"）**未达成**。
- 4 款设备的蓝牙服务 UUID / USB VID/PID / HID descriptor：未采集（键盘三模各自身份也未知）。
- vivo TWS 3i、iQOO TWS 2 的私有通道握手与电量查询：未尝试。
- AULA F87 Pro 的具体型号（Pro / Pro V2）与电量暴露方式：未核实。
- M0.4 / M0.5 全部内容未开始：`gatt`、`hid` 源，设置页，发布脚本。

## 阻塞与未知

- **待你验收**：清单见 `KICKOFF_PLAN.md` §5.3，本次重点是托盘图标外观、弹层三态（正常 / 未知 / 断连）、过期透明度、DPI 100/150/200%、深色模式、读屏；以及一台真实设备是否能显示百分比。
- **未实测**：低于 26100 时门禁的失败分支（弹窗后退出）无法在本机复现，仅由阈值单测覆盖。
- **你已明确不验收**（2026-12-06）：DPI 100/150/200%、深色模式、读屏。保留为已知未验证项，见 `RISKS.md` §3。
- 实机观察（22:26）：`vivo TWS 3i` 仍被枚举且 `connected`，`BatteryLife` 缺失 → 弹层当时只有一行 `vivo TWS 3i —`，因此未出现「无设备」空态（空态渲染本身已验证正常）。
- `BLOCKED: requires physical device` — 4 款设备（含 AULA F87 Pro 与其 2.4G 接收器）必须在真机上采集身份信息。当前会话未见设备在场的证据；此项不阻塞 M0.1–M0.2。
- 未知：Windows 是否向第三方程序暴露 vivo 私有 RFCOMM 服务（`00000837-d102-11e1-9b23-00025b00a5a5`）——只有真机服务发现才能回答。
- 未知：iQOO TWS 2 是否复用 vivo GAIA Profile。已知协议证据来自其他型号（如 TWS 3e），不能推及目标型号。
- 未知：VALKYRIE M1 接收器是否存在主机侧可读电量接口。
- 未知：AULA F87 Pro 是 Pro 还是 Pro V2；三模下是否暴露标准 HID/系统电量属性；电量是否只在官方驱动页可见。

## 下一步（按序）

1. **鼠标 VALKYRIE M1（2.4G）**：标准路径已排除（无 HID Battery Strength、无系统电量），只剩厂商私有报告。需要你选一种取证方式：
   - A. 装厂商配置软件，我用 USBPcap 观察它查询电量时的 USB 交换（只读观察，不重放写命令）；
   - B. 以管理员身份运行一个只读描述符读取器，先看有没有厂商用途页（`0xFF00` 等）；
   - C. 暂停 2.4G 电量，先用有线/蓝牙模式验证同一套逻辑。
2. 耳机（TWS 3i / iQOO TWS 2）的 GATT 与私有 RFCOMM：暂缓，等鼠标这条线有结论。
3. 视觉项（DPI、深色、读屏）：你已明确不验收，仅在需要时抽查。

## 证据入口

- 环境与工具链：本文件"已完成"表（实测命令见 `RUNBOOK.md` R-01、R-02）。
- 目录与计划结构：`MAP.md`。
- 决策状态：`DECISIONS.md`（方案 ADR 目前是"拟定"，非已确认）。
- 风险与验证缺口：`RISKS.md`。
- 执行命令与当前可用性：`RUNBOOK.md`。

## 推送状态

本地提交按 `AGENTS.md` §7 自动创建，**不自动 push**。当前是否存在未推送提交、最近一次 push 结果，以 `git status -sb` / `git log origin/main..main` 为唯一事实来源，本文件不重复记录。
