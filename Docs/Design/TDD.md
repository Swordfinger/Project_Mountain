# ProjectMountain — Technical Design Document V0.2

> 项目文档 · SYNC-002 · 版本 V0.2 · 更新日期 2026-12-31
> 决策状态：TDD-001 至 TDD-006 已获开发者 A 明确设计选择；B 的确认仍待实际反馈。技术实现及验收尚待执行。

## 1. 已确认技术方向

### TDD-001：混合式模块化数据驱动架构

采用以下组合：

- MonoBehaviour。
- 纯 C# 核心逻辑。
- ScriptableObject 静态配置。
- 独立运行时数据。
- Interface。
- 模块化设计。
- 必要的事件机制。
- 状态机。
- Assembly Definition。
- 自动化测试。

不提前引入不必要的第三方框架或过度复杂的底层架构。具体模块职责、程序集边界、依赖方向、数据生命周期、测试结构及具体实现尚待后续正式设计。

### TDD-002：混合模块化目录

计划目录：

~~~text
Assets/
  _Project/
    Core/
    Bootstrap/
    Gameplay/
    World/
    Presentation/
    Infrastructure/
    Content/
    Shared/
    Scenes/
    Editor/
    Tests/
  ThirdParty/
~~~

按实际开发需求逐步创建目录与程序集。此目录规划尚未执行，本次不创建任何 Unity 工程目录。

## 2. TDD-003：HD-2D 渲染与摄像机

**A 已确认 D + P3**（SYNC-002）。D 为自适应混合视角，P3 为通过技术原型比较 Perspective 与 Orthographic 后决定正式投影方式。B 的确认待反馈。

### 建议运行模式（待验证）

- Exploration Camera：探索镜头。
- Combat Camera：战斗镜头。
- Narrative Camera：剧情镜头。
- Boss Camera：首领战镜头。

### 建议技术原型要求（尚未执行）

1. 使用相同角色、地形、建筑、灯光和测试动作。
2. 分别验证 Perspective 与 Orthographic，尽可能匹配玩家附近的可视范围。
3. 对比角色清晰度、像素稳定性、战斗可读性、建筑遮挡、镜头平滑度及性能。
4. 对比 AI 生成美术资源的适配程度和场景生产成本。
5. 输出截图、条件允许时的录像、性能数据与测试报告。
6. 双方创作者依据实际结果决定最终投影方式。

当前未执行摄像机技术原型。具体 Camera 参数、镜头切换实现、默认投影方式均待决策。

## 3. TDD-004：玩家控制与 Input System

**A 已确认 D + M3 + I2**（SYNC-002）。D 为模块化混合角色控制；M3 为 360° 连续移动、独立瞄准及八方向 Sprite 动画；I2 为键盘鼠标、手柄及自定义按键支持。B 的确认待反馈。

### 初始技术方向

- 使用 CharacterController 作为玩家运动组件；场景中的物理交互对象可以使用 Rigidbody。
- 模块化接口管理移动、冲刺、击退及技能位移。
- 使用 Unity Input System，使输入设备与实际角色行为解耦。
- 独立管理运动方向、攻击方向和 Sprite 表现方向。
- 支持程序化输入及自动化行为测试。
- 角色状态机协调玩家行为。

默认键位、移动速度、加速度、闪避数值、瞄准辅助及状态优先级尚未确定。上述技术方向尚未实施或验收。

## 4. TDD-005：战斗系统与伤害计算

**A 已确认 D + H4 + S3**（SYNC-002）。D 为模块化数据驱动战斗架构；H4 为混合命中检测；S3 为分阶段伤害管线与可组合效果系统。B 的确认待反馈。

### 命中检测方向

- Hitbox / Hurtbox。
- Raycast / Shape Cast。
- Projectile。
- 范围空间查询。

### 建议统一攻击处理流程（待验证）

1. Attack Request。
2. Validation。
3. Attack Execution。
4. Hit Detection。
5. Damage Resolution。
6. Effect Application。
7. Combat Events。
8. Presentation。

攻击、伤害及效果规则尽可能支持纯 C# 测试，与 Unity 物理及视觉表现适配层分离。通过配置组合经验证的效果组件，减少武器、敌人及技能的重复实现。

具体伤害公式、属性缩放系数、暴击倍率、抗性公式、效果种类及命中判定细节尚未确定。MVP 仅实现实际需要的攻击类型及效果组件。战斗架构、伤害流程及命中检测尚未实施或验收。

## 5. TDD-006：装备、属性与技能

**A 已确认 D + P3 + S3**（SYNC-002）。D 为混合模块化装备架构；P3 为分层属性计算系统；S3 为通用可组合能力系统。B 的确认待反馈。

### 装备系统方向

- 固定属性、可选随机词条。
- 主动技能、被动能力、条件触发能力。
- 装备强化、熟练度及特殊装备机制。

### 属性系统方向

- 基础属性、来源明确的属性修正器。
- 分层计算与派生属性。
- 属性变化通知及正确移除已失效的属性修正。

### 技能与能力系统方向

- 装备授予能力、技能树解锁能力、熟练度解锁能力。
- 特殊传承及剧情解锁。
- 能力授予、移除、验证、激活及冷却。
- 复用 TDD-005 战斗与效果管线。

采用轻量级 Unity 能力系统，不默认引入第三方大型框架。角色保持无固定职业，以装备构筑为核心。

具体装备栏位、随机词条概率、属性名称、属性公式、技能树结构、装备及能力内容尚未确定。上述技术方向尚未实施或验收。

## 6. 其余技术决策

TDD-007 至 TDD-015 保持待决策，不自行补全题目、方案、优先级与验收要求。SYNC-002 仅同步文档，等待审核后继续 TDD-007。

完整游戏系统的技术实现须与 [GDD.md](GDD.md) 的 MVP 范围共同确认。工具选型与高级 AI 能力也尚待验证。

## 7. 工程技术基线与核对（SYNC-001 记录）

| 组件 | 记录基线 | SYNC-001 核对 |
| --- | --- | --- |
| Unity Editor | 6000.7.1f1 | 项目版本文件及 MCP 实时返回一致 |
| URP | 17.7.0 | manifest 一致 |
| Input System | 6.7.0 | manifest 一致 |
| Unity Pipeline | 1.2.0 | manifest 与 CLI 实时发现一致 |
| Unity CLI | 1.4.0 | 实际版本输出一致 |
| Unity Agent Plugin | 0.1.12-beta | 此前验收记录；本次未重新读取版本 |
| Codex CLI | 0.180.0（此前记录） | 实际输出 0.180.0-alpha.5.1，记录差异，未调整 |
| Git LFS | 3.6.1 | 实际版本输出一致 |
| Asset Serialization | Force Text | EditorSettings 序列化模式为 2 |
| Version Control | Visible Meta Files | 项目配置一致 |
| GitHub 仓库 | Swordfinger/Project_Mountain | 实际为 Public |

开发者 B 必须独立核对其自身版本与环境。版本或依赖变更需明确授权，本次不调整。

## 8. 工程约束

遵循仓库 AGENTS.md、Docs/TECH_STACK.md、Docs/DEVELOPMENT_SETUP.md 与 Docs/GIT_WORKFLOW.md。文档分支、工程分支及验收记录见 [PROJECT_STATUS.md](../Management/PROJECT_STATUS.md)。

真实 Editor 状态通过官方 CLI/MCP 查询，执行前确认目标工程。保留 Meta/GUID、分支隔离、沙箱和人工审核。工具链选择尚未完成，不能由 AI 自动扩展安全权限、成本或工程依赖。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| V0.1 | 2026-12-31 | 记录 TDD-001、002 及 TDD-003 未决状态，整理版本核对结果。 |
| V0.2 | 2026-12-31 | SYNC-002 记录 A 确认的 TDD-003 至 TDD-006、建议方案及待验证要求；B 确认、最终投影和 TDD-007 至 TDD-015 待完成。 |
