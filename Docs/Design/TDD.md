# ProjectMountain — Technical Design Document V0.1

> 项目文档 · SYNC-001 · 版本 V0.1 · 更新日期 2026-12-31
> 决策状态：见各节。此版本按项目负责人最终授权发布至 Public 仓库；双方仍需审核确认。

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

## 2. TDD-003：HD-2D 渲染与摄像机（待决策）

当前确认二维角色与三维环境结合，但渲染实现和摄像机方案未最终确定。

候选视角：

- 固定斜俯视角。
- 等距或近等距视角。
- 可旋转斜俯视角。
- 自适应混合视角。

投影待选：透视投影、正交投影，或经过技术原型对比后决定。

**AI 建议（仅供审核）**：授权后用同一组临时场景与角色测试不同候选方案，比较角色可读性、遮挡、相机与动作表现、像素/视觉稳定性及性能，再由两名创作者确定视角和投影。本次不选择候选项、不制作原型、不提前设定推荐结论。

## 3. 其余技术决策

TDD-004 至 TDD-015 未正式完成，保持原编号待认领。尚未明确题目、方案、优先级与验收要求，不自行补全。

完整游戏系统的技术实现须与 [GDD.md](GDD.md) 的 MVP 范围共同确认。工具选型与高级 AI 能力也尚待验证。

## 4. 工程技术基线与核对

| 组件 | 记录基线 | 本次核对 |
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

## 5. 工程约束

遵循仓库 AGENTS.md、Docs/TECH_STACK.md、Docs/DEVELOPMENT_SETUP.md 与 Docs/GIT_WORKFLOW.md。文档分支、工程分支及验收记录见 [PROJECT_STATUS.md](../Management/PROJECT_STATUS.md)。

真实 Editor 状态通过官方 CLI/MCP 查询，执行前确认目标工程。保留 Meta/GUID、分支隔离、沙箱和人工审核。工具链选择尚未完成，不能由 AI 自动扩展安全权限、成本或工程依赖。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| V0.1 | 2026-12-31 | 记录 TDD-001、002 及 TDD-003 未决状态，整理版本核对结果。 |
