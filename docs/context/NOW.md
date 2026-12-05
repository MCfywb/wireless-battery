# NOW

当前状态唯一权威。更新日期：2026-12-06。旧状态被替代时直接修订本文件，不追加矛盾快照；有价值的旧过程归档到 `history/`。

## 当前目标

1. 建立可接续的项目文档底座（本次完成）。
2. 进入开发方案 Phase 0：硬件侦察与技术探针，先确认 4 款设备（含 AULA F87 Pro 键盘）真实可访问的读取路径，再写产品代码。

依据：`development-plan.md` §14 Phase 0、§15 里程碑（P0 优先）、文末"最终建议"。

## 已完成（有证据）

| 事项 | 证据 | 日期 |
| --- | --- | --- |
| 文档体系建立 | 本仓库根目录 `AGENTS.md`、`PROJECT_INDEX.md` 与 `docs/context/*` | 2026-12-06 |
| 两份源文档入库 | `docs/context/development-plan.md`、`docs/context/feasibility-report.md`（内容未改动） | 2026-12-06 |
| 仓库基线确认 | 分支 `main`，远程 `origin` = github.com/MCfywb/wireless-battery，此前的提交为 `ebb24b1 chore: 初始化仓库（干净起点）`；建立文档前工作区无代码 | 2026-12-06 |
| 工具链核对 | `dotnet --list-sdks` → `11.0.100`；运行时含 `Microsoft.NETCore.App 11.0.0` 与 `Microsoft.WindowsDesktop.App 11.0.0`；Windows `10.0.26300` | 2026-12-06 |
| 目标框架约束落地 | 根级 `global.json`（SDK `11.0.100`）、`Directory.Build.props`（`net11.0-windows`、x64）、`.gitignore`；仓库根 `dotnet --version` 返回 `11.0.100` | 2026-12-06 |
| 命名与设备范围确定 | 项目名 `BatteryMonitor`（纳入参考项目同名区分约定）；设备范围扩至 4 款，新增 AULA F87 Pro；见 `DECISIONS.md` D-010、D-011 与 `DEVICE_SUPPORT.md` | 2026-12-06 |
| 首次推送完成 | `5beb091` 已推送到 `origin/main`（经本地代理），其后改动尚未推送 | 2026-12-06 |

## 未开始（无任何证据，勿当作已完成）

- 解决方案与任何 `.csproj`：不存在（仅根级构建约束就位，尚无项目继承它）。
- 托盘应用、统一电量模型、插件宿主：未实现。
- 4 款设备的蓝牙服务 UUID / USB VID/PID / HID descriptor：未采集（键盘三模各自身份也未知）。
- vivo TWS 3i、iQOO TWS 2 的私有通道握手与电量查询：未尝试。
- AULA F87 Pro 的具体型号（Pro / Pro V2）与电量暴露方式：未核实。
- 任何构建、单元测试、实机测试：从未运行。

## 阻塞与未知

- `BLOCKED: requires physical device` — 4 款设备（含 AULA F87 Pro 与其 2.4G 接收器）必须在真机上采集身份信息。当前会话未见设备在场的证据。
- 未知：Windows 是否向第三方程序暴露 vivo 私有 RFCOMM 服务（`00000837-d102-11e1-9b23-00025b00a5a5`）——只有真机服务发现才能回答。
- 未知：iQOO TWS 2 是否复用 vivo GAIA Profile。已知协议证据来自其他型号（如 TWS 3e），不能推及目标型号。
- 未知：VALKYRIE M1 接收器是否存在主机侧可读电量接口。
- 未知：AULA F87 Pro 是 Pro 还是 Pro V2；三模下是否暴露标准 HID/系统电量属性；电量是否只在官方驱动页可见。

## 下一步（按序，未执行）

1. Phase 0 基建：创建解决方案与 `src/` 骨架（`global.json` 已将 SDK 锁到 11.0.100），验证 Release 构建。
2. 编写 `DeviceInventory` 只读小工具：枚举蓝牙已配对设备、服务 UUID、USB VID/PID、HID 接口与报告长度。
3. 对 vivo TWS 3i 做服务发现与最小只读握手 spike；对 iQOO TWS 2 **独立**重复一遍，不共享结论。
4. 采集 VALKYRIE M1 接收器实机标识，先查标准 HID Battery Strength 与 Windows 设备属性。
5. 按 `RUNBOOK.md` R-11 采集 AULA F87 Pro 三模身份，确认型号；能走标准 HID/系统属性则不写私有插件。
6. 把上述结果写入 `DEVICE_SUPPORT.md` 的状态列（该文件已是设备范围权威，无需另建设备矩阵）。

## 证据入口

- 环境与工具链：本文件"已完成"表（实测命令见 `RUNBOOK.md` R-01、R-02）。
- 目录与计划结构：`MAP.md`。
- 决策状态：`DECISIONS.md`（方案 ADR 目前是"拟定"，非已确认）。
- 风险与验证缺口：`RISKS.md`。
- 执行命令与当前可用性：`RUNBOOK.md`。

## 推送状态

本地提交按 `AGENTS.md` §7 自动创建，**不自动 push**。当前是否存在未推送提交、最近一次 push 结果，以 `git status -sb` / `git log origin/main..main` 为唯一事实来源，本文件不重复记录。
