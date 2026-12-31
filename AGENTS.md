# ProjectMountain 开发 Agent 规范

本规范适用于整个仓库。两名开发者分别使用独立本地工程和 Codex，共同维护 GitHub 仓库。

## 开发前

- 必须阅读本文件、[README](README.md)、[技术基线](Docs/TECH_STACK.md)、[环境验收](Docs/DEVELOPMENT_SETUP.md)、[Git 工作流](Docs/GIT_WORKFLOW.md) 及相关、已获授权访问的设计文档。
- 双方 Codex 每次开始新任务前，必须读取最新的 AGENTS.md、[GDD](Docs/Design/GDD.md)、[TDD](Docs/Design/TDD.md)、[决策记录](Docs/Management/DECISION_LOG.md) 和 [项目状态](Docs/Management/PROJECT_STATUS.md)。先核实自己的分支及文档版本；缺失或存在差异时协调同步。
- 已确认的设计决策须及时更新对应文档和决策记录，记录版本、更新时间及变更。AI 建议或未讨论机制不得标记为正式决定；各开发者的验收状态须依据其本人实际报告更新。
- 确认任务范围、Git 分支和工作区状态。发现其他开发者的修改或冲突时，保留现场并协调处理。
- 禁止擅自改变已确定的产品定位或决定未确定的游戏设计。
- 禁止擅自修改超出当前任务范围的模块。

## Unity 与安全

- 优先使用官方 Unity CLI、MCP 和 Skills。
- 执行 Editor 操作前，使用 unity pipeline editors --json 和 unity command editor status 核对目标工程路径及状态。使用 MCP 时也要确认连接的是当前开发者的本地工程。
- 活动场景、Hierarchy、GameObject、Console 和 Editor 状态必须通过实时接口查询。
- 禁止硬编码个人绝对路径、账号、凭证、端口及进程 PID，使用当前工程目录或动态发现机制。
- 禁止未经批准修改 Unity 版本、第三方依赖及其锁定版本。
- 遵守沙箱和安全审批机制。遇到权限限制时，为必要操作申请权限，禁止擅自关闭沙箱或修改安全配置。
- 两名开发者分别完成环境验收，一人的结果不能代替另一人。

## 资源与公开仓库

- 使用 Force Text 和 Visible Meta Files，保留 Unity Meta 文件和资源 GUID。移动资源时保留对应 Meta。
- 禁止提交 Library、Temp、Logs、UserSettings 等生成目录及机器专属配置。
- Unity 自动生成的 .agents/skills/unity-pipeline/ 暂不提交，通过官方工具重新生成。项目自编 Skills 可以纳入版本管理。
- 仓库为 Public，未经授权不得写入未公开的世界观、策划内容、个人信息或访问凭证。

## Git 协作

- 所有功能开发使用独立分支，禁止直接在 main 上开发。
- 创建分支前确认工作区安全及远端基线状态。
- 禁止擅自覆盖其他开发者的修改。遇到冲突先协调。
- Commit、Push、PR 合并均须明确授权。创建或更新对外 PR 前也须获得授权。
- 禁止强制推送及未经授权的破坏性 Git 操作。
- 提交前审查 Diff、Meta 配对、依赖版本、忽略规则及公开内容。

## 验证与交付

- 涉及代码修改的任务应进行必要的编译和相关测试，按影响范围执行 Play Mode 测试。
- 使用实时 Console 和 Editor 状态核对结果。如无法执行测试，必须报告原因、影响和未验证事项。
- 开发任务结束时必须报告当前分支、变更文件、验证结果、风险及未完成事项，并说明等待人工授权的 Git 操作。
