# PROJECT_INDEX

项目定位（一句话）：**BatteryMonitor** —— Windows 托盘外设电量监控程序，优先读取 vivo TWS 3i、iQOO TWS 2、VALKYRIE M1、AULA F87 Pro 的电量，用独立设备插件扩展新硬件；默认只读、绝不伪造读数。

本文件只做路由，不复制专题正文。按任务查表，再去对应文件的对应章节读片段。

## 任务 → 文件或章节

| 任务 / 问题 | 去处 |
| --- | --- |
| 了解项目目标、边界、第一阶段不做什么 | `docs/context/development-plan.md` §1（§1.2 设备表为 2026-10-26 基线，范围以 `DEVICE_SUPPORT.md` 为准；§1.3 非目标） |
| 有哪些设备、某型号验证到什么程度、还要采集什么 | `docs/context/DEVICE_SUPPORT.md`（权威：设备范围 + 验证状态 + 采集清单） |
| AULA F87 Pro 键盘怎么研究、三模差异 | `docs/context/DEVICE_SUPPORT.md` §2、§4；`RUNBOOK.md` R-11 |
| 判断整体可行性、某款设备是否有戏 | `docs/context/feasibility-report.md` §1、§3、§8；口径见文末"证据口径说明" |
| 选开源参考项目、看能否复用代码 | `docs/context/feasibility-report.md` §2（含 §2.1 组合取舍）；`docs/context/development-plan.md` §2 ADR-004 |
| 技术栈 / 选型是否有定论 | `docs/context/DECISIONS.md`（权威）；背景理由见 `development-plan.md` §2 |
| 架构分层、各层该做什么 | `docs/context/development-plan.md` §3.1 图、§3.2 职责表 |
| 目录/项目应怎么切分 | `docs/context/MAP.md`（当前实际 + 计划目录） |
| 改目标框架、SDK 版本、建新项目 | 根目录 `global.json`、`Directory.Build.props`；说明见 `MAP.md` §3、`DECISIONS.md` D-009、`RUNBOOK.md` R-02 |
| 统一电量数据模型、字段语义 | `docs/context/development-plan.md` §4 |
| 插件包结构、manifest、Worker JSONL IPC | `docs/context/development-plan.md` §5；安全与隔离动机见 `feasibility-report.md` §5.4 |
| 托盘菜单、图标行为、设置项 | `docs/context/development-plan.md` §6 |
| Windows 蓝牙 / BLE 标准读取路径与限制 | `docs/context/development-plan.md` §7；优先级表见 `feasibility-report.md` §4.1 |
| vivo TWS 3i / iQOO TWS 2 协议线索与研究步骤 | `docs/context/development-plan.md` §8；协议事实汇总见 `feasibility-report.md` §3.1–3.2 |
| VALKYRIE M1 的 HID / 2.4GHz 研究 | `docs/context/development-plan.md` §9；判断表见 `feasibility-report.md` §3.3 |
| Agent 如何参与逆向、生成插件、审批安装 | `docs/context/development-plan.md` §10；工作流与门禁见 `feasibility-report.md` §6 |
| 轮询节奏、失败分类、资源释放 | `docs/context/development-plan.md` §11 |
| 隐私、日志脱敏、插件 ZIP 安全 | `docs/context/development-plan.md` §12 |
| 测试怎么写、验证状态怎么升 | `docs/context/development-plan.md` §13；验收用例见 `feasibility-report.md` §7.2 |
| 阶段划分、里程碑优先级 | `docs/context/development-plan.md` §14、§15；顺序建议见 `feasibility-report.md` §7.1 |
| "做完"的标准 | `docs/context/development-plan.md` §16 |
| 现在做到哪了、卡在哪、下一步干什么 | `docs/context/NOW.md`（权威） |
| 开工要建什么、先做哪一步、怎么算做完 | `docs/context/KICKOFF_PLAN.md`（§1 目标范围、§2 架构、§3 设计规范、§4 里程碑、§5 验证清单） |
| 界面能写什么字、不能写什么字、尺寸与状态形态 | `docs/context/KICKOFF_PLAN.md` §3；硬规则见 `AGENTS.md` §6.9 |
| 项目分几个、依赖方向、Provider 契约 | `docs/context/KICKOFF_PLAN.md` §2（权威）；原六项目方案见 `development-plan.md` §3 |
| 风险有哪些、当前状态 | `docs/context/RISKS.md`（权威状态）；分析依据见 `development-plan.md` §17、`feasibility-report.md` §7.3 |
| 已定的决定及理由 | `docs/context/DECISIONS.md`（权威） |
| 怎么构建、怎么跑、怎么采集设备信息 | `docs/context/RUNBOOK.md`（权威执行状态） |
| 找旧状态、旧结论 | `docs/context/history/README.md`（先搜索再读） |
| 长期规则、读写纪律 | `AGENTS.md` |

## 文件职责一览

| 文件 | 类型 | 说明 |
| --- | --- | --- |
| `AGENTS.md` | 规则 | 接手必读；读写规则与工程硬约束 |
| `PROJECT_INDEX.md` | 索引 | 本文件 |
| `docs/context/NOW.md` | 当前状态 | 目标 / 进展 / 阻塞 / 下一步 / 证据入口 |
| `docs/context/MAP.md` | 映射 | 目录、工具链版本、部署位置 |
| `docs/context/RUNBOOK.md` | 操作 | 命令、前置条件、验证信号、执行状态 |
| `docs/context/DECISIONS.md` | 决策 | 已确认 + 拟定（标注状态与来源） |
| `docs/context/RISKS.md` | 风险 | 风险、验证缺口、缓解、当前状态 |
| `docs/context/DEVICE_SUPPORT.md` | 范围 | 4 款设备、逐型号验证状态、待采集项、适配器划分 |
| `docs/context/KICKOFF_PLAN.md` | 计划 | Phase 0 分层实施计划与验收清单 |
| `docs/context/development-plan.md` | 计划 | 详细开发方案（属计划，非当前状态） |
| `docs/context/feasibility-report.md` | 调研 | 可行性报告（证据等级口径以此为准） |
| `docs/context/history/README.md` | 归档索引 | 有价值旧过程的入口 |

## 已知缺口（避免误以为文件丢了）

- 开发方案里提到的 `docs/STATUS.md`、`docs/architecture.md`、`docs/plugin-sdk.md`、`docs/device-support-matrix.md`、`docs/protocols/*`、`docs/decisions/ADR-*.md` **尚未创建**。当前状态由 `NOW.md` 承载；设备矩阵职责已由 `DEVICE_SUPPORT.md` 承担；架构说明暂由 `development-plan.md` §3 承载。
- 仓库目前没有 `src/`、`tests/`、`plugins/` 与解决方案文件；计划中的目录见 `MAP.md`。
- 4 款设备的实机标识（蓝牙服务 UUID、USB VID/PID、HID descriptor）**尚无任何采集记录**，标 `待核实`。
