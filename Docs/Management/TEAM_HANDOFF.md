# ProjectMountain — SYNC-003 双人交接

> 项目文档 · SYNC-003 · 版本 V0.3 · 更新日期 2026-12-31
> 决策状态：Kevin 已明确选择 TDD-001 至 TDD-010，Ian 待实际反馈；正式系统实现和验收待开展。
>
> 状态：SYNC-003 维护共享文档分支；已取得 Ian 部分工程报告及 LFS 上传证据，尚未取得其设计确认或 PR 审核结果。

## 1. 阅读顺序

| 文件 | 阅读目的 |
| --- | --- |
| [PROJECT_VISION.md](../Design/PROJECT_VISION.md) | 长期 IP、首作方向及产品边界 |
| [GDD.md](../Design/GDD.md) | GDD-001 至 GDD-011、完整愿景与 MVP |
| [TDD.md](../Design/TDD.md) | Kevin 已确认的 TDD-001 至 TDD-010，最终投影、实现细节及 TDD-011 至 TDD-015 待决策 |
| [AI_PRODUCTION_PIPELINE.md](../Production/AI_PRODUCTION_PIPELINE.md) | 人类与 AI 职责、已验证能力、工具建设 |
| [DECISION_LOG.md](DECISION_LOG.md) | 逐项决策状态及历史依据 |
| [PROJECT_STATUS.md](PROJECT_STATUS.md) | 实际 Git、PR 与独立环境验收记录 |
| TEAM_HANDOFF.md | 本交接清单 |

七份文件按固定路径纳入 Git，保持相对链接及文档版本、更新日期、决策状态和变更记录。现有 GDD V0.1 原文件未找到，V0.2 依据本次创作者指令重建。若 B 持有原文件，请双方核对历史差异后再批准更新。

## 2. 需要 Ian 与 Kevin 确认的内容

- 首作前传倾向及单主角范围；名称、老者与使者的身份关系仍未确定。
- GDD-001 至 GDD-011 机制摘要是否准确保留双方已作决定。
- MVP 暂定规模是否符合前传剧情方向，完整愿景与最小实现范围需分开审议。
- TDD-001、TDD-002 已获 A 确认的架构与目录方向。
- TDD-003 D + P3 为自适应混合视角，双投影原型比较后决定正式投影，四种运行模式是建议；目前未执行原型。
- TDD-004 D + M3 + I2 为模块化混合角色控制、360° 连续移动、独立瞄准、八方向 Sprite 动画以及键鼠、手柄和自定义按键。
- TDD-005 D + H4 + S3 为模块化数据驱动战斗、混合命中检测、分阶段伤害和可组合效果。
- TDD-006 D + P3 + S3 为混合模块化装备、分层属性计算、通用可组合能力系统。
- TDD-007 D + G4 + R3 为混合场景加载、模块化 Prefab 与程序化辅助定向地图、Unity 原生加载和扩展接口。
- TDD-008 D + P3 + N3 + L3 为模块化 AI、多感官、混合导航及分层模拟。
- TDD-009 D + T3 + E4 + F4 为分层事件驱动世界、统一可配置时钟、数据驱动事件、分层势力及区域模拟。
- TDD-010 D + C4 + Q3 为数据驱动叙事、条件与事件对话、原创剧情及规则驱动动态任务。
- Ian 对上述技术选择的实际确认；Camera 参数及投影、数值、正式地图、敌人行为、世界规则和具体剧情内容均未确定，TDD-011 至 TDD-015 保持待决策。
- AI-first 实施职责、权限、成本、质量审核和安全约束。
- 双方各自的工具版本及独立验收记录，尤其 B 的验收证据。

## 3. Ian 的工程验收和 Git 同步

Kevin 使用 Windows，Ian 使用 macOS ARM64，通过同一个 Public GitHub 仓库协作。双方安装路径、Shell 与权限配置可以不同，Unity、依赖版本、Git LFS 规则及共享工程规范保持兼容。按 [环境验收](../DEVELOPMENT_SETUP.md) 与 [项目状态](PROJECT_STATUS.md) 补充各自证据。

- 查看 PR #1，审阅 INFRA-001 工程规范文件，记录实际审核结论。合并须获明确授权。
- Ian 已报告 Mac 端 Unity、Codex、MCP、GitHub 及 LFS 上传测试完成。实际远端 test/ian-lfs-roundtrip 提交 e5d4ec4b6873739752e75873897458fb957dad6e 与 Pointer 已核实；Kevin 的 STEP B06.10.7 两次独立 Windows 下载均 PASS。
- Windows → Mac 反向下载待 Ian 实际验证。在独立临时仓库和空白 LFS 缓存中验证 test/git-lfs-roundtrip，预期 Commit 0007240c093771db5d12131d77e6f283ff9e00ac，文件 Tests/LFS/roundtrip-silence.wav，1048576 字节，SHA-256 3fee593c09bb667e4efc19ac02ea43c5770ede310e70c0eaa0bd4eecfe33d1d5。
- Ian 补充实际工具版本、Unity CLI/Plugin/Skills、Pipeline、实时 Editor 详细结果、主动编译、Domain Reload、Play Mode、反向下载及 PR 审核结果。
- 远端当前未见 Ian 已提交的验收文档或灰盒地图原型。Ian 若在本机开展独立原型，继续保留其成果，协调资源范围并提供实际证据；不假设正式系统已实施。
- 避免同时修改相同资源。按 AGENTS.md 和 Git 工作流保存独立任务与审核记录。

如发现版本、权限、配置、配额、冲突或环境异常，应保留现有工作并协调，不能自行升级、不关闭沙箱、不购买服务。

## 4. GitHub 同步方式

项目负责人最终授权将本次确认及暂定设计摘要公开发布至当前仓库；仓库可见性保持 Public。不要提交凭证、私人邀请链接、个人敏感信息、未经授权的剧情原稿或第三方内容。

文档分支：docs/project-design-sync，依赖 INFRA-001。SYNC-002 已推送提交为 494ef5bd8880e51933794bdba612b7ce06860171；SYNC-003 实际 Fetch 确认共享分支与本地一致，并发现 Ian 的 LFS 测试分支。PR #1 仍未合并且没有 Review，暂无文档 PR；本次继续维护共享分支。等 INFRA-001 合并后核对 main 与文档分支的差异，并在授权范围内建立文档 PR。

Ian 首先确认自己的工作区无未提交变更；如存在变更或正在进行独立地图原型，先保留成果并协调。Mac 终端可通过以下命令取得文档分支：

~~~bash
git status --short --branch
git fetch origin
git switch -c docs/project-design-sync --track origin/docs/project-design-sync
~~~

若本地已有同名分支，在工作区安全并确认 upstream 后使用 git switch docs/project-design-sync 和 git pull --ff-only。同步后用 git rev-parse HEAD 检查实际提交与远端文档分支一致。首次使用时，也可查看远端分支上的 Docs 目录或使用 git clone --branch docs/project-design-sync https://github.com/Swordfinger/Project_Mountain.git。

Ian 阅读后，由双方记录反馈、文档版本、同意或待修改事项。当前不假设 Ian 已阅读、确认技术选择或审阅 PR。

## 5. 下一步与停止点

等待 Kevin、Ian 审核 SYNC-003 并反馈 TDD-001 至 TDD-010 选择，随后在新的明确授权下继续 TDD-011。本次不创建技术原型或实施游戏功能，后续任务仍须独立获得授权。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| V0.1 | 2026-12-31 | 改为 GitHub 统一同步，明确分支依赖、读取规则与审核确认方式。 |
| V0.2 | 2026-12-31 | SYNC-002 更新 A 的技术选择、B 待反馈范围、共享文档分支与同步指令，保留 INFRA-001 依赖。 |
| V0.3 | 2026-12-31 | SYNC-003 更新 Kevin/Ian 双平台身份、TDD-007 至 TDD-010、跨平台传输实际证据、Mac 同步方式及待审核事项。 |
