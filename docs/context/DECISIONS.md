# DECISIONS

已确认决策与拟定方案的唯一记录。涉及相关选择时读本文件；决策被推翻或替代时直接修订，并在 `history/` 保留必要旧版本。

状态口径：
- `已确认`：项目所有者明确同意，或本次文档整理中为治理结构所做并明示可被推翻的约定。
- `拟定`：来自开发方案的 ADR，未被所有者逐条确认，**不能当作定论**；实施前先确认。
- `已替代`：被新决策取代，保留 ID 与指向。

## 已确认（D-001–D-012：文档治理、命名、框架、范围）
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
- 修订：目标框架的平台版本号已按 D-021 改为 `net11.0-windows10.0.26100.0`。
- 来源：用户指令（2026-12-06），落地方式由用户在"只加构建约束 / 建解决方案骨架 / 只改文档"中选定第一项。
- 状态：`已确认`。

### D-010 项目名定为 BatteryMonitor

- 决策：解决方案名、根命名空间、配置目录统一使用 `BatteryMonitor`（如 `BatteryMonitor.sln`、`BatteryMonitor.App`、`%LocalAppData%/BatteryMonitor/`）。
- 理由：用户指定。短、与领域一致，替代方案中临时使用的 `PeripheralBatteryMonitor`。
- 已知副作用：调研文档中的参考项目 `JKWTCN/BatteryMonitor`（Qt/C++ 上游）与本地项目同名。约定：正文中"本项目 BatteryMonitor"指本仓库，"上游 BatteryMonitor / [R1]"指该开源项目；引用来源时始终带仓库归属。
- 范围：`development-plan.md` §3.3、§5.2 仍写 `PeripheralBatteryMonitor`，按本决策理解为 `BatteryMonitor`；实际目录以 `MAP.md` 为准。
- 来源：用户指令（2026-12-06）。
- 实施附注：SDK 11 的 `dotnet new sln` 默认生成 `.slnx`，实测 `dotnet sln add` 后项目未写入；已改用经典 `.sln`（`-f sln`）。`.slnx` 不需要。
- 状态：`已确认`。

### D-011 第一阶段设备范围增加 AULA F87 Pro 键盘

- 决策：设备范围由 3 款扩为 4 款，新增 AULA F87 Pro 机械键盘；其读数目标为整机电量与充电状态（不拆部件）。设备清单、公开资料与待采集项统一记录在 `docs/context/DEVICE_SUPPORT.md`，该文件为范围权威。
- 理由：用户要求纳入自有设备；键盘与鼠标共用"标准 HID Battery Strength 优先"的读取路径，复用现有 provider 分层，不需要新架构。
- 待确认：本机是 **F87 Pro** 还是 **F87 Pro V2**（电池与驱动形态不同，DID/协议可能不同）；三模各自的 VID/PID；是否暴露标准 HID 电池页面。
- 来源：用户指令（2026-12-06）；公开规格来自京东商品页与 AULA 官网（检索 2026-12-05），仅作假设，不作兼容性证据。
- 状态：`已确认`（范围）；具体型号与协议细节 `待核实`。

### D-012 界面文案纪律：不写口号、引导、解释

- 决策：界面默认不出现标语、操作引导、功能解释、次要标签。只允许三类文本：数值（`72%`、`3 分钟前`）、状态事实词（`未连接`、`无设备`）、无障碍名（不可见）。任何页面若离开说明文案就读不懂，**改布局**而不是补文案。
- 理由：用户明确要求按"苹果备忘录式"的干净标准推进。
- 范围：所有可见 UI——托盘提示、设备列表、设置页、错误呈现、空状态。
- 判定法：删掉这句，用户是否会做错事？不会即删。
- 来源：用户指令（2026-12-06）；已作为硬约束写入 `AGENTS.md` §6.9。
- 状态：`已确认`。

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

## 已确认（D-013–D-021：Phase 0 简化与框架修订）
来源：用户于 2026-12-06 对 `KICKOFF_PLAN.md` §6 三项一次性同意（3 项目架构 / 界面不显示时间与来源 / 托盘不显示数字），等同确认下表全部条目。实施进度见 `NOW.md`。

| ID | 决定 | 用户体验 | 开发者体验 | 智能体体验 |
| --- | --- | --- | --- | --- |
| D-013 | 项目从 6 个减到 3 个（App/Core/Providers），`PluginHost`/`PluginSdk`/`Diagnostics` 延后到"标准路径读不到"时再建 | 少一个后台进程，启动更快、崩溃面更小 | 目录浅、一次构建 3 个项目、不必先懂 IPC 与 manifest | 定位代码一步到位；生成新 source 只需实现一个方法，不必同时写宿主协议 |
| D-014 | 主界面 = 单一 320px 设备列表弹层；无标题/页脚/导航；托盘图标不显示数字 | 打开即见数，零层级；小图标上数字本就不可读 | 一个 `Form` + 自绘行，不需要导航框架与 DataGrid | UI 状态空间小，截图断言稳定；不必处理页面路由 |
| D-015 | 行内只有"名称 + 值"；过期用透明度（0.55）；界面不显示时间与来源 | 扫一眼就得到数字，没有解释性噪声 | 渲染无格式化分支、无本地化字符串 | 快照比对不因时间格式漂移而失败 |
| D-016 | 未知/断连显示 `—`；错误不组成句子，详情只进日志 | 不会把"没读到"误读成 0%，也不会被错误长句干扰 | 单一 `null` 语义贯穿模型、合并、渲染 | 可机械断言"界面不出现伪造电量" |
| D-017 | 契约只有 `ReadAsync` 返回列表；Provider 不向 UI 抛异常 | 一个源失败不影响其它行显示 | 新增一个源 = 一个类 ≈ 30 行，无生命周期/能力协商 | 模板固定，生成即编译；无需理解调度细节 |
| D-018 | 不用 DI 容器/MVVM/ORM/第三方 UI 库；设置单页 ≤6 项、即时生效无保存 | 没有"保存/取消"的心理负担 | 新人不读框架文档就能改；构造关系肉眼可见 | 无需维护容器注册表；改动点局部化 |
| D-019 | 删可见文案的前提：每行有 `AccessibleName`，键盘全可达 | 键盘与读屏用户仍能拿到完整语义 | 每行一处赋值，成本极低 | 语义字段可被断言，删文案的合规性可自动检查 |
| D-020 | 不做"关于/帮助/检查更新/插件入口/onboarding/确认框" | 菜单只有 4 项，无死路 | 少 6 个页面与 6 套文案 | 路由表短，不会误入空页面 |

### D-021 目标框架加入 Windows 平台版本（D-009 修订）

- 决策：`TargetFramework` 由 `net11.0-windows` 改为 `net11.0-windows10.0.26100.0`，其余（x64、可空引用、`global.json` 锁 SDK）不变。
- 理由：读 `System.Devices.BatteryLife` 必须走 WinRT（`Windows.Devices.Enumeration`），纯 `net11.0-windows` 不含 WinRT 投影；不改则只能改走 SetupAPI P/Invoke，代码量更大且需自造属性键常量。
- 证据：`Microsoft.Windows.SDK.NET.Ref 10.0.26100.87` 已在本地 NuGet 缓存；改造后 4 个项目 Release 构建 0 警告 0 错误，测试 24 项全绿。
- 范围：全仓库所有项目；代价是目标机器最低 Windows 版本被抬高到 10.0.26100 平台（本机 `10.0.26300` 满足），若将来要支持更低版本需回到 SetupAPI 方案。
- 来源：M0.3 实施必需（2026-12-06），非用户指令。
- 状态：`已追认`（用户于 2026-12-06 决定保留该框架并进一步锁定平台下限，见 D-022）。

### D-022 平台下限锁定 Windows 11 24H2（10.0.26100）

- 决策：项目**只在 Windows 11 24H2（内部版本 26100）及以上运行**，放弃 Windows 10。约束在四处统一落实：
  1. **构建属性**（`Directory.Build.props`）：`TargetFramework=net11.0-windows10.0.26100.0`；`TargetPlatformMinVersion=10.0.26100.0`（`SupportedOSPlatformVersion` 由其派生，不重复声明）；`WindowsSdkPackageVersion=10.0.26100.87` 钉住 WinRT 投影包。
  2. **项目文件**：`BatteryMonitor.App` 引用 `app.manifest`，声明 `supportedOS`（Windows 10/11 家族 GUID）与 `maxversiontested 10.0.26100.0`。
  3. **依赖声明**：WinRT 投影版本固定，不再随 SDK 补丁浮动。
  4. **运行时检查**：`Program.Main` 以 `OperatingSystem.IsWindowsVersionAtLeast(10, 0, 26100)` 拦截；不满足则显示所需版本与当前版本后退出，不创建托盘、不写日志。
- 理由：用户明确要求只支持 Windows 11 24H2 及以上。
- 证据（2026-12-06 实测）：`-getProperty` 返回 `TargetFramework=net11.0-windows10.0.26100.0`、`TargetPlatformMinVersion=10.0.26100.0`、`SupportedOSPlatformVersion=10.0.26100.0`、`WindowsSdkPackageVersion=10.0.26100.87`；Release 构建 0 警告 0 错误；测试 32 项通过（含边界 26100 / 26101 / 26300 与 26099 / 22631 / 19045）。
- 影响：`feasibility-report.md`、`development-plan.md` 中"Windows 10 / 11"的兼容表述失效，以本决策为准；将来若误用高于 26100 的 API 会触发 CA1416，必须显式处理。
- 未验证：门禁的**失败分支**（低于 26100 时弹窗并退出）无法在本机复现，仅由阈值单测覆盖。
- 来源：用户指令（2026-12-06）。
- 状态：`已确认`。

## 记录纪律

- 新决策用递增 ID；替代旧决策时保留旧 ID 并标 `已替代 → D-xxx`。
- "建议"不写入本节。风险缓解措施放 `RISKS.md`，实施进度放 `NOW.md`。
