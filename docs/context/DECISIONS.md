# DECISIONS

已确认决策与拟定方案的唯一记录。涉及相关选择时读本文件；决策被推翻或替代时直接修订，并在 `history/` 保留必要旧版本。

状态口径：
- `已确认`：项目所有者明确同意，或本次文档整理中为治理结构所做并明示可被推翻的约定。
- `拟定`：来自开发方案的 ADR，未被所有者逐条确认，**不能当作定论**；实施前先确认。
- `已替代`：被新决策取代，保留 ID 与指向。

## 已确认

### D-001 文档结构：根目录规则+索引，专题在 docs/context/

- 决策：`AGENTS.md`、`PROJECT_INDEX.md` 置于仓库根；`NOW/MAP/RUNBOOK/DECISIONS/RISKS` 与归档索引置于 `docs/context/`；用户提供的两份源文档复制为 `docs/context/development-plan.md` 与 `docs/context/feasibility-report.md`，内容不改动。
- 理由：入口固定、专题集中，避免在每个子目录重复放规则文件；复制入库使项目自包含，不依赖仓库外的临时路径。
- 范围：仅文档组织，不约束代码目录。
- 来源：本次文档整理（2026-12-06）。可由所有者推翻，推翻时同步改 `PROJECT_INDEX.md` 路由。
- 状态：`已确认`。

### D-002 当前状态由 NOW.md 唯一承载，暂不启用 docs/STATUS.md

- 决策：`docs/context/NOW.md` 是"做到哪、卡在哪、下一步"的唯一权威。开发方案 §19 给出的 `docs/STATUS.md` 模板暂不创建，避免两份状态记录互相矛盾。
- 理由：遵守"每类事实一个权威来源"。若将来确实需要对外状态页，应迁移内容并删除 `NOW.md` 对应段落，而不是并存。
- 来源：本次文档整理（2026-12-06）；与 `development-plan.md` §19 的模板存在差异，属有意取舍。
- 状态：`已确认`。

### D-009 目标框架锁定 .NET 11（net11.0-windows / SDK 11.0.100）

- 决策：在仓库根建立构建约束，所有项目默认继承：`global.json` 锁定 SDK `11.0.100`（`rollForward: latestFeature`、不允许预览版）；`Directory.Build.props` 设 `TargetFramework=net11.0-windows`、`Platforms/PlatformTarget=x64`、`RuntimeIdentifiers=win-x64`、`Nullable=enable`、`ImplicitUsings=enable`。本期**不创建**任何 `.csproj` 或解决方案。
- 理由：仓库此前无项目文件，"升级"没有对象可改；把框架约束前移到仓库级，Phase 0 建项目时自动继承，避免各项目手写 `TargetFramework` 漂移。
- 范围：所有未来项目。单个项目可在自己的 `.csproj` 覆盖（例如测试项目、非 Windows 项目）。
- 证据：仓库根执行 `dotnet --version` → `11.0.100`（2026-12-06），`global.json` 被识别；SDK 与 `Microsoft.WindowsDesktop.App 11.0.0` 均存在。
- 来源：用户指令（2026-12-06），落地方式由用户在"只加构建约束 / 建解决方案骨架 / 只改文档"中选定第一项。
- 状态：`已确认`。

### D-010 项目名定为 BatteryMonitor

- 决策：解决方案名、根命名空间、配置目录统一使用 `BatteryMonitor`（如 `BatteryMonitor.sln`、`BatteryMonitor.App`、`%LocalAppData%/BatteryMonitor/`）。
- 理由：用户指定。短、与领域一致，替代方案中临时使用的 `PeripheralBatteryMonitor`。
- 已知副作用：调研文档中的参考项目 `JKWTCN/BatteryMonitor`（Qt/C++ 上游）与本地项目同名。约定：正文中"本项目 BatteryMonitor"指本仓库，"上游 BatteryMonitor / [R1]"指该开源项目；引用来源时始终带仓库归属。
- 范围：`development-plan.md` §3.3、§5.2 仍写 `PeripheralBatteryMonitor`，按本决策理解为 `BatteryMonitor`；实际目录以 `MAP.md` 为准。
- 来源：用户指令（2026-12-06）。
- 状态：`已确认`。

### D-011 第一阶段设备范围增加 AULA F87 Pro 键盘

- 决策：设备范围由 3 款扩为 4 款，新增 AULA F87 Pro 机械键盘；其读数目标为整机电量与充电状态（不拆部件）。设备清单、公开资料与待采集项统一记录在 `docs/context/DEVICE_SUPPORT.md`，该文件为范围权威。
- 理由：用户要求纳入自有设备；键盘与鼠标共用"标准 HID Battery Strength 优先"的读取路径，复用现有 provider 分层，不需要新架构。
- 待确认：本机是 **F87 Pro** 还是 **F87 Pro V2**（电池与驱动形态不同，DID/协议可能不同）；三模各自的 VID/PID；是否暴露标准 HID 电池页面。
- 来源：用户指令（2026-12-06）；公开规格来自京东商品页与 AULA 官网（检索 2026-12-05），仅作假设，不作兼容性证据。
- 状态：`已确认`（范围）；具体型号与协议细节 `待核实`。

## 拟定（来自开发方案，待所有者确认）

以下四条是 `development-plan.md` §2 的 ADR。记录在此便于引用，但状态仍是"拟定"：

| ID | 决策内容 | 依据 | 待确认点 |
| --- | --- | --- | --- |
| D-003 | 采用 C# / .NET 11（STS）/ WinForms `NotifyIcon`，x64 自包含发布 | ADR-001；本机已装 SDK 11.0.100 | 目标框架已由 D-009 确认、命名已由 D-010 确认；仍待确认：WinRT RFCOMM/BLE 在桌面项目中的可用性（未 spike） |
| D-004 | 核心内置"Windows 标准蓝牙/BLE + 标准 HID"读取；型号私有协议走独立插件，每个型号独立 Profile | ADR-002 | 尚无插件实现，分层未落地 |
| D-005 | 插件通过独立 Worker 进程 + stdin/stdout JSON Lines IPC 运行；`AssemblyLoadContext` 不作安全沙箱 | ADR-003 | IPC 超时/熔断阈值未实测 |
| D-006 | 复用开源协议证据而非照搬整套应用；GPL-3.0 代码复制前先做许可决策 | ADR-004 | 尚未确定是否引用任何上游源码，NOTICE 未建立 |

## 拟定（范围类）

| ID | 决策内容 | 依据 | 状态 |
| --- | --- | --- | --- |
| D-007 | 第一阶段只读电量：不做耳机控制面板、不估算百分比、不实现 2.4GHz 空口解调 | `development-plan.md` §1.3 | `拟定` |
| D-008 | 型号验证状态用五级枚举 `unknown / candidate / captured / protocol-verified / hardware-verified`，逐型号评定 | `development-plan.md` §13.4 | `拟定`，但已作为硬约束写入 `AGENTS.md` |

## 记录纪律

- 新决策用递增 ID；替代旧决策时保留旧 ID 并标 `已替代 → D-xxx`。
- "建议"不写入本节。风险缓解措施放 `RISKS.md`，实施进度放 `NOW.md`。
