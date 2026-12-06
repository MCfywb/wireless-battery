# DEVICE_SUPPORT

第一阶段设备范围与逐型号验证状态的**唯一权威**。`development-plan.md` §1.2 的表格是 2026-10-26 基线（3 款设备），范围以本文件为准。

状态枚举（与 `AGENTS.md` §6.3 一致，逐型号独立评定）：

`unknown` → `candidate` → `captured` → `protocol-verified` → `hardware-verified`

> 当前全部为 `unknown`：没有任何一项来自本机实机采集。品牌相同、协议家族相同都不构成支持声明。

## 1. 设备清单

| 设备 | 类型 | 连接模式（公开资料，待实机核实） | 第一阶段目标读数 | 状态 |
| --- | --- | --- | --- | --- |
| vivo TWS 3i | TWS 耳机 | 经典蓝牙；私有 RFCOMM 通道**未确认** | 左耳 / 右耳 / 充电盒 百分比 + 充电状态 | `candidate` |
| iQOO TWS 2 | TWS 耳机 | 经典蓝牙；私有 RFCOMM 通道**未确认** | 左耳 / 右耳 / 充电盒 百分比 + 充电状态 | `unknown` |
| VALKYRIE M1 | 鼠标 | 2.4GHz 接收器（已确认在 2.4G 模式）+ 蓝牙（若该版本支持）+ 有线/底座 | 整机电量 + 充电状态（按设备实际可报字段） | `candidate` |
| AULA F87 Pro | 机械键盘 | 三模：Type-C 有线 / 2.4G 接收器 / 蓝牙 | 整机电量 + 充电状态（键盘通常只有单一电池仓，不拆部件） | `unknown` |

## 1.1 实测记录（只追加，不改写历史）

| 日期 | 设备 | 观察 | 结论边界 |
| --- | --- | --- | --- |
| 2026-12-06 | vivo TWS 3i | 应用内 `pnp` 源枚举成功；`System.Devices.Aep.IsConnected` 为真；`System.Devices.BatteryLife` 缺失（日志 `vivo TWS 3i\|null\|on`） | 只证明 **P0 设备属性路径**对该机型不返回电量；不证明 GATT 0x180F 或私有 RFCOMM 不可用 |
| 2026-12-06 | iQOO TWS 2 / VALKYRIE M1 / AULA F87 Pro | 未出现在蓝牙枚举结果中 | 未连接或未配对，无任何结论 |
| 2026-12-06 | 蓝牙无线电关闭态 | `bt.radio=Off`，但 `vivo TWS 3i` 的 `Aep.IsConnected` 仍为 True | **AEP 连接态在无线电关闭时不可信**；`pnp` 源已加无线电门禁（关则返回空） |
| 2026-12-06 | VALKYRIE M1（2.4G 模式） | 总线描述 `VK M1s`；`VID_3151&PID_402D`；系统共 57 个 HID 接口，`Battery Strength (0x06:0x20)` 选择器命中 **0** | 2.4G 模式**没有标准 HID 电量**；只能走厂商私有报告或空口分析 |
| 2026-12-06 | 其他 HID 设备 | `VID_3554&PID_FA09` 总线描述 `2.4G Wireless Receiver`；`VID_048D&PID_C992` 为 ITE 键盘控制器 | 尚未归属到具体设备，待确认 |

## 2. AULA F87 Pro 已知与未知

公开资料（京东商品页与 AULA 官网产品页，检索于 2026-12-05；**仅作假设来源，不作为兼容性证据**）：

- 三模连接：Type-C 有线 + 2.4G（随附接收器）+ 蓝牙。
- 供电：内置充电电池，商品页标注 `4000–7999mAh` 区间，包装含充电线与 2.4G 接收器。
- 型号歧义：市面同时存在 **F87 Pro** 与 **F87 Pro V2**（后者电池 10000/12000mAh、支持网页版驱动、双 8000Hz）。**本机是哪一款待核实**，不同型号的 DID/协议可能不同，不能混用。
- 官方驱动形态：V2 描述为网页版驱动（Fn+M 热键唤起），是否显示电量、是否有本地 HID 接口**未核实**。

未知（必须实机确认，不得推测）：

- 三种连接模式下各自的 USB VID/PID（有线与 2.4G 接收器很可能是不同 PID）。
- 是否暴露标准 HID Battery Strength（Usage Page `0x06` / Battery System，或 `0x84` Power Device）。
- Windows 设备属性中是否已有电量（`System.Devices.BatteryLife`）。
- 电量显示方式：键盘本体指示（如 Fn 组合键 / 灯效提示）、驱动页显示、还是完全不对外暴露。
- 切换连接模式后是否产生重复设备实例（同一物理设备出现两个 ID）。

## 3. 每款设备的采集清单（全部未执行）

统一按 `RUNBOOK.md` 的采集条目执行，四款设备都缺同一组基础事实：

1. Windows 设备实例 ID、友好名、连接状态、是否已配对。
2. 蓝牙：服务 UUID 列表（重点看是否有 `0x180F` Battery Service、厂商私有 UUID）。
3. USB：`VID_xxxx&PID_yyyy`、接口/Collection 划分、HID Report Descriptor、Input/Output/Feature 报告长度。
4. 系统是否直接给出电量（设备属性 / 设置页），以及断连后该值是否残留。
5. 读数是否随真实电量变化（需跨状态样本，至少 2 个不同电量点）。

对应条目：`RUNBOOK.md` R-05（蓝牙）、R-06（USB/HID）、R-07（抓包）、R-08（耳机私有通道）。

## 4. 计划中的适配器划分（未实现）

| 插件 ID（候选） | 覆盖 | 说明 |
| --- | --- | --- |
| `bluetooth-windows` | 通用 | 内置：Windows 设备属性 + 标准 BLE GATT Battery Service，覆盖任何系统已暴露电量的设备 |
| `standard-hid-battery` | 通用 | 内置：标准 HID Battery Strength，覆盖键鼠接收器 |
| `vivo-tws-3i` | vivo TWS 3i | 私有 RFCOMM/GAIA 只读查询；**不得**与 iQOO 共用验证结论 |
| `iqoo-tws-2` | iQOO TWS 2 | 同上，独立 Profile |
| `valkyrie-m1-2p4g` | VALKYRIE M1 | 接收器侧 HID 私有报告 |
| `aula-f87pro` | AULA F87 Pro | 优先走通用 provider；仅当通用路径读不到时才做私有协议，且需先确认具体型号 |

原则：能由通用 provider 读到就不写私有插件；私有插件按"协议 + 传输 + 型号匹配规则"绑定，不按品牌名绑定。

## 5. 更新规则

- 验证状态升级必须附证据：测试日期、Windows 版本、连接模式、原始帧或属性截图（脱敏）、固件版本（如可得）。
- 新增设备在本文件加行，并同步 `PROJECT_INDEX.md` 路由；不要在 `NOW.md` 维护第二份设备清单。
