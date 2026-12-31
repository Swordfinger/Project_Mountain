# ProjectMountain — SYNC-002 双人交接

> 项目文档 · SYNC-002 · 版本 V0.2 · 更新日期 2026-12-31
> 决策状态：A 已明确选择 TDD-001 至 TDD-006，B 待实际反馈；技术实现未开始。
>
> 状态：SYNC-002 继续维护共享文档分支；未取得 B 阅读、审核或独立验收的证据。

## 1. 阅读顺序

| 文件 | 阅读目的 |
| --- | --- |
| [PROJECT_VISION.md](../Design/PROJECT_VISION.md) | 长期 IP、首作方向及产品边界 |
| [GDD.md](../Design/GDD.md) | GDD-001 至 GDD-011、完整愿景与 MVP |
| [TDD.md](../Design/TDD.md) | A 已确认的 TDD-001 至 TDD-006，最终投影、实现细节及 TDD-007 至 TDD-015 待决策 |
| [AI_PRODUCTION_PIPELINE.md](../Production/AI_PRODUCTION_PIPELINE.md) | 人类与 AI 职责、已验证能力、工具建设 |
| [DECISION_LOG.md](DECISION_LOG.md) | 逐项决策状态及历史依据 |
| [PROJECT_STATUS.md](PROJECT_STATUS.md) | 实际 Git、PR 与独立环境验收记录 |
| TEAM_HANDOFF.md | 本交接清单 |

七份文件按固定路径纳入 Git，保持相对链接及文档版本、更新日期、决策状态和变更记录。现有 GDD V0.1 原文件未找到，V0.2 依据本次创作者指令重建。若 B 持有原文件，请双方核对历史差异后再批准更新。

## 2. 需要 B 与 A 确认的内容

- 首作前传倾向及单主角范围；名称、老者与使者的身份关系仍未确定。
- GDD-001 至 GDD-011 机制摘要是否准确保留双方已作决定。
- MVP 暂定规模是否符合前传剧情方向，完整愿景与最小实现范围需分开审议。
- TDD-001、TDD-002 已获 A 确认的架构与目录方向。
- TDD-003 D + P3 为自适应混合视角，双投影原型比较后决定正式投影，四种运行模式是建议；目前未执行原型。
- TDD-004 D + M3 + I2 为模块化混合角色控制、360° 连续移动、独立瞄准、八方向 Sprite 动画以及键鼠、手柄和自定义按键。
- TDD-005 D + H4 + S3 为模块化数据驱动战斗、混合命中检测、分阶段伤害和可组合效果。
- TDD-006 D + P3 + S3 为混合模块化装备、分层属性计算、通用可组合能力系统。
- B 对上述技术选择的实际确认；默认 Camera 参数及投影、角色数值、战斗公式、装备和技能具体内容均未确定，TDD-007 至 TDD-015 保持待决策。
- AI-first 实施职责、权限、成本、质量审核和安全约束。
- 双方各自的工具版本及独立验收记录，尤其 B 的验收证据。

## 3. B 的工程验收和 Git 同步

工程与获授权的设计文档通过同一个 Public GitHub 仓库协作。B 应在自己的本地工程按 [环境验收](../DEVELOPMENT_SETUP.md) 完成独立验收。

- 查看 PR #1，审阅 INFRA-001 工程规范文件，记录实际审核结论。合并须获明确授权。
- 在自己安全的独立工程或临时仓库内验证测试分支 test/git-lfs-roundtrip，当前测试 Commit 为 0007240c093771db5d12131d77e6f283ff9e00ac。测试文件为 Tests/LFS/roundtrip-silence.wav，预期 1048576 字节及 SHA-256 3fee593c09bb667e4efc19ac02ea43c5770ede310e70c0eaa0bd4eecfe33d1d5。
- 自己实际验证 Unity CLI/MCP/Plugin/Skills、编译及 Play Mode，记录本人结果，并验证 LFS 实际上传、下载和 GitHub 读写权限。
- 避免同时修改相同资源。按 AGENTS.md 和 Git 工作流保存独立任务与审核记录。

如发现版本、权限、配置、配额、冲突或环境异常，应保留现有工作并协调，不能自行升级、不关闭沙箱、不购买服务。

## 4. GitHub 同步方式

项目负责人最终授权将本次确认及暂定设计摘要公开发布至当前仓库；仓库可见性保持 Public。不要提交凭证、私人邀请链接、个人敏感信息、未经授权的剧情原稿或第三方内容。

文档分支：docs/project-design-sync，基于 INFRA-001 的 e9fea512a3be5a65c952dafff1db5cafa650d317，SYNC-001 已推送提交为 313f6302ba3c2d0cdff1fd0922bab797237a603d。SYNC-002 实际 Fetch 确认共享分支与本地一致，PR #1 当前仍未合并，暂无文档 PR；本次继续维护共享分支。等 INFRA-001 合并后再核对 main 与文档分支的差异，并在授权范围内建立文档 PR。

B 首先确认自己的工作区无未提交变更；如存在变更，先协调。已有本地工程可通过以下命令取得文档分支：

~~~powershell
git status --short --branch
git fetch origin
git switch -c docs/project-design-sync --track origin/docs/project-design-sync
~~~

若本地已有同名分支，在工作区安全并确认 upstream 后使用 git switch docs/project-design-sync 和 git pull --ff-only。同步后用 git rev-parse HEAD 检查实际提交与远端文档分支一致。首次使用时，也可查看远端分支上的 Docs 目录或使用 git clone --branch docs/project-design-sync https://github.com/Swordfinger/Project_Mountain.git。

B 阅读后，由双方记录反馈、文档版本、同意或待修改事项。当前不假设 B 已收件、阅读或审核。

## 5. 下一步与停止点

等待 A、B 审核 SYNC-002 并反馈 TDD-001 至 TDD-006 选择，随后在新的明确授权下继续 TDD-007。技术原型制作、游戏功能实现及长期执行尚未启动，后续任务仍须独立获得授权。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| V0.1 | 2026-12-31 | 改为 GitHub 统一同步，明确分支依赖、读取规则与审核确认方式。 |
| V0.2 | 2026-12-31 | SYNC-002 更新 A 的技术选择、B 待反馈范围、共享文档分支与同步指令，保留 INFRA-001 依赖。 |
