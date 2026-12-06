# RUNBOOK

操作的唯一权威：步骤、前置条件、验证信号、执行状态。执行对应操作前读本文件。

状态图例：
- `已执行`：本轮实际运行并有输出，注明日期。
- `未执行`：步骤有依据但从未在本仓库运行过。
- `不可用`：前置条件不满足（缺文件/缺工具/缺设备），执行会失败。
- `待核实`：来源不明或版本可能已变，使用前需核对。

重要：本文件的命令是操作说明，**不构成执行授权**；"命令已写好"不等于"执行成功"。

## R-01 核对 .NET 工具链

- 前置：无。
- 命令：`dotnet --list-sdks` / `dotnet --list-runtimes` / `cmd /c ver`
- 验证信号：SDK 含 `11.0.100`；运行时含 `Microsoft.NETCore.App 11.0.0`。
- 状态：`已执行`（2026-12-06）。输出摘要：SDK `11.0.100`；运行时 5.0.17–11.0.0 多版本；Windows `10.0.26300`。

## R-02 仓库级构建约束与解决方案骨架

### R-02a 构建约束（已完成）

- 步骤：根目录建 `global.json`（SDK `11.0.100`，`rollForward: latestFeature`）；建 `Directory.Build.props`（`TargetFramework=net11.0-windows`、`Platforms/PlatformTarget=x64`、`RuntimeIdentifiers=win-x64`、`Nullable`/`ImplicitUsings` 开启）；建 `.gitignore` 排除 `bin/`、`obj/`、`TestResults/` 等。
- 验证信号：仓库根 `dotnet --version` 返回 `11.0.100`，无 "global.json not found / incompatible SDK" 报错。
- 状态：`已执行`（2026-12-06），实测输出 `11.0.100`。
- 局限：仓库尚无 `.csproj`，因此只验证了 SDK 选择逻辑，**未验证任何实际编译**。

### R-02b 创建解决方案与项目（已执行）

- 前置：R-01、R-02a 通过；项目名 `BatteryMonitor`（D-010）。
- 实际做法：`dotnet new sln -n BatteryMonitor -f sln`（SDK 11 默认生成 `.slnx`，改用经典 `.sln`）→ 手写 `BatteryMonitor.App`（`WinExe` + `UseWindowsForms`）与 `BatteryMonitor.Core`（`classlib`）两个 `.csproj`，不写 `TargetFramework` → `dotnet sln add --in-root`。
- 验证信号：`dotnet build -c Release` 成功；产物路径含 `net11.0-windows`。
- 状态：`已执行`（2026-12-06）：2 个项目，构建 0 警告 0 错误。`Providers` 项目按计划在 M0.3 建，当前不存在。

## R-03 Release 构建与测试

- 前置：R-02 完成。
- 命令：`dotnet build BatteryMonitor.sln -c Release`；`dotnet test BatteryMonitor.sln -c Release`
- 验证信号：0 警告 0 错误；测试全绿。
- 状态：`已执行`（2026-12-06）：构建 0 警告 0 错误；测试 **24 通过 / 0 失败**（`ReadingMergerTests` 9 + `ProvidersTests` 15）。NuGet 还原成功，未显式配置代理。
- 注意（2026-12-06 实测）：`dotnet clean` 不会删除**旧目标框架**的产物目录（换 TFM 后残留 `bin/.../net11.0-windows/`），会干扰"干净构建"判断。换框架或需要彻底重编时，直接删除 `src`、`tests` 下的 `bin`、`obj`。
- 注意：bin 里部分 dll 时间戳来自 NuGet 包解压时间（如 `xunit.abstractions.dll`），不能用它判断是否重编译；判断依据是 `BatteryMonitor*.dll` 的时间戳。

## R-04 运行托盘应用

- 前置：已构建，路径 `src/BatteryMonitor.App/bin/x64/Release/net11.0-windows/BatteryMonitor.exe`。
- 命令：直接运行 exe；调试时 `dotnet run --project src/BatteryMonitor.App -c Release`。
- 验证信号：托盘出现图标；左键开合弹层；右键菜单四项；退出后进程消失。
- 状态：`已执行（冒烟，2026-12-06）`：Release 无数据源时首实例存活 3 秒未崩溃、第二实例立即退出（单实例生效）、进程数 1、结束后 0 残留；Debug 构建带 `--demo` 启动存活 5 秒未崩溃、清理后 0 残留。**未做人工视觉验收**（图标外观、弹层布局、三态观感、DPI、读屏）。

## R-05 采集蓝牙设备与服务 UUID

- 前置：目标耳机已与 Windows 配对/连接；只读操作。
- 方式 A（计划）：运行 `DeviceInventory` 诊断工具（未实现）。
- 方式 B（可用替代）：Windows 设置 → 蓝牙和设备 → 设备属性，手工记录名称、连接状态、是否暴露电量；服务 UUID 需第三方工具（如 Bluetooth LE Explorer / 蓝牙服务枚举），`待核实` 具体工具与权限。
- 验证信号：记录到设备名称、实例 ID、服务 UUID 列表、连接状态、采集时间。
- 状态：`不可用`（工具未实现；未连接实机，无法确认设备在场）。
- 2026-12-06 部分观察：应用内 `pnp` 源（AssociationEndpoint 枚举）已能列出已连接蓝牙设备并读到连接状态；`vivo TWS 3i` 的 `BatteryLife` 属性缺失。**服务 UUID 仍未采集**，需专用枚举。
- 注意：`00000837-d102-11e1-9b23-00025b00a5a5` 是 vivo TWS 家族（TWS 3e）的候选 UUID，**不是** TWS 3i/iQOO TWS 2 的已验证事实。

## R-06 采集 VALKYRIE M1 的 USB/HID 身份

- 前置：接收器已插入；USBTreeView（或设备管理器"硬件 ID"）可用。
- 步骤：记录 `VID_xxxx&PID_yyyy`、接口数量、HID Usage Page/Usage、Report Descriptor、Input/Output/Feature 报告长度；检查是否已有标准 Battery Strength。
- 验证信号：形成完整 descriptor 记录与报告长度清单，可复现。
- 状态：`未执行`（工具未安装、设备未确认在场）。

## R-07 USB 侧抓包

- 前置：USBPcap + Wireshark 安装；目标为接收器与主机之间的交换。
- 步骤：只过滤目标设备；在"打开电量页面/刷新"等单一动作前后分段抓取；导出 pcap 并脱敏。
- 验证信号：能对齐动作与报告；样本进入 `testdata/sanitized-packets/`（目录未建）。
- 状态：`未执行`。
- 注意：USB 侧抓到报告 ≠ 看到 2.4GHz 空口；不得据此宣称已解析无线协议。

## R-08 耳机私有通道最小只读探测

- 前置：R-05 完成且发现候选 RFCOMM/GATT 通道；已实现 `IRfcommTransport` 抽象（未实现）。
- 步骤：连接 → 最小握手（候选 `0x0300`）→ 仅发 `0x0207` 查询 → 记录原始帧 → 校验 `0x8207` 响应长度/命令码/百分比范围。
- 验证信号：收到结构合法响应并留脱敏 fixture；无响应时记录具体失败边界（超时/拒绝/通道不存在）。
- 状态：`不可用`（无代码、无实机）。
- 禁止：不得复现降噪、配对、EQ 等写命令。

## R-09 插件安装 / 卸载 / 回滚

- 前置：插件管理 UI 与 manifest 校验实现（未实现）。
- 步骤：导入本地 zip → 显示 manifest 与 SHA-256 → 以禁用状态安装 → 用户显式启用 → 失败可回滚。
- 验证信号：禁用后不再轮询；卸载后 Worker 进程不存在；目录内无越界文件。
- 状态：`不可用`。

## R-10 日志与诊断导出

- 前置：诊断模块实现（未实现）。
- 验证信号：导出包不含 MAC、序列号、用户目录绝对路径；脱敏预览可查看。
- 状态：`不可用`。

## R-11 AULA F87 Pro 三模身份采集

- 前置：键盘在手边、已充电；确认型号是 **F87 Pro** 还是 **F87 Pro V2**（机身/包装/序列号贴纸）。
- 步骤：三种模式各采集一遍，每换一次模式等待 Windows 重新枚举设备 ——
  1. Type-C 有线：记录 VID/PID、接口数量、是否出现独立 HID collection。
  2. 2.4G 接收器：记录接收器 VID/PID（很可能与有线不同）、报告长度、是否有 Battery Strength。
  3. 蓝牙：记录蓝牙设备名、服务 UUID（重点 `0x180F`）、系统是否暴露电量。
- 验证信号：三份记录分别带时间与模式标注；同一物理设备是否出现重复实例、切换后是否残留旧实例写清楚。
- 状态：`未执行`（无实机采集）。
- 禁止：不发送灯光、宏、固件等任何写入命令；官方驱动只用于观察是否会显示电量，不从中反推协议后再写命令。

## R-12 平台约束核对

- 前置：无。
- 命令：`dotnet build src/BatteryMonitor.App/BatteryMonitor.App.csproj -getProperty:TargetFramework -getProperty:TargetPlatformMinVersion -getProperty:SupportedOSPlatformVersion -getProperty:WindowsSdkPackageVersion`
- 期望：`net11.0-windows10.0.26100.0` / `10.0.26100.0` / `10.0.26100.0` / `10.0.26100.87`。
- 状态：`已执行`（2026-12-06），四值全部符合。
- 运行时门禁：低于 26100 时 `Program.Main` 弹提示并退出。**失败分支未实测**（本机为 26300，无法降级验证），阈值逻辑由 `PlatformRequirementTests` 覆盖。

## R-13 只读诊断（蓝牙状态 / 端点 / HID 清单）

- 前置：Debug 构建（`--diagnose` 只在 Debug 存在）。
- 命令：运行 `src/BatteryMonitor.App/bin/x64/Debug/net11.0-windows10.0.26100.0/BatteryMonitor.exe --diagnose`，然后读 `%LocalAppData%/BatteryMonitor/logs/battery-monitor.log`。
- 输出行：`bt.adapter`、`bt.radio`（On/Off）、`bt.aep` 及逐条端点、`hid.batteryUsage`、`hid.all` 及逐条 HID 接口。
- 状态：`已执行`（2026-12-06）。结果：`bt.radio=Off`；`bt.aep=3` 且 TWS 3i 报 `connected=True`（属性不可信）；`hid.batteryUsage=0`、`hid.all=57`。
- 已尝试并失败：用 `IOCTL_HID_GET_REPORT_DESCRIPTOR` 读描述符（`GENERIC_READ` 与零访问两种方式），52 个接口全部失败（`open:2/3/5`、`ioctl:1`）。相关试探代码已删除，不留未验证实现。

## 未执行命令清单（防止误读为已验证）

`dotnet new`、`dotnet build`、`dotnet test`、`dotnet run`、USBTreeView、USBPcap、Wireshark、任何 RFCOMM 连接、任何键盘/鼠标模式切换采集 —— 均**未在本项目执行过**。
